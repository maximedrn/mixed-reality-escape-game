# /// script
# requires-python = ">=3.10"
# dependencies = ["numpy>=2,<3"]
# ///
"""Build compact KNN prototypes from the CC BY 4.0 MicroGEXT dataset.

Li, He and Kristensson, Data supporting Evaluating the Usability of
Microgestures for Text Editing Tasks in Virtual Reality (2025).
https://doi.org/10.17863/CAM.115757
"""

import argparse
import csv
import hashlib
import io
import json
from collections import Counter, defaultdict
from pathlib import Path
from urllib.request import urlretrieve
from zipfile import ZipFile

import numpy as np

URL = (
    "https://www.repository.cam.ac.uk/bitstreams/"
    "62db7300-500e-4791-923d-0271df59757e/download"
)
EGO_URL = (
    "https://huggingface.co/datasets/travis-moore/"
    "egocentric-xr-hand-gestures/resolve/"
    "f39772def12b8817e23c495a35c0b20ce985da0f/data/"
)
FINGERS = ("Index", "Middle", "Ring", "Little")
LABELS = (
    "Unknown",
    "OpenHand",
    "ClosedHand",
    "Point",
    "PinchIndex",
    "PinchMiddle",
    "PinchRing",
    "PinchPinky",
)
HOLDOUT = {9, 10}
REACH_SCALE = 8.5
CONTACT_SCALE = 4.0
PROTOTYPES = 32
MOTION_LABELS = (
    "Unknown",
    "Stationary",
    "Left",
    "Right",
    "Up",
    "Down",
    "Forward",
    "Backward",
)


def positions(data, joint):
    """Return the XYZ position of one recorded joint."""
    return np.column_stack([data[f"{joint}_Pos{axis}"] for axis in "XYZ"])


def features(data):
    """Use only the joints available both in MicroGEXT and in Quest 3."""
    wrist = positions(data, "Wrist")
    thumb = positions(data, "ThumbTip")
    tips = [positions(data, finger + "Tip") for finger in FINGERS]
    segments = [
        np.linalg.norm(tip - positions(data, finger + "Distal"), axis=1)
        for finger, tip in zip(FINGERS, tips)
    ]
    scale = np.mean(segments, axis=0)
    reach = [
        np.linalg.norm(tip - wrist, axis=1) / (scale * REACH_SCALE)
        for tip in tips
    ]
    contact = [
        np.linalg.norm(tip - thumb, axis=1) / (scale * CONTACT_SCALE)
        for tip in tips
    ]
    return np.clip(np.column_stack(reach + contact), 0, 1)


def label(gesture, vector):
    """Map annotated poses and weak-label contacts in other recordings."""
    reach, contact = vector[:4], vector[4:]
    closest = int(np.argmin(contact))
    ordered = np.sort(contact)
    if gesture == "fist":
        return 2
    if gesture in {"cube", "vertical"}:
        return 1
    if gesture in {"ring", "pinky"}:
        expected = 2 if gesture == "ring" else 3
        return (
            expected + 4
            if closest == expected and contact[expected] < 0.4
            else -1
        )
    if gesture in {"null", "slide"}:
        if (
            ordered[0] < 0.30
            and ordered[1] - ordered[0] > 0.10
            and reach[closest] > 0.40
        ):
            return closest + 4
        if reach[0] > 0.78 and max(reach[1:]) < 0.58 and contact[0] > 0.35:
            return 3
    return 0


def prototypes(vectors, count):
    """Select real representatives nearest to deterministic cluster centers."""
    values = np.asarray(vectors)
    if len(values) <= count:
        return values
    # Seed with a central observation, then cover the observed variation.
    center = values.mean(axis=0)
    selected = [int(np.argmin(np.sum((values - center) ** 2, axis=1)))]
    distance = np.full(len(values), np.inf)
    for _ in range(count - 1):
        distance = np.minimum(
            distance, np.sum((values - values[selected[-1]]) ** 2, axis=1)
        )
        selected.append(int(np.argmax(distance)))
    centers = values[selected]
    for _ in range(8):
        assignment = np.argmin(
            np.sum((values[:, None] - centers) ** 2, axis=2), axis=1
        )
        for index in range(len(centers)):
            members = values[assignment == index]
            if len(members):
                mean = members.mean(axis=0)
                centers[index] = members[
                    np.argmin(np.sum((members - mean) ** 2, axis=1))
                ]
    return centers


def classify(features, samples, labels, radius=0.45, pose=True):
    """Reproduce the runtime 3-neighbor majority vote and radius rejection."""
    result = []
    for sample in features:
        distance = np.sum((samples - sample) ** 2, axis=1)
        indices = np.argsort(distance, kind="stable")[:3]
        votes = Counter(
            labels[index] for index in indices if distance[index] <= radius**2
        )
        winner = votes.most_common(1)[0][0] if votes else 0
        if pose and winner in range(4, 8):
            contact = sample[winner]
            if contact > 0.4 or np.any(sample[4:] < contact):
                winner = 0
        result.append(winner)
    return result


def write_examples(path, samples, names, kind):
    """Emit generated C# with only anonymous normalized prototype vectors."""
    text = [
        "namespace Project.Interactions.Constants",
        "{",
        "    /// <summary>",
        "    /// MicroGEXT prototypes (CC BY 4.0) and finger augmentation.",
        "    /// https://doi.org/10.17863/CAM.115757",
        (
            "    /// Point data: travis-moore/egocentric-xr-hand-gestures "
            "(CC BY 4.0)."
        ),
        "    /// Generated by tools/hand-gestures/train.py.",
        "    /// </summary>",
        "    internal static class HandGestureTrainingData",
        "    {",
    ]
    for group, records in samples.items():
        text += [
            f"        /// <summary>Measured {group.lower()} vectors.</summary>",
            "        internal static readonly (int Label, float[] Features)[]",
            f"            {group}Examples =",
            "        {",
        ]
        for tag, vector in records:
            enum = kind[group]
            name = names[group][tag]
            text += [
                "            (",
                f"                (int){enum}.{name},",
                "                new[]",
                "                {",
            ]
            text += [f"                    {v:.5f}f," for v in vector]
            text += ["                }", "            ),"]
        text += ["        };", ""]
    text += ["    }", "}", ""]
    path.write_text("\n".join(text), encoding="utf-8")


def egocentric_points(folder):
    """Use independently annotated pointing samples in metric coordinates."""
    names = ("metadata.csv", "mediapipe_keypoints.jsonl")
    files = [folder / ("egocentric-" + name) for name in names]
    for name, file in zip(names, files):
        if not file.exists():
            urlretrieve(EGO_URL + name, file)
    with files[0].open(encoding="utf-8") as source:
        labels = {
            row["file_name"]: row["label"] for row in csv.DictReader(source)
        }
    points = []
    with files[1].open(encoding="utf-8") as source:
        for line in source:
            record = json.loads(line)
            if labels[record["file_name"]] != "point":
                continue
            for hand in record["hands"]:
                joints = np.asarray(hand["world_m"])
                tips = joints[[8, 12, 16, 20]]
                distal = joints[[7, 11, 15, 19]]
                scale = np.linalg.norm(tips - distal, axis=1).mean()
                if scale <= 0:
                    continue
                vector = np.concatenate(
                    (
                        np.linalg.norm(tips - joints[0], axis=1)
                        / (scale * REACH_SCALE),
                        np.linalg.norm(tips - joints[4], axis=1)
                        / (scale * CONTACT_SCALE),
                    )
                )
                points.append(np.clip(vector, 0, 1))
    # The extra source contains only one participant. Hold out the last
    # third of this recording, explicitly distinct from the Quest holdout.
    split = len(points) * 2 // 3
    return points[:split], points[split:]


def motion_prototypes(groups):
    """Rotate measured dominant motion axes to balance all six directions."""
    canonical = []
    for vectors in groups.values():
        for vector in vectors:
            axis = int(np.argmax(np.abs(vector)))
            canonical.append(np.roll(vector, -axis) * np.sign(vector[axis]))
    centers = prototypes(canonical, 12)
    result = []
    for axis, pair in enumerate(((2, 3), (5, 4), (7, 6))):
        for sign, tag in zip((-1, 1), pair):
            for vector in centers:
                rotated = np.roll(vector, axis) * sign
                result.append((tag, rotated))
    return result


def main():
    """Train with whole participants held out and write evaluation evidence."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("report", type=Path)
    args = parser.parse_args()
    if not args.archive.exists():
        args.archive.parent.mkdir(parents=True, exist_ok=True)
        urlretrieve(URL, args.archive)
    train, test = defaultdict(list), defaultdict(list)
    motion_train, motion_test = defaultdict(list), defaultdict(list)
    with ZipFile(args.archive) as archive:
        for name in sorted(archive.namelist()):
            parts = name.split("/")
            if len(parts) != 4 or not name.endswith(".csv"):
                continue
            participant = int(parts[1].split("_")[-1])
            data = np.genfromtxt(
                io.BytesIO(archive.read(name)), names=True, delimiter=","
            )
            values = features(data)
            group = test if participant in HOLDOUT else train
            for vector in values[::8]:
                if np.isfinite(vector).all():
                    tag = label(parts[2], vector)
                    if tag >= 0:
                        group[tag].append(vector)
            # Measure actual wrist directions over a short interval. The
            # Labels are geometric because the archive has no head pose.
            wrist = positions(data, "Wrist")
            delta = wrist[8:] - wrist[:-8]
            lengths = np.linalg.norm(delta, axis=1)
            motions = motion_test if participant in HOLDOUT else motion_train
            for vector, length in zip(delta[::8], lengths[::8]):
                if length < 0.02 or not np.isfinite(length):
                    continue
                unit = vector / length
                axis = int(np.argmax(np.abs(unit)))
                pair = ((2, 3), (5, 4), (7, 6))[axis]
                motions[pair[int(unit[axis] > 0)]].append(unit)
    point_train, point_test = egocentric_points(args.archive.parent)
    train[3].extend(point_train)
    records = [
        (tag, vector)
        for tag in sorted(train)
        for vector in prototypes(train[tag], 96 if tag == 0 else PROTOTYPES)
    ]
    # The source has very few middle contacts. Augment the measured ring
    # contacts by exchanging middle/ring reach and thumb-distance features.
    # These derived vectors are explicitly excluded from the holdout data.
    middle_augmented = []
    for vector in prototypes(train[6], PROTOTYPES):
        derived = vector.copy()
        derived[[1, 2]] = derived[[2, 1]]
        derived[[5, 6]] = derived[[6, 5]]
        middle_augmented.append((5, derived))
    records.extend(middle_augmented)
    motions = motion_prototypes(motion_train)
    print("Pose counts", {LABELS[k]: len(v) for k, v in train.items()})
    print("Held-out", {LABELS[k]: len(v) for k, v in test.items()})
    sample_labels = np.array([tag for tag, _ in records])
    samples = np.array([vector for _, vector in records])
    report = {
        "archive_sha256": hashlib.sha256(args.archive.read_bytes()).hexdigest(),
        "source": "https://doi.org/10.17863/CAM.115757",
        "license": "CC BY 4.0",
        "held_out_participants": sorted(HOLDOUT),
        "pose_prototypes": len(records),
        "middle_augmented": len(middle_augmented),
        "motion_prototypes": len(motions),
        "pose": {},
    }
    for tag in sorted(test):
        predicted = classify(test[tag], samples, sample_labels)
        report["pose"][LABELS[tag]] = {
            "training": len(train[tag]),
            "test": len(predicted),
            "correct": predicted.count(tag),
            "accuracy": round(predicted.count(tag) / len(predicted), 4),
        }
    for tag in (3, 5):
        if tag not in test:
            report["pose"][LABELS[tag]] = {
                "training": len(train[tag]),
                "test": 0,
                "accuracy": None,
            }
    motion_labels = np.array([tag for tag, _ in motions])
    motion_vectors = np.array([vector for _, vector in motions])
    report["motion"] = {}
    for tag, vectors in motion_test.items():
        predictions = classify(
            vectors, motion_vectors, motion_labels, 0.85, pose=False
        )
        report["motion"][MOTION_LABELS[tag]] = {
            "training": len(motion_train[tag]),
            "test": len(vectors),
            "accuracy": round(predictions.count(tag) / len(vectors), 4),
        }
    point_predictions = classify(point_test, samples, sample_labels)
    report["egocentric_point"] = {
        "source": (
            "https://huggingface.co/datasets/travis-moore/"
            "egocentric-xr-hand-gestures"
        ),
        "license": "CC BY 4.0",
        "training": len(point_train),
        "test": len(point_test),
        "accuracy": round(point_predictions.count(3) / len(point_test), 4),
        "split": "same participant, temporal holdout",
    }
    print(json.dumps(report, indent=2))
    # Print reference observations for regression fixtures.
    for tag in range(1, 8):
        vectors = point_test if tag == 3 else test.get(tag, train[tag])
        predictions = classify(vectors, samples, sample_labels)
        candidates = np.asarray(
            [
                v
                for v, prediction in zip(vectors, predictions)
                if prediction == tag
            ]
        )
        if len(candidates):
            reference = prototypes(candidates, 1)[0]
            print(LABELS[tag], ", ".join(f"{v:.5f}f" for v in reference))
    args.report.write_text(
        json.dumps(report, indent=2) + "\n", encoding="utf-8"
    )
    write_examples(
        args.output,
        {"Pose": records, "Motion": motions},
        {"Pose": LABELS, "Motion": MOTION_LABELS},
        {"Pose": "HandGesture", "Motion": "HandMotion"},
    )


if __name__ == "__main__":
    main()
