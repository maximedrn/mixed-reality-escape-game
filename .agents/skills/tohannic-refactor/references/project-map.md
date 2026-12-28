# Tohannic: No Way Out — project map

The active Unity project is `Unity` (editor version in `ProjectSettings/ProjectVersion.txt`). Read `ProjectSettings/EditorBuildSettings.asset` to determine the selected room; local calibrated rooms live in `Assets/_LocalRoomPreview`. The preview room generator is `Assets/_Game/Scenes/RoomAppearance.unity`. The Android build uses the Meta Quest profile.

## Assembly ownership

| Assembly | Direct references | Assembly definition |
| --- | --- | --- |
| `Project.Core` |  | `Assets/_Game/Modules/Core/Project.Core.asmdef` |
| `Project.GameFlow` | `Project.Core` | `Assets/_Game/Modules/GameFlow/Project.GameFlow.asmdef` |
| `Project.Interactions` | `Project.Core`, `Project.Spatial` | `Assets/_Game/Modules/Interactions/Project.Interactions.asmdef` |
| `Project.Interface` | `Project.Core`, `Project.GameFlow`, `Project.Spatial`, `Project.Monster`, `Project.Interactions`, `Oculus.VR`, `Oculus.Interaction`, `UnityEngine.UI`, `Unity.TextMeshPro`, `Unity.RenderPipelines.Universal.Runtime` | `Assets/_Game/Modules/Interface/Project.Interface.asmdef` |
| `Project.Monster` | `Project.Core`, `Project.Spatial`, `Project.Interactions` | `Assets/_Game/Modules/Monster/Project.Monster.asmdef` |
| `Project.Persistence` | `Gilzoide.SqliteNet`, `Project.Core` | `Assets/_Game/Modules/Persistence/Project.Persistence.asmdef` |
| `Project.Puzzles` | `Project.Core`, `Project.Interactions` | `Assets/_Game/Modules/Puzzles/Project.Puzzles.asmdef` |
| `Project.Spatial` | `Project.Core`, `Oculus.VR`, `meta.xr.mrutilitykit`, `Unity.RenderPipelines.Universal.Runtime` | `Assets/_Game/Modules/Spatial/Project.Spatial.asmdef` |
| `Project.Tests.EditMode` | `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `Project.Core`, `Project.GameFlow`, `Project.Puzzles`, `Project.Monster`, `Project.Spatial`, `Project.Persistence`, `Gilzoide.SqliteNet` | `Assets/_Game/Tests/EditMode/Project.Tests.EditMode.asmdef` |
| `Project.Tests.PlayMode` | `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `Project.Core`, `Project.Spatial`, `Project.Interactions`, `Project.Monster` | `Assets/_Game/Tests/PlayMode/Project.Tests.PlayMode.asmdef` |

## Feature ownership

- GameFlow/Session contains the session model and controller.
- Interface/Grimoire contains the menu model, view and controller; Interface/Hud contains its visual components, Interface/Session links session and menu, and Interface/Hands adapts Quest joint data.
- Interactions/Hands contains the pure KNN and press state; Interactions/Items contains the physical item model and controller. Training is reproducible with `tools/hand-gestures/train.py`.
- Monster contains Decision, Perception, Navigation and Presentation features, organized by MVC responsibility.
- Spatial contains Calibration, Room, Architecture, Furniture and Lighting features; Persistence groups database models by business feature, with dedicated repositories.
- Each module maintains its Constants folder and assembly definition. Script moves preserve MonoScript GUIDs and namespaces.

## Data and assets

- Authored game modules are under `Assets/_Game/Modules`; procedural art and import tooling under `Assets/_Game/Editor`; textures, models, materials, fonts and sounds under `Assets/_Game/Art`.
- `Persistence/Resources/Configuration/fr.jsonc` and `game-settings.jsonc` contain grouped language and gameplay settings. The JSONC importer preserves source text. SQLite stores validated documents and their SHA-256 revisions; runtime reads an immutable snapshot. The database schema and seed are under `Persistence/Resources/Database`.
- Main scene and test assemblies use the current Meta XR, MRUK, OpenXR and URP package versions declared by `Packages/manifest.json` and `packages-lock.json`.
- Existing CMake tasks validate CSharpier, literal ownership and C# analyzers. Unity tests live under `Assets/_Game/Tests`. The Meta operator skills under `Unity/.codex/skills` remain separate.
- Room alignment and geometry are based on the physical scan. Preserve scene bindings, GUIDs and measured transforms. Read the actual implementation before treating design documentation as shipped behavior.

