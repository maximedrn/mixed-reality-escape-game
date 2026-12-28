# /// script
# requires-python = ">=3.10"
# dependencies = ["numpy>=2,<3"]
# ///
"""Measure the Quest pose classifier on the desktop webcam dataset."""

import csv
import json
import re
from collections import Counter
from pathlib import Path

import numpy as np
from train import CONTACT_SCALE, LABELS, REACH_SCALE, classify

ROOT = Path(__file__).resolve().parents[2]
CSV = ROOT / "tools/knn/dataset/collected_gestures.csv"
PROTOTYPES = ROOT / (
    "Unity/Assets/_Game/Modules/Interactions/Constants/HandGestureTrainingData.cs"
)
FINGERS = (8, 12, 16, 20)
PINCH_LABELS = set(LABELS[4:])
FLOAT_TOKEN = re.compile(r"([-+]?[0-9.]+)f")
EXAMPLE = re.compile(r"HandGesture\.(\w+),\s*new\[\]\s*\{([^}]+)\}")


def webcam_features(points):
    """Match the eight distance features used in the Quest runtime."""
    tips = points[list(FINGERS)]
    distal = points[np.array(FINGERS) - 1]
    normalizer = float(np.mean(np.linalg.norm(tips - distal, axis=1)))
    if normalizer <= 0 or not np.isfinite(points).all():
        raise ValueError("Invalid hand pose")
    reach = np.linalg.norm(tips - points[0], axis=1)
    contact = np.linalg.norm(tips - points[4], axis=1)
    return np.clip(
        np.concatenate((reach / REACH_SCALE, contact / CONTACT_SCALE)) / normalizer,
        0,
        1,
    )


def main():
    """Report a confusion matrix without adding webcam samples to training."""
    entries = EXAMPLE.findall(PROTOTYPES.read_text(encoding="utf-8-sig"))
    prototypes = np.array(
        [[float(token) for token in FLOAT_TOKEN.findall(data)] for _, data in entries]
    )
    labels = [LABELS.index(label) for label, _ in entries]
    if prototypes.ndim != 2 or prototypes.shape[1] != 8:
        raise ValueError("Quest prototype format has changed")
    with CSV.open(encoding="utf-8-sig", newline="") as stream:
        samples = list(csv.DictReader(stream))
    data = np.array(
        [
            webcam_features(
                np.array([float(sample[f"f{i}"]) for i in range(63)]).reshape(21, 3)
            )
            for sample in samples
        ]
    )
    counts = {}
    predicted = classify(data, prototypes, labels)
    for row, index in zip(samples, predicted):
        raw = LABELS[index]
        label = "Pinch" if raw in PINCH_LABELS else raw
        counts.setdefault(row["gesture"], Counter())[label] += 1
    print(json.dumps({"samples": len(samples), "predicted": counts}, indent=2))


if __name__ == "__main__":
    main()
