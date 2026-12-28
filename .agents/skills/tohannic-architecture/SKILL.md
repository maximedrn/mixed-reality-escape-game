---
name: tohannic-architecture
description: "Use for Tohannic when changing C# module ownership, SOLID boundaries, factories, value types, interfaces, dependency direction, or asmdef references."
---

# C# architecture and assemblies

Use this for the active Tohannic project. Verify the checkout before editing, preserve existing work and check the current files against the [project map](../tohannic-refactor/references/project-map.md). Keep roadmap-only features out of routine refactors.

## Map dependencies before moving files

From the repository root run `python3 .agents/skills/tohannic-architecture/scripts/assembly_graph.py Unity`. Inspect the nearest `.asmdef`, `.asmref`, version defines, platform restrictions and test references manually. The helper resolves local names and GUIDs under Assets only. Verify unresolved references against Packages. Use [the current map](../tohannic-refactor/references/project-map.md).

## Design a small boundary

- Keep `Project.Core` engine-independent. Move a value there only for shared semantics, compatible invariants, independent consumers and a clear owner. A repeated number or a single feature's DTO is insufficient. Prefer the owning module when reuse is speculative.
- Start with a concrete reason to change. Keep domain invariants in plain C#, orchestration in Application, narrow capabilities in Ports when substitution is useful, provider-specific mappers in Infrastructure and lifecycle in a Unity adapter. Follow existing folders. Create no empty layers.
- Apply SOLID through focused responsibilities, extensible policies where a second variation exists, substitutable implementations tested by one contract, minimal consumer interfaces and dependency inversion across volatile boundaries. Compose at the scene or bootstrap edge. Use a factory for validated multi-step creation or real implementation selection. Avoid service locators and one-interface-per-class scaffolding.
- Use explicit outcomes, stable typed IDs, small immutable values and exhaustive decisions where supported. Follow `SessionId`, `Result<T, E>` and `Unit`. Check default structs and invalid enum values. Express mutually exclusive cases with constructors or separate types. Keep genuinely optional SQL fields nullable at the mapping edge.
- Example extraction from `QrRoomCalibration` splits a pose stability rule, an MRUK observation adapter and a HUD presenter only where tests or profiling justify the split. Keep serialized fields on their original owner during the first step.

## Acceptance

Show dependencies before and after, one concrete change made easier and at least one preserved behavior. Run the graph again and compile the relevant Unity assemblies. Check Core, test references, player builds and [asset identity](../tohannic-serialization/SKILL.md) before declaring a move safe.
