"""Audit the re-imported actions, including the weighted support pads."""

from __future__ import annotations

import hashlib
import json
import sys
from pathlib import Path

import numpy as np
from scipy.spatial import cKDTree
from scipy.spatial.transform import Rotation

from src.config.runtime import comparison, settings
from src.direction.direct import (
    ATTACKS,
    MOVING,
    PROPS,
    SIDES,
    STILL,
    PoseLibrary,
    mat,
    mv,
)
from src.direction.gait import GAIT, REFERENCE
from src.utils import animation as motion

REIMPORT_DRIFT_M: float = 0.0001
NECK_HEIGHT_ERROR_M: float = 0.001
MIN_CLOSE_TRAVEL_M: float = 0.21
MAX_CLOSE_START_MM: int = -10
LID_HEIGHT_ERROR_M: float = 0.001
MIN_TRAVEL_MM: int = 210
MIN_CURTAIN_TRAVEL_M: float = 0.35
RIGHT_REACH_M: float = -0.15
LEFT_REACH_M: float = 0.09
MIN_GRIP_DEG: int = 80
MIN_HEAD_CLEARANCE_MM: int = 20
PLANTED_END: float = 0.735
PLANTED_BEGIN: float = 0.285
TABLE_HOLD_END: float = 0.66
TABLE_HOLD_BEGIN: float = 0.36
MIN_SPINE_GAP_M: float = 0.10
MIN_STRIKE_RATIO: float = 1.5
LOAD_END: float = 0.4
STRIKE_WINDOW_END: float = 0.64
STRIKE_WINDOW_BEGIN: float = 0.41
MAX_GAZE_SPEED: int = 195
GAZE_EPSILON: float = 0.01
GAZE_END: float = 0.87
GAZE_BEGIN: float = 0.15
MIN_SWEEP_DEG: int = 58
MAX_DOOR_REACH_MM: int = 35
PIVOT_STEP_M: float = 0.015
PIVOT_ARC_MM: int = 120
PIVOT_ERROR_DEG: float = 0.05
TURN_DRIFT_M: float = 0.0001
MIN_DRAG_MM: int = 750
MIN_STRIDE_MM: int = 180
LEFT_LIFT_M: float = 0.05
STEP_DETECTION_M: float = 0.035
GRAB_DRIFT_MM: float = 0.1
START_YAW_DEG: float = 0.4
HEAD_WEIGHT: float = 0.25

library = PoseLibrary(Path(sys.argv[1]), Path(sys.argv[2]))
BASE_SPEED = library.params["base_speed"]
CACHE = Path(sys.argv[3])
SOURCE = Path(__file__).resolve().parents[1]
rules = settings()["validation"]
past = comparison("previous")
gait = comparison("gait")
turn = comparison("turn")
manifest = json.loads((CACHE / "layout.json").read_text(encoding="utf-8"))


def digest(path: Path) -> str:
    """Identify the exact input to an animation measurement."""
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


result = {}
vertices = library.skin_field("xyz").reshape(-1, 3)
weights = library.skin_field("weights").reshape(-1, 12)
ids = library.skin_field("joints", "u1").reshape(-1, 12)
head = np.flatnonzero(
    ((ids == library.bones.index("Head")) * weights).sum(axis=1) > HEAD_WEIGHT
)
for c in library.directed_clips():
    planned = library.output / (c["id"] + ".npy")
    assert planned.exists(), planned
    name = c["family"] if c["set"] == motion.CAPTURES else c["name"]
    dest = CACHE / next(
        a["file"] for a in manifest["clips"] if a["name"] == name
    )
    data = (
        np.fromfile(dest, "<f4")
        .reshape(-1, len(library.bones), 7)
        .astype(float)
    )
    expected = np.load(planned)
    d = library.rotations(data)
    p = data[:, :, :3]
    target = mv(expected[:, :, :3, :3], library.rest) + expected[:, :, :3, 3]
    family = c["family"]
    delta = np.linalg.norm(target - p, axis=-1)
    actual = Rotation.from_matrix(
        (d @ mat(expected[:, :, :3, :3])).reshape(-1, 3, 3)
    )
    record = {
        "input_file": c["file"],
        "directed_file": planned.name,
        "evaluated_file": dest.name,
        "source": digest(library.root / c["file"]),
        "directed": digest(planned),
        "evaluated": digest(dest),
        "frames": len(data),
        "max_error_mm": float(delta.max() * 1000),
        "max_rotation_deg": float(np.degrees(actual.magnitude().max())),
    }
    if family in ("walk_start", "door_walk", "door_duck"):
        heading = d[:, [0, 3, 5]]
        record["yaw_deg"] = float(
            np.abs(
                np.degrees(
                    np.arctan2(-heading[:, :, 0, 1], heading[:, :, 1, 1])
                )
            ).max()
        )
        assert record["yaw_deg"] < START_YAW_DEG, (name, record["yaw_deg"])
    if family == motion.ATTACK_FINAL:
        hold = p[len(p) // 2 + 1 :, 26:44]
        record["terminal_drift_mm"] = float(
            np.linalg.norm(hold - hold[0], axis=-1).max() * 1000
        )
        assert record["terminal_drift_mm"] < GRAB_DRIFT_MM
    if (
        family in GAIT
        or family.startswith("door")
        or family
        in (
            "look_under_table",
            "hit_reaction",
            "hit_to_stunned",
            "stunned",
            "stun_recovery",
        )
    ):
        # Measure the two skinned surfaces, including fingers and wrists.
        joint = ids[np.arange(len(ids)), np.argmax(weights, axis=1)]
        deformation = np.concatenate(
            (d, (p - mv(d, library.rest))[:, :, :, None]), axis=3
        )

        def surface(
            start: int,
            end: int,
            joint: np.ndarray = joint,
            deformation: np.ndarray = deformation,
        ) -> np.ndarray:
            """Evaluate weighted vertices influenced by a joint range."""
            active = np.flatnonzero((joint >= start) & (joint <= end))
            return np.einsum(
                "tijkl,ij,il->tik",
                deformation[:, ids[active]],
                weights[active],
                np.c_[vertices[active], np.ones(len(active))],
            )

        for a, b, i in ((7, 24, 44), (26, 43, 48)):
            arm = surface(a, b)
            leg = surface(i, i + 3)
            distances = [
                cKDTree(y).query(x)[0].min() * 1000
                for x, y in zip(arm, leg, strict=True)
            ]
            record[library.bones[a] + "_to_leg_mm"] = float(min(distances))
            assert min(distances) > rules["arm_leg_gap_mm"], (
                family,
                library.bones[a],
                min(distances),
            )
    if family in ("hit_to_stunned", "stunned", "stun_recovery"):
        feet = [46, 47, 50, 51]
        # The ankle moves vertically as the shin changes the deformation
        # of the heel. Check the actual pads for height and the ankle for slip.
        record["foot_slip_mm"] = float(
            np.linalg.norm(
                p[:, [46, 50], :2] - p[0, [46, 50], :2], axis=2
            ).max()
            * 1000
        )
        record["foot_drift_mm"] = float(
            np.linalg.norm(p[:, feet] - p[0, feet], axis=2).max() * 1000
        )
        record["hip_travel_mm"] = float(
            np.linalg.norm(p[:, 0] - p[0, 0], axis=1).max() * 1000
        )
    elif family in STILL | PROPS | ATTACKS:
        stable = [0, *range(44, 52)]
        record["lower_drift_mm"] = float(
            np.linalg.norm(p[:, stable] - p[0, stable], axis=2).max() * 1000
        )
    if family in ("alert", "look_around", "look_down", "target_lost"):
        record["neck_drift_mm"] = float(
            np.linalg.norm(p[:, 0:6] - p[0, 0:6], axis=2).max() * 1000
        )
    if family in MOVING | {"hit_to_stunned", "stunned", "stun_recovery"}:
        height = []
        for side, _sign in SIDES:
            for name in ("heel", "toe"):
                height.append(
                    sum(
                        ((d[:, j, 2] @ points.T) + p[:, j, 2, None]) * w
                        for j, points, w in library.pads[side, name]
                    ).min(axis=1)
                )
        four = np.asarray(height).reshape(2, 2, -1)
        if family in ("hit_to_stunned", "stunned", "stun_recovery"):
            record["both_feet_mm"] = float(np.abs(four).max() * 1000)
        if family in GAIT:

            def travel(points: np.ndarray) -> np.ndarray:
                """Measure each ankle's travel relative to the hips."""
                return (
                    np.ptp(points[:, [46, 50], 1] - points[:, 0:1, 1], axis=0)
                    * 1000
                )

            lift = four[0].mean(axis=0)
            count = 2 if family == motion.WALK else 1
            lifted = lift > STEP_DETECTION_M
            steps = int(np.count_nonzero(lifted[1:] & ~lifted[:-1]))
            assert steps == count and lift.max() > LEFT_LIFT_M, (family, steps)
            lengths = travel(p)
            assert lengths.min() > MIN_STRIDE_MM
            record.update(
                reference_sha256=digest(library.root / (REFERENCE + ".bin")),
                ankle_travel_mm=lengths.tolist(),
                left_steps=steps,
                left_lift_mm=float(lift.max() * 1000),
            )
            if gait is not None:
                previous = np.fromfile(gait / dest.name, "<f4").reshape(
                    -1, len(library.bones), 7
                )
                record["previous_sha256"] = digest(gait / dest.name)
                record["previous_ankle_travel_mm"] = travel(previous).tolist()
            if family == motion.WALK:
                # In each support window, add back the distance covered
                # by the agent. The planted foot stays fixed while the
                # right ankle catches up without breaking contact.
                def drag_speed(
                    points: np.ndarray, fps: int = c["fps"]
                ) -> np.ndarray:
                    """Measure ankle speed over the first half stride."""
                    return (
                        -np.diff(points[: len(points) // 2 + 1, 50, 1]) * fps
                    )

                new = drag_speed(p)
                record["right_peak_mps"] = float(new.max())
                record["right_recovery_seconds"] = float(
                    np.sum(new > 0) / c["fps"]
                )
                if gait is not None:
                    old = drag_speed(previous)
                    record["prior_recovery_seconds"] = float(
                        np.sum(old > 0) / c["fps"]
                    )
                    record["prior_peak_mps"] = float(old.max())
                    assert new.max() < old.max() * 0.7
                    assert np.sum(new > 0) >= np.sum(old > 0) * 1.4
                for part in np.split(p[:-1], count):
                    time = np.arange(len(part)) / c["fps"]
                    stance = time > 0.46 * len(part) / c["fps"]
                    left = (
                        part[:, 46, 1] * library.prefab_scale
                        - BASE_SPEED * time
                    )
                    right = (
                        part[:, 50, 1] * library.prefab_scale
                        - BASE_SPEED * time
                    )
                    slip = np.ptp(left[stance]) * 1000
                    drag = np.ptp(right[stance]) * 1000
                    assert slip < 1 and drag > MIN_DRAG_MM, (slip, drag)
                    record["left_support_slip_mm"] = float(slip)
                    record["right_drag_during_support_mm"] = float(drag)
            record["drag_right_mm"] = float(np.abs(four[1]).max() * 1000)
        record["sole_error_mm"] = float(
            np.abs(four).max(axis=1).min(axis=0).max() * 1000
        )
        record["heel_to_toe_mm"] = float(
            np.abs(four[:, 0] - four[:, 1]).max() * 1000
        )
    if family.startswith("turn"):
        local = CACHE / f"local-{family}.bin"
        record["in_place_sha256"] = digest(local)
        if turn is not None:
            prior = turn / dest.name
            record["original_sha256"] = digest(prior)
            a, b = (
                np.fromfile(path, "<f4").reshape(-1, len(library.bones), 7)
                for path in (prior, local)
            )
            error = np.linalg.norm(
                a[:, :44, :3] - b[:, :44, :3], axis=-1
            ).max()
            record["upper_body_error_mm"] = float(1000 * error)
            assert error < TURN_DRIFT_M, error
        facing = d[:, 3]
        angle = np.degrees(np.arctan2(-facing[:, 0, 1], facing[:, 1, 1]))
        record["turn_deg"] = float(angle[-1] - angle[0])
        assert (
            abs(
                record["turn_deg"]
                - (90 if family == motion.TURN_LEFT else -90)
            )
            < PIVOT_ERROR_DEG
        )
        record["drag_right_mm"] = float(np.abs(four[1]).max() * 1000)
        record["right_arc_mm"] = float(
            np.linalg.norm(np.diff(p[:, 50, :2], axis=0), axis=-1).sum() * 1000
        )
        assert record["right_arc_mm"] > PIVOT_ARC_MM
        raised = four[0].mean(axis=0) > PIVOT_STEP_M
        assert np.count_nonzero(raised[1:] & ~raised[:-1]) == 1
    if family.startswith("door"):
        horizontal = p[:, [9, 28], 1] - p[:, [7, 26], 1]
        record["max_forward_reach_mm"] = float(-horizontal.min() * 1000)
        assert record["max_forward_reach_mm"] < MAX_DOOR_REACH_MM
    if family == motion.TARGET_LOST:
        time = np.linspace(0, 1, len(p))
        yaw = np.degrees(np.arctan2(-d[:, 5, 0, 1], d[:, 5, 1, 1]))
        left, right = np.argmax(yaw), np.argmin(yaw)
        assert (
            left < right
            and yaw[left] > MIN_SWEEP_DEG
            and yaw[right] < -MIN_SWEEP_DEG
        )
        assert (
            np.max(np.abs(yaw[(time < GAZE_BEGIN) | (time > GAZE_END)]))
            < GAZE_EPSILON
        )
        assert np.diff(yaw[left : right + 1]).max() < GAZE_EPSILON
        record["head_sweep_deg"] = float(np.ptp(yaw))
        record["peak_head_deg_s"] = float(abs(np.diff(yaw)).max() * c["fps"])
        assert record["peak_head_deg_s"] < MAX_GAZE_SPEED
    if family in ("attack_backhand", "attack_down", "attack_up"):
        time = np.linspace(0, 1, len(p))[1:]
        speed = np.linalg.norm(np.diff(p[:, 28], axis=0), axis=1) * c["fps"]
        peak = speed[
            (time > STRIKE_WINDOW_BEGIN) & (time < STRIKE_WINDOW_END)
        ].max()
        record["peak_vs_load"] = float(peak / speed[time < LOAD_END].max())
        record["peak_phase"] = float(time[np.argmax(speed)])
        assert record["peak_vs_load"] > MIN_STRIKE_RATIO, (
            c["id"],
            record["peak_vs_load"],
        )
        if family == motion.ATTACK_BACKHAND:
            # Trace the closest distance of the forearm to the rib axis.
            a = p[:, 27, None, :]
            v = p[:, 28, None, :] - a
            ribs = p[:, 1, None, :] + np.linspace(0, 1, 25)[None, :, None] * (
                p[:, 3, None, :] - p[:, 1, None, :]
            )
            u = np.clip(
                np.sum((ribs - a) * v, axis=2) / np.sum(v * v, axis=2), 0, 1
            )
            gap = np.linalg.norm(a + u[:, :, None] * v - ribs, axis=2)
            record["forearm_to_spine_mm"] = float(gap.min() * 1000)
            assert gap.min() > MIN_SPINE_GAP_M
    if family == motion.ATTACK_FINAL:
        record["palm_height_m"] = float(
            np.mean(p[len(p) // 2, [28, 35], 2]) * library.prefab_scale
        )
    if family == motion.LOOK_UNDER_TABLE:
        t = np.linspace(0, 1, len(p))
        hold = (t >= TABLE_HOLD_BEGIN) & (t <= TABLE_HOLD_END)
        wrist = p[hold, 28]
        # Include the weighted pads and the actual claw meshes. The
        # hand may hang below table height outside the front edge.
        planted = (t >= PLANTED_BEGIN) & (t <= PLANTED_END)
        hand = surface(28, 43)
        heights = hand[:, :, 2] - library.table_top
        edge = hand[:, :, 1] <= -library.table_edge
        record["table_clearance_mm"] = float(heights[edge].min() * 1000)
        record["palm_support_mm"] = float(
            (
                surface(28, 28)[planted, :, 2].min(axis=1) - library.table_top
            ).max()
            * 1000
        )
        record["digit_clearance_mm"] = {
            library.bones[i]: float(
                (surface(i, i + 2)[planted, :, 2].min() - library.table_top)
                * 1000
            )
            for i in range(29, 44, 3)
        }
        assert (
            record["table_clearance_mm"] >= 0
            and 0 <= record["palm_support_mm"] < rules["palm_gap_mm"]
        ), record
        assert min(record["digit_clearance_mm"].values()) >= 0, record
        if past is not None:
            previous = (
                np.fromfile(past / dest.name, "<f4")
                .reshape(-1, len(library.bones), 7)
                .astype(float)
            )
            before_d = library.rotations(previous)
            before_p = previous[:, :, :3]
            old = np.concatenate(
                (
                    before_d,
                    (before_p - mv(before_d, library.rest))[:, :, :, None],
                ),
                axis=3,
            )
            record["previous_table_clearance_mm"] = float(
                (
                    surface(28, 43, deformation=old)[planted, :, 2].min()
                    - library.table_top
                )
                * 1000
            )
            record["previous_sha256"] = digest(past / dest.name)
        # Evaluate weighted skull vertices, not just the head pivot.
        row = np.concatenate(
            [
                d[hold, :, 2, :],
                (p[hold, :, 2] - mv(d[hold], library.rest)[:, :, 2])[
                    :, :, None
                ],
            ],
            axis=-1,
        )
        top = np.einsum(
            "tijk,ij,ik->ti",
            row[:, ids[head]],
            weights[head],
            np.c_[vertices[head], np.ones(len(head))],
        ).max(axis=1)
        record["skull_below_palm_mm"] = float(np.min(wrist[:, 2] - top) * 1000)
        assert record["skull_below_palm_mm"] > MIN_HEAD_CLEARANCE_MM
        record["wrist_drift_mm"] = float(
            np.linalg.norm(wrist - wrist[0], axis=1).max() * 1000
        )
        record["palm_inclination_deg"] = float(
            np.degrees(
                np.arcsin(
                    np.abs(
                        (p[hold, 35, 2] - wrist[:, 2])
                        / np.linalg.norm(p[hold, 35] - wrist, axis=1)
                    )
                )
            ).max()
        )
    if family in ATTACKS | PROPS:
        mid = len(p) // 2
        wrist = library.bones.index("RightHand")
        middle = library.bones.index("RightHandMiddle1")
        phalanx = library.bones.index("RightHandMiddle3")
        record["reach_left_m"] = float(np.max(p[:, wrist, 0]))
        record["reach_right_m"] = float(np.min(p[:, wrist, 0]))
        record["finger_fold_deg"] = float(
            np.degrees(
                np.arccos(
                    np.clip(
                        np.dot(
                            (p[mid, middle] - p[mid, wrist])
                            / np.linalg.norm(p[mid, middle] - p[mid, wrist]),
                            (p[mid, phalanx] - p[mid, middle])
                            / np.linalg.norm(p[mid, phalanx] - p[mid, middle]),
                        ),
                        -1,
                        1,
                    )
                )
            )
        )
        if family in ("attack_down", "attack_up"):
            assert record["finger_fold_deg"] > MIN_GRIP_DEG
        if family in (
            "attack_backhand",
            "curtain_open_left",
            "curtain_open_right",
        ):
            assert record["reach_left_m"] > LEFT_REACH_M
        if family == motion.CURTAIN_OPEN_RIGHT:
            assert record["reach_right_m"] < RIGHT_REACH_M
        if family.startswith("curtain_open"):
            dx = (
                p[round(0.78 * (len(p) - 1)), wrist, 0]
                - p[round(0.22 * (len(p) - 1)), wrist, 0]
            )
            record["pull_x_m"] = float(dx)
            assert (
                dx * (1 if family.endswith("left") else -1)
                > MIN_CURTAIN_TRAVEL_M
            )
        if family in ("locker_open", "locker_close"):
            start, end = p[
                np.rint(np.array([0.22, 0.78]) * (len(p) - 1)).astype(int),
                wrist,
                :,
            ]
            record["travel_mm"] = float(np.linalg.norm(start - end) * 1000)
            assert record["travel_mm"] > MIN_TRAVEL_MM
        if family == motion.BARREL_OPEN:
            record["lift_mm"] = float(
                (p[-1, wrist, 2] - p[round(0.358 * (len(p) - 1)), wrist, 2])
                * 1000
            )
            assert record["lift_mm"] > MIN_TRAVEL_MM
            record["hold_seconds"] = float(
                np.sum(p[:, wrist, 2] > p[-1, wrist, 2] - 0.001) / c["fps"]
            )
            assert record["hold_seconds"] > 1
        if family in ("barrel_close", "barrel_drop"):
            record["initial_hand_rise_mm"] = float(
                (p[8, wrist, 2] - p[0, wrist, 2]) * 1000
            )
            if family == motion.BARREL_DROP:
                release = round(library.release * (len(p) - 1))
                if past is not None:
                    previous = np.fromfile(past / dest.name, "<f4").reshape(
                        -1, len(library.bones), 7
                    )
                    record["previous_sha256"] = digest(past / dest.name)
                record["release_right_mm"] = float(
                    1000 * (p[0, wrist, 0] - p[release, wrist, 0])
                )
                if past is not None:
                    record["previous_right_mm"] = float(
                        1000
                        * (previous[0, wrist, 0] - previous[release, wrist, 0])
                    )
                record["release_game_m"] = (
                    record["release_right_mm"] * library.prefab_scale / 1000
                )
                assert (
                    abs(record["release_right_mm"] - 1000 * library.lid_side)
                    < 1
                )
                assert np.ptp(p[: release + 1, wrist, 2]) < LID_HEIGHT_ERROR_M
            else:
                assert record["initial_hand_rise_mm"] < MAX_CLOSE_START_MM
                assert p[0, wrist, 2] - p[38, wrist, 2] > MIN_CLOSE_TRAVEL_M
    if family == motion.DOOR_WALK:

        def jitter(raw: np.ndarray) -> float:
            """Estimate high-frequency knee and ankle motion."""
            # Third frame difference of the two knees and ankles, same fps.
            legs = raw[:, [45, 46, 49, 50], :3]
            return float(
                np.sqrt(np.mean(np.diff(legs, n=3, axis=0) ** 2)) * 1000
            )

        raw = (
            np.fromfile(library.root / c["file"], "<f4")
            .reshape(-1, len(library.bones), 7)
            .astype(float)
        )
        record["jitter_before"] = jitter(raw)
        record["jitter_after"] = jitter(data)
        assert record["jitter_after"] < record["jitter_before"]
    result[c["id"]] = record

for k in [
    "max_error_mm",
    "max_rotation_deg",
    "lower_drift_mm",
    "neck_drift_mm",
    "drag_right_mm",
    "both_feet_mm",
    "foot_slip_mm",
    "sole_error_mm",
    "heel_to_toe_mm",
    "palm_height_m",
    "wrist_drift_mm",
    "palm_inclination_deg",
]:
    subset = [(r[k], key) for key, r in result.items() if k in r]
    print(k, len(subset), max(subset))
assert len(result) == motion.ACTION_COUNT
for metric, tolerance in {
    "max_error_mm": 0.25,
    "max_rotation_deg": 0.15,
    "lower_drift_mm": 0.1,
    "both_feet_mm": 0.02,
    "foot_slip_mm": 0.05,
    "drag_right_mm": 0.05,
    "neck_drift_mm": 0.01,
    "sole_error_mm": 0.05,
    "heel_to_toe_mm": 0.02,
    "wrist_drift_mm": 0.1,
    "palm_inclination_deg": 0.02,
}.items():
    assert (
        max(r[metric] for r in result.values() if metric in r) < tolerance
    ), metric
for r in result.values():
    if motion.PALM_HEIGHT_M in r:
        assert (
            abs(r["palm_height_m"] - settings()["direction"]["neck_height"])
            < NECK_HEIGHT_ERROR_M
        )
for file, kind in (("openings", "ouvertures"), ("attacks", "attaques")):
    proof = json.loads(
        (library.output / f"{file}.json").read_text(encoding="utf-8")
    )
    group = manifest["sources"][kind]
    assert proof["result_sha256"] == group["sha256"]
    assert proof["source_sha256"] == manifest["sources"]["captures"]["sha256"]
    for key, info in proof["actions"].items():
        assert group[key]["reference"] == info["source"]
        assert group[key]["position_error_m"] < REIMPORT_DRIFT_M

joins = {}
for a, b in (
    ("barrel_open", "barrel_close"),
    ("barrel_open", "barrel_drop"),
    ("idle", "walk_start"),
    ("walk_start", "limp_walk"),
    ("limp_walk", "walk_stop"),
    ("walk_stop", "idle"),
    ("idle", "door_duck"),
    ("door_duck", "door_walk"),
    ("door_walk", "door_stand"),
    ("door_stand", "idle"),
    ("limp_walk", "limp_walk"),
    ("door_walk", "door_walk"),
    ("hit_reaction", "hit_to_stunned"),
    ("hit_to_stunned", "stunned"),
    ("stunned", "stun_recovery"),
    ("stun_recovery", "idle"),
):
    end, start = [
        np.fromfile(
            CACHE
            / (
                (
                    "ouvertures-"
                    if clip.startswith("barrel")
                    else "performance-"
                )
                + clip
                + ".bin"
            ),
            "<f4",
        ).reshape(-1, len(library.bones), 7)[step]
        for clip, step in ((a, 12 if a == motion.HIT_REACTION else -1), (b, 0))
    ]
    mm = float(np.linalg.norm(end[:, :3] - start[:, :3], axis=1).max() * 1000)
    diff = (
        Rotation.from_quat(end[:, 3:]) * Rotation.from_quat(start[:, 3:]).inv()
    )
    degrees = float(np.degrees(diff.magnitude().max()))
    joins[a + " -> " + b] = {"gap_mm": mm, "angle_deg": degrees}
    assert mm < rules["seam_mm"] and degrees < rules["seam_degrees"], (
        a,
        b,
        mm,
        degrees,
    )
idle = np.fromfile(CACHE / "performance-idle.bin", "<f4").reshape(
    -1, len(library.bones), 7
)[0]
for clip in manifest["clips"]:
    if clip["name"] in (
        "barrel_open",
        "walk_start",
        "limp_walk",
        "door_duck",
        "door_walk",
        "stunned",
        "hit_to_stunned",
        "attack_final",
    ):
        continue
    # End turns in the same stance in the new navigation frame.
    file = (
        "local-" + clip["name"] + ".bin"
        if clip["name"].startswith("turn_")
        else clip["file"]
    )
    end = np.fromfile(CACHE / file, "<f4").reshape(-1, len(library.bones), 7)[
        -1
    ]
    mm = float(np.linalg.norm(end[:, :3] - idle[:, :3], axis=1).max() * 1000)
    angle = float(
        np.degrees(
            (
                Rotation.from_quat(end[:, 3:])
                * Rotation.from_quat(idle[:, 3:]).inv()
            )
            .magnitude()
            .max()
        )
    )
    joins[clip["name"] + " -> idle"] = {"gap_mm": mm, "angle_deg": angle}
    assert mm < rules["seam_mm"] and angle < rules["seam_degrees"], (
        clip["name"],
        mm,
        angle,
    )
report = {
    "joins": joins,
    "export_source": manifest["sources"]["captures"]["sha256"],
    "before": library.data["sources"],
    "after": manifest["sources"],
    "actions": result,
    "scripts": {
        p.relative_to(SOURCE).as_posix(): digest(p)
        for p in sorted(SOURCE.rglob("*.py"))
    },
}
(library.output / "mesures.json").write_text(
    json.dumps(report, indent=2) + "\n"
)
