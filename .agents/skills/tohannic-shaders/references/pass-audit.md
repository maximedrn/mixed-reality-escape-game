# Shader pass audit

## Start with a draw

Record project, scene, camera, renderer, draw event, material, shader, pass, API, enabled keywords and relevant XR mode. Capture the painful viewpoint. Verify the draw actually appears. Trace each active material through its shader GUID. Imported package shaders can dominate GPU time even when there are no custom .shader files.

## Review authored room and interface shaders

Inspect `Assets/_Game/Art/Shaders/Room/RoomLightFog.shader` and the interface shaders in `Assets/_Game/Art/Shaders/Interface`. Check the active material and renderer settings for both eyes; validate transparent ordering, depth and motion with an actual capture.

## Review checklist

1. Inspect `Tags`, render queue, depth write, depth test, blending, culling, color mask and referenced passes. Trace depth-only, depth normals, shadow caster and any motion-vector consumers before removing a pass. Inspect the render graph for full-screen copies or resolves.
2. For custom vertex and fragment paths, compare the installed URP templates for instance ID input and setup, stereo output initialization, eye-index transfer and texture arrays. Check `UNITY_VERTEX_INPUT_INSTANCE_ID`, `UNITY_SETUP_INSTANCE_ID`, `UNITY_VERTEX_OUTPUT_STEREO`, `UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO` and fragment setup where appropriate. Use current XR-aware texture macros for screen-space targets. Shader Graph may generate this code automatically.
3. Keep material constant layout consistent across passes. Inspect SRP Batcher compatibility, instance data and batch breaks in the actual frame. Measure per-renderer property overrides instead of assuming they improve batching. Avoid touching shared material values globally when highlighting one object.
4. Count variants actually compiled and retained per API. Check mutually exclusive states, keyword scope, runtime switches and stripping logs. Test triggers such as highlighting or a cold first use. Check both device eyes for missing shaders, mismatched depth or pink fallbacks.
5. For each experiment retain a same-view comparison, GPU time distribution, build effect and visual decision. A shorter shader can still cost more on the GPU.

References • [Unity stereo instancing](https://docs.unity3d.com/6000.3/Documentation/Manual/SinglePassInstancing.html) · [Shader variants](https://docs.unity3d.com/6000.3/Documentation/Manual/SL-MultipleProgramVariants.html) · [Untethered XR optimization](https://docs.unity3d.com/6000.3/Documentation/Manual/xr-untethered-device-optimization.html)
