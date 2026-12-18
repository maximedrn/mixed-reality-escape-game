
import cv2
import mediapipe as mp
import pandas as pd
import numpy as np

import csv
from pathlib import Path

from features import normalize_landmarks


# ==========================================
# 1. CONFIGURATION
# ==========================================

GESTURES = [
    "OpenHand",
    "ClosedHand",
    "Pinch",
    "Point"
]

SAMPLE_EVERY = 8

# Chemin du dataset
BASE_DIR = Path(__file__).resolve().parent.parent
DATASET_DIR = BASE_DIR / "dataset"
CSV_PATH = DATASET_DIR / "collected_gestures.csv"

DATASET_DIR.mkdir(exist_ok=True)


# ==========================================
# 2. INITIALISER MEDIAPIPE
# ==========================================

mp_hands = mp.solutions.hands
mp_draw = mp.solutions.drawing_utils

hands = mp_hands.Hands(
    static_image_mode=False,
    max_num_hands=2,
    min_detection_confidence=0.5,
    min_tracking_confidence=0.5
)


# ==========================================
# 3. CHOISIR LE GESTE
# ==========================================

print("\n===== HAND GESTURE COLLECTOR =====")

for i, gesture in enumerate(GESTURES):
    print(f"{i + 1}. {gesture}")

choice = input("\nChoisis un geste (1-4) : ")

if choice not in ["1", "2", "3", "4"]:
    print("Choix invalide.")
    hands.close()
    raise SystemExit

selected_gesture = GESTURES[int(choice) - 1]

print("\nGeste sélectionné :", selected_gesture)


# ==========================================
# 4. PREPARER LE FICHIER CSV
# ==========================================

columns = ["gesture", "hand"] + [
    f"f{i}" for i in range(63)
]

file_exists = CSV_PATH.exists() and CSV_PATH.stat().st_size > 0

file = open(
    CSV_PATH,
    mode="a",
    newline="",
    encoding="utf-8"
)

writer = csv.writer(file)

if not file_exists:
    writer.writerow(columns)
    file.flush()


# ==========================================
# 5. OUVRIR LA WEBCAM
# ==========================================

cap = cv2.VideoCapture(0)

if not cap.isOpened():
    print("Impossible d'ouvrir la webcam.")
    file.close()
    hands.close()
    raise SystemExit


# ==========================================
# 6. VARIABLES DE COLLECTE
# ==========================================

collecting = False

frame_count = 0
sample_count = 0

print("\nCommandes :")
print("ESPACE : commencer / arrêter la collecte")
print("Q      : quitter")


# ==========================================
# 7. BOUCLE PRINCIPALE
# ==========================================

try:

    while cap.isOpened():

        success, frame = cap.read()

        if not success:
            print("Erreur de lecture webcam.")
            break

        frame = cv2.flip(frame, 1)

        rgb_frame = cv2.cvtColor(
            frame,
            cv2.COLOR_BGR2RGB
        )

        results = hands.process(rgb_frame)

        frame_count += 1

        # Détection des mains
        if results.multi_hand_landmarks:

            for i, hand_landmarks in enumerate(
                results.multi_hand_landmarks
            ):

                # Dessiner les landmarks
                mp_draw.draw_landmarks(
                    frame,
                    hand_landmarks,
                    mp_hands.HAND_CONNECTIONS
                )

                # Identifier la main
                hand_label = results.multi_handedness[i].classification[0].label

                # Afficher la main détectée
                cv2.putText(
                    frame,
                    hand_label,
                    (30, 100 + i * 40),
                    cv2.FONT_HERSHEY_SIMPLEX,
                    0.8,
                    (255, 0, 0),
                    2
                )

                # Collecter toutes les 5 frames
                if collecting and frame_count % SAMPLE_EVERY == 0:

                    # Récupérer les 21 landmarks
                    landmarks = np.array([
                        [lm.x, lm.y, lm.z]
                        for lm in hand_landmarks.landmark
                    ], dtype=np.float32)

                    try:

                        # Normaliser les landmarks
                        features = normalize_landmarks(landmarks)

                        # Construire une ligne CSV
                        row = [
                            selected_gesture,
                            hand_label
                        ] + features.tolist()

                        # Enregistrer
                        writer.writerow(row)
                        file.flush()

                        sample_count += 1

                    except ValueError as error:
                        print("Landmarks invalides :", error)

        # Afficher le geste sélectionné
        cv2.putText(
            frame,
            f"Gesture: {selected_gesture}",
            (20, 35),
            cv2.FONT_HERSHEY_SIMPLEX,
            0.8,
            (0, 255, 0),
            2
        )

        # Afficher l'état de collecte
        status = "RECORDING" if collecting else "PAUSED"

        cv2.putText(
            frame,
            status,
            (20, 70),
            cv2.FONT_HERSHEY_SIMPLEX,
            0.8,
            (0, 0, 255) if collecting else (255, 255, 255),
            2
        )

        cv2.putText(
            frame,
            f"Samples: {sample_count}",
            (20, 140),
            cv2.FONT_HERSHEY_SIMPLEX,
            0.7,
            (255, 255, 0),
            2
        )

        cv2.imshow("Hand Gesture Collector", frame)

        # Lire les touches
        key = cv2.waitKey(1) & 0xFF

        # Espace : démarrer / arrêter
        if key == ord(' '):

            collecting = not collecting

            if collecting:
                print("Collecte démarrée...")
            else:
                print("Collecte en pause.")

        # Q : quitter
        elif key == ord('q'):
            break


finally:

    # ======================================
    # 8. LIBERER LES RESSOURCES
    # ======================================

    cap.release()
    hands.close()
    file.close()
    cv2.destroyAllWindows()

    print("\nCollecte terminée.")
    print("Nombre d'observations :", sample_count)
    print("Fichier sauvegardé :", CSV_PATH)

    
