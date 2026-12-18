# Geometric mocap retargeting implementation plan

**Goal** — Process each FreeMoCap clip from its own TOML and export clips, automatic transitions and a continuous sequence on the monster rig.

**Architecture** — The configured batch loads the per-clip settings and uses the existing capture and skeleton code. Filtering, constraint projection and transition selection work on world-motion `Animation` objects. Publish only validated results through the existing JSON and GLB exporter.

**Tech stack** — Python, Pydantic, NumPy, SciPy and the existing motion package.

**Spec** — [Geometric retargeting design](../specs/2026-12-05-mocap-retargeting-geometrique-design.md)

## Contracts and checks

Use seconds with half-open intervals on the trimmed clip, metres in the ground frame and intrinsic `XYZ` angles relative to bind. Keep all existing CLI configurations usable. Evaluate positional constraints before stripping horizontal root motion. Test malformed intervals, conflicting constraints, unavailable appuis, window duration and consistent timing across exports.

- [x] Define and test `config/clip.py`. Parse the example TOML structure and resolve names and frame intervals. Register file paths and named sequences in the project configuration.
- [x] Implement and test `services/clip_filter.py`. Derive the pose from the raw capture, apply separate temporal filters and compute support candidates on the target rig.
- [x] Implement and test `services/clip_constraints.py`. Enforce joint angle ranges, world travel and speed bounds and explicit planted-foot windows. Check the final pose for incompatible limits.
- [x] Implement and test `services/clip_transitions.py`. Rank pairs within configured windows, align the incoming motion and blend overlapping tracks. Test shared support and the continuity of the sampled frames.
- [x] Connect the configured build to the existing CLI. Carry both clips’ constraints into each transition and choose compatible joins for the continuous sequences. Verify in-place and root-motion GLB/JSON exports and their frame references.
- [x] Tune the three actual takes using a batch example and three TOMLs. Run the package checks and tests. Import and render the source rig with the generated clips, transitions and continuous sequence, then inspect the renders.
