"""Probe the editable rig in metres without producing alternate clips."""

from __future__ import annotations

from json import dumps, loads
from math import atan2, isfinite, radians
from os import environ
from pathlib import Path
from sys import argv
from typing import Final

from bpy import context, data
from bpy import types as bt
from mathutils import Matrix, Vector

from src.config.runtime import CONTACTS, PROFILE
from src.utils import animation as clips
from src.utils.constants import TEXT_ENCODING

TRIAL_KEY: Final = "trials"
CONTROL: Final = "IK."
STATUS: Final = "status"
BLOCKED: Final = "blocked"
HEAD_RADIUS: Final = "head_radius"
OK: Final = "ok"
FOREARM: Final = "RightForeArm"
THICKNESS: Final = "top_thickness"
CONFIG: Final = loads(environ[PROFILE])
IK: Final = CONFIG[CONTACTS]
REACH: Final = IK["reach"]
TRIALS: Final = IK[TRIAL_KEY]
DIRECTION: Final = CONFIG["direction"]
SCALE: Final = DIRECTION["prefab_scale"]
RIG: Final = next(o for o in context.scene.objects if o.type == clips.ARMATURE)
WORLD: Final = RIG.matrix_world.copy()
BONES: Final = RIG.pose.bones
RIGHT: Final = "RightHand"
HIPS: Final = "Hips"
FEET: Final = ("RightFoot", "LeftFoot")
HAND: Final = CONTROL + RIGHT
MIDDLE: Final = RIGHT + "Middle1"
HALF: Final = 0.5
LIMITED: Final = "limited"
FLEX_AXIS: Final = "X"
HEAD_CONTROL: Final = CONTROL + clips.HEAD
SPINE: Final = clips.RIG_PREFIX + "Spine"
GRIPS: Final = "handles"
BARRELS: Final = "barrels"
TABLES: Final = "tables"
PLAYERS: Final = "headsets"
LINTELS: Final = "lintels"
OPEN: Final = IK[GRIPS]["grip_start"]
ATTACK: Final = IK["attacks"]
IMPACT: Final = HALF * (ATTACK["strike_start"] + ATTACK["strike_end"])
ACTIONS: Final = {
    clips.LOOK_UNDER_TABLE: (TABLES, HALF),
    clips.BARREL_OPEN: (BARRELS, IK[GRIPS]["lid_grip"]),
    "barrel_close": (BARRELS, IK[GRIPS]["lid_rest"]),
    clips.BARREL_DROP: (BARRELS, DIRECTION["release"] * HALF),
    clips.CHEST_OPEN: (GRIPS, OPEN),
    clips.LOCKER_OPEN: (GRIPS, OPEN),
    clips.LOCKER_CLOSE: (GRIPS, OPEN),
    "curtain_open_left": (GRIPS, OPEN),
    clips.CURTAIN_OPEN_RIGHT: (GRIPS, OPEN),
    clips.ATTACK_BACKHAND: (PLAYERS, IMPACT),
    clips.ATTACK_DOWN: (PLAYERS, IMPACT),
    clips.ATTACK_UP: (PLAYERS, IMPACT),
    clips.ATTACK_FINAL: (PLAYERS, HALF),
    clips.DOOR_WALK: (LINTELS, HALF),
}


def position(name: str) -> Vector:
    """Read an evaluated deform joint at prefab scale in Blender axes.

    :param name: Deforming joint suffix.
    :type name: str
    :return: Joint position in world metres.
    :rtype: Vector
    """
    return (WORLD @ BONES[clips.RIG_PREFIX + name].head) * SCALE


def move(name: str, goal: Vector) -> None:
    """Place a control in world metres without touching any f-curves.

    :param name: Control bone name.
    :type name: str
    :param goal: Desired point at prefab scale.
    :type goal: Vector
    :return: No return value.
    :rtype: None
    """
    matrix: Matrix = BONES[name].matrix.copy()
    matrix.translation = WORLD.inverted() @ (goal / SCALE)
    BONES[name].matrix = matrix


def palm() -> Vector:
    """Use the same wrist-to-middle reference as the Unity hand solver.

    :return: Centre of the right palm.
    :rtype: Vector
    """
    return (position(RIGHT) + position(MIDDLE)) * HALF


def pose(clip: str, phase: float) -> None:
    """Restore the sampled pose and clear unkeyed offsets between trials.

    :param clip: Unique action name.
    :type clip: str
    :param phase: Fraction of the action to evaluate.
    :type phase: float
    :return: No return value.
    :rtype: None
    """
    action: bt.Action = data.actions[clip]
    RIG.animation_data.action = action
    RIG.animation_data.action_slot = action.slots[0]
    start, end = action.frame_range
    for name in (HAND, "IK.LeftFoot", "IK.RightFoot", HEAD_CONTROL):
        BONES[name].matrix_basis = Matrix.Identity(4)
    context.scene.frame_set(round(start + phase * (end - start)))
    context.view_layer.update()


def probe(clip: str, family: str, height: float) -> dict[str, object]:
    """Test a world-space height independently of the captured wrist.

    :param clip: Unique action name.
    :type clip: str
    :param family: Group of real-world heights.
    :type family: str
    :param height: Absolute support, headset or lintel height.
    :type height: float
    :return: Measured drift, contact and clearance.
    :rtype: dict[str, object]
    """
    feet: dict[str, Vector] = {name: position(name) for name in FEET}
    goal: float = height
    if clip == clips.ATTACK_FINAL:
        goal -= ATTACK["neck_offset"]
    if clip == clips.BARREL_DROP:
        goal += REACH["lid_lift"]
    if family == TABLES:
        goal += DIRECTION["palm_depth"] * SCALE
    if family == LINTELS:
        frame: dict[str, float] = IK["passage"]
        if height < frame["door_height"] + frame["door_margin"]:
            return {STATUS: BLOCKED}
        gap: float = max(
            0, position(clips.HEAD).z + REACH[HEAD_RADIUS] - height
        )
        return {STATUS: OK if not gap else LIMITED, "overlap_m": gap}
    if family in (GRIPS, BARRELS) and not (
        REACH["min_grip"] <= height <= REACH["max_grip"]
    ):
        return {STATUS: BLOCKED}

    # Probe the vertical envelope at a known working distance. Record
    # the remaining error, even if the requested contact is impossible.
    before: Vector = palm()
    shoulder: Vector = position("RightArm")
    stance: float = (
        IK["table"]["table_stance"] if family == TABLES else REACH["stance"]
    )
    target: Vector = Vector((before.x, -stance, goal))
    # Search rotates toward a grip before the interaction starts.
    if family != TABLES:
        target.x = 0
    reach: float = (shoulder - position(FOREARM)).length + (
        position(FOREARM) - position(RIGHT)
    ).length
    gap = (target - shoulder).length - reach
    lower: float = max(
        0, HALF * (before.z - goal), gap if goal < shoulder.z else 0
    )
    if family == TABLES:
        lower = max(
            0,
            before.z - goal,
            position(clips.HEAD).z
            + REACH[HEAD_RADIUS]
            + REACH[THICKNESS]
            - height,
        )
    lower = min(REACH["crouch"], lower)
    hips: bt.PoseBone = BONES[clips.RIG_PREFIX + HIPS]
    initial: Matrix = hips.matrix_basis.copy()
    try:
        setback: float = REACH["setback"] * max(
            0, lower - IK["table"]["max_table_dip"]
        )
        move(
            clips.RIG_PREFIX + HIPS,
            position(HIPS) + Vector((0, setback, -lower)),
        )
        context.view_layer.update()
        # Curve the torso with the IK handle instead of rotating the feet.
        spine: Vector = BONES[SPINE].head.copy()
        tip: Vector = BONES[HEAD_CONTROL].head.copy()
        delta: Vector = (target - shoulder).normalized()
        flex: float = atan2(
            before.z - goal - lower + max(0, gap) * max(0, -delta.y), reach
        )
        flex = min(
            radians(REACH["spine_bend"]),
            max(-radians(REACH["straighten"]), flex),
        )
        bent: Vector = spine + Matrix.Rotation(flex, 3, FLEX_AXIS) @ (
            tip - spine
        )
        move(HEAD_CONTROL, (WORLD @ bent) * SCALE)
        context.view_layer.update()
        for name, anchor in feet.items():
            move(CONTROL + name, anchor)
        context.view_layer.update()
        move(HAND, target - (palm() - position(RIGHT)))
        context.view_layer.update()
        residual: float = (target - palm()).length
        drift: float = max((position(n) - p).length for n, p in feet.items())
        if not isfinite(residual + drift):
            raise ValueError(f"Nonfinite IK solution for {clip}")
        crown: float = position(clips.HEAD).z + REACH[HEAD_RADIUS]
        accepted: bool = (
            residual <= TRIALS["tolerance"]
            and drift <= TRIALS["foot_drift"]
            and (family != TABLES or crown <= height - REACH[THICKNESS])
        )
        return {
            STATUS: OK if accepted else LIMITED,
            "target_m": list(target),
            "palm_m": list(palm()),
            "error_m": residual,
            "foot_drift_m": drift,
            "pelvis_drop_m": lower,
            "setback_m": setback,
            "crown_m": crown,
        }
    finally:
        hips.matrix_basis = initial


def main() -> None:
    """Write all probe results, including the refused and limited poses.

    :return: No return value.
    :rtype: None
    """
    directory: Path = Path(argv[-1])
    selection: list[dict[str, str]] = loads(
        (directory / "selection.json").read_text(encoding=TEXT_ENCODING)
    )
    names: set[str] = {entry["name"] for entry in selection}
    if (
        len(selection) != len(names)
        or len(names) != clips.ACTION_COUNT
        or names != {a.name for a in data.actions}
    ):
        raise ValueError("Expected one Blender action per selected clip")
    rows: list[dict[str, object]] = []
    for clip, (family, phase) in ACTIONS.items():
        for height in TRIALS[family]:
            pose(clip, phase)
            row: dict[str, object] = probe(clip, family, height)
            rows.append(
                {"clip": clip, "phase": phase, "height_m": height, **row}
            )
    report: dict[str, object] = {
        "clips": len(names),
        "settings": IK,
        TRIAL_KEY: rows,
    }
    (directory / "ik.json").write_text(
        dumps(report, indent=2, allow_nan=False), encoding=TEXT_ENCODING
    )
    failures: list[dict[str, object]] = [
        row for row in rows if row[STATUS] == LIMITED
    ]
    if failures:
        raise ValueError(f"{len(failures)} IK probes failed, see ik.json")
    print("IK trials", len(rows), flush=True)


if __name__ == "__main__":
    main()
