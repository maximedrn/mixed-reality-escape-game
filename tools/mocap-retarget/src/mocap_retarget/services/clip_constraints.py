"""Project clip constraints onto the authored skeleton in world space."""

from functools import partial
from math import inf, radians
from typing import ClassVar, Final
from warnings import catch_warnings

from numpy import (
    argmin,
    asarray,
    bool_,
    clip,
    diff,
    float64,
    full,
    isfinite,
    maximum,
    minimum,
    rad2deg,
    rint,
    stack,
    where,
)
from numpy.linalg import norm
from numpy.typing import NDArray
from pydantic import BaseModel, ConfigDict
from scipy.spatial.transform import Rotation

from mocap_retarget.config.clip import (
    ClipConstraint,
    bone_index,
    frames_for_interval,
)
from mocap_retarget.models.skeleton import Animation, Skeleton
from mocap_retarget.services.anatomical_legs import WorldPose
from mocap_retarget.services.clip_filter import continuous_quaternions
from mocap_retarget.services.clip_ik import (
    JointPositionLimits,
    Leg,
    PoseSolver,
    PositionLimit,
    adjust_pelvis,
    leg_chains,
)
from mocap_retarget.services.clip_transitions import yaw_rotation
from mocap_retarget.services.geometry import apply_rotation
from mocap_retarget.services.skeleton import rest_pose, short_name, world_pose
from mocap_retarget.services.sole import SolePair
from mocap_retarget.utils.constants import (
    INTRINSIC_XYZ,
    LEGS,
    LOCK_POSITION_METRIC,
    MAX_DISTANCE_METRIC,
    MAX_SPEED_METRIC,
    PELVIS_ADJUSTMENT_METRIC,
    PLANTED_YAW_METRIC,
    ROOT_POSITIONS_FIELD,
    ROTATION_METRIC_FORMAT,
    ROTATIONS_FIELD,
    Axis,
)

DISTANCE_TOLERANCE_M: Final = 0.001
SPEED_TOLERANCE_MPS: Final = 0.01
ANGLE_TOLERANCE_DEG: Final = 0.05
HALF_TURN_DEG: Final = 180.0
FULL_TURN_DEG: Final = 360.0
QUARTER_TURN_DEG: Final = 90.0
GIMBAL_TOLERANCE_DEG: Final = 0.00001
XYZ_AXES: Final = (Axis.X, Axis.Y, Axis.Z)
CLIP_SOLVE_PASSES: Final = 8

type Points = NDArray[float64]
type AngularBounds = tuple[Points, Points]
type JointAngleLimits = dict[int, AngularBounds]


class ConstraintWindow(BaseModel):
    """Store a frame interval and its fixed references in the ground frame."""

    model_config: ClassVar[ConfigDict] = ConfigDict(
        arbitrary_types_allowed=True, frozen=True
    )

    constraint: ClipConstraint
    joint: int
    start: int
    stop: int
    origin: Points
    sole_point: Points | None = None
    distance_origin: Points | None = None
    orientation: Rotation | None = None


class _Limit(BaseModel):
    """Describe one limit in its original frame interval."""

    bone: str
    start: int
    stop: int
    metric: str
    minimum: float | None = None
    maximum: float


class ConstraintViolation(_Limit):
    """Describe an unsatisfied limit measured on the final world pose."""

    frame: int
    observed: float


def constraint_windows(
    animation: Animation,
    constraints: tuple[ClipConstraint, ...],
    soles: SolePair,
) -> tuple[ConstraintWindow, ...]:
    """Resolve clip-local windows and capture references from the input pose.

    :param animation: Motion after smoothing and before constraint projection.
    :type animation: Animation
    :param constraints: Rules from the clip settings.
    :type constraints: tuple[ClipConstraint, ...]
    :param soles: The rig's low vertices in each foot's local axes.
    :type soles: SolePair
    :return: Constraints in frame coordinates with fixed world references.
    :rtype: tuple[ConstraintWindow, ...]
    """
    if not constraints:
        return ()
    positions, orientations = world_pose(animation)
    _, rest_orientations = world_pose(rest_pose(animation.skeleton))
    windows: list[ConstraintWindow] = []
    for constraint in constraints:
        joint: int = bone_index(animation.skeleton, constraint.bone)
        span: slice = frames_for_interval(
            constraint.interval_s, len(positions), animation.fps
        )
        first: int = int(span.start)
        origin: Points = positions[first, joint].copy()
        sole_point: Points | None = None
        facing: Rotation | None = (
            None
            if constraint.planted_yaw_deg is None
            else yaw_rotation(radians(constraint.planted_yaw_deg))
            * rest_orientations[joint][0]
        )
        distance_origin: Points | None = (
            None
            if constraint.distance_center_m is None
            else asarray(constraint.distance_center_m, dtype=float64)
        )
        name: str = short_name(animation.skeleton.names[joint])
        for (_, _, foot, _, _), samples in zip(LEGS, soles, strict=True):
            if name == foot and constraint.lock_position and len(samples):
                world_samples: Points = apply_rotation(
                    orientations[joint][first] if facing is None else facing,
                    samples,
                )
                lowest: int = int(argmin(world_samples[:, 1]))
                sole_point = samples[lowest].copy()
                if (
                    constraint.max_distance_m is not None
                    and distance_origin is None
                ):
                    distance_origin = origin.copy()
                origin += world_samples[lowest]
                origin[1] = 0
        windows.append(
            ConstraintWindow(
                constraint=constraint,
                joint=joint,
                start=first,
                stop=int(span.stop),
                origin=origin,
                sole_point=sole_point,
                distance_origin=distance_origin,
                orientation=facing,
            )
        )
    return tuple(windows)


def _angular_limits(
    count: int, windows: tuple[ConstraintWindow, ...]
) -> JointAngleLimits:
    """Intersect each joint's local angular bounds at every active frame.

    :param count: Number of poses.
    :type count: int
    :param windows: Bounds expressed in clip frame coordinates.
    :type windows: tuple[ConstraintWindow, ...]
    :return: Lower and upper angle arrays indexed by joint.
    :rtype: JointAngleLimits
    """
    limits: JointAngleLimits = {}
    for window in windows:
        if not window.constraint.rotation_deg:
            continue
        if window.joint not in limits:
            limits[window.joint] = (
                full((count, len(XYZ_AXES)), -inf, dtype=float64),
                full((count, len(XYZ_AXES)), inf, dtype=float64),
            )
        minima, maxima = limits[window.joint]
        span: slice = slice(window.start, window.stop)
        for axis, (lower, upper) in window.constraint.rotation_deg.items():
            column: int = XYZ_AXES.index(axis)
            minima[span, column] = maximum(minima[span, column], lower)
            maxima[span, column] = minimum(maxima[span, column], upper)
    return limits


def _clip_angles(angles: Points, bounds: AngularBounds) -> Points:
    """Project Euler coordinates, centering conflicting configured bounds.

    :param angles: One or more intrinsic XYZ triplets in degrees.
    :type angles: Points
    :param bounds: Lower and upper limits for these frames.
    :type bounds: AngularBounds
    :return: Angles projected into the allowed ranges.
    :rtype: Points
    """
    lower, upper = bounds
    crossed: NDArray[bool_] = lower > upper
    midpoint: Points = 0.5 * (
        where(crossed, lower, 0) + where(crossed, upper, 0)
    )
    return clip(
        angles,
        where(crossed, midpoint, lower),
        where(crossed, midpoint, upper),
    )


def _near_bounds(angles: Points, bounds: AngularBounds) -> Points:
    """Choose equivalent angles nearest to the center of the active range.

    :param angles: Intrinsic XYZ degrees for one representation.
    :type angles: Points
    :param bounds: Current frame's lower and upper limits.
    :type bounds: AngularBounds
    :return: The unchanged rotation represented near the requested angles.
    :rtype: Points
    """
    lower, upper = bounds
    bounded: NDArray[bool_] = isfinite(lower) & isfinite(upper)
    center: Points = 0.5 * (
        where(bounded, lower, 0) + where(bounded, upper, 0)
    )
    turns: Points = rint((center - angles) / FULL_TURN_DEG)
    return angles + where(bounded, turns, 0) * FULL_TURN_DEG


def _gimbal_branch(angles: Points, bounds: AngularBounds) -> Points:
    """Split the observable X and Z combination near both configured ranges.

    :param angles: Canonical intrinsic XYZ angles with a zero final axis.
    :type angles: Points
    :param bounds: Lower and upper limits for these frames.
    :type bounds: AngularBounds
    :return: Angles using the free degree of rotation at a singularity.
    :rtype: Points
    """
    lower, upper = bounds
    preferred: Points = _clip_angles(angles, bounds)
    sign: Points = where(angles[..., 1] < 0, -1.0, 1.0)
    canonical_x: Points = angles[..., 0]
    preferred_phase: Points = preferred[..., 0] + sign * preferred[..., 2]
    phase: Points = canonical_x + FULL_TURN_DEG * rint(
        (preferred_phase - canonical_x) / FULL_TURN_DEG
    )
    z1: Points = sign * (phase - lower[..., 0])
    z2: Points = sign * (phase - upper[..., 0])
    z_min: Points = maximum(lower[..., 2], minimum(z1, z2))
    z_max: Points = minimum(upper[..., 2], maximum(z1, z2))
    compromise: Points = 0.5 * (
        preferred[..., 2] + sign * (phase - preferred[..., 0])
    )
    z: Points = where(
        z_min <= z_max, clip(compromise, z_min, z_max), compromise
    )
    return stack((phase - sign * z, angles[..., 1], z), axis=-1)


def _angle_components(
    local: Rotation, bind: Rotation, bounds: AngularBounds
) -> Points:
    """Use the equivalent bind-relative XYZ representation nearest the bounds.

    :param local: Animated rotation in the parent coordinate system.
    :type local: Rotation
    :param bind: Authored local bind orientation.
    :type bind: Rotation
    :param bounds: Applicable lower and upper limits.
    :type bounds: AngularBounds
    :return: Intrinsic XYZ coordinates in degrees.
    :rtype: Points
    """
    with catch_warnings(record=True):
        canonical: Points = asarray(
            (bind.inv() * local).as_euler(INTRINSIC_XYZ, degrees=True),
            dtype=float64,
        )
    alternate: Points = canonical + HALF_TURN_DEG
    alternate[..., 1] = HALF_TURN_DEG - canonical[..., 1]
    first: Points = _near_bounds(canonical, bounds)
    second: Points = _near_bounds(alternate, bounds)
    first_error: Points = norm(
        first - _clip_angles(first, bounds), axis=-1, keepdims=True
    )
    second_error: Points = norm(
        second - _clip_angles(second, bounds), axis=-1, keepdims=True
    )
    closest: Points = where(second_error < first_error, second, first)
    singular: NDArray[bool_] = (
        abs(abs(canonical[..., 1]) - QUARTER_TURN_DEG) <= GIMBAL_TOLERANCE_DEG
    )
    if singular.any():
        candidate: Points = _near_bounds(
            _gimbal_branch(canonical, bounds), bounds
        )
        error: Points = norm(
            candidate - _clip_angles(candidate, bounds), axis=-1, keepdims=True
        )
        closest = where(
            singular[..., None] & (error < minimum(first_error, second_error)),
            candidate,
            closest,
        )
    return closest


def _limited_rotation(
    local: Rotation, bind: Rotation, bounds: AngularBounds
) -> Rotation:
    """Apply local bind-relative angular limits without changing the bind.

    :param local: Animated local rotation.
    :type local: Rotation
    :param bind: Authored local bind orientation.
    :type bind: Rotation
    :param bounds: Effective limits for these frames.
    :type bounds: AngularBounds
    :return: Limited local rotation.
    :rtype: Rotation
    """
    angles: Points = _angle_components(local, bind, bounds)
    return bind * Rotation.from_euler(
        INTRINSIC_XYZ, _clip_angles(angles, bounds), degrees=True
    )


def _position_limits(
    windows: list[ConstraintWindow],
    positions: Points,
    frame: int,
    step: int,
    fps: int,
) -> JointPositionLimits:
    """Collect active distances and speed balls for one frame.

    :param windows: Positional rules active at this frame.
    :type windows: list[ConstraintWindow]
    :param positions: Current estimate of world joint positions for the clip.
    :type positions: Points
    :param frame: Index of the pose being adjusted.
    :type frame: int
    :param step: Forward or backward neighbor direction.
    :type step: int
    :param fps: Sampling rate of the clip.
    :type fps: int
    :return: Centers, radii and possible local contact offsets by joint.
    :rtype: JointPositionLimits
    """
    limits: JointPositionLimits = {}
    neighbor: int = frame - step
    for window in windows:
        current: list[PositionLimit] = limits.setdefault(window.joint, [])
        rule: ClipConstraint = window.constraint
        if (
            rule.max_speed_mps is not None
            and window.start <= neighbor < window.stop
        ):
            current.append(
                (
                    positions[neighbor, window.joint],
                    rule.max_speed_mps / fps,
                    None,
                )
            )
        if rule.max_distance_m is not None:
            center: Points = (
                window.origin
                if window.distance_origin is None
                else window.distance_origin
            )
            current.append((center, rule.max_distance_m, None))
        if rule.lock_position:
            current.append((window.origin, 0, window.sole_point))
    return limits


def _active_positions(
    count: int, windows: tuple[ConstraintWindow, ...]
) -> dict[int, list[ConstraintWindow]]:
    """Index frames where an actual positional correction may be needed.

    :param count: Number of poses in the clip.
    :type count: int
    :param windows: All configuration windows in output frame coordinates.
    :type windows: tuple[ConstraintWindow, ...]
    :return: Positional rules indexed by frame when active.
    :rtype: dict[int, list[ConstraintWindow]]
    """
    active: dict[int, list[ConstraintWindow]] = {}
    for window in windows:
        rule: ClipConstraint = window.constraint
        if (
            rule.lock_position
            or rule.max_speed_mps is not None
            or rule.max_distance_m is not None
        ):
            for index in range(max(0, window.start), min(count, window.stop)):
                active.setdefault(index, []).append(window)
    return active


def _limit_joint(
    rig: Skeleton, limits: JointAngleLimits, joint: int, rotation: Rotation
) -> Rotation:
    """Keep every rotational edit inside the same effective joint ranges.

    :param rig: Skeleton with authored local bind orientations.
    :type rig: Skeleton
    :param limits: Angular bounds for joints at the current frame.
    :type limits: JointAngleLimits
    :param joint: Index of the joint receiving an IK update.
    :type joint: int
    :param rotation: Candidate joint orientation.
    :type rotation: Rotation
    :return: Corrected orientation inside the active ranges.
    :rtype: Rotation
    """
    bounds: AngularBounds | None = limits.get(joint)
    if bounds is None:
        return rotation
    return _limited_rotation(
        rotation, Rotation.from_quat(rig.rotations[joint]), bounds
    )


def _solve_sweep(
    animation: Animation,
    angles: JointAngleLimits,
    active: dict[int, list[ConstraintWindow]],
    baseline: Points,
    maximum_adjustment: float,
    *,
    backwards: bool,
) -> None:
    """Fit adjacent poses in either time direction through speed constraints.

    :param animation: Mutable corrected root and quaternion buffers.
    :type animation: Animation
    :param angles: Local bound arrays for angular correction at each joint.
    :type angles: JointAngleLimits
    :param active: Position limits per frame.
    :type active: dict[int, list[ConstraintWindow]]
    :param baseline: Smoothed root track used for the adjustment budget.
    :type baseline: Points
    :param maximum_adjustment: Maximum allowed deviation from that root track.
    :type maximum_adjustment: float
    :param backwards: Whether to enforce speed limits from later frames.
    :type backwards: bool
    :return: None.
    :rtype: None
    """
    positions, _ = world_pose(animation)
    rig: Skeleton = animation.skeleton
    chains: dict[int, Leg] = leg_chains(rig)
    neutral: WorldPose = world_pose(rest_pose(rig))
    step: int = -1 if backwards else 1
    for index in sorted(active, reverse=backwards):
        span: slice = slice(index, index + 1)
        frame: Animation = animation.model_copy(
            update={
                ROTATIONS_FIELD: animation.rotations[span],
                ROOT_POSITIONS_FIELD: animation.root_positions[span],
            }
        )
        limits: JointPositionLimits = _position_limits(
            active[index], positions, index, step, animation.fps
        )
        locked_orientations: dict[int, Rotation] = {
            window.joint: window.orientation
            for window in active[index]
            if window.orientation is not None
        }
        adjust_pelvis(
            frame, limits, chains, baseline[index], maximum_adjustment
        )
        local_angles: JointAngleLimits = {
            joint: (lower[index], upper[index])
            for joint, (lower, upper) in angles.items()
            if isfinite(lower[index]).any()
        }
        solver: PoseSolver = PoseSolver(
            motion=frame,
            neutral=neutral,
            limit_rotation=partial(_limit_joint, rig, local_angles),
            limited_joints=frozenset(local_angles),
        )
        for joint in sorted(limits, key=lambda joint: joint in chains):
            if joint and limits[joint]:
                solver.fit_position(
                    joint,
                    limits[joint],
                    chains.get(joint),
                    orientation=locked_orientations.get(joint),
                )
        positions[span], _ = world_pose(frame)


def constrain_clip(
    animation: Animation,
    windows: tuple[ConstraintWindow, ...],
    max_adjustment_m: float,
    *,
    baseline_root: Points | None = None,
) -> Animation:
    """Apply the active clip constraints to a smoothed animation.

    :param animation: Smoothed rig motion in the ground frame.
    :type animation: Animation
    :param windows: Active limits and locked positions.
    :type windows: tuple[ConstraintWindow, ...]
    :param max_adjustment_m: Permitted pelvis change per frame.
    :type max_adjustment_m: float
    :param baseline_root: Smoothed root before any earlier correction.
    :type baseline_root: Points | None
    :return: Corrected local rotations and bounded root translations.
    :rtype: Animation
    """
    if not windows:
        return animation
    baseline: Points = (
        animation.root_positions if baseline_root is None else baseline_root
    )
    rotations: Points = animation.rotations.copy()
    limits: JointAngleLimits = _angular_limits(len(rotations), windows)
    for joint, bounds in limits.items():
        live: NDArray[bool_] = isfinite(bounds[0]).any(axis=1)
        rotations[live, joint] = _limited_rotation(
            Rotation.from_quat(rotations[live, joint]),
            Rotation.from_quat(animation.skeleton.rotations[joint]),
            (bounds[0][live], bounds[1][live]),
        ).as_quat()
    corrected: Animation = animation.model_copy(
        update={
            ROTATIONS_FIELD: rotations,
            ROOT_POSITIONS_FIELD: animation.root_positions.copy(),
        }
    )
    active: dict[int, list[ConstraintWindow]] = _active_positions(
        len(rotations), windows
    )
    if not active:
        return corrected.model_copy(
            update={ROTATIONS_FIELD: continuous_quaternions(rotations)}
        )
    for iteration in range(CLIP_SOLVE_PASSES):
        if not constraint_violations(
            corrected, windows, baseline, max_adjustment_m
        ):
            break
        _solve_sweep(
            corrected,
            limits,
            active,
            baseline,
            max_adjustment_m,
            backwards=bool(iteration % 2),
        )
    return corrected.model_copy(
        update={ROTATIONS_FIELD: continuous_quaternions(rotations)}
    )


def _excesses(
    values: Points,
    limit: _Limit,
    tolerance: float,
    *,
    first: int | None = None,
) -> list[ConstraintViolation]:
    """Produce metrics for every pose whose bound is exceeded.

    :param values: World or angle measurements for active frames.
    :type values: Points
    :param limit: The reported bound and its unit.
    :type limit: _Limit
    :param tolerance: Allowed numerical residual for this measurement.
    :type tolerance: float
    :param first: First sample frame if different from the interval start.
    :type first: int | None
    :return: One report record per out-of-tolerance frame.
    :rtype: list[ConstraintViolation]
    """
    start: int = limit.start if first is None else first
    lower: float = -inf if limit.minimum is None else limit.minimum
    return [
        ConstraintViolation(
            bone=limit.bone,
            start=limit.start,
            stop=limit.stop,
            frame=start + int(index),
            metric=limit.metric,
            observed=float(values[index]),
            minimum=limit.minimum,
            maximum=limit.maximum,
        )
        for index in (
            (values < lower - tolerance) | (values > limit.maximum + tolerance)
        ).nonzero()[0]
    ]


def _window_limit(
    window: ConstraintWindow,
    metric: str,
    maximum_bound: float,
    minimum_bound: float | None = None,
) -> _Limit:
    """Describe a particular limit and preserve its configured time window.

    :param window: Compiled rule with frame coordinates.
    :type window: ConstraintWindow
    :param metric: Measurement name for the report.
    :type metric: str
    :param maximum_bound: Upper bound on the measurement.
    :type maximum_bound: float
    :param minimum_bound: Lower bound if configured.
    :type minimum_bound: float | None
    :return: Bound in the units of the reported metric.
    :rtype: _Limit
    """
    return _Limit(
        bone=window.constraint.bone,
        start=window.start,
        stop=window.stop,
        metric=metric,
        minimum=minimum_bound,
        maximum=maximum_bound,
    )


def _world_violations(
    window: ConstraintWindow,
    positions: Points,
    orientation: Rotation,
    fps: int,
) -> list[ConstraintViolation]:
    """Validate positional limits and the orientation of a planted foot.

    :param window: One frame interval and its world-space reference.
    :type window: ConstraintWindow
    :param positions: World bone positions throughout the window.
    :type positions: Points
    :param orientation: World rotation of the constrained bone in this window.
    :type orientation: Rotation
    :param fps: Sampling rate of the animation.
    :type fps: int
    :return: Unsatisfied world-space constraints.
    :rtype: list[ConstraintViolation]
    """
    rule: ClipConstraint = window.constraint
    violations: list[ConstraintViolation] = []
    if rule.lock_position:
        locked: Points = positions
        if window.sole_point is not None:
            locked = locked + apply_rotation(orientation, window.sole_point)
        violations.extend(
            _excesses(
                norm(locked - window.origin, axis=1),
                _window_limit(window, LOCK_POSITION_METRIC, 0),
                DISTANCE_TOLERANCE_M,
            )
        )
    if window.orientation is not None:
        error: Points = asarray(
            rad2deg((window.orientation.inv() * orientation).magnitude()),
            dtype=float64,
        )
        violations.extend(
            _excesses(
                error,
                _window_limit(window, PLANTED_YAW_METRIC, 0),
                ANGLE_TOLERANCE_DEG,
            )
        )
    if rule.max_distance_m is not None:
        origin: Points = (
            window.origin
            if window.distance_origin is None
            else window.distance_origin
        )
        violations.extend(
            _excesses(
                norm(positions - origin, axis=1),
                _window_limit(
                    window, MAX_DISTANCE_METRIC, rule.max_distance_m
                ),
                DISTANCE_TOLERANCE_M,
            )
        )
    if rule.max_speed_mps is not None:
        violations.extend(
            _excesses(
                fps * norm(diff(positions, axis=0), axis=1),
                _window_limit(window, MAX_SPEED_METRIC, rule.max_speed_mps),
                SPEED_TOLERANCE_MPS,
                first=window.start + 1,
            )
        )
    return violations


def constraint_violations(
    animation: Animation,
    windows: tuple[ConstraintWindow, ...],
    baseline_root: Points,
    max_adjustment_m: float,
) -> list[ConstraintViolation]:
    """Measure final constraints with tolerances of 1 mm, 1 cm/s and 0.05°.

    :param animation: Final poses in the ground frame after all IK.
    :type animation: Animation
    :param windows: Applicable local and world limits in frame coordinates.
    :type windows: tuple[ConstraintWindow, ...]
    :param baseline_root: Smoothed pelvis trajectory before correction.
    :type baseline_root: Points
    :param max_adjustment_m: Maximum pelvis deviation from that baseline.
    :type max_adjustment_m: float
    :return: Unsatisfied limits with the observed values and frame intervals.
    :rtype: list[ConstraintViolation]
    """
    count: int = len(animation.root_positions)
    positions, orientations = world_pose(animation)
    angles: dict[int, Points] = {}
    for joint, bounds in _angular_limits(count, windows).items():
        angles[joint] = _angle_components(
            Rotation.from_quat(animation.rotations[:, joint]),
            Rotation.from_quat(animation.skeleton.rotations[joint]),
            bounds,
        )
    violations: list[ConstraintViolation] = []
    for window in windows:
        span: slice = slice(window.start, window.stop)
        violations.extend(
            _world_violations(
                window,
                positions[span, window.joint],
                orientations[window.joint][span],
                animation.fps,
            )
        )
        for axis, (lower, upper) in window.constraint.rotation_deg.items():
            limit: _Limit = _window_limit(
                window,
                ROTATION_METRIC_FORMAT.format(axis),
                upper,
                lower,
            )
            values: Points = angles[window.joint][span, XYZ_AXES.index(axis)]
            violations.extend(_excesses(values, limit, ANGLE_TOLERANCE_DEG))
    pelvis: _Limit = _Limit(
        bone=short_name(animation.skeleton.names[0]),
        start=0,
        stop=count,
        metric=PELVIS_ADJUSTMENT_METRIC,
        maximum=max_adjustment_m,
    )
    violations.extend(
        _excesses(
            norm(animation.root_positions - baseline_root, axis=1),
            pelvis,
            DISTANCE_TOLERANCE_M,
        )
    )
    return violations
