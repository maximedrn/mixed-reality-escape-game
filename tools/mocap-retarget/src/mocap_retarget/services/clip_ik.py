"""Solve world targets while retaining the rig's authored segment lengths."""

from collections.abc import Callable
from typing import ClassVar, Final

from numpy import asarray, float64
from numpy.typing import NDArray
from pydantic import BaseModel, ConfigDict
from scipy.spatial.transform import Rotation

from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.anatomical_legs import WorldPose, fitted_leg
from mocap_retarget.services.geometry import (
    EPSILON,
    align_directions,
    apply_rotation,
    vector_length,
)
from mocap_retarget.services.skeleton import short_name, world_pose
from mocap_retarget.utils.constants import LEGS

POSITION_TOLERANCE_M: Final = 0.00002
PROJECTION_PASSES: Final = 12
CCD_PASSES: Final = 12
CCD_MAX_ANCESTORS: Final = 4
CCD_STEP_RAD: Final = 0.45

type Points = NDArray[float64]
type Leg = tuple[int, int, int]
type Ball = tuple[Points, float]
type PositionLimit = tuple[Points, float, Points | None]
type JointPositionLimits = dict[int, list[PositionLimit]]


def project_point(point: Points, bounds: list[Ball]) -> Points:
    """Project a 3D point onto the intersection of several closed balls.

    :param point: Starting estimate in world coordinates.
    :type point: Points
    :param bounds: World centers and allowed radii.
    :type bounds: list[Ball]
    :return: World target after bounded alternating projection.
    :rtype: Points
    """
    for _ in range(PROJECTION_PASSES):
        previous: Points = point
        for center, radius in bounds:
            delta: Points = point - center
            distance: float = vector_length(delta)
            if distance > radius:
                point = center + delta * (radius / distance)
        if vector_length(point - previous) < POSITION_TOLERANCE_M:
            break
    return point


def leg_chains(rig: Skeleton) -> dict[int, Leg]:
    """Identify the rig's recognizable contiguous thigh-shin-foot chains.

    :param rig: Parent-first skeletal hierarchy.
    :type rig: Skeleton
    :return: Anatomical leg chain for each matching foot.
    :rtype: dict[int, Leg]
    """
    joints: dict[str, int] = {
        short_name(name): i for i, name in enumerate(rig.names)
    }
    chains: dict[int, Leg] = {}
    for thigh, shin, foot, _, _ in LEGS:
        if thigh in joints and shin in joints and foot in joints:
            hip, knee, ankle = joints[thigh], joints[shin], joints[foot]
            if rig.parents[ankle] == knee and rig.parents[knee] == hip:
                chains[ankle] = hip, knee, ankle
    return chains


def joint_balls(
    orientation: Rotation, limits: list[PositionLimit]
) -> list[Ball]:
    """Convert local contact offsets into allowed positions of the joint head.

    :param orientation: Current world orientation of the joint.
    :type orientation: Rotation
    :param limits: Position limits in the ground frame.
    :type limits: list[PositionLimit]
    :return: World centers and radii for the joint head.
    :rtype: list[Ball]
    """
    return [
        (
            center
            if offset is None
            else center - apply_rotation(orientation, offset),
            radius,
        )
        for center, radius, offset in sorted(limits, key=lambda rule: -rule[1])
    ]


class PoseSolver(BaseModel):
    """Update a one-frame pose while preserving every local bind offset."""

    model_config: ClassVar[ConfigDict] = ConfigDict(
        arbitrary_types_allowed=True
    )

    motion: Animation
    neutral: WorldPose
    limit_rotation: Callable[[int, Rotation], Rotation]
    limited_joints: frozenset[int]

    def set_rotation(self, joint: int, rotation: Rotation) -> None:
        """Write a local rotation through any active angular limits.

        :param joint: Index of the joint being edited.
        :type joint: int
        :param rotation: Candidate joint orientation in its parent's axes.
        :type rotation: Rotation
        :return: None.
        :rtype: None
        """
        self.motion.rotations[0, joint] = self.limit_rotation(
            joint, rotation
        ).as_quat()

    def fit_position(
        self,
        joint: int,
        limits: list[PositionLimit],
        leg: Leg | None,
        *,
        orientation: Rotation | None = None,
    ) -> None:
        """Move a joint into its linear bounds using the appropriate IK chain.

        :param joint: End effector of the positional rule.
        :type joint: int
        :param limits: Active bounds of the effector in the ground frame.
        :type limits: list[PositionLimit]
        :param leg: Authored anatomical chain if the joint is a foot.
        :type leg: Leg | None
        :param orientation: Desired world orientation for a planted foot.
        :type orientation: Rotation | None
        :return: None.
        :rtype: None
        """
        pose: WorldPose = world_pose(self.motion)
        if orientation is not None:
            parent: int = self.motion.skeleton.parents[joint]
            self.set_rotation(joint, pose[1][parent][0].inv() * orientation)
            pose = world_pose(self.motion)
        positions, rotations = pose
        current: Points = positions[0, joint]
        target: Points = project_point(
            current, joint_balls(rotations[joint][0], limits)
        )
        if vector_length(target - current) <= POSITION_TOLERANCE_M:
            return
        if leg is not None:
            self.fit_leg(leg, pose, target)
        else:
            self.fit_chain(joint, target)

    def fit_leg(self, chain: Leg, pose: WorldPose, target: Points) -> None:
        """Use the authored knee pole and keep the ankle orientation.

        :param chain: Indices of thigh, shin and foot in the rig.
        :type chain: Leg
        :param pose: World positions and orientations before solving the leg.
        :type pose: WorldPose
        :param target: Desired world ankle position.
        :type target: Points
        :return: None.
        :rtype: None
        """
        corrected: tuple[Rotation, Rotation, Rotation] = fitted_leg(
            self.motion.skeleton, pose, self.neutral, chain, target[None]
        )
        for joint, rotation in zip(chain, corrected, strict=True):
            self.set_rotation(joint, rotation[0])
        if self.limited_joints.intersection(chain):
            self.fit_chain(chain[-1], target, lower_joint=chain[0])

    def fit_chain(
        self, joint: int, target: Points, *, lower_joint: int = 0
    ) -> None:
        """Apply bounded cyclic coordinate descent to the effector's ancestors.

        :param joint: End effector whose head is the target of IK.
        :type joint: int
        :param target: Desired world position of the head.
        :type target: Points
        :param lower_joint: Highest ancestor allowed to move.
        :type lower_joint: int
        :return: None.
        :rtype: None
        """
        parents: tuple[int, ...] = self.motion.skeleton.parents
        ancestors: list[int] = []
        pivot: int = parents[joint]
        while pivot >= lower_joint and len(ancestors) < CCD_MAX_ANCESTORS:
            ancestors.append(pivot)
            pivot = parents[pivot]
        for _ in range(CCD_PASSES):
            for pivot in ancestors:
                if self.ccd_step(joint, pivot, target):
                    return

    def ccd_step(self, joint: int, pivot: int, target: Points) -> bool:
        """Turn one ancestor toward the world goal with a limited angular step.

        :param joint: End effector of the chain.
        :type joint: int
        :param pivot: Ancestor receiving the rotation update.
        :type pivot: int
        :param target: Desired world position of the head.
        :type target: Points
        :return: Whether the target was already within the solver tolerance.
        :rtype: bool
        """
        positions, rotations = world_pose(self.motion)
        tip: Points = positions[0, joint]
        if vector_length(target - tip) <= POSITION_TOLERANCE_M:
            return True
        center: Points = positions[0, pivot]
        turn: Rotation = align_directions(
            (tip - center)[None], (target - center)[None]
        )[0]
        size: float = float(turn.magnitude())
        if size > CCD_STEP_RAD:
            turn = Rotation.from_rotvec(
                asarray(turn.as_rotvec(), dtype=float64) * CCD_STEP_RAD / size
            )
        parent: int = self.motion.skeleton.parents[pivot]
        candidate: Rotation = turn * rotations[pivot][0]
        if parent >= 0:
            candidate = rotations[parent][0].inv() * candidate
        self.set_rotation(pivot, candidate)
        return False


def adjust_pelvis(
    frame: Animation,
    limits: JointPositionLimits,
    chains: dict[int, Leg],
    baseline: Points,
    max_adjustment_m: float,
) -> None:
    """Enforce root constraints and bring supporting legs into reach.

    :param frame: One mutable pose view into the output animation.
    :type frame: Animation
    :param limits: Active limits on joints in this pose.
    :type limits: JointPositionLimits
    :param chains: Available anatomical leg chains indexed by ankle.
    :type chains: dict[int, Leg]
    :param baseline: Smoothed pelvis position before all corrections.
    :type baseline: Points
    :param max_adjustment_m: Maximum movement from that position.
    :type max_adjustment_m: float
    :return: None.
    :rtype: None
    """
    if not max_adjustment_m:
        return
    positions, orientations = world_pose(frame)
    head: Points = frame.root_positions[0]
    balls: list[Ball] = joint_balls(orientations[0][0], limits.get(0, []))
    for ankle, (hip, knee, _) in chains.items():
        if not limits.get(ankle):
            continue
        destination: Points = project_point(
            positions[0, ankle],
            joint_balls(orientations[ankle][0], limits[ankle]),
        )
        pelvis_target: Points = head + destination - positions[0, hip]
        reach: float = vector_length(
            frame.skeleton.offsets[knee]
        ) + vector_length(frame.skeleton.offsets[ankle])
        balls.append((pelvis_target, max(0, reach - EPSILON)))
    balls.append((baseline, max_adjustment_m))
    frame.root_positions[0] = project_point(head, balls)
