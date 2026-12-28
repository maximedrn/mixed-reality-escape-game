"""Extend a four-target monster library without changing the source FBX.

Drive connected IK proxies from a second FK branch with the original keys.
The controls ride that branch, so the wrist carries the fingertip targets
and a neutral handle preserves each captured action, including the thumb.
"""

from __future__ import annotations

from collections.abc import Iterator
from hashlib import sha256
from json import dumps
from pathlib import Path
from sys import argv

from bpy import app, context, data, ops
from bpy import types as bt
from bpy_extras.anim_utils import action_ensure_channelbag_for_slot
from mathutils import Matrix, Vector

from src.config.runtime import settings

params = settings()["rigging"]
HAND: str = "Hand"
SHOULDER: str = "Shoulder"
POSE: str = "POSE"
DRIFT: str = "neutral_m"
ERROR: str = "error_m"
STIFFNESS: float = params["stiffness"]
TIP_SHIFT: float = params["tip_shift"]
ARMATURE: str = "ARMATURE"
MESH: str = "MESH"
HEAD: str = "Head"
PATH_PARTS: int = 3
PREFIX: str = "mixamorig:"
SIDES: tuple[str, ...] = ("Left", "Right")
DIGITS: tuple[str, ...] = ("Thumb", "Index", "Middle", "Ring", "Pinky")
TORSO: tuple[str, ...] = ("Spine", "Spine1", "Spine2", "Neck", HEAD)
SIZE: float = 0.012
TOLERANCE: float = params["tolerance"]
ITERATIONS: int = int(params["iterations"])
FK: str = "Source."
GUIDE: str = "Guide."
SOLVE: str = "Solve."
BIND: str = "Bind."
IK: str = "IK."
IDENTITY: Matrix = Matrix.Identity(4)
CONTROL: str = "Monster IK"


def chains() -> Iterator[tuple[str, list[str]]]:
    """Identify additional chains by their handle suffix.

    :yield: Handle suffix and its ordered joints.
    :ytype: tuple[str, list[str]]
    """
    yield HEAD, [PREFIX + node for node in TORSO]
    for side in SIDES:
        yield side + HAND, [PREFIX + side + SHOULDER]
        for digit in DIGITS:
            stem: str = side + HAND + digit
            yield stem, [PREFIX + stem + str(i) for i in range(1, 4)]


def helper(
    bones: bt.ArmatureEditBones,
    name: str,
    reference: bt.EditBone,
    parent: bt.EditBone,
) -> bt.EditBone:
    """Match the original rest axes, including the imported bone roll.

    :param bones: Editable rest hierarchy.
    :type bones: bt.ArmatureEditBones
    :param name: Unique helper identifier.
    :type name: str
    :param reference: Bone providing the bind axes.
    :type reference: bt.EditBone
    :param parent: Parent on the selected branch.
    :type parent: bt.EditBone
    :return: New non-deforming bone.
    :rtype: bt.EditBone
    """
    bone: bt.EditBone = bones.new(name)
    bone.use_deform = False
    bone.head = reference.head
    bone.tail = reference.tail
    bone.roll = reference.roll
    bone.parent = parent
    return bone


def build_branch(
    bones: bt.ArmatureEditBones, handle: str, names: list[str]
) -> None:
    """Make an FK reference and a parallel solver with true joint lengths.

    :param bones: Editable rest hierarchy.
    :type bones: bt.ArmatureEditBones
    :param handle: Target name without the control prefix.
    :type handle: str
    :param names: Ordered skinned joints.
    :type names: list[str]
    :return: None.
    :rtype: None
    """
    base: bt.EditBone = bones[names[0]].parent
    previous: bt.EditBone = base
    parent: bt.EditBone = base
    arm: bool = handle.endswith(HAND)
    for index, name in enumerate(names):
        skin: bt.EditBone = bones[name]
        ref: bt.EditBone = helper(bones, FK + name, skin, previous)
        solver: bt.EditBone = helper(bones, SOLVE + name, skin, parent)
        if arm:
            upper: bt.EditBone = bones[SOLVE + name.replace(SHOULDER, "Arm")]
            solver.tail = upper.head
            upper.parent = solver
            upper.use_connect = True
        elif index + 1 < len(names):
            solver.tail = bones[names[index + 1]].head
        solver.align_roll(skin.z_axis)
        solver.use_connect = index > 0
        # The reference carries the animated rotation into the solver axes.
        helper(bones, GUIDE + name, solver, ref)
        helper(bones, BIND + name, skin, solver)
        previous, parent = ref, solver
    if not arm:
        tip: bt.EditBone = bones.new(IK + handle)
        tip.use_deform = False
        tip.head = previous.tail
        tip.tail = tip.head + Vector(
            (0, SIZE if handle != HEAD else SIZE * 4, 0)
        )
        tip.parent = previous


def copy_rotation(rig: bt.Object, owner: str, target: str) -> None:
    """Use pose-space offsets so the deform hierarchy stays intact.

    :param rig: Monster armature.
    :type rig: bt.Object
    :param owner: Joint receiving the rotation.
    :type owner: str
    :param target: Proxy carrying the rest correction.
    :type target: str
    :return: None.
    :rtype: None
    """
    constraint: bt.Constraint = rig.pose.bones[owner].constraints.new(
        "COPY_ROTATION"
    )
    constraint.name = CONTROL
    constraint.target = rig
    constraint.subtarget = target
    constraint.owner_space = POSE
    constraint.target_space = POSE


def install(rig: bt.Object) -> None:
    """Retain the four tracked controls and add all ten fingers and spine.

    :param rig: Four-handle monster rig.
    :type rig: bt.Object
    :return: None.
    :rtype: None
    """
    context.view_layer.objects.active = rig
    rig.select_set(True)
    ops.object.mode_set(mode="EDIT")
    for handle, names in chains():
        build_branch(rig.data.edit_bones, handle, names)
    ops.object.mode_set(mode="OBJECT")
    names = {name for _, chain in chains() for name in chain}
    # Retarget original channels once, without resampling any keys.
    for action in data.actions:
        bag: bt.ActionChannelbag = action_ensure_channelbag_for_slot(
            action, action.slots[0]
        )
        for curve in bag.fcurves:
            name: list[str] = curve.data_path.split('"')
            if len(name) == PATH_PARTS and name[1] in names:
                name[1] = FK + name[1]
                curve.data_path = '"'.join(name)
    bones: bt.PoseBones = rig.pose.bones
    for handle, parts in chains():
        for name in parts:
            bones[name].matrix_basis = IDENTITY
            copy_rotation(rig, SOLVE + name, GUIDE + name)
            copy_rotation(rig, name, BIND + name)
        end: bt.PoseBone = bones[SOLVE + parts[-1]]
        if handle.endswith(HAND):
            end.ik_stiffness_x = STIFFNESS
            end.ik_stiffness_y = STIFFNESS
            end.ik_stiffness_z = STIFFNESS
            forearm: bt.PoseBone = bones[
                SOLVE + parts[0].replace(SHOULDER, "ForeArm")
            ]
            forearm.constraints[CONTROL].chain_count = 3
        else:
            c: bt.KinematicConstraint = end.constraints.new("IK")
            c.name = CONTROL
            c.target = rig
            c.subtarget = IK + handle
            c.chain_count = len(parts)
            c.iterations = ITERATIONS
            c.use_stretch = False
    for bone in rig.data.bones:
        bone.hide = not bone.name.startswith(IK)
        if not bone.hide:
            bone.color.palette = (
                "THEME03" if SIDES[0] in bone.name else "THEME04"
            )


def activate(rig: bt.Object, action: bt.Action) -> None:
    """Read the pose at the midpoint without adding keyframes.

    :param rig: Rig under test.
    :type rig: bt.Object
    :param action: Captured movement to sample.
    :type action: bt.Action
    :return: None.
    :rtype: None
    """
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]
    context.scene.frame_set(round(sum(action.frame_range) / 2))


def probe(rig: bt.Object) -> dict:
    """Measure neutral drift and displaced controls on all captured actions.

    :param rig: Rig with all contacts installed.
    :type rig: bt.Object
    :return: Drift and residuals in model metres.
    :rtype: dict
    """
    bones: bt.PoseBones = rig.pose.bones
    report: dict = {}
    for action in data.actions:
        activate(rig, action)
        neutral: float = max(
            (bones[name].tail - bones[FK + name].tail).length
            for _, parts in chains()
            for name in parts
        )
        errors: dict[str, float] = {}
        for handle, parts in chains():
            target: bt.PoseBone = bones[IK + handle]
            anchor: Vector = bones[parts[0]].head
            delta: float = (
                SIZE if handle.endswith(HAND) or handle == HEAD else TIP_SHIFT
            )
            matrix: Matrix = target.matrix.copy()
            matrix.translation += (anchor - target.head).normalized() * delta
            target.matrix = matrix
        context.view_layer.update()
        for handle, parts in chains():
            tip: Vector = (
                bones[PREFIX + handle].head
                if handle.endswith(HAND)
                else bones[parts[-1]].tail
            )
            errors[handle] = (bones[IK + handle].head - tip).length
        report[action.name] = {DRIFT: neutral, ERROR: errors}
        for handle, _ in chains():
            bones[IK + handle].matrix_basis = IDENTITY
        context.view_layer.update()
    return report


def main() -> None:
    """Write a separate editable library and a per-action validation log.

    :return: None.
    :rtype: None
    """
    output: Path = Path(argv[argv.index("--") + 1]).resolve()
    output.mkdir(parents=True, exist_ok=True)
    source: Path = Path(data.filepath)
    rig: bt.Object = next(
        o for o in context.scene.objects if o.type == ARMATURE
    )
    if IK + HEAD in rig.data.bones:
        raise ValueError("Already extended")
    hidden: list[bt.Object] = [
        o
        for o in context.scene.objects
        if o.type == MESH and not o.hide_viewport
    ]
    for obj in hidden:
        obj.hide_viewport = True
    initial: bt.Action = rig.animation_data.action
    install(rig)
    report: dict = probe(rig)
    worst: float = max(max(d[ERROR].values()) for d in report.values())
    neutral: float = max(d[DRIFT] for d in report.values())
    print("PROBE", len(report), "neutral", neutral, "error", worst, flush=True)
    (output / "contact-validation.json").write_text(
        dumps(
            {
                "source_sha256": sha256(source.read_bytes()).hexdigest(),
                "blender": app.version_string,
                "actions": report,
            },
            indent=2,
        )
        + "\n"
    )
    if worst > TOLERANCE or neutral > TOLERANCE:
        raise RuntimeError("Controls exceed tolerance")
    activate(rig, initial)
    context.scene.frame_set(1)
    for obj in hidden:
        obj.hide_viewport = False
    ops.object.mode_set(mode=POSE)
    context.preferences.filepaths.save_version = 0
    ops.wm.save_as_mainfile(filepath=str(output / "MonsterContacts.blend"))


if __name__ == "__main__":
    main()
