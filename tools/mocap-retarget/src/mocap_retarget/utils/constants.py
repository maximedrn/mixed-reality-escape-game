"""Name the shared humanoid semantics used by the source and target rigs."""

from enum import StrEnum
from typing import Final, Literal


class Joint(StrEnum):
    """Identify the standard Mixamo body joints by local names."""

    HIPS = "Hips"  # noqa: TYP001, RUF100
    SPINE = "Spine"  # noqa: TYP001, RUF100
    SPINE1 = "Spine1"  # noqa: TYP001, RUF100
    SPINE2 = "Spine2"  # noqa: TYP001, RUF100
    NECK = "Neck"  # noqa: TYP001, RUF100
    HEAD = "Head"  # noqa: TYP001, RUF100
    LEFT_SHOULDER = "LeftShoulder"  # noqa: TYP001, RUF100
    LEFT_ARM = "LeftArm"  # noqa: TYP001, RUF100
    LEFT_FOREARM = "LeftForeArm"  # noqa: TYP001, RUF100
    LEFT_HAND = "LeftHand"  # noqa: TYP001, RUF100
    RIGHT_SHOULDER = "RightShoulder"  # noqa: TYP001, RUF100
    RIGHT_ARM = "RightArm"  # noqa: TYP001, RUF100
    RIGHT_FOREARM = "RightForeArm"  # noqa: TYP001, RUF100
    RIGHT_HAND = "RightHand"  # noqa: TYP001, RUF100
    LEFT_THIGH = "LeftUpLeg"  # noqa: TYP001, RUF100
    LEFT_SHIN = "LeftLeg"  # noqa: TYP001, RUF100
    LEFT_FOOT = "LeftFoot"  # noqa: TYP001, RUF100
    LEFT_TOE = "LeftToeBase"  # noqa: TYP001, RUF100
    RIGHT_THIGH = "RightUpLeg"  # noqa: TYP001, RUF100
    RIGHT_SHIN = "RightLeg"  # noqa: TYP001, RUF100
    RIGHT_FOOT = "RightFoot"  # noqa: TYP001, RUF100
    RIGHT_TOE = "RightToeBase"  # noqa: TYP001, RUF100


LEFT_HEEL_LANDMARK: Final = "left_heel"
RIGHT_HEEL_LANDMARK: Final = "right_heel"
LEFT_TOE_LANDMARK: Final = "left_big_toe"
RIGHT_TOE_LANDMARK: Final = "right_big_toe"
HUMAN_PARENTS: Final[dict[Joint, Joint | None]] = {
    Joint.HIPS: None,
    Joint.SPINE: Joint.HIPS,
    Joint.SPINE1: Joint.SPINE,
    Joint.SPINE2: Joint.SPINE1,
    Joint.NECK: Joint.SPINE2,
    Joint.HEAD: Joint.NECK,
    Joint.LEFT_SHOULDER: Joint.SPINE2,
    Joint.LEFT_ARM: Joint.LEFT_SHOULDER,
    Joint.LEFT_FOREARM: Joint.LEFT_ARM,
    Joint.LEFT_HAND: Joint.LEFT_FOREARM,
    Joint.RIGHT_SHOULDER: Joint.SPINE2,
    Joint.RIGHT_ARM: Joint.RIGHT_SHOULDER,
    Joint.RIGHT_FOREARM: Joint.RIGHT_ARM,
    Joint.RIGHT_HAND: Joint.RIGHT_FOREARM,
    Joint.LEFT_THIGH: Joint.HIPS,
    Joint.LEFT_SHIN: Joint.LEFT_THIGH,
    Joint.LEFT_FOOT: Joint.LEFT_SHIN,
    Joint.LEFT_TOE: Joint.LEFT_FOOT,
    Joint.RIGHT_THIGH: Joint.HIPS,
    Joint.RIGHT_SHIN: Joint.RIGHT_THIGH,
    Joint.RIGHT_FOOT: Joint.RIGHT_SHIN,
    Joint.RIGHT_TOE: Joint.RIGHT_FOOT,
}

LEFT_SHOULDER_LANDMARK: Final = "left_shoulder"
LEFT_ELBOW_LANDMARK: Final = "left_elbow"
LEFT_WRIST_LANDMARK: Final = "left_wrist"
LEFT_HIP_LANDMARK: Final = "left_hip"
LEFT_KNEE_LANDMARK: Final = "left_knee"
LEFT_ANKLE_LANDMARK: Final = "left_ankle"
RIGHT_SHOULDER_LANDMARK: Final = "right_shoulder"
RIGHT_ELBOW_LANDMARK: Final = "right_elbow"
RIGHT_WRIST_LANDMARK: Final = "right_wrist"
RIGHT_HIP_LANDMARK: Final = "right_hip"
RIGHT_KNEE_LANDMARK: Final = "right_knee"
RIGHT_ANKLE_LANDMARK: Final = "right_ankle"

BODY_LANDMARKS: Final[dict[Joint, str]] = {
    Joint.HIPS: "hips_center",
    Joint.NECK: "neck_center",
    Joint.HEAD: "head_center",
    Joint.LEFT_ARM: LEFT_SHOULDER_LANDMARK,
    Joint.LEFT_FOREARM: LEFT_ELBOW_LANDMARK,
    Joint.LEFT_HAND: LEFT_WRIST_LANDMARK,
    Joint.RIGHT_ARM: RIGHT_SHOULDER_LANDMARK,
    Joint.RIGHT_FOREARM: RIGHT_ELBOW_LANDMARK,
    Joint.RIGHT_HAND: RIGHT_WRIST_LANDMARK,
    Joint.LEFT_THIGH: LEFT_HIP_LANDMARK,
    Joint.LEFT_SHIN: LEFT_KNEE_LANDMARK,
    Joint.LEFT_FOOT: LEFT_ANKLE_LANDMARK,
    Joint.LEFT_TOE: LEFT_TOE_LANDMARK,
    Joint.RIGHT_THIGH: RIGHT_HIP_LANDMARK,
    Joint.RIGHT_SHIN: RIGHT_KNEE_LANDMARK,
    Joint.RIGHT_FOOT: RIGHT_ANKLE_LANDMARK,
    Joint.RIGHT_TOE: RIGHT_TOE_LANDMARK,
}

# A primary child drives swing. The hips use the lateral body axis.
AIM_CHILDREN: Final[dict[str, Joint]] = {
    Joint.SPINE: Joint.SPINE1,
    Joint.SPINE1: Joint.SPINE2,
    Joint.SPINE2: Joint.NECK,
    Joint.NECK: Joint.HEAD,
    Joint.LEFT_SHOULDER: Joint.LEFT_ARM,
    Joint.LEFT_ARM: Joint.LEFT_FOREARM,
    Joint.LEFT_FOREARM: Joint.LEFT_HAND,
    Joint.RIGHT_SHOULDER: Joint.RIGHT_ARM,
    Joint.RIGHT_ARM: Joint.RIGHT_FOREARM,
    Joint.RIGHT_FOREARM: Joint.RIGHT_HAND,
    Joint.LEFT_THIGH: Joint.LEFT_SHIN,
    Joint.LEFT_SHIN: Joint.LEFT_FOOT,
    Joint.LEFT_FOOT: Joint.LEFT_TOE,
    Joint.RIGHT_THIGH: Joint.RIGHT_SHIN,
    Joint.RIGHT_SHIN: Joint.RIGHT_FOOT,
    Joint.RIGHT_FOOT: Joint.RIGHT_TOE,
}

LEGS: Final = (
    (
        Joint.LEFT_THIGH,
        Joint.LEFT_SHIN,
        Joint.LEFT_FOOT,
        LEFT_HEEL_LANDMARK,
        LEFT_TOE_LANDMARK,
    ),
    (
        Joint.RIGHT_THIGH,
        Joint.RIGHT_SHIN,
        Joint.RIGHT_FOOT,
        RIGHT_HEEL_LANDMARK,
        RIGHT_TOE_LANDMARK,
    ),
)

UP_VECTOR: Final = (0, 1, 0)
FRONT_VECTOR: Final = (0, 0, 1)
RIGHTWARD_VECTOR: Final = (-1, 0, 0)
LEFTWARD_VECTOR: Final = (1, 0, 0)
DOWN_VECTOR: Final = (0, -1, 0)
UTF8: Final = "utf-8"
CSV_SUFFIX: Final = ".csv"
CSV_FRAME: Final = "frame"
CSV_KEYPOINT: Final = "keypoint"
FIRST_FRAME: Final = "0"
MIXAMO_SEPARATOR: Final = ":"
RAW_NPY: Final = "rtmpose_body_3d_xyz.npy"
RIGID_NPY: Final = "rtmpose_body_rigid_3d_xyz.npy"
FILTER_OUTPUT: Final[Literal["sos"]] = "sos"
TAKE_PATTERN: Final = r"^[a-zA-Z0-9][a-zA-Z0-9_-]*$"

FOOT_LANDMARKS: Final = (
    LEFT_HEEL_LANDMARK,
    RIGHT_HEEL_LANDMARK,
    LEFT_TOE_LANDMARK,
    RIGHT_TOE_LANDMARK,
)
SPINE_FRACTIONS: Final[dict[Joint, float]] = {
    Joint.SPINE: 0.2,
    Joint.SPINE1: 0.45,
    Joint.SPINE2: 0.72,
}
COLLAR_ARMS: Final[dict[Joint, Joint]] = {
    Joint.LEFT_SHOULDER: Joint.LEFT_ARM,
    Joint.RIGHT_SHOULDER: Joint.RIGHT_ARM,
}
COLLAR_FRACTION: Final = 0.4
FOOT_REST_HEIGHT: Final = 0.06
REST_DIRECTIONS: Final[dict[Joint, tuple[int, int, int]]] = {
    Joint.LEFT_SHOULDER: LEFTWARD_VECTOR,
    Joint.LEFT_ARM: LEFTWARD_VECTOR,
    Joint.LEFT_FOREARM: LEFTWARD_VECTOR,
    Joint.LEFT_HAND: LEFTWARD_VECTOR,
    Joint.LEFT_THIGH: LEFTWARD_VECTOR,
    Joint.LEFT_SHIN: DOWN_VECTOR,
    Joint.LEFT_FOOT: DOWN_VECTOR,
    Joint.LEFT_TOE: FRONT_VECTOR,
    Joint.RIGHT_SHOULDER: RIGHTWARD_VECTOR,
    Joint.RIGHT_ARM: RIGHTWARD_VECTOR,
    Joint.RIGHT_FOREARM: RIGHTWARD_VECTOR,
    Joint.RIGHT_HAND: RIGHTWARD_VECTOR,
    Joint.RIGHT_THIGH: RIGHTWARD_VECTOR,
    Joint.RIGHT_SHIN: DOWN_VECTOR,
    Joint.RIGHT_FOOT: DOWN_VECTOR,
    Joint.RIGHT_TOE: FRONT_VECTOR,
}
INITIAL_HEADING_FRAMES: Final = 5
FLOOR_QUANTILE: Final = 0.1
MODEL_FPS: Final = 30

MIN_CONTACT_FRAMES: Final = 3
CONTACT_NEAR_FLOOR_M: Final = 0.11
CONTACT_SPEED_MPS: Final = 0.28
CONTACT_HEIGHT_QUANTILE: Final = 0.15

SPACE: Final = " "
NEWLINE: Final = "\n"
XYZ_EULER: Final[Literal["XYZ"]] = "XYZ"

BUILD_COMMAND: Final = "build"
TRANSITION_COMMAND: Final = "transition"
BACKEND_OPTION: Final = "--backend"
CONFIG_OPTION: Final = "--config"
GEOMETRIC_BACKEND: Final = "geometric"
CLI_NAME: Final = "mocap-retarget"
OUTPUT_DATA: Final = "output_data"
JSON_SUFFIX: Final = ".json"
GLB_SUFFIX: Final = ".glb"
REPORT_FILE: Final = "report.json"
INPLACE_AXES: Final = (0, 2)
LOOP_BLEND_FRAMES: Final = 6
LOOP_MIN_FRAMES: Final = 4
READ_BYTES: Final = "rb"
FORBID: Final[Literal["forbid"]] = "forbid"
COMMAND_KEY: Final = "command"

TRANSITION_DIRECTORY: Final = "transitions"
TRANSITION_STANCE_SPEED_MPS: Final = 0.1
TRANSITION_STANCE_DISTANCE_M: Final = 0.025
TRANSITION_STANCE_HEIGHT_M: Final = 0.13
JSON_MODE: Final[Literal["json"]] = "json"

EMPTY: Final = ""
MAIN_MODULE: Final = "__main__"
MAX_FPS: Final = 240
DEFAULT_SPIKE_M: Final = 0.08
DEFAULT_TRANSITION_GAP: Final = 12
GROUND_QUANTILE: Final = 0.05
ROTATIONS_FIELD: Final = "rotations"


class Axis(StrEnum):
    """Identify the three authored local angular axes."""

    X = "x"  # noqa: TYP001, RUF100
    Y = "y"  # noqa: TYP001, RUF100
    Z = "z"  # noqa: TYP001, RUF100


CSV_COORDINATES: Final = (Axis.X, Axis.Y, Axis.Z)
CAPTURE_CSV_TOLERANCE_MM: Final = 1e-4


LEFT_EAR_LANDMARK: Final = "left_ear"
RIGHT_EAR_LANDMARK: Final = "right_ear"
NOSE_LANDMARK: Final = "nose"
ROOT_POSITIONS_FIELD: Final = "root_positions"
SOLE_POSITION_ATTRIBUTE: Final = "POSITION"
SOLE_JOINT_ATTRIBUTE: Final = "JOINTS_0"
SOLE_WEIGHT_ATTRIBUTE: Final = "WEIGHTS_0"
MESHES_KEY: Final = "meshes"
SOLE_WEIGHT_THRESHOLD: Final = 0.5
SOLE_LOW_VERTEX_QUANTILE: Final = 0.15
SOLE_FLOOR_MARGIN_M: Final = 0.002
SOLE_BLEND_FRAMES: Final = 3
SOLE_REACH_MARGIN_M: Final = 0.012
SOLE_DISTANCE_EPSILON_M: Final = 1e-8
SOLE_MAX_PELVIS_DROP_M: Final = 0.045
SOLE_ROOT_SMOOTH_FRAMES: Final = 2.0

FOOT_YAW_LIMIT_RAD: Final = 0.6
FOOT_PITCH_UP_LIMIT_RAD: Final = 0.55
FOOT_PITCH_DOWN_LIMIT_RAD: Final = 0.5
FOOT_POSE_SMOOTH_FRAMES: Final = 2.0

STEP_CONTACT_SPEED_MPS: Final = 0.12
STEP_SMOOTH_FRAMES: Final = 2.0
STEP_CLEARANCE_LIMIT_M: Final = 0.05
STEP_MIN_STANCE_WIDTH: Final = 0.55
STEP_PELVIS_BEND_M: Final = 0.035

DEFAULT_POSITION_HZ: Final = 6.0
DEFAULT_ROTATION_HZ: Final = 5.0

INTRINSIC_XYZ: Final = XYZ_EULER
LOCK_POSITION_METRIC: Final = "lock_position"
PLANTED_YAW_METRIC: Final = "planted_yaw_deg"
MAX_SPEED_METRIC: Final = "max_speed_mps"
MAX_DISTANCE_METRIC: Final = "max_distance_m"
PELVIS_ADJUSTMENT_METRIC: Final = "max_adjustment_m"
ROTATION_METRIC_FORMAT: Final = "rotation_deg.{}"

WINDOW_START: Final = "start"
WINDOW_STOP: Final = "stop"
WINDOW_ORIGIN: Final = "origin"
WINDOW_DISTANCE_ORIGIN: Final = "distance_origin"
WINDOW_ORIENTATION: Final = "orientation"
SOFT_CONTACT_RAMP_FRAMES: Final = 2

CLEANUP_FIELD: Final = "cleanup"
CLEANUP_RIGID_FIELD: Final = "rigid"
CLEANUP_CUTOFF_FIELD: Final = "cutoff_hz"
JOIN_NAME_FORMAT: Final = "{source}_to_{target}"
POSITION_HZ_FIELD: Final = "position_hz"
ROTATION_HZ_FIELD: Final = "rotation_hz"

DOORWAY_CLIPS: Final = ("door_duck", "door_walk", "door_stand")
DOORWAY_SEQUENCE: Final = "door_crossing"
DOORWAY_REPORT_FIELD: Final = "doorway"
FLOOR_MARKER_PARTS: Final = ("heel", "big_toe", "small_toe")
SIDE_LANDMARK_PREFIXES: Final[tuple[Literal["left"], Literal["right"]]] = (
    "left",
    "right",
)
LANDMARK_NAME: Final = "{side}_{part}"
FLOOR_LEVEL_LOSS: Final[Literal["soft_l1"]] = "soft_l1"
CAPTURE_POINTS_FIELD: Final = "points"
DOORWAY_AXIS_PITCH: Final[Literal["X"]] = "X"
DOORWAY_AXIS_YAW: Final[Literal["Y"]] = "Y"

ARM_WORLD_TO_LOCAL: Final = "fij,fkj->fki"
ARM_LOCAL_TO_WORLD: Final = "fij,fi->fj"
ARM_CLEARANCE_CHAINS: Final = (
    (
        (Joint.LEFT_ARM, Joint.LEFT_FOREARM, Joint.LEFT_HAND),
        (Joint.LEFT_THIGH, Joint.LEFT_SHIN, Joint.LEFT_FOOT),
        1,
    ),
    (
        (Joint.RIGHT_ARM, Joint.RIGHT_FOREARM, Joint.RIGHT_HAND),
        (Joint.RIGHT_THIGH, Joint.RIGHT_SHIN, Joint.RIGHT_FOOT),
        -1,
    ),
)

PLANT_BONES: Final = (Joint.LEFT_FOOT, Joint.RIGHT_FOOT)
DEFAULT_ARM_CLEARANCE_M: Final[float] = 0.125
MAX_ARM_CLEARANCE_M: Final[float] = 0.25
MAX_GAZE_ELEVATION_DEG: Final[float] = 90

PROP_GRIP_POSE: Final = "prop"
FIST_GRIP_POSE: Final = "fist"
GRIP_JOINT_NAME: Final = "{hand}{digit}{segment}"

type FingerBends = tuple[tuple[float, float, float], ...]

# Bind-relative rotation vectors in left-wrist axes, in degrees. The wrist's
# +Y points along the fingers and +Z runs from the index toward the pinky.
DIGIT_POSES: Final[dict[str, dict[str, FingerBends]]] = {
    "Thumb": {
        PROP_GRIP_POSE: ((4, -8, 22), (10, -3, 19), (9, -1, 12)),
        FIST_GRIP_POSE: (
            (-13.69, -0.28, 40.77),
            (18.52, 12.89, -2.28),
            (30.83, 34.53, 5.68),
        ),
    },
    "Index": {
        PROP_GRIP_POSE: ((0, 0, 36), (0, 0, 42), (0, 0, 21)),
        FIST_GRIP_POSE: ((0.59, 4.4, 76.7), (1.15, 0, 53.21), (7.53, 0, -7.0)),
    },
    "Middle": {
        PROP_GRIP_POSE: ((0, 0, 39), (0, 0, 40), (0, 0, 22)),
        FIST_GRIP_POSE: (
            (-14.0, 5.73, 69.03),
            (-6.8, 0, 64.04),
            (4.02, 0, 25.0),
        ),
    },
    "Ring": {
        PROP_GRIP_POSE: ((4, 0, 42), (0, 0, 45), (0, 0, 26)),
        FIST_GRIP_POSE: (
            (5.69, 4.03, 79.43),
            (3.87, 0, 58.57),
            (6.71, 0, 0.4),
        ),
    },
    "Pinky": {
        PROP_GRIP_POSE: ((11, 0, 45), (0, 0, 43), (0, 0, 23)),
        FIST_GRIP_POSE: (
            (-1.16, -3.72, 85.13),
            (-1.05, 0, 56.1),
            (-0.7, 0, -1.81),
        ),
    },
}
