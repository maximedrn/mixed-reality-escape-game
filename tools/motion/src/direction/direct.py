"""Direct Blender poses in world coordinates, using model metres."""

from __future__ import annotations

import json
import sys
from pathlib import Path

import numpy as np
from scipy.ndimage import gaussian_filter1d
from scipy.spatial.transform import Rotation

from src.config.runtime import finger_angles, settings
from src.direction.gait import GAIT, REFERENCE, Limp
from src.utils import animation as motion

BONE_LENGTH_EPSILON_M: float = 0.00003
ROTATION_EPSILON: float = 0.0001
HEAD_JOINT: int = 5
TORSO_JOINTS: int = 6
DISTAL_JOINT: int = 2
SOLE_DEPTH_M: float = 0.013
TOE_END_M: float = -0.04
HEEL_START_M: float = 0.01

X, Y, Z = np.eye(3)
IDENTITY = np.eye(3)
SIDES = (("Left", 1), ("Right", -1))
STILL = {
    "idle",
    "idle_exhausted",
    "alert",
    "look_around",
    "look_down",
    "target_lost",
    "hit_reaction",
    "stunned",
    "stun_recovery",
}
MOVING = {
    "walk",
    "walk_start",
    "walk_stop",
    "door_walk",
    "turn_left",
    "turn_right",
    "door_duck",
    "door_stand",
}
ATTACKS = {
    "attack_backhand",
    "attack_down",
    "attack_up",
    "attack_final",
}
PROPS = {
    "barrel_open",
    "barrel_close",
    "barrel_drop",
    "chest_open",
    "locker_open",
    "locker_close",
    "curtain_open_left",
    "curtain_open_right",
}


def unit(v: np.ndarray) -> np.ndarray:
    """Normalize each vector without amplifying zero-length samples."""
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-10)


def dot(a: np.ndarray, b: np.ndarray) -> np.ndarray:
    """Keep the last dimension for broadcasting along a limb."""
    return np.sum(a * b, axis=-1, keepdims=True)


def mv(m: np.ndarray, v: np.ndarray) -> np.ndarray:
    """Apply one rotation per sample to a vector track."""
    return np.einsum("...ij,...j->...i", m, v)


def mat(v: np.ndarray) -> np.ndarray:
    """Transpose only the matrix axes of a batched rotation."""
    return np.swapaxes(v, -1, -2)


def frame(a: np.ndarray, b: np.ndarray) -> np.ndarray:
    """Build a proper basis even when a wrist or limb changes heading."""
    a = unit(a)
    c = unit(np.cross(a, b))
    return np.stack(np.broadcast_arrays(a, np.cross(c, a), c), axis=-1)


def rot(axis: np.ndarray, angle: np.ndarray | float) -> np.ndarray:
    """Turn a unit axis and angles in degrees into rotation matrices."""
    v = np.radians(np.asarray(angle))[..., None] * axis
    return (
        Rotation.from_rotvec(v.reshape(-1, 3))
        .as_matrix()
        .reshape((*v.shape[:-1], 3, 3))
    )


def mix(a: np.ndarray, b: np.ndarray, w: np.ndarray | float) -> np.ndarray:
    """Interpolate positions along the final coordinate axis."""
    return a + (b - a) * np.asarray(w)[..., None]


def blend(a: np.ndarray, b: np.ndarray, w: np.ndarray | float) -> np.ndarray:
    """Blend joint orientations in rotation-vector space."""
    delta = b @ mat(a)
    rv = Rotation.from_matrix(delta).as_rotvec() * np.asarray(w)[..., None]
    return Rotation.from_rotvec(rv).as_matrix() @ a


def smooth(
    a: np.ndarray | float, b: np.ndarray | float, t: np.ndarray
) -> np.ndarray:
    """Ease into and out of a normalized time window."""
    v = np.clip((t - a) / (b - a), 0, 1)
    return v * v * (3 - 2 * v)


def drive(start: float, end: float, t: np.ndarray) -> np.ndarray:
    """Accelerate through the arc before braking near the end stop."""
    u = np.clip((t - start) / (end - start), 0, 1)
    return u**3 * (4 - 3 * u)


def pulse(t: np.ndarray, a: float, b: float, c: float, d: float) -> np.ndarray:
    """Combine entry and exit ramps around a held pose."""
    return smooth(a, b, t) * (1 - smooth(c, d, t))


class PoseLibrary:
    """Bind the rig, controls and sampling metadata to one build."""

    def __init__(self, root: Path, output: Path) -> None:
        """Load the selected rig without changing its stored poses."""
        self.root = root
        self.output = output
        self.data = json.loads(
            (root / "view.json").read_text(encoding="utf-8")
        )
        self.bones = self.data["bones"]
        self.parents = self.data["parents"]
        self.bind = np.linalg.inv(self.data["inverse"])
        self.rest = self.bind[:, :3, 3]
        self.axes = self.bind[:, :3, :3]
        self.params = settings()["direction"]
        self.prefab_scale = self.params["prefab_scale"]
        self.neck_height = self.params["neck_height"] / self.prefab_scale
        self.finger_angles = finger_angles()
        self.table_top = self.params["table_top"]
        self.table_edge = self.params["table_edge"]
        self.palm_depth = self.params["palm_depth"]
        self.lid_side = self.params["lid_side"]
        self.release = self.params["release"]
        self.pads = self.contacts()

    def source(self, key: str) -> np.ndarray:
        """Read joint positions and quaternions in the rig's bone order."""
        return (
            np.fromfile(self.root / (key + ".bin"), "<f4")
            .reshape(-1, len(self.bones), 7)
            .astype(float)
        )

    def rotations(self, raw: np.ndarray) -> np.ndarray:
        """Convert the recorded quaternions to world-space bases."""
        return Rotation.from_quat(
            raw[:, :, 3:].reshape(-1, 4)
        ).as_matrix().reshape(len(raw), -1, 3, 3) @ mat(self.axes)

    def skin_field(self, key: str, dtype: str = "f") -> np.ndarray:
        """Read one component of the packed skinned mesh."""
        offset, n = self.data["skin"][key]
        return np.fromfile(
            self.root / "skin.bin", dtype=dtype, count=n, offset=offset
        )

    def contacts(
        self,
    ) -> dict[tuple[str, str], list[tuple[int, np.ndarray, np.ndarray]]]:
        """Select weighted heel and toe vertices from the rest mesh."""
        # Keep only vertices on the support pads, including ankle skin weights.
        xyz = self.skin_field("xyz").reshape(-1, 3)
        weights = self.skin_field("weights").reshape(-1, 12)
        ids = self.skin_field("joints", "u1").reshape(-1, 12)
        pads = {}
        for side, sign in SIDES:
            for name, region in (
                ("heel", xyz[:, 1] > HEEL_START_M),
                ("toe", xyz[:, 1] < TOE_END_M),
            ):
                indices = np.flatnonzero(
                    region
                    & (xyz[:, 0] * sign > 0)
                    & (xyz[:, 2] < SOLE_DEPTH_M)
                )
                _, unique = np.unique(xyz[indices], axis=0, return_index=True)
                indices = indices[unique]
                pads[side, name] = [
                    (
                        j,
                        (xyz[indices] - self.rest[j]),
                        np.sum(weights[indices] * (ids[indices] == j), axis=1),
                    )
                    for j in np.unique(ids[indices][weights[indices] > 0])
                ]
        return pads

    def idx(self, key: str) -> int:
        """Find a deform joint in the shared bone order."""
        return self.bones.index(key)

    def directed_clips(self) -> list[dict]:
        """Choose one performance per action in the Unity controller."""
        takes = {
            f"{action}_{number}"
            for action, number in settings()["selection"].items()
        }
        available = {
            c["name"]
            for c in self.data["clips"]
            if c["set"] == motion.CAPTURES
        }
        if missing := sorted(takes - available):
            raise ValueError(f"Missing selected interaction takes: {missing}")
        clips = [
            c
            for c in self.data["clips"]
            if (
                c["set"] == motion.UNITY
                and c["family"] in STILL | MOVING | {"look_under_table"}
            )
            or (c["set"] == motion.CAPTURES and c["name"] in takes)
        ]
        opening = next(c for c in clips if c["family"] == motion.LOCKER_OPEN)
        clips.append(
            dict(
                opening,
                id=opening["id"].replace("locker_open", "locker_close"),
                name=opening["name"].replace("locker_open", "locker_close"),
                family="locker_close",
            )
        )
        hit = next(c for c in clips if c["family"] == motion.HIT_REACTION)
        clips.append(
            dict(
                hit,
                id="unity-hit_to_stunned",
                family="hit_to_stunned",
                name="hit_to_stunned",
            )
        )
        lid = next(c for c in clips if c["family"] == motion.BARREL_OPEN)
        for action in ("barrel_close", "barrel_drop"):
            clips.append(
                dict(
                    lid,
                    id=lid["id"].replace("barrel_open", action),
                    name=lid["name"].replace("barrel_open", action),
                    family=action,
                )
            )
        if len(clips) != motion.ACTION_COUNT:
            raise ValueError("The complete set of 31 actions is required.")
        priority = {
            "idle": 0,
            "walk": 1,
            "door_walk": 1,
            "stunned": 1,
            "hit_to_stunned": 3,
        }
        return sorted(clips, key=lambda c: priority.get(c["family"], 2))


def xyz(
    x: np.ndarray | float, y: np.ndarray | float, z: np.ndarray | float
) -> np.ndarray:
    """Broadcast each axis over the same timeline."""
    return np.stack(np.broadcast_arrays(x, y, z), axis=-1)


class Pose:
    """World-space direction with a single FK root and length-preserving IK."""

    def __init__(self, library: PoseLibrary, c: dict) -> None:
        """Resample the chosen input and derive the action's timing."""
        self.library = library
        self.c = c
        self.family = c["family"]
        self.fps = c["fps"]
        self.raw = self.library.source(c["file"].removesuffix(".bin"))
        lengths = {
            **GAIT,
            "stun_recovery": 45,
            "hit_to_stunned": 22,
            "target_lost": 101,
            "barrel_open": 141,
            "barrel_close": 89,
            "barrel_drop": 45,
        }
        if self.family in lengths:
            frames = lengths[self.family]
            self.raw = self.raw[
                np.linspace(0, len(self.raw) - 1, frames).round().astype(int)
            ]
        self.n = len(self.raw)
        self.t = np.linspace(0, 1, self.n)
        # The two exits share the same held key, including every finger.
        self.phase = self.t
        if self.family == motion.BARREL_OPEN:
            self.t = self.phase * (140 / 228)
        elif self.family in ("barrel_close", "barrel_drop"):
            self.t = (140 + 88 * self.phase) / 228
        self.pivot = False
        self.gait = (
            Limp(
                self.family,
                self.t,
                self.library.source(REFERENCE),
                self.library.prefab_scale,
            )
            if self.family in GAIT
            else None
        )
        self.pos = self.raw[:, :, :3].copy()
        self.d = self.library.rotations(self.raw)
        self.original = self.d.copy()
        self.variant = (c["variant"] or 1) - 1
        self.unity = c["set"] == motion.UNITY
        self.yaw = np.zeros(self.n)
        self.heading = np.broadcast_to(IDENTITY, (self.n, 3, 3)).copy()
        # The blow crosses the player at the existing impact event. Keep
        # the fast part in seconds despite different lengths of the takes.
        duration = (self.n - 1) / self.fps
        half = np.clip(0.17 / duration, 0.045, 0.105)
        # Peak velocity comes just after the line of impact.
        self.strike = drive(0.52 - 1.30 * half, 0.52 + 0.95 * half, self.t)
        self.hold = pulse(self.t, 0.015, 0.415, 0.68, 0.99)
        self.table = pulse(self.t, 0.01, 0.355, 0.665, 0.995)
        self.stagger = (
            1 - smooth(0, 0.96, self.t)
            if self.family == motion.STUN_RECOVERY
            else np.ones(self.n)
        )
        self.swing = np.zeros(self.n)
        self.angle = np.zeros(self.n)

    def smooth(self, v: np.ndarray, s: float = 0.09) -> np.ndarray:
        """Express the temporal filter width in seconds."""
        return gaussian_filter1d(v, s * self.fps, axis=0, mode="nearest")

    def place(self, j: int) -> np.ndarray:
        """Rebuild the joint position from its parent's orientation."""
        parent = self.library.parents[j]
        self.pos[:, j] = self.pos[:, parent] + mv(
            self.d[:, parent], self.library.rest[j] - self.library.rest[parent]
        )
        return self.pos[:, j]

    def ik(
        self,
        upper: str,
        lower: str,
        tip: str,
        target: np.ndarray,
        pole: np.ndarray,
    ) -> np.ndarray:
        """Fix the end point on the intersection of two bone-length spheres."""
        i, j, k = map(self.library.idx, (upper, lower, tip))
        base = self.place(i)
        u = self.library.rest[j] - self.library.rest[i]
        v = self.library.rest[k] - self.library.rest[j]
        a, b = np.linalg.norm(u), np.linalg.norm(v)
        reach = target - base
        line = unit(reach)
        length = np.clip(
            np.linalg.norm(reach, axis=1), abs(a - b) + 0.002, a + b - 0.00012
        )
        along = (a * a - b * b + length * length) / (2 * length)
        lift = np.sqrt(np.maximum(a * a - along**2, 0))
        side = unit(pole - line * dot(pole, line))
        seg = line * along[:, None] + side * lift[:, None]
        # Rotate the original bend plane with the limb to avoid forearm roll.
        normal = unit(np.cross(seg, line))
        n0 = unit(np.cross(u, v))
        self.d[:, i] = frame(seg, normal) @ frame(u, n0).T
        self.place(j)
        self.d[:, j] = (
            frame(line * length[:, None] - seg, normal) @ frame(v, n0).T
        )
        return self.place(k)

    def stationary(self) -> None:
        """Keep the pelvis anchored during gestures with planted feet."""
        # Keep the same asymmetric stance between idle and alert.
        idle = self.library.source("unity-idle")[:1]
        self.pos[:, 0] = idle[0, 0, :3]
        self.d[:, 0] = self.library.rotations(idle)[0, 0]
        if self.family == motion.LOOK_UNDER_TABLE:
            # Share the descent across the knees and the spine. Reserve
            # enough vertical room above the skull for the board itself.
            depth = self.table
            self.pos[:, 0, 2] += depth * (0.406 - self.pos[:, 0, 2])
            self.pos[:, 0, 1] += depth * (0.146 - self.pos[:, 0, 1])
            self.d[:, 0] = blend(self.d[:, 0], rot(X, 69), depth)
        elif self.family in ("stunned", "stun_recovery"):
            phase = 2 * np.pi * self.t
            weight = self.stagger
            sway = (np.sin(phase) + 0.27 * np.sin(phase * 2)) * weight
            if self.family == motion.STUN_RECOVERY:
                sway *= 0.36
            self.pos[:, 0, 0] += 0.015 * sway
            self.pos[:, 0, 2] -= 0.008 * weight + 0.005 * sway * sway
            self.d[:, 0] = rot(Y, 3.8 * sway) @ self.d[:, 0]
        self.legs(False)

    def pad(self, side: str, name: str) -> np.ndarray:
        """Evaluate the weighted skin under a heel or toe."""
        return sum(
            ((self.d[:, j, 2] @ points.T) + self.pos[:, j, 2, None]) * w
            for j, points, w in self.library.pads[side, name]
        ).min(axis=1)

    def legs(self, moving: bool) -> None:
        """Fit both knees to the stance and enforce ground contact."""
        feet = []
        door = self.family.startswith("door")
        for side, sign in SIDES:
            j = self.library.idx(side + "Foot")
            goal = np.broadcast_to(self.library.rest[j], (self.n, 3)).copy()
            yaw = np.zeros(self.n)
            if self.pivot:
                # The lead foot replants once. The loaded right sole stays
                # down and describes a slower arc after the body turns.
                t = self.t
                phase = (
                    smooth(0.24, 0.57, t)
                    if sign > 0
                    else smooth(0.43, 0.965, t)
                )
                relative = self.degrees * (phase - self.rotation)
                goal[:] = mv(rot(Z, relative), self.library.rest[j])
                if sign > 0:
                    arc = np.sin(np.pi * np.clip((t - 0.22) / 0.38, 0, 1)) ** 2
                    goal[:, 2] += 0.037 * arc
                    goal[:, 0] += 0.016 * arc
                else:
                    goal[:, 0] -= 0.026 * np.sin(np.pi * phase)
                yaw = np.radians(relative)
            elif self.gait:
                yaw = self.gait.foot(goal, sign)
            elif moving:
                ankle = self.raw[:, j, :3].copy()
                delta = self.raw[:, j + 1, :3] - ankle
                yaw = np.unwrap(
                    np.arctan2(delta[:, 0], -delta[:, 1])
                ) - np.arctan2(
                    self.library.rest[j + 1, 0] - self.library.rest[j, 0],
                    self.library.rest[j, 1] - self.library.rest[j + 1, 1],
                )
                yaw = self.smooth(yaw, 0.09 if door else 0.045)
                height = np.maximum(
                    ankle[:, 2] - np.percentile(ankle[:, 2], 5) - 0.001, 0
                )
                goal[:, :2] = self.smooth(
                    ankle[:, :2], 0.067 if door else 0.018
                )
                goal[:, 2] += self.smooth(height, 0.048 if door else 0.018)
            if door and self.unity:
                # The jamb test includes a capsule around the knee. Align the
                # stance to the threshold as well as narrowing the foot spread.
                goal[:, 0] = 0.067 * sign
                yaw[:] = 0
            feet.append([goal, yaw])
        # Ensure at least one sole is down. Pitch is calibrated on LOD0 heel
        # and forefoot vertices, rather than flattening the ankle-to-toe bones.
        lift = np.minimum(
            feet[0][0][:, 2] - self.library.rest[46, 2],
            feet[1][0][:, 2] - self.library.rest[50, 2],
        )
        for (side, sign), (goal, _yaw) in zip(SIDES, feet, strict=True):
            j = self.library.idx(side + "Foot")
            goal[:, 2] -= lift
            if sign < 0 and (self.gait or self.pivot):
                # The lame foot glides horizontally for the entire stride.
                goal[:, 2] = self.library.rest[j, 2]
            goal[:, 2] -= 0.005
        # Lower the pelvis where a fully planted ankle would be out of reach.
        for (side, _sign), (goal, _yaw) in zip(SIDES, feet, strict=True):
            j = self.library.idx(side + "UpLeg")
            thigh = self.place(j)
            maximum = (
                np.linalg.norm(self.library.rest[j] - self.library.rest[j + 1])
                + np.linalg.norm(
                    self.library.rest[j + 2] - self.library.rest[j + 1]
                )
                - 0.001
            )
            z = np.sqrt(
                np.maximum(
                    0.001,
                    maximum**2
                    - np.sum((thigh[:, :2] - goal[:, :2]) ** 2, axis=1),
                )
            )
            self.pos[:, 0, 2] -= np.maximum(thigh[:, 2] - goal[:, 2] - z, 0)
        for (side, sign), (goal, yaw) in zip(SIDES, feet, strict=True):
            j = self.library.idx(side + "Foot")
            plane = rot(Z, np.degrees(yaw))
            # Captures have free yaw and need the original knee plane.
            # Only the navigation clip runs in the aligned doorway frame.
            outward = 0.015 if door and self.unity else 0.14
            pole = mv(plane, xyz(outward * sign, -1, 0))
            height = goal[:, 2] - self.library.rest[j, 2] + 0.005
            pitch = np.full(self.n, -3.22 if sign > 0 else -4.06)
            for _ in range(4):
                self.ik(
                    side + "UpLeg", side + "Leg", side + "Foot", goal, pole
                )
                self.d[:, j] = plane @ rot(X, pitch)
                self.d[:, j + 1] = self.d[:, j]
                self.place(j + 1)
                heel = self.pad(side, "heel")
                toe = self.pad(side, "toe")
                # Linearise the two contacts about the ankle. Re-evaluate the
                # weighted heel after the shin moves, including in the limp.
                pitch -= np.degrees((heel - toe) / 0.097)
                goal[:, 2] += height - (0.8 * heel + 0.2 * toe)

    def travel(self) -> None:
        """Remove drift from clips driven by Unity navigation."""
        if self.gait:
            gait = self.gait
            self.pos[:, 0] = gait.pelvis()
            self.d[:, 0] = self.heading @ rot(Y, -3 * gait.load) @ rot(X, -3)
            self.legs(True)
            self.swing = gait.swing()
            return
        door = self.family.startswith("door")
        if door:
            self.pos[:, 0] = self.smooth(self.pos[:, 0], 0.085)
        yaw = np.unwrap(np.arctan2(self.d[:, 0, 1, 0], self.d[:, 0, 0, 0]))
        self.yaw = np.degrees(self.smooth(yaw, 0.092))
        if not self.family.startswith("turn"):
            self.yaw.fill(0)
            for k in range(6):
                world = self.d[:, k]
                angle = np.degrees(np.arctan2(-world[:, 0, 1], world[:, 1, 1]))
                self.d[:, k] = rot(Z, -angle) @ world
        self.heading = rot(Z, self.yaw)
        if door:
            self.d[:, 0] = self.heading @ rot(X, -3)
        self.legs(True)
        lag = max(1, round(0.085 * self.fps))
        # The opposite foot drives the swing, delayed by the arm's inertia.
        stride = dot(self.pos[:, 46] - self.pos[:, 50], mv(self.heading, Y))[
            :, 0
        ]
        signal = self.smooth(stride, 0.105)
        self.swing = np.clip(
            np.interp(np.arange(self.n) - lag, np.arange(self.n), signal)
            * 0.32,
            -0.062,
            0.062,
        )
        if self.family.startswith("turn"):
            omega = self.smooth(np.gradient(self.yaw) * self.fps, 0.1)
            self.swing += np.clip(omega * 0.00051, -0.066, 0.066)
        if self.unity and self.family in ("walk", "door_walk"):
            self.swing -= self.t * (self.swing[-1] - self.swing[0])

    def torso(self) -> None:
        """Distribute the gesture between the spine, neck and head."""
        f, t = self.family, self.t
        dur = (self.n - 1) / self.fps
        cycles = max(
            1,
            round(
                dur
                / (
                    2.05
                    if f == motion.IDLE_EXHAUSTED
                    else self.library.params["breath_seconds"]
                )
            ),
        )
        if f == motion.IDLE_EXHAUSTED:
            # One longer breath even in the short captures.
            cycles = min(1.0, dur / 4.5)
            if self.unity:
                cycles = 1.0
        wave = np.sin(2 * np.pi * cycles * t)
        self.angle = wave
        pitch = 28 + 0 * t
        look = 21 + 0 * t
        gaze = t * 0
        twist = t * 0
        if f in ("idle", "idle_exhausted"):
            amount = (
                self.library.params["exhaustion_amplitude"]
                if f == motion.IDLE_EXHAUSTED
                else 1
            ) * (1 + 0.045 * self.variant)
            pitch += amount * (
                1.9 * wave + (1.35 if f == motion.IDLE_EXHAUSTED else 0)
            )
            look += amount * (
                3.25 * np.sin(2 * np.pi * cycles * t - 0.42) + 1.32
            )
        elif f == motion.ALERT:
            look -= 25 * smooth(0.02, 0.58, t)
        elif f == motion.TARGET_LOST:
            # One search sweep, framed by stillness on both sides.
            gaze = 59 * (
                smooth(0.155, 0.355, t)
                - 2 * smooth(0.39, 0.68, t)
                + smooth(0.752, 0.865, t)
            )
        elif f == motion.LOOK_AROUND:
            gaze = (
                (1 if self.variant % 2 == 0 else -1)
                * 44
                * np.sin(2 * np.pi * t)
                * pulse(t, 0, 0.12, 0.88, 1)
            )
        elif f == motion.LOOK_DOWN:
            look += 35 * pulse(t, 0.02, 0.4, 0.79, 1)
        elif f == motion.HIT_REACTION:
            amount = pulse(t, 0, 0.23, 0.31, 1)
            pitch -= 12 * amount
            look -= 18 * amount
        elif f in ("stunned", "stun_recovery"):
            amount = self.stagger
            if f == motion.STUNNED:
                amount = 1 - 0.065 * np.sin(2 * np.pi * t) ** 2
            pitch += 13 * amount
            look += 38 * amount
            twist = 2.2 * amount * np.sin(2 * np.pi * t)
            if f == motion.STUN_RECOVERY:
                self.angle *= self.stagger
        elif f == motion.LOOK_UNDER_TABLE:
            depth = self.table
            pitch += depth * (108 + 4 * np.sin(np.pi * t) ** 2)
            look += depth * (1 + 9 * np.sin(4 * np.pi * t))
            gaze = depth * 24 * np.sin(4 * np.pi * t)
            twist = gaze * 0.18
        elif f.startswith("door"):
            duck = np.ones(self.n)
            if f == motion.DOOR_DUCK:
                duck = smooth(0.03, 0.93, t)
            if f == motion.DOOR_STAND:
                duck = 1 - smooth(0.09, 0.97, t)
            if f == motion.DOOR_WALK and not self.unity:
                duck = pulse(t, 0, 0.22, 0.79, 1)
            pitch = 28 + 47 * duck
            look = 21 - 18 * duck
        elif self.gait:
            # Eyes lead the turn. Leave the start and walk facing forward.
            pitch += 3 - 95 * self.gait.weight
            look -= 65 * self.gait.weight
        elif f.startswith("turn"):
            # Retain the original rotation and lean of the selected take.
            for j in range(1, 6):
                self.place(j)
            return
        elif f in PROPS | ATTACKS:
            amount = pulse(t, 0.02, 0.25, 0.76, 0.98)
            pitch += amount * (
                14 if f.startswith("barrel_") or f == motion.CHEST_OPEN else 3
            )
            if f in ATTACKS:
                twist = -12 * np.sin(t * np.pi * 2) * amount
                if f == motion.ATTACK_BACKHAND:
                    twist = (18 - 39 * self.strike) * self.hold
            if f.startswith("curtain"):
                side = 1 if f.endswith("left") else -1
                twist = side * 16 * (2 * smooth(0.22, 0.78, t) - 1) * amount
            if f.startswith("curtain"):
                look -= 14 * amount
        for j, k in enumerate((0.34, 0.68, 1.0), 1):
            self.place(j)
            # The hinge starts at the hips so the knees stay soft.
            flex = (
                69 * self.table + (pitch - 69 * self.table) * k
                if f == motion.LOOK_UNDER_TABLE
                else k * pitch
            )
            self.d[:, j] = self.heading @ rot(Z, twist * k) @ rot(X, flex)
        self.place(4)
        neck = np.maximum(12, pitch * 0.68)
        if f == motion.LOOK_UNDER_TABLE:
            neck -= self.table * 9
        self.d[:, 4] = self.heading @ rot(Z, twist) @ rot(X, neck)
        self.place(5)
        self.d[:, 5] = self.heading @ rot(Z, gaze) @ rot(X, look)

    def reach(
        self, hang: np.ndarray
    ) -> tuple[np.ndarray, np.ndarray, np.ndarray]:
        """Return wrist path, approach and release envelopes in model space."""
        t = self.t
        f = self.family
        w = pulse(t, 0.015, 0.22, 0.78, 0.99)
        grip = pulse(t, 0.163, 0.239, 0.773, 0.875)
        p = np.clip((t - 0.22) / 0.56, 0, 1)
        arc = drive(0, 0.29, p) * (1 - smooth(0.71, 1, p))
        if f.startswith("barrel_"):
            if f == motion.BARREL_DROP:
                # Carry the lid to the monster's right before uncurling
                # the claws. The forearm follows through after release.
                u = self.phase
                grip = 1 - smooth(
                    self.library.release - 0.09, self.library.release + 0.07, u
                )
                w = 1 - smooth(self.library.release, 0.94, u)
                arc = np.ones_like(u)
            goal = xyz(
                -0.115 - 0.023 * np.sin(np.pi * arc),
                -0.247 + 0.029 * arc - 0.048 * np.sin(np.pi * arc),
                0.473 + 0.265 * arc,
            )
            if f == motion.BARREL_DROP:
                goal[:, 0] -= self.library.lid_side * smooth(
                    0, self.library.release, u
                )
                goal[:, 0] -= 0.023 * pulse(
                    u, self.library.release, 0.45, 0.5, 0.82
                )
                goal[:, 2] += 0.018 * pulse(
                    u, self.library.release, 0.46, 0.48, 0.67
                )
                goal[:, 1] += 0.048 * smooth(self.library.release, 0.64, u)
        elif f == motion.CHEST_OPEN:
            # The chest motion is articulated from the upper arm in arms().
            return hang, w, w
        elif f in ("locker_open", "locker_close"):
            lift = smooth(0, 1, p)
            if f == motion.LOCKER_CLOSE:
                lift = 1 - lift
            goal = xyz(
                -0.078 - 0.171 * lift,
                -0.345 + 0.174 * lift,
                0.676 + 0.014 * lift,
            )
        elif f.startswith("curtain"):
            # Actor left is +X. The grip drifts slightly in three axes
            # as the fabric catches and releases along the rail.
            sign = 1 if f.endswith("left") else -1
            env = np.sin(np.pi * p) ** 2
            noise = env * (
                np.sin(3 * np.pi * p) + 0.26 * np.sin(5 * np.pi * p)
            )
            vel = smooth(0, 1, p) + 0.004 * noise
            x = -0.245 + 0.39 * vel if sign > 0 else 0.145 - 0.39 * vel
            goal = xyz(
                x,
                -0.248 - 0.028 * np.sin(np.pi * vel) + 0.002 * noise,
                0.833 + 0.003 * env * np.sin(2 * np.pi * p) + 0.001 * noise,
            )
            u = np.clip(t / 0.22, 0, 1)
            approach = smooth(0, 1, u)
            release = 1 - smooth(0.79, 0.995, t)
            start = mix(hang, goal, approach)
            start[:, 2] = hang[:, 2] + (goal[:, 2] - hang[:, 2]) * np.log1p(
                5 * approach
            ) / np.log(6)
            result = mix(hang, start, release)
            result[:, 1] -= 0.1 * np.sin(np.pi * approach * release)
            return result, approach * release, grip
        elif f == motion.LOOK_UNDER_TABLE:
            contact = pulse(t, 0.025, 0.285, 0.735, 0.978)
            goal = xyz(
                -0.154,
                -self.library.table_edge - 0.026,
                self.library.table_top + self.library.palm_depth,
            )
            path = mix(hang, goal, contact)
            # Clear the edge on both approach and withdrawal. Spread the
            # claws before lowering the hand onto its support.
            path[:, 2] += 0.145 * np.sin(np.pi * contact)
            return path, contact, 0 * t
        elif f == motion.ATTACK_BACKHAND:
            return hang, self.hold, 0 * t
        elif f == motion.ATTACK_DOWN:
            u = self.strike
            theta = np.radians(49 - 110 * u)
            goal = xyz(
                -0.098 - 0.047 * np.sin(np.pi * u),
                -0.354 * np.cos(theta),
                0.354 * np.sin(theta),
            )
            goal[:, 1:] += self.pos[:, self.library.idx("RightArm"), 1:]
            w = self.hold
            grip = pulse(t, 0, 0.13, 0.84, 1)
        elif f == motion.ATTACK_UP:
            u = self.strike
            goal = xyz(
                -0.109 - 0.042 * np.sin(np.pi * u),
                -0.21 - 0.147 * np.sin(np.pi * u),
                0.48 + 0.485 * u,
            )
            w = self.hold
            grip = pulse(t, 0, 0.14, 0.85, 1)
        else:
            goal = xyz(-0.018, -0.311, self.library.neck_height)
            w = smooth(0.02, 0.468, t)
            grip = smooth(0.125, 0.45, t)
        result = mix(hang, goal, w)
        # Keep the elbow clear when the hand crosses the chest on entry.
        if f in ATTACKS or f in PROPS:
            result[:, 1] -= 0.085 * np.sin(np.pi * w)

        return result, w, grip

    def hand(
        self, side: str, sign: int, w: np.ndarray, grip: np.ndarray
    ) -> None:
        """Use the knuckle plane, not the FBX wrist axes, to orient a palm."""
        f = self.family
        j = self.library.idx(side + "Hand")
        along = self.library.rest[j + 7] - self.library.rest[j]
        across = self.library.rest[j + 4] - self.library.rest[j + 13]
        palm = unit(np.cross(across, along)) * (-sign)
        rest = frame(along, palm)
        loose = self.heading @ frame(-Z - 0.09 * Y, -sign * X) @ rest.T
        direction = -Y
        normal = Z
        if f == motion.LOOK_UNDER_TABLE:
            normal = -Z
            direction = -Y - 0.18 * X
        elif f in ("locker_open", "locker_close"):
            normal = X
        elif f.startswith("curtain"):
            direction = Z - 0.35 * Y
            normal = X
        elif f in ("attack_down", "attack_up"):
            direction = unit(self.pos[:, j] - self.pos[:, j - 1])
            normal = X
        elif f == motion.ATTACK_FINAL:
            direction = -Y
            normal = X
        elif f == motion.ATTACK_BACKHAND:
            u = self.strike
            direction = unit(xyz(0.71 - 1.42 * u, -0.83, -0.12))
            normal = unit(xyz(0.82, 0.71 - 1.42 * u, -0.21))
        elif f.startswith("barrel_"):
            normal = -Z
        if f == motion.LOOK_UNDER_TABLE and sign < 0:
            w = pulse(self.t, 0.03, 0.185, 0.835, 0.97)
        held = frame(direction, normal) @ rest.T
        orient = blend(loose, held, w)
        if f == motion.CHEST_OPEN and sign < 0:
            # Supination comes from the forearm, leaving the wrist almost
            # neutral. Continue the forearm line through the middle knuckle.
            forearm = unit(self.pos[:, j] - self.pos[:, j - 1])
            orient = blend(loose, frame(forearm, Z + 0.25 * X) @ rest.T, w)
        if f == motion.ATTACK_BACKHAND and sign < 0:
            forearm = unit(self.pos[:, j] - self.pos[:, j - 1])
            orient = blend(loose, frame(forearm, -Z + 0.38 * X) @ rest.T, w)
        self.d[:, j] = orient
        # The monster has long claw tips. Preserve the natural spread at rest,
        # then curl about the palm axis on either mirrored hand.
        flat = f == motion.LOOK_UNDER_TABLE
        curl = (
            (60, 132, 195)
            if f in ("attack_down", "attack_up")
            else (33, 92, 145)
        )
        if f == motion.ATTACK_FINAL:
            curl = (4, 27, 64)
        if f == motion.CHEST_OPEN:
            curl = (8, 21, 34)
        forward = unit(along)
        across = unit(np.cross(forward, palm))
        for digit, base in enumerate((j + 1, j + 4, j + 7, j + 10, j + 13)):
            for k in range(3):
                h = base + k
                self.place(h)
                axis = (
                    self.library.rest[h + 1] - self.library.rest[h]
                    if k < DISTAL_JOINT
                    else self.library.rest[h] - self.library.rest[h - 1]
                )
                target = forward
                if digit == 0:
                    target = unit(
                        forward * 0.66
                        + unit(
                            self.library.rest[j + 4]
                            - self.library.rest[j + 13]
                        )
                        * 0.61
                    )
                    if f == motion.ATTACK_FINAL:
                        target = unit(forward * 0.48 + palm * 0.9)
                    elif not flat:
                        target = unit(
                            forward * 0.55 + palm * 0.52 + across * sign * 0.44
                        )
                else:
                    angle = curl[k] if not flat else 0
                    target = forward
                    target = unit(target + (digit - 2.5) * 0.032 * across)
                if flat:
                    # Each knuckle starts at a different depth. Unroll the
                    # thumb first, then let the fingertips rest on their pads.
                    target = unit(target - palm * np.dot(target, palm))
                    if sign < 0:
                        target = unit(
                            target
                            + palm
                            * np.tan(
                                np.radians(
                                    self.library.finger_angles[digit][k]
                                )
                            )
                        )
                delta = Rotation.align_vectors(target, unit(axis))[
                    0
                ].as_matrix()
                strength = w if flat else grip
                open_finger = rot(
                    Rotation.from_matrix(delta).as_rotvec(),
                    np.degrees(strength),
                )
                if digit and not flat:
                    open_finger = rot(across, angle * strength) @ open_finger
                self.d[:, h] = orient @ open_finger

    def coordinated_arm(self, w: np.ndarray) -> None:
        """Rotate the shoulder and elbow through the load and stroke.

        Keep the wrist within reach of both pivots.
        """
        upper = self.library.idx("RightArm")
        lower = self.library.idx("RightForeArm")
        hand = self.library.idx("RightHand")
        u = self.strike
        if self.family == motion.CHEST_OPEN:
            # The signed roll is shared between upper arm and forearm.
            u = drive(0.298, 0.505, self.t)
            upper_dir = unit(
                xyz(-0.24 - 0.13 * np.sin(np.pi * u), 0.16 - 0.79 * u, -1)
            )
            fore_dir = unit(
                xyz(-0.04 + 0.08 * np.sin(np.pi * u), -1, -0.60 + 1.23 * u)
            )
            roll = 23 + 14 * u
            palm = Z + 0.25 * X
        else:
            # At windup the elbow points forward, well clear of the ribs,
            # and most of the cross-body reach comes from the forearm.
            upper_dir = unit(
                xyz(
                    0.19 - 0.72 * u,
                    -1,
                    -0.34 + 0.19 * u + 0.145 * np.sin(np.pi * u),
                )
            )
            fore_dir = unit(
                xyz(
                    0.947 - 1.67 * u,
                    -0.37 - 0.58 * np.sin(np.pi * u) - 0.18 * u,
                    -0.26 + 0.2 * u + 0.24 * np.sin(np.pi * u),
                )
            )
            roll = 8 - 18 * u
            palm = -Z + 0.38 * X

        # Rotate the upper arm from its hanging orientation with minimal roll.
        def swing(j: int, v: np.ndarray) -> np.ndarray:
            """Rotate a bone toward the next point on its arc."""
            old = unit(
                mv(
                    self.d[:, j],
                    self.library.rest[j + 1] - self.library.rest[j],
                )
            )
            axis = unit(np.cross(old, v))
            angle = np.degrees(np.arccos(np.clip(dot(old, v)[:, 0], -1, 1)))
            return rot(axis, angle) @ self.d[:, j]

        self.d[:, upper] = blend(
            self.d[:, upper], rot(upper_dir, roll) @ swing(upper, upper_dir), w
        )
        self.place(lower)
        hand_axis = self.library.rest[hand + 7] - self.library.rest[hand]
        hand_normal = unit(
            np.cross(
                self.library.rest[hand + 4] - self.library.rest[hand + 13],
                hand_axis,
            )
        )
        # Match the palm plane on the radius and ulna before setting the wrist.
        fore = (
            frame(fore_dir, palm)
            @ frame(
                self.library.rest[hand] - self.library.rest[lower], hand_normal
            ).T
        )
        self.d[:, lower] = blend(self.d[:, lower], fore, w)
        self.place(hand)

    def arms(self) -> None:
        """Combine the passive arm swing and active interaction."""
        f, t = self.family, self.t
        for side, sign in SIDES:
            j = self.library.idx(side + "Arm")
            self.place(j - 1)
            self.d[:, j - 1] = self.d[:, 3]
            if f == motion.LOOK_UNDER_TABLE:
                self.d[:, j - 1] = (
                    rot(Y, -sign * 44 * self.table) @ self.d[:, j - 1]
                )
            base = self.place(j)
            amp = 0.016 if f != motion.IDLE_EXHAUSTED else 0.032
            sway = amp * self.angle + sign * 0.003 * self.angle
            if f in MOVING:
                sway = sign * self.swing
            reach = 0.339
            if f in ("stunned", "stun_recovery"):
                reach += 0.009 * self.stagger
            # A suspended arm trails the shoulder. Both branches retain
            # a slight elbow bend, including on the long downstroke.
            # Keep the hanging claws outside the swept knee, also in a turn.
            knee = self.pos[:, self.library.idx(side + "Leg")]
            outside = dot(knee - base, mv(self.heading, sign * X))[:, 0]
            margin = 0.083 + np.maximum(0, self.smooth(outside, 0.09) - 0.015)
            margin = np.minimum(margin, 0.195)
            if self.gait:
                margin += 0.032
            if f in ("stunned", "stun_recovery"):
                margin += 0.022 * self.stagger
            if f.startswith("door"):
                # Let gravity pull both arms down. The advancing thigh
                # nudges the hanging hand out, without lifting the arms.
                brush = smooth(0.13, 0.24, base[:, 1] - knee[:, 1])
                margin = 0.083 + 0.018 * brush
                sway = 0.48 * sway + 0.042 + 0.012 * brush
            offset = xyz(
                margin * sign,
                sway - 0.018,
                -np.sqrt(reach**2 - sway**2 - margin**2),
            )
            hang = base + mv(self.heading, offset)
            if f == motion.LOOK_UNDER_TABLE:
                hang[:, 2] = np.maximum(hang[:, 2], 0.176)
                hang[:, 0] += sign * (
                    0.036 * self.table
                    + 0.025 * pulse(t, 0.025, 0.1, 0.91, 0.98)
                )
                hang[:, 1] -= 0.132 * self.table
            w = grip = t * 0
            goal = hang
            if sign < 0 and f in ATTACKS | PROPS | {"look_under_table"}:
                goal, w, grip = self.reach(hang)
                goal = np.broadcast_to(goal, hang.shape).copy()
            if f in ("stunned", "stun_recovery"):
                goal[:, 1] -= 0.054 * self.stagger
            pole = mv(
                self.heading,
                xyz(sign * (0.37 + 0.65 * w), 1 - 0.76 * w, -0.88 * w),
            )
            if f == motion.LOOK_UNDER_TABLE:
                pole = mix(pole, xyz(sign * 1.6, 0.18, -0.22), self.table)
            self.ik(side + "Arm", side + "ForeArm", side + "Hand", goal, pole)
            if sign < 0 and f in (
                "chest_open",
                "attack_backhand",
            ):
                self.coordinated_arm(w)
            self.hand(side, sign, w, grip)

    def transition(self) -> None:
        """Match ankle IK and fingers to both neighbouring poses.

        Keep the centre of each captured step.
        """
        f = self.family
        if f in ("idle", "stun_recovery", "attack_final", "walk", "door_walk"):
            return

        def corrected(
            name: str, frame_index: int
        ) -> tuple[np.ndarray, np.ndarray]:
            """Read one generated key for an exact pose handoff."""
            obj = np.load(self.library.output / (name + ".npy"))[frame_index]
            return mv(obj[:, :3, :3], self.library.rest) + obj[:, :3, 3], obj[
                :, :3, :3
            ]

        idle = corrected("unity-idle", 0)
        if f == motion.STUNNED:
            end = self.pos[0].copy(), self.d[0].copy()
            borders = [(end, smooth(0.83, 1, self.t))]
        elif f in ("walk_start", "walk_stop", "door_duck", "door_stand"):
            gait = corrected(
                "unity-door_walk"
                if f.startswith("door")
                else "unity-limp_walk",
                0,
            )
            start = f in ("walk_start", "door_duck")
            entry, exit_at = (0.13, 0.83) if self.gait else (0.36, 0.59)
            borders = [
                (idle if start else gait, 1 - smooth(0, entry, self.t)),
                (gait if start else idle, smooth(exit_at, 0.98, self.t)),
            ]
        else:
            # One-shots settle on frame one, including fingers and breathing.
            borders = [
                (idle, 1 - smooth(0, 0.115, self.t)),
                (idle, smooth(0.855, 0.985, self.t)),
            ]
        for (points, axes), weight in borders:
            goal = points
            self.pos[:, 0] = mix(self.pos[:, 0], goal[0], weight)
            for k in range(44):
                self.d[:, k] = blend(self.d[:, k], axes[k], weight)
                if k:
                    self.place(k)
            if f not in MOVING and f not in ("stunned", "look_under_table"):
                continue
            # Solve each leg after changing pelvis position. Interpolating
            # just the local knee rotation would lift the dragging foot.
            for side, sign in SIDES:
                k = self.library.idx(side + "Foot")
                self.d[:, k] = blend(self.d[:, k], axes[k], weight)
                self.d[:, k + 1] = self.d[:, k]
                ankle = mix(self.pos[:, k], goal[k], weight)
                desired = mix(self.pos[:, k - 1], goal[k - 1], weight)
                start = self.place(k - 2)
                for _ in range(4):
                    self.ik(
                        side + "UpLeg",
                        side + "Leg",
                        side + "Foot",
                        ankle,
                        desired - start,
                    )
                    self.place(k + 1)
                    heel = self.pad(side, "heel")
                    toe = self.pad(side, "toe")
                    # Interpolating ankle rotation changes sole pitch even
                    # on the raised foot. Keep its lift while levelling it.
                    heading = unit(self.pos[:, k + 1] - self.pos[:, k])
                    lateral = unit(np.cross(Z, heading))
                    self.d[:, k] = (
                        rot(lateral, -np.degrees((heel - toe) / 0.097))
                        @ self.d[:, k]
                    )
                    self.d[:, k + 1] = self.d[:, k]
                    if sign < 0 and self.gait:
                        ankle[:, 2] -= 0.8 * heel + 0.2 * toe
                self.place(k + 1)
            exact = weight == 1
            self.pos[exact] = goal
            self.d[exact] = axes

    def collapse(self) -> None:
        """Join the recoil at 40% to the first unstable pose, feet planted."""
        recoil = np.load(self.library.output / "unity-hit_reaction.npy")
        start = recoil[round(0.4 * (len(recoil) - 1))]
        end = np.load(self.library.output / "unity-stunned.npy")[0]
        a, b = start @ self.library.bind, end @ self.library.bind
        t = self.t
        dip = pulse(t, 0.045, 0.49, 0.545, 1)
        self.pos[:, 0] = mix(a[0, :3, 3], b[0, :3, 3], smooth(0, 1, t))
        self.pos[:, 0] += xyz(0.016 * dip, 0.009 * dip, -0.024 * dip)
        self.d[:, 0] = rot(Y, 3.5 * dip) @ blend(
            start[0, :3, :3], end[0, :3, :3], smooth(0, 1, t)
        )
        self.legs(False)
        for k in range(1, 44):
            # The head falls after the ribs and the arms overshoot slightly.
            delay = 0.04 * k if k < TORSO_JOINTS else 0.14
            amount = smooth(delay, 0.79 + delay, t)
            if k in (4, 5):
                amount += 0.085 * pulse(t, 0.51, 0.8, 0.81, 1)
            self.place(k)
            self.d[:, k] = blend(start[k, :3, :3], end[k, :3, :3], amount)
            if k > HEAD_JOINT:
                self.d[:, k] = (
                    rot(X, -6 * np.sin(2 * np.pi * t) * dip) @ self.d[:, k]
                )
        self.pos[[0, -1]] = np.stack((a, b))[:, :, :3, 3]
        self.d[[0, -1]] = np.stack((start, end))[:, :, :3, :3]

    def bake(self) -> np.ndarray:
        """Write validated world-space deformation matrices for Blender."""
        if self.family == motion.HIT_TO_STUNNED:
            self.collapse()
        else:
            if self.family in MOVING:
                self.travel()
            else:
                self.stationary()
            self.torso()
            self.arms()
            self.transition()
        self.pivot = self.family in ("turn_left", "turn_right")
        if self.pivot:
            # Keep the earlier take above the hips. Re-solve only the legs
            # after matching the upper body's first and last idle poses.
            self.degrees = 90 if self.family == motion.TURN_LEFT else -90
            self.rotation = smooth(0.08, 0.92, self.t)
            self.legs(True)
        if self.family == motion.ATTACK_FINAL:
            # Keep the entire chain still through the terminal grab.
            held = round((self.n - 1) * 0.50)
            self.pos[held:] = self.pos[held]
            self.d[held:] = self.d[held]
        assert np.isfinite(self.d).all()
        assert np.abs(np.linalg.det(self.d) - 1).max() < ROTATION_EPSILON
        length = np.linalg.norm(
            self.pos[:, 1:] - self.pos[:, self.library.parents[1:]], axis=-1
        )
        target = np.linalg.norm(
            self.library.rest[1:]
            - self.library.rest[self.library.parents[1:]],
            axis=-1,
        )
        assert np.max(abs(length - target)) < BONE_LENGTH_EPSILON_M
        obj = np.zeros((self.n, 52, 4, 4))
        obj[:, :, :3, :3] = self.d
        obj[:, :, :3, 3] = self.pos - mv(self.d, self.library.rest)
        obj[:, :, 3, 3] = 1
        if self.pivot:
            # Blender shows the full turn. Unity owns the world rotation.
            np.save(self.library.output / (self.c["id"] + "-local.npy"), obj)
            world = np.broadcast_to(np.eye(4), (self.n, 4, 4)).copy()
            world[:, :3, :3] = rot(Z, self.degrees * self.rotation)
            obj = world[:, None] @ obj
        np.save(self.library.output / (self.c["id"] + ".npy"), obj)
        return self.pos


if __name__ == "__main__":
    library = PoseLibrary(Path(sys.argv[1]), Path(sys.argv[2]))
    library.output.mkdir(parents=True, exist_ok=True)
    clips = library.directed_clips()
    done = []
    chosen = [
        {
            "id": c["id"],
            "fps": c["fps"],
            "input": c["file"],
            "name": c["name"] if c["set"] == motion.UNITY else c["family"],
        }
        for c in clips
    ]
    (library.output / "selection.json").write_text(
        json.dumps(chosen, indent=2)
    )
    for c in clips:
        Pose(library, c).bake()
        done.append(c["id"])
    print("Directed", len(done), "actions", flush=True)
