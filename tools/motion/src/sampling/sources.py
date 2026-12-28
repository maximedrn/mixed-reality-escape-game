"""Collect an editable pose library from the IK rig and the game's model."""

import json
import sys
from pathlib import Path

import bpy

from src.sampling.poses import digest, open_source, sample, validate
from src.utils import animation as motion


def main() -> None:
    """Preserve the FBX and FreeMoCap timebases in one joint layout."""
    output, model = (Path(arg) for arg in sys.argv[-2:])
    manifest = {"sources": {}, "clips": []}
    for group, path, fps in (
        ("captures", output / "ik/MonsterContacts.blend", 48),
        ("unity", model, 24),
    ):
        rig, mesh, source = open_source(manifest, group, path, fps, output)
        for index, action in enumerate(bpy.data.actions):
            key = action.name.rsplit("|", 1)[-1]
            family = "walk" if key == motion.LIMP_WALK else key
            variant = None
            if group == motion.CAPTURES:
                family, suffix = key.rsplit("_", 1)
                variant = int(suffix)
            poses = sample(rig, action)
            if index == 0:
                source["skin_error_m"] = validate(rig, mesh)
            name = f"{group}-{key}"
            file = output / f"{name}.bin"
            poses.tofile(file)
            manifest["clips"].append(
                {
                    "id": name,
                    "set": group,
                    "family": family,
                    "name": key,
                    "file": file.name,
                    "fps": fps,
                    "frames": len(poses),
                    "variant": variant,
                    "sha256": digest(file),
                }
            )
    (output / "view.json").write_text(json.dumps(manifest), encoding="utf-8")


if __name__ == "__main__":
    main()
