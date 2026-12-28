"""Link every chapter to its source, pose bytes and previous capture trace."""

from __future__ import annotations

import hashlib
import json
import subprocess
import sys
from pathlib import Path

from src.utils import animation as motion

TIMECODE_EPSILON: float = 0.001
POSE_EPSILON: float = 1e-4

REVIEW = Path(sys.argv[2]).resolve()
HERE = REVIEW / "galerie"
CACHE = Path(sys.argv[1])
FILM = REVIEW / "Animations-Monstre.mp4"
VIEWER = REVIEW / "Animations-Monstre.html"
SOURCES = {
    "captures": REVIEW / "ik/MonsterContacts.blend",
    "attaques": Path("Assets/_Game/Art/Animations/Monster/MonsterAttacks.fbx"),
    "performance": Path(
        "Assets/_Game/Art/Animations/Monster/MonsterPerformance.fbx"
    ),
    "ouvertures": Path(
        "Assets/_Game/Art/Animations/Monster/MonsterOpenings.fbx"
    ),
}


def read(path: Path) -> dict:
    """Load a catalogue or an archived trace."""
    return json.loads(path.read_text(encoding="utf-8"))


def digest(path: Path) -> str:
    """Identify the exact outputs used by the viewer."""
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def probe() -> dict:
    """Read the film timebase and chapter boundaries."""
    info = subprocess.check_output(
        [
            "ffprobe",
            "-v",
            "error",
            "-select_streams",
            "v:0",
            "-show_chapters",
            "-show_entries",
            "stream=codec_name,width,height,nb_frames,duration,r_frame_rate",
            "-of",
            "json",
            str(FILM),
        ]
    )
    return json.loads(info)


def verify() -> None:
    """Compare chapter timings and hashes with the source takes."""
    catalogue = read(CACHE / "view.json")
    trace = read(REVIEW / "ik/trace.json")["sources"]
    meta = probe()
    stream = meta["streams"][0]
    assert stream["r_frame_rate"] == motion.VIDEO_RATE
    assert (
        len(catalogue["clips"]) == len(meta["chapters"]) == motion.ACTION_COUNT
    )
    for kind, path in SOURCES.items():
        src = catalogue["sources"][kind]
        src["path"] = path.name
        assert src["sha256"] == digest(path)
    for entry in read(REVIEW / "ik/openings.json")["actions"]:
        result = catalogue["sources"]["ouvertures"][entry]
        assert (
            max(result["rotation_error"], result["position_error_m"])
            < POSE_EPSILON
        )
    chapters = []
    offset = 0
    for clip, chapter in zip(
        catalogue["clips"], meta["chapters"], strict=True
    ):
        assert digest(CACHE / clip["file"]) == clip["sha256"]
        assert chapter["tags"]["title"].endswith(" ·   " + clip["name"])
        assert (
            abs(float(chapter["start_time"]) - offset / 48) < TIMECODE_EPSILON
        )
        record = {
            "id": clip["id"],
            "source": clip["set"],
            "title": chapter["tags"]["title"],
            "frames": clip["frames"],
            "fps": clip["fps"],
            "pose_sha256": clip["sha256"],
            "film_start_frame": offset,
            "seconds": round(offset / 48, 6),
        }
        offset += clip["frames"] * (48 // clip["fps"])
        assert abs(float(chapter["end_time"]) - offset / 48) < TIMECODE_EPSILON
        if clip["set"] not in ("unity", "performance"):
            source = clip["name"]
            if clip["set"] in ("ouvertures", "attaques"):
                source = catalogue["sources"][clip["set"]][source]["reference"]
            if source.startswith("locker_close_"):
                record["derived_action"] = source
                source = source.replace("locker_close", "locker_open")
            if source.startswith("barrel_"):
                record["derived_action"] = clip["name"]
                source = "barrel_open_1"
            else:
                assert trace[source]["frames"] == clip["frames"]
            record["capture"] = source
            record["raw_sha256"] = trace[source]["raw_sha256"]
            record["history_chain"] = trace[source]["history_chain"]
        if clip["family"] in (
            "walk",
            "walk_start",
            "walk_stop",
            "door_walk",
        ):
            record.update(
                reference="walk_1",
                raw_sha256=trace["walk_1"]["raw_sha256"],
                history_chain=trace["walk_1"]["history_chain"],
            )
        elif clip["name"] == motion.HIT_TO_STUNNED:
            record["derived_action"] = "hit_reaction (40 %) → stunned"
        chapters.append(record)
    assert int(stream["nb_frames"]) == offset
    assert abs(float(stream["duration"]) - offset / 48) < TIMECODE_EPSILON
    report = {
        "viewer_sha256": digest(VIEWER),
        "film_sha256": digest(FILM),
        "texture_sha256": digest(
            Path("Assets/_Game/Art/Textures/Monster/Monster_BaseColor.png")
        ),
        "trace_sha256": digest(REVIEW / "ik/trace.json"),
        "stream": stream,
        "sources": catalogue["sources"],
        "source_frames": sum(c["frames"] for c in chapters),
        "chapters": chapters,
    }
    (HERE / "catalogue.json").write_text(
        json.dumps(report, indent=2, ensure_ascii=False) + "\n",
        encoding="utf-8",
    )
    print(len(chapters), "chapters checked,", offset, "frames")


if __name__ == "__main__":
    verify()
