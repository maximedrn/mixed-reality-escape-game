"""Keep a measured limp in the local frame of the navigation agent."""

from __future__ import annotations

import numpy as np
from scipy.ndimage import gaussian_filter1d

from src.config.runtime import settings

# Number of keys at 24 Hz, including the shared seam.
from src.utils import animation as motion

GAIT = {
    "walk": 85,
    "walk_start": 43,
    "walk_stop": 43,
    "door_walk": 61,
}
REFERENCE = "captures-walk_1"


def ease(a: float, b: float, t: np.ndarray) -> np.ndarray:
    """Apply a smooth acceleration curve to one stride phase."""
    u = np.clip((t - a) / (b - a), 0, 1)
    return u**3 * (10 + u * (6 * u - 15))


class Limp:
    """Left leg bears weight before the right leg is pulled forward."""

    def __init__(
        self, family: str, time: np.ndarray, capture: np.ndarray, scale: float
    ) -> None:
        """Extract a left step and the delayed right-foot drag."""
        self.params = settings()["direction"]
        self.door = family == motion.DOOR_WALK
        steps = 2 if family == motion.WALK else 1
        self.phase = p = time * steps % 1
        self.stride = (
            self.params["base_speed"] * (1.5 if self.door else 1.75) / scale
        )
        # The second stride is clear of the lead-in and the change of
        # direction. Use its actual lift and weight transfer, without
        # inheriting the turn or applying the performer's travel twice.
        sample = capture[146:246]

        def cycle(values: np.ndarray, width: float) -> np.ndarray:
            """Smooth across the stride boundary before resampling."""
            shape = gaussian_filter1d(values, width, mode="wrap")
            return np.interp(
                p, np.arange(len(shape)) / len(shape), shape, period=1
            )

        lift = sample[:, 46, 2]
        self.lift = cycle(lift - lift.min(), 3.8) * self.params["left_lift"]
        self.lift *= ease(0.025, 0.13, p) * (1 - ease(0.34, 0.455, p))
        self.weight = cycle(sample[:, 0, 2] - sample[:, 0, 2].mean(), 5)
        if self.door:
            self.lift = (
                self.params["door_lift"]
                * np.sin(np.pi * np.clip((p - 0.025) / 0.42, 0, 1)) ** 3
            )
            self.stride *= 0.85
        self.load = np.sin(2 * np.pi * (p - 0.29))
        self.drive = ease(0.055, 0.425, p)
        self.drag = self.trailing(p)

    def trailing(self, phase: np.ndarray) -> np.ndarray:
        """Delay the grounded right foot while the left takes the load."""
        if self.door:
            return ease(0.465, 0.965, phase)
        # Remain weighted after touchdown and scrape into the next
        # cycle, without a sudden pull to catch the other foot.
        start, duration = (
            self.params["drag_start"],
            self.params["drag_duration"],
        )
        cycle = np.floor(phase - start)
        u = np.clip((phase - start - cycle) / duration, 0, 1)
        return cycle + u * u * (3 - 2 * u)

    def pelvis(self) -> np.ndarray:
        """Offset the hips to balance the weight over the supporting leg."""
        # Drop onto the sound leg, then take the weight off the weak one.
        return np.column_stack(
            (
                0.002 + (0.008 if self.door else 0.026) * self.load,
                0.048 + 0.007 * np.sin(2 * np.pi * self.phase),
                0.594 + 0.78 * self.weight,
            )
        )

    def foot(self, goal: np.ndarray, sign: int) -> np.ndarray:
        """Set the ankle goal for one leg and return its yaw."""
        p = self.phase
        left = sign > 0
        if left:
            goal[:, 2] += self.lift
        # During stance the travel of the root exactly cancels the motion
        # of the lead foot. The trailing leg takes longer to catch up.
        if left:
            goal[:, 1] += self.stride * (p - self.drive + 0.145)
            goal[:, 0] += 0.16 * self.lift
        else:
            goal[:, 1] += self.stride * (
                p - self.drag - (0.092 if self.door else 0.108)
            )
        return np.zeros_like(p)

    def swing(self) -> np.ndarray:
        """Apply the small arm swing opposite the leading foot."""
        # Delay the shoulder response by two keys and wrap the signal
        # across the seam so that elbows don't hitch on the next step.
        p = (self.phase - 0.06) % 1
        shift = ease(0.055, 0.425, p) - self.trailing(p)
        return 0.088 * (shift - 0.45)
