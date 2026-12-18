"""Diagnostics for capture cleanup and rig conversion."""

from typing import Final

INVALID_AXES: Final = "Capture axes must use each of ±1, ±2 and ±3 once."
CAPTURE_SHAPE: Final = "Capture array and keypoint CSV disagree."
INVALID_CUTOFF: Final = "Cutoff must be below half the frame rate."
MISSING_OBSERVATIONS: Final = "Landmark {joint} has no finite observations."
UNSUPPORTED_RIG: Final = (
    "Expected a single, contiguous skin with unit scale and identity "
    "ancestors."
)
MISSING_BODY_LANDMARK: Final = (
    "Capture is missing the required RTMPose landmark {name}."
)
INVALID_LEG_LENGTH: Final = "Could not calibrate leg lengths from the take."
CLI_DESCRIPTION: Final = (
    "Clean FreeMoCap takes and export clips on the monster rig."
)
NO_TAKES: Final = "Configure at least one take for build."
DUPLICATE_TAKE_NAMES: Final = (
    "Each take in the batch must have a unique output name."
)
TRIM_RANGE: Final = "Take {take} has an invalid or too short frame range."
REPLACE_INPUT: Final = "The output would overwrite an input file."
EXPORTED_CLIP: Final = "{clip}: {frames} frames → {path}"
NONFINITE_ANIMATION: Final = "The solved motion contains invalid pose data."
LOOP_TOO_SHORT: Final = "An animation loop needs at least four frames."
TRANSITION_RIG_MISMATCH: Final = (
    "The transition clips must use the configured rig and the same FPS."
)
TRANSITION_ANCHORS: Final = (
    "Both clips must have enough frames for the requested anchor windows."
)
NO_TRANSITIONS: Final = "Configure at least one transition."
TRANSITION_ROOT_TRANSLATION: Final = (
    "Transition input contains non-root translation channels."
)
RESERVED_TAKE_NAME: Final = "The take name {name} is reserved for the report."
OUTPUT_ANCHOR_COLLISION: Final = (
    "A transition output would overwrite an input clip."
)
SOLE_MESH_FORMAT: Final = (
    "The target mesh must provide foot skin weights and positions."
)

CLIP_ROTATION_RANGE: Final = "Invalid rotation range: minimum exceeds maximum."
CLIP_EMPTY_FILTER: Final = (
    "Smoothing override needs a position or rotation cutoff."
)
CLIP_EMPTY_RULE: Final = "A constraint must set at least one limit."
CLIP_DISTANCE_CENTER: Final = "distance_center_m requires max_distance_m."
CLIP_PLANTED_YAW: Final = "planted_yaw_deg requires a locked foot."
CLIP_PLANT_BLEND: Final = "plant_blend_s requires planted_yaw_deg."
CLIP_INTERVAL: Final = "Invalid or empty clip interval {interval}."
CLIP_TURN_HEADING: Final = (
    "The captured turn must change heading by at least one degree."
)
CLIP_GRIP_TIMING: Final = "Invalid grip timing {timing}."
CLIP_UNKNOWN_BONE: Final = "Unknown or ambiguous joint {bone}."

CLIP_SEPARATE_BATCH: Final = (
    "clip_configs cannot be combined with takes, transitions or a batch "
    "joint limit file."
)
CLIP_UNKNOWN_TRANSITION: Final = (
    "Unknown clip {name} in the transition or sequence."
)
CLIP_DUPLICATE_OUTPUT: Final = "Duplicate or reserved export name {name}."
CLIP_DUPLICATE_SMOOTHING: Final = (
    "Overlapping smoothing overrides for joint {bone} and filter {filter}."
)
CLIP_MISSING_EDGE: Final = "No transition declared from {source} to {target}."
CLIP_NO_JOIN: Final = (
    "No valid transition from {source} to {target} in the configured windows."
)
CLIP_NO_SEQUENCE: Final = (
    "No compatible set of transitions for sequence {name}."
)
CLIP_ISSUES: Final = (
    "Some requested clips or transitions failed. See {report}."
)
CLIP_LOOP_REQUIRED: Final = "Loop clip {name} needs a transition to itself."

CLIP_CONSTRAINTS_FAILED: Final = (
    "The corrected clip exceeds a configured limit."
)
CLIP_SOURCE_UNAVAILABLE: Final = (
    "Clip {name} has no valid poses for the transition."
)

CLIP_NO_POSITION_TRACK: Final = (
    "Joint {bone} has no position track in the body capture."
)

DOORWAY_CALIBRATION_SPANS: Final = "Invalid doorway floor calibration spans"
DOORWAY_CALIBRATION_TAKE: Final = (
    "The selected doorway take needs its own calibration plateaus"
)
DOORWAY_CALIBRATION_PLANE: Final = (
    "Doorway calibration poses cannot determine a floor plane"
)
DOORWAY_CAPTURE_PHASE: Final = (
    "No forward progress in doorway frames {start} to {end}"
)
DOORWAY_SETTINGS: Final = (
    "The doorway profile needs the three doorway clip TOMLs, one raw take, "
    "matching source/export rates and a common smoothing configuration"
)
DOORWAY_TRIMS: Final = (
    "Invalid doorway trims or swing windows. Duck and walk must share one "
    "boundary frame, and the two swings must lie within the walk"
)
DOORWAY_PROFILE_RULE: Final = (
    "Set doorway pose and contact targets in its shared profile. "
    "Use the continuous door_crossing sequence for playback"
)
DOORWAY_UNREACHABLE: Final = (
    "Doorway support {bone} is out of anatomical reach"
)
