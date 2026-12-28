"""Inspect project-local asmdef references. External dependencies remain unresolved by design."""
import argparse
import json
import re
from pathlib import Path


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("project", type=Path)
    assets = parser.parse_args().project / "Assets"
    definitions, guids = {}, {}
    for path in sorted(assets.rglob("*.asmdef")):
        data = json.loads(path.read_text(encoding="utf-8-sig"))
        name = data["name"]
        if name in definitions:
            parser.error(f"Duplicate assembly {name}")
        definitions[name] = data
        meta = path.with_suffix(".asmdef.meta")
        if meta.is_file():
            match = re.search(r"^guid:\s*([0-9a-fA-F]{32})", meta.read_text(), re.M)
            if match:
                key = "GUID:" + match[1].lower()
                if key in guids:
                    parser.error(f"Duplicate GUID {key}")
                guids[key] = name
    if not definitions:
        parser.error("Expected assembly definitions under Assets")
    graph = {}
    failed = False
    for name, data in definitions.items():
        refs = [guids.get(r, r) for r in data.get("references", [])]
        graph[name] = [r for r in refs if r in definitions]
        unresolved = [r for r in refs if r not in definitions]
        print(name, "->", ", ".join(graph[name]) or "(none)")
        if unresolved:
            print("  external or unresolved:", ", ".join(unresolved))
        for ref in unresolved:
            if ref.startswith("Project."):
                print("  Review missing project reference", ref)
                failed = True
        if name == "Project.Core" and (graph[name] or not data.get("noEngineReferences")):
            print("  Review local dependencies or engine access in Core")
            failed = True
    stack, done = [], set()

    def visit(name):
        nonlocal failed
        if name in stack:
            print("Cycle", " -> ".join(stack[stack.index(name):] + [name]))
            failed = True
            return
        if name in done:
            return
        stack.append(name)
        for ref in graph[name]:
            visit(ref)
        stack.pop()
        done.add(name)

    for name in sorted(graph):
        visit(name)
    return int(failed)


if __name__ == "__main__":
    raise SystemExit(main())
