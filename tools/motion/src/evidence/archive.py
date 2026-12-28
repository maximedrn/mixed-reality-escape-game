"""Package the review ledger, controls and reproducible pose sources."""

from __future__ import annotations

import hashlib
import json
import re
import sys
from pathlib import Path
from xml.etree import ElementTree
from zipfile import ZIP_DEFLATED, ZipFile

from src.utils import animation as motion

review = Path(sys.argv[1]).resolve()
repo = Path.cwd().parent
audit = repo / "artifacts/animation-audit"
initial = audit / "avant-direction"
build = audit / "appui-lacher"
previous = audit / "avant-appui-lacher"
art = Path("Assets/_Game/Art/Animations/Monster").resolve()
files = []
for path in [review / "direction", review / "galerie", review / "ik"]:
    files.extend(
        f for f in path.iterdir() if f.is_file() and f.name != motion.LEDGER
    )
files.extend(
    [
        review / "Contraintes-Monstre.xlsx",
        build / "rig.json",
        build / "selection.json",
        build / "bake.log",
        audit / "PalmBind.log",
        audit / "avant-reprise-marche/performance-turn_left.bin",
        audit / "avant-reprise-marche/performance-turn_right.bin",
        audit / "Visualisation/local-turn_left.bin",
        audit / "Visualisation/local-turn_right.bin",
        previous / "MonsterAnimation.cs",
        previous / "MonsterBrain.cs",
        previous / "MonsterArmContact.cs",
        previous / "MonsterBehaviorTests.cs",
        previous / "view.json",
        previous / "layout.json",
        previous / "Contraintes-Monstre.xlsx",
        previous / "direction/mesures.json",
        previous / "galerie/catalogue.json",
        Path("Assets/_Game/Art/Models/Monster/Monster.fbx.meta").resolve(),
        Path("Assets/_Game/Prefabs/Monster/Monster.prefab").resolve(),
        initial / "ik/MonsterContacts.blend",
        initial / "view.json",
        initial / "catalogue.json",
        initial / "layout.json",
        art / "MonsterAnimator.controller",
        audit / "PalmQuality.log",
        audit / "PalmPlayModeQuality.log",
        audit / "Visualisation/comparaison/chapters.json",
    ]
)
history = review.parent / "evidence/monster-contact"
files.extend(
    [
        history / "verify.py",
        history / "manifest.sha256",
        history / "commands.json",
        history / "takes/barrel_open_1/history.json",
        history / "takes/barrel_open_1/final.npz",
        review.parent / "raw/barrel_open_1/3d_models/barrel_open_1.fbx",
        audit / "PalmHistory.log",
        previous / "MonsterOpening.cs",
        previous / "MonsterHandContact.cs",
        previous / "game-settings.jsonc",
        build / "attacks.log",
        build / "props.log",
        Path("Assets/_Game/Art/Models/Monster/Monster.fbx").resolve(),
    ]
)
files.extend((history / "tools").glob("*.py"))
files.extend((repo / "tools/motion/src").rglob("*.py"))
files.extend((review.parent / "pipeline").glob("*.toml"))
files.extend((audit / "avant-gestes-tonneau").glob("performance-*walk*.bin"))
files.extend(build.glob("*.npy"))
files.extend(initial.glob("*.bin"))
files.extend(previous.glob("*.bin"))
files.extend(art.glob("*.fbx*"))
files.extend(
    (repo / "Unity/Assets/_Game/Modules/Monster/Animation").rglob("*.cs")
)
for name in (
    "Modules/Monster/Presentation/View/MonsterAnimation.cs",
    "Modules/Monster/Presentation/View/MonsterSounds.cs",
    "Modules/Monster/Constants/MonsterSoundsConstants.cs",
    "Modules/Interface/Grimoire/Controller/GrimoireController.cs",
    "Modules/Interface/Session/Controller/MonsterSessionBridge.cs",
    "Modules/Monster/Decision/Controller/MonsterBrain.cs",
    "Modules/Monster/Navigation/Controller/MonsterMovement.cs",
    "Modules/Monster/Constants/MonsterAnimationConstants.cs",
    "Modules/Monster/Constants/MonsterBrainConstants.cs",
    "Modules/Monster/Constants/MonsterContactConstants.cs",
    "Tests/PlayMode/MonsterBehaviorTests.cs",
    "Modules/Core/Configuration/SettingId.cs",
    "Modules/Persistence/Resources/Configuration/game-settings.jsonc",
    "Editor/MonsterSceneInstaller.cs",
    "Editor/Constants/MonsterSceneInstallerConstants.cs",
):
    files.append((Path("Assets/_Game") / name).resolve())
out = {}
for mode, tag in (
    ("PlayMode", "Palm"),
    ("EditMode", "Palm"),
):
    f = audit / (mode + tag + ".xml")
    run = ElementTree.parse(f).getroot()
    tests = [
        i.attrib["fullname"]
        for i in run.iter("test-case")
        if i.attrib["result"] == motion.PASSED
    ]
    assert run.attrib["result"] == motion.PASSED and len(tests) == int(
        run.attrib["total"]
    )
    out[mode] = tests
    files.append(f)


def digest(p: Path) -> str:
    """Hash a captured input or a generated output."""
    with p.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def key(p: Path) -> str:
    """Keep archived paths relative to the repository."""
    return p.relative_to(repo).as_posix()


media = [
    review / f
    for f in (
        "Animations-Monstre.html",
        "Animations-Monstre.mp4",
        "Avant-Apres.mp4",
    )
]
m = json.loads((review / "galerie/catalogue.json").read_text(encoding="utf-8"))
assert (
    digest(media[0]) == m["viewer_sha256"]
    and digest(media[1]) == m["film_sha256"]
)
# Prove the game references only the delivered motion libraries.
controller = (art / "MonsterAnimator.controller").read_text(encoding="utf-8")
guids = re.findall(r"m_Motion: .*?guid: ([0-9a-f]{32})", controller)
assert (
    len(guids) == motion.ACTION_COUNT
    and motion.ARM_ATTACK not in controller
    and motion.BEND_DOWN not in controller
    and motion.BEND_UP not in controller
)
bindings = {}
for file, expected in (
    ("MonsterPerformance", 19),
    ("MonsterOpenings", 8),
    ("MonsterAttacks", 4),
):
    meta = (art / (file + ".fbx.meta")).read_text(encoding="utf-8")
    guid = re.search(r"^guid: ([0-9a-f]{32})", meta, re.MULTILINE).group(1)
    assert guids.count(guid) == expected
    bindings[file] = {"guid": guid, "states": expected}
for clip in m["chapters"]:
    if clip["source"] != motion.CAPTURES:
        name = clip["id"].split("-", 1)[1]
        assert "  m_Name: " + name + "\n" in controller, name
for quality in ("PalmQuality.log", "PalmPlayModeQuality.log"):
    assert not re.search(
        r": (warning|error) [A-Z]+[0-9]+",
        (audit / quality).read_text(encoding="utf-8", errors="replace"),
    )


# Link each evaluated pose to its actual input, including derived gestures.
def read(path: Path) -> dict:
    """Load a UTF-8 proof document."""
    return json.loads(path.read_text(encoding="utf-8"))


trace = read(review / "ik/trace.json")
catalogue = read(initial / "catalogue.json")
assert catalogue["trace_sha256"] == digest(review / "ik/trace.json")
for group, path in (
    ("unity", repo / "Unity/Assets/_Game/Art/Models/Monster/Monster.fbx"),
    ("captures", initial / "ik/MonsterContacts.blend"),
):
    assert digest(path) == catalogue["sources"][group]["sha256"]
assert len(trace["sources"]) == motion.ORIGINAL_TAKE_COUNT
for take, record in trace["sources"].items():
    raw = review.parent / "raw" / take / "3d_models" / (take + ".fbx")
    events = read(history / "takes" / take / "history.json")
    assert digest(raw) == record["raw_sha256"] == events[0]["sha256"], take
    assert record["history_chain"] == events[-1]["chain"], take
    assert record["pose_sha256"] == events[-2]["sha256"], take

measures = read(review / "direction/mesures.json")
source_ids = {
    c["pose_sha256"]: c["id"]
    for c in catalogue["chapters"]
    if c["source"] in ("unity", "captures")
}
outputs = {c["pose_sha256"]: c for c in m["chapters"]}
links = {}
for item in read(build / "selection.json"):
    name = item["name"]
    action = measures["actions"][item["id"]]
    source_id = source_ids[action["source"]]
    output = outputs[action["evaluated"]]
    assert output["id"].split("-", 1)[1] == name
    assert digest(initial / (source_id + ".bin")) == action["source"]
    assert digest(build / (item["id"] + ".npy")) == action["directed"]
    assert (
        digest(audit / "Visualisation" / (output["id"] + ".bin"))
        == action["evaluated"]
    )
    links[name] = {
        "input": source_id,
        "directed": item["id"],
        "output": output["id"],
        "film_seconds": output["seconds"],
    }
    if source_id.startswith("captures-"):
        take = source_id.split("-", 1)[1]
        assert output["raw_sha256"] == trace["sources"][take]["raw_sha256"]
        links[name]["capture"] = take
assert len(links) == motion.ACTION_COUNT
assert links["barrel_drop"]["capture"] == motion.BARREL_SOURCE
assert links["look_under_table"]["input"] == motion.TABLE_SOURCE
report = {
    "controller": bindings,
    "pose_inputs": links,
    "raw_checked": len(trace["sources"]),
    "tests": out,
    "prior": {
        key(p): digest(p)
        for p in (
            previous / "Animations-Monstre.html",
            previous / "Animations-Monstre.mp4",
            previous / "Avant-Apres.mp4",
        )
    },
    "sha256": {key(p): digest(p) for p in sorted(files + media)},
}
ledger = audit / "bilan-rechecked.json"
ledger.write_text(
    json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
)
z = audit / "Preuves-Appui-Lacher-rechecked.zip"
with ZipFile(z, "w", compression=ZIP_DEFLATED, compresslevel=2) as archive:
    for p in [*files, ledger]:
        archive.write(p, key(p))
with ZipFile(z) as archive:
    assert archive.testzip() is None
print(len(files), z.stat().st_size, "bytes, archive verified")
