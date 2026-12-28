"""Deflect a hand away from the torso and limbs using a shoulder swing."""

from __future__ import annotations

import math

import numpy as np
from mathutils import Matrix, Vector

RIG = "mixamorig:"
SIDES = ("Left", "Right")
STEP = math.radians(2)
PADDING = 0.008
EPSILON = 1e-10
LEAD = 0.14
MAX_SWING = math.radians(125)
TORSO = (
    ("Hips", "Spine", 0.097),
    ("Spine", "Spine1", 0.069),
    ("Spine1", "Spine2", 0.081),
    ("Spine2", "Neck", 0.090),
    ("Neck", "Head", 0.059),
    ("Head", "Head", 0.082),
)
LEGS = (
    ("UpLeg", "Leg", 0.057),
    ("Leg", "Foot", 0.043),
    ("Foot", "ToeBase", 0.060),
)
FINGERS = ("Thumb", "Index", "Middle", "Ring", "Pinky")
TIP_LENGTH = 0.045


def points(poses: list[dict]) -> dict[str, np.ndarray]:
    """Collect pivot positions in a compact frame-major layout."""
    return {
        name.removeprefix(RIG): np.array(
            [p[name].translation for p in poses], dtype=float
        )
        for name in poses[0]
    }


def volumes(joints: dict, side: str) -> tuple[np.ndarray, ...]:
    """Construct the body and opposing arm capsules in model metres."""
    other = SIDES[1] if side == SIDES[0] else SIDES[0]
    segments = list(TORSO)
    for label in SIDES:
        segments.extend((label + a, label + b, r) for a, b, r in LEGS)
        segments.append((label + "Shoulder", label + "Arm", 0.043))
    segments.extend(
        [
            (other + "Arm", other + "ForeArm", 0.038),
            (other + "ForeArm", other + "Hand", 0.035),
            (other + "Hand", other + "HandMiddle3", 0.048),
        ]
    )
    base = np.stack([joints[a] for a, _, _ in segments], axis=1)
    delta = np.stack([joints[b] for _, b, _ in segments], axis=1) - base
    radii = np.array([r for _, _, r in segments])
    return base, delta, radii


def probes(joints: dict, side: str) -> tuple[np.ndarray, np.ndarray]:
    """Enclose the palm, knuckles and the unrigged ends of the claws."""
    hand = side + "Hand"
    wrist = joints[hand]
    middle = joints[hand + "Middle1"]
    cloud = [wrist, (wrist + middle) / 2, middle]
    radii = [0.034, 0.049, 0.047]
    for finger in FINGERS:
        second = joints[hand + finger + "2"]
        third = joints[hand + finger + "3"]
        direction = third - second
        length = np.linalg.norm(direction, axis=1, keepdims=True)
        end = third + direction * TIP_LENGTH / np.maximum(length, EPSILON)
        cloud.extend([second, third, (third + end) / 2, end])
        radii.extend([0.024, 0.023, 0.022, 0.018])
    return np.stack(cloud, axis=1), np.array(radii)


def distances(
    cloud: np.ndarray,
    radii: np.ndarray,
    body: tuple[np.ndarray, ...],
    indices: np.ndarray,
) -> np.ndarray:
    """Minimum signed gap per frame across all hand/body pairs."""
    base, delta, thickness = body
    start = base[indices, None, :, :]
    segment = delta[indices, None, :, :]
    diff = cloud[:, :, None, :] - start
    scalar = np.einsum("...i,...i->...", diff, segment)
    length = np.einsum("...i,...i->...", segment, segment)
    t = np.clip(scalar / np.maximum(length, EPSILON), 0, 1)
    diff -= t[..., None] * segment
    gap = np.sqrt(np.einsum("...i,...i->...", diff, diff))
    return (gap - radii[None, :, None] - thickness).min(axis=(1, 2))


def arc(
    origin: np.ndarray,
    outward: np.ndarray,
    cloud: np.ndarray,
    radii: np.ndarray,
    body: tuple,
    fps: float,
) -> tuple:
    """Search one shoulder arc without changing the elbow or fingers."""
    ray = cloud[:, 1] - origin
    axes = np.cross(ray, outward)
    axes /= np.maximum(np.linalg.norm(axes, axis=1, keepdims=True), EPSILON)
    rel = cloud - origin[:, None, :]
    along = axes[:, None, :] * np.einsum("fpi,fi->fp", rel, axes)[:, :, None]
    radial = rel - along
    tangents = np.cross(axes[:, None, :], radial)
    angles = np.zeros(len(origin))
    samples = np.arange(len(origin))

    def evaluate(indices: np.ndarray) -> np.ndarray:
        angle = angles[indices, None, None]
        moved = (
            origin[indices, None, :]
            + along[indices]
            + radial[indices] * np.cos(angle)
            + tangents[indices] * np.sin(angle)
        )
        return distances(moved, radii, body, indices)

    # Spread the minimum displacement over the neighbouring frames. A
    # final projection after blending makes the clearance a hard limit.
    window = max(1, round(LEAD * fps))
    for _ in range(3):
        missing = samples[evaluate(samples) < PADDING]
        if not len(missing):
            break
        while len(missing):
            angles[missing] += STEP
            failed = evaluate(missing) < PADDING
            missing = missing[failed & (angles[missing] < MAX_SWING)]
        padded = np.pad(angles, window, mode="edge")
        envelope = np.lib.stride_tricks.sliding_window_view(
            padded, 2 * window + 1
        ).max(axis=1)
        kernel = np.hanning(2 * window + 1)
        angles = np.maximum(
            angles,
            np.convolve(
                np.pad(envelope, window, mode="edge"),
                kernel / kernel.sum(),
                mode="valid",
            ),
        )
    after = evaluate(samples)
    changes = np.diff(axes * angles[:, None], axis=0)
    cost = (
        angles.max()
        + np.mean(angles)
        + 2 * np.linalg.norm(changes, axis=1).max(initial=0)
    )
    if after.min() < 0:
        cost += math.tau
    return cost, axes, angles, after


def solve(poses: list[dict], side: str, fps: float) -> dict:
    """Prefer a forward slide around the ribs over spreading the elbows."""
    joints = points(poses)
    body = volumes(joints, side)
    cloud, radii = probes(joints, side)
    origin = joints[side + "Arm"]
    other = SIDES[1] if side == SIDES[0] else SIDES[0]
    outward = origin - joints[other + "Arm"]
    forward = np.cross(joints["LeftUpLeg"] - joints["RightUpLeg"], [0, 0, 1])
    before = distances(cloud, radii, body, np.arange(len(poses)))
    # Keep one avoidance direction per take to prevent alternating sides.
    candidates = [
        arc(origin, outward + forward * bias, cloud, radii, body, fps)
        for bias in (2.5, 0.0, 6.0)
    ]
    _, axes, angles, after = min(candidates, key=lambda item: item[0])
    prefix = RIG + side
    affected = [name for name in poses[0] if name.startswith(prefix + "Hand")]
    affected.extend([prefix + "Arm", prefix + "ForeArm"])
    for frame in np.flatnonzero(angles):
        pivot = Vector(origin[frame])
        rotation = Matrix.Rotation(
            float(angles[frame]), 4, Vector(axes[frame])
        )
        adjustment = (
            Matrix.Translation(pivot) @ rotation @ Matrix.Translation(-pivot)
        )
        for name in affected:
            poses[frame][name] = adjustment @ poses[frame][name]
    return {
        "before_gap_m": float(before.min()),
        "after_gap_m": float(after.min()),
        "adjusted_frames": int(np.count_nonzero(angles)),
        "peak_swing_deg": float(np.rad2deg(angles.max())),
        "swing_deg": np.rad2deg(angles).round(4).tolist(),
    }
