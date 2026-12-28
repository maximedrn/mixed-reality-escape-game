"""Persist data lineage and replayable bone matrices for one capture."""

from __future__ import annotations

import hashlib
import json
import time
from datetime import UTC, datetime
from pathlib import Path

import numpy as np


def digest(path: Path) -> str:
    """Hash the bytes actually consumed or written by a stage."""
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def timestamp() -> str:
    """Return an unambiguous UTC timestamp for an event."""
    return datetime.now(UTC).isoformat()


class History:
    """Keep immutable stage data and a chronological per-take index."""

    def __init__(self, base: Path, take: str) -> None:
        """Create or resume a single capture journal."""
        self.folder = base / take
        self.folder.mkdir(parents=True, exist_ok=True)
        self.index = self.folder / "history.json"
        self.entries = (
            json.loads(self.index.read_text()) if self.index.exists() else []
        )

    def record(self, stage: str, path: Path, **metadata: object) -> None:
        """Chain each file digest to its predecessor and its stage settings."""
        entry = {
            "stage": stage,
            "utc": timestamp(),
            "file": path.name,
            "sha256": digest(path),
            "previous": self.entries[-1]["chain"] if self.entries else None,
            **metadata,
        }
        entry["chain"] = hashlib.sha256(
            json.dumps(entry, sort_keys=True).encode()
        ).hexdigest()
        self.entries.append(entry)
        temp = self.index.with_suffix(".tmp")
        temp.write_text(json.dumps(self.entries, indent=2) + "\n")
        # On Windows the asset indexer can hold the destination briefly.
        deadline = time.monotonic() + 10
        while True:
            try:
                temp.replace(self.index)
                break
            except PermissionError:
                if time.monotonic() >= deadline:
                    raise
                time.sleep(0.1)

    def poses(self, stage: str, poses: list[dict], **metadata: object) -> None:
        """Save world transforms, indexed by frame and bone, in metres."""
        names = sorted(poses[0])
        matrices = np.array(
            [[pose[name] for name in names] for pose in poses], dtype="<f4"
        )[:, :, :3].copy()
        path = self.folder / f"{stage}.npz"
        np.savez_compressed(path, bones=names, world=matrices)
        self.record(
            stage,
            path,
            frames=len(poses),
            joints=len(names),
            matrix_sha256=hashlib.sha256(matrices.tobytes()).hexdigest(),
            **metadata,
        )

    def sample(
        self, stage: str, rig: object, frames: range, **metadata: object
    ) -> None:
        """Read the actual evaluated armature without touching the action."""
        import bpy

        poses = []
        for frame in frames:
            bpy.context.scene.frame_set(frame)
            poses.append(
                {
                    bone.name: rig.matrix_world @ bone.matrix
                    for bone in rig.pose.bones
                    if bone.bone.use_deform
                }
            )
        self.poses(stage, poses, **metadata)
