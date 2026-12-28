"""Relier les preuves du transfert aux contrôles et aux tests de contact."""

from __future__ import annotations

import hashlib
import json
import sys
from pathlib import Path
from xml.etree import ElementTree

from src.utils import animation as motion

QUALITY_BUILDS: int = 2
HISTORY_STAGES: int = 14

root = Path(sys.argv[1]).resolve()
repo = Path.cwd().parent
assert Path.cwd().name == motion.UNITY_PROJECT
audit = repo / "artifacts/animation-audit"
archive = root.parent / "evidence/monster-contact"
ik = root / "ik"
runtime = [
    "Assets/_Game/Modules/Monster/Constants/MonsterContactConstants.cs",
    "Assets/_Game/Modules/Monster/Constants/MonsterGuardConstants.cs",
    "Assets/_Game/Modules/Monster/Animation/Controller/MonsterArmContact.cs",
    "Assets/_Game/Modules/Monster/Animation/Controller/MonsterHandContact.cs",
    "Assets/_Game/Modules/Monster/Presentation/View/MonsterAnimation.cs",
    "Assets/_Game/Modules/Monster/Decision/Controller/MonsterBrain.cs",
    "Assets/_Game/Modules/Monster/Navigation/Controller/MonsterMovement.cs",
    "Assets/_Game/Modules/Monster/Animation/Controller/MonsterFingerContact.cs",
    "Assets/_Game/Modules/Monster/Animation/Controller/MonsterOpening.cs",
    "Assets/_Game/Modules/Monster/Animation/Controller/MonsterDoorway.cs",
    "Assets/_Game/Modules/Monster/Animation/Controller/MonsterDoorContact.cs",
    "Assets/_Game/Modules/Monster/Animation/Controller/MonsterHandGuard.cs",
    "Assets/_Game/Modules/Monster/Animation/Controller/MonsterBodyGuard.cs",
    "Assets/_Game/Modules/Monster/Navigation/Controller/MonsterNavMeshBuilder.cs",
    "Assets/_Game/Modules/Persistence/Resources/Configuration/game-settings.jsonc",
    "Assets/_Game/Modules/Core/Configuration/SettingId.cs",
    "Assets/_Game/Art/Animations/Monster/MonsterOpenings.fbx",
    "Assets/_Game/Art/Animations/Monster/MonsterOpenings.fbx.meta",
    "Assets/_Game/Art/Animations/Monster/MonsterAnimator.controller",
    "Assets/_Game/Tests/PlayMode/MonsterBehaviorTests.cs",
]


def digest(path: Path) -> str:
    """Hash an input without holding the whole file in memory."""
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def read(path: Path) -> dict:
    """Read a saved contact report."""
    return json.loads(path.read_text(encoding="utf-8"))


def manifest(paths: list[Path]) -> dict[str, str]:
    """Associate each file with its repository path and digest."""
    return {p.resolve().relative_to(repo).as_posix(): digest(p) for p in paths}


def tests(label: str) -> dict:
    """Record passing test names together with the original XML."""
    path = audit / f"{label}.xml"
    tree = ElementTree.parse(path)
    cases = tree.findall(".//test-case")
    info = tree.getroot().attrib
    assert (
        info["result"] == motion.PASSED
        and len(cases) == int(info["passed"]) > 0
    )
    return {
        "finished": info["end-time"],
        "result": info["result"],
        "passed": len(cases),
        "xml": manifest([path]),
        "cases": [t.attrib["fullname"] for t in cases],
    }


def link(name: str) -> dict:
    """Verify the chain from the raw FBX to the final poses."""
    folder = archive / "takes" / name
    events = read(folder / "history.json")
    assert len(events) == HISTORY_STAGES
    previous = None
    for event in events:
        assert event["previous"] == previous
        previous = event.pop("chain")
        assert (
            hashlib.sha256(
                json.dumps(event, sort_keys=True).encode()
            ).hexdigest()
            == previous
        )
    start = events[0]
    raw = root.parent / "raw" / name / "3d_models" / start["file"]
    assert start["sha256"] == digest(raw)
    final = next(k for k in events if k["stage"] == motion.FINAL_POSE)
    assert (
        final["sha256"]
        == neutral[name]["reference_sha256"]
        == digest(folder / "final.npz")
    )
    assert final["blend"] == control["source_sha256"]
    return {
        "raw_sha256": start["sha256"],
        "history_chain": previous,
        "pose_sha256": final["sha256"],
        "frames": final["frames"],
    }


neutral = read(ik / "neutral.json")
control = read(ik / "contact-validation.json")
opened = read(ik / "openings.json")
assert control["source_sha256"] == digest(
    root.parent / "retargeted/MonsterRetargeted.blend"
)
assert opened["source_sha256"] == digest(ik / "MonsterContacts.blend")
assert opened["result_sha256"] == digest(
    Path("Assets/_Game/Art/Animations/Monster/MonsterOpenings.fbx")
)
assert len(neutral) == motion.ORIGINAL_TAKE_COUNT
takes = {name: link(name) for name in sorted(neutral)}
tools = [
    repo / "tools/motion/src" / file
    for file in ("rigging/contacts.py", "export/contacts.py")
]
validation = (audit / "ik-verified.log").read_text(
    encoding="utf-8", errors="replace"
)
assert (
    validation.count("0 violation(s)") == QUALITY_BUILDS
    and validation.count("0 Erreur(s)") >= QUALITY_BUILDS
)
report = {
    "sources": takes,
    "frames": sum(t["frames"] for t in takes.values()),
    "controls": {
        "blender": control["blender"],
        "actions": len(neutral),
        "joints": 52,
        "max_neutral_joint_mm": max(
            t["peak_joint_mm"] for t in neutral.values()
        ),
        "max_displaced_error_mm": 1000
        * max(max(v["error_m"].values()) for v in control["actions"].values()),
        "files": manifest(
            [
                ik / name
                for name in (
                    "contact-validation.json",
                    "neutral.json",
                    "MonsterContacts.blend",
                    "openings.json",
                    "Contacts.md",
                )
            ]
        ),
    },
    "export": opened,
    "review": manifest(
        [
            root / name
            for name in (
                "Contraintes-Monstre.xlsx",
                "door-current.json",
                "door-game_fbx.json",
                "passage-envelope.json",
            )
        ]
    ),
    "scripts": manifest([*tools, Path(__file__).resolve()]),
    "unity": manifest([Path(p) for p in runtime]),
    "checks": {
        "edit": tests("ik-edit-final"),
        "play": tests("ik-play-final"),
        "csharp": manifest([audit / "ik-verified.log"]),
    },
    "scope": (
        "Mesures Blender et tests Unity Editor. Aucun test visuel sur casque. "
        "La traversée est simulée sur une ouverture aux dimensions du scan."
    ),
}
# Historical reruns write a new result alongside the original audit.
(audit / "contacts-rechecked.json").write_text(
    json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
)
print("Preuves de", len(takes), "prises reliées,", report["frames"], "images.")
for mode in ("edit", "play"):
    print(mode, report["checks"][mode]["passed"])
