# Mocap Retarget

Turn FreeMoCap RTMPose body trajectories into verified in-place animation GLBs on the original monster rig. The tool also writes the repository's [motion JSON format](../motion/README.md) with local quaternions, hip translations and joint trajectories.

## Generate clips from per-animation TOMLs

From the repository root, run the geometric build with the validated monster animation batch.

```bash
uv run --locked --project tools/mocap-retarget mocap-retarget build \
  --config assets/motion/monster/animation/retarget/config.toml
```

The batch lists the approved [animation TOMLs](../../assets/motion/monster/animation/retarget/). Edit the defaults in `[smoothing]` and add `[[smoothing_overrides]]` for a joint or time window. Use separate position and rotation cutoffs in hertz. Zero disables the corresponding low-pass filter. The batch reads the raw RTMPose trajectories and repairs isolated spikes before resampling. Use `start` and `stop` to trim raw capture frames. All `interval_s` and transition windows are seconds on the trimmed clip, including the first time and excluding the last.

Use `[[constraints]]` for intrinsic `XYZ` angle limits relative to the bind pose, world speed in m/s, distance in metres from the start of the active interval, or a planted foot. `[pelvis].max_adjustment_m` bounds changes to the smoothed pelvis. Each `[[transitions]]` entry supplies the destination, the two allowed windows and the blend duration. The tool ranks overlapping windows, fits common supporting feet and validates the declared limits. A self-transition on a clip marked `loop = true` closes the selected cycle. A batch `[[sequences]]` entry joins its named clips using the same accepted raccords as the standalone assets.

With `max_distance_m`, set `distance_center_m = [x, y, z]` to bound the joint around a specific point instead of its captured position at the start of the interval. Use metres in the retargeted clip's ground frame with Y up and Z forward. The horizontal root path is removed after solving when exporting in place.

Set `min_stance_width_m` at the clip level to give the ankle targets a minimum side-to-side spacing before the ground and leg reach solve.

A foot rule with `lock_position = true` can also set `planted_yaw_deg` to keep its sole flat and its heading fixed throughout the interval. The angle rotates the authored foot orientation around the ground frame's vertical axis.

Set `plant_blend_s = [approach, release]` on a rigid foot lock to ease between the capture and the plant on the adjacent free frames. Both values are in seconds. When two plants border a swing, each can use up to half of its free frames.

Add a `[final_pose]` section to correct a standalone action after its playable
range is resolved. `arm_clearance_m` sets the forward wrist target relative to
the legs. Set the correction weight independently with `left_arm_guide` and
`right_arm_guide`. Zero keeps the smoothed capture for that arm and one
applies the full clearance pose. `left_windup_s` and `right_windup_s` ease that target during listed
intervals when a gesture takes a backswing. Use `crossing_depth_m` to guide a
reach past the torso and head, and `left_side_m` or `right_side_m` to keep a
passive hand clear on its side. Turn on `right_cross_body_reach` when the right
hand needs to cross in front of the torso during the recorded gesture.
`left_arm_bridge_s` and `right_arm_bridge_s` give
endpoint times to smooth over a brief tracking glitch. `lock_feet` plants both
soles for a stationary action. `left_grip` and `right_grip` set the finger
closure from zero to one. Use `grip_pose = "fist"` to tuck the thumb and curl
the fingers more tightly for a closed-fist action. The default shape is a prop grip.
Set `left_grip_timing_s` or `right_grip_timing_s` to four standalone times in
seconds for closing start, contact, release start, and fully open. The hand
eases into the grip, holds through the contact interval, and then relaxes.
Set `right_elbow_hinge_until_s` to stabilize the opening elbow roll through
that time while preserving the wrist trajectory and palm orientation.
These exports retain the root path so the support foot can hold its position.
The three doorway stages share one correction before their boundary cuts.

Set `gaze_elevation_deg` at clip level to aim the head along the pelvis's
horizontal heading before assembling transitions. Zero sets a horizontal
gaze. Positive values look up and negative values look down.

Use `[turn]` on a recorded pivot to set a signed heading change with
`angle_deg`. Positive angles turn left. `playback_rate` below one lengthens
the clip at the same export frame rate. `settle_s` eases the heading into
the final angle. Set foot plant windows in seconds on the retimed timeline.

The monster batch writes its outputs to `tools/mocap-retarget/generated/selected-actions/geometric/`. Standalone GLBs default to in-place playback. The final pose settings retain the root path. If sequences are configured, their GLBs include the horizontal path. Each GLB has a corresponding JSON. `report.json` lists the artifacts from the current run, unstripped root paths, selected frame ranges, alignment, playback indices and any failed constraints. A build with failed requests exits with an error after publishing the valid artifacts and report. The example uses an approximate floor elevation of -0.69 m in the configured axes and assumes a source rate of 30 FPS.

The monster batch builds two continuous sequences. `table_inspection` applies
the configured overlaps between `bend_down`, `look_under_table` and `bend_up`.
`door_crossing` reconstructs `door_duck`, `door_walk` and `door_stand` on a
shared world timeline. Their clip TOMLs select the same take, matching
smoothing settings and the source ranges. The shared `doorway_profile.toml`
defines floor calibration samples, stance, swing and joint targets. The
doorway report gives inclusive source and output ranges. Adjacent clips
share a boundary pose. Use `door_crossing` to play both steps with their
horizontal root motion.

## Select transition frames manually

From the repository root, use Python 3.13 and `uv`.

```bash
uv sync --locked --project tools/mocap-retarget
uv run --locked --project tools/mocap-retarget mocap-retarget build \
  --config tools/mocap-retarget/example.toml
uv run --locked --project tools/mocap-retarget mocap-retarget transition \
  --config tools/mocap-retarget/example.toml
```

The example builds `walk_start`, `walk` and `walk_stop`, then joins two selected phases. Results go into `generated/geometric/` and `generated/transitions/geometric/`. The tool writes a `.glb` and a `.json` for each clip. `report.json` lists half-open contact intervals and mean horizontal ankle speed in estimated stance, in rig metres per second. `world_feet` measures the solve with its temporary world root path before export. `in_place_feet` measures the baked clip after horizontal root removal and any joint limits. Relating the world metric to Unity playback requires matching the script speed to the source motion. `geometric_before_lock_feet` records the geometric solve before foot locking.

`[[takes]]` takes a capture directory with `output_data/rtmpose_body_3d_xyz.{csv,npy}` or its `rigid` equivalent, and optional source-frame `start` and exclusive `stop`. Use `loop = true` on a trimmed period whose start and end poses already match closely. The tool uses body observations for the pelvis, torso and limbs. Finger rotations stay in the rig's authored bind pose during retargeting. The optional `constraints` path accepts the existing joint-limit JSON for exported takes.

The example uses `[2, -1, -3]` to map the local session to X-left, Y-up, Z-forward before aligning each take's initial heading. Set your measured source rate in `[cleanup].source_fps`. The example assumes 30 FPS for the mocap input because the synchronized videos are encrypted and this checkout has no decryption key. The model output rate is 30 FPS. Use `floor_y_m` with a measured floor elevation in the converted camera coordinates when available. Set `cutoff_hz = 0` to keep the export's existing filtering, while still repairing isolated spikes and non-finite landmarks.

## Development

```bash
uv run --locked --project tools/mocap-retarget poe -C tools/mocap-retarget check
uv run --locked --project tools/mocap-retarget poe -C tools/mocap-retarget test
uv build --project tools/mocap-retarget
```

`config/` defines the typed TOML settings, `models/` defines capture and animation data, `services/` contains the geometric pipeline, and `utils/` holds shared constants and diagnostics. The wheel depends on the sibling `motion` package, resolved by `uv` from this repository for normal use.
