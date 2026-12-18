
import cv2
import mediapipe as mp
import numpy as np
import joblib

from pathlib import Path
from collections import deque, Counter

from features import normalize_landmarks
from udp_sender import UDPSender


# 1. CONFIGURATION

BASE_DIR = Path(__file__).resolve().parent.parent

MODEL_PATH = BASE_DIR / "models" / "knn_gesture_model.joblib"

WINDOW_SIZE = 5

# Configuration UDP
UDP_IP = "127.0.0.1"
UDP_PORT = 5005


# 2. CHARGER LE MODELE KNN

if not MODEL_PATH.exists():
    raise FileNotFoundError(
        f"Modèle introuvable : {MODEL_PATH}"
    )

model = joblib.load(MODEL_PATH)

print("Modèle KNN chargé !")
print("Classes :", model.classes_)


# 3. INITIALISER UDP SENDER

udp_sender = UDPSender(
    ip=UDP_IP,
    port=UDP_PORT
)


# 4. LISSAGE TEMPOREL


gesture_histories = {}


def smooth_prediction(hand_label, prediction):

    if hand_label not in gesture_histories:

        gesture_histories[hand_label] = deque(
            maxlen=WINDOW_SIZE
        )

    history = gesture_histories[hand_label]

    history.append(prediction)

    votes = Counter(history)

    smoothed_prediction = votes.most_common(1)[0][0]

    return smoothed_prediction


# 5. INITIALISER MEDIAPIPE

mp_hands = mp.solutions.hands
mp_draw = mp.solutions.drawing_utils

hands = mp_hands.Hands(
    static_image_mode=False,
    max_num_hands=2,
    min_detection_confidence=0.5,
    min_tracking_confidence=0.5
)


# 6. OUVRIR LA WEBCAM

cap = cv2.VideoCapture(0)

if not cap.isOpened():

    print("Impossible d'ouvrir la webcam.")

    hands.close()
    udp_sender.close()

    raise SystemExit


print("\nReconnaissance en temps réel démarrée.")
print("Lissage temporel activé.")
print(f"Taille de la fenêtre : {WINDOW_SIZE}")

print(f"Communication UDP : {UDP_IP}:{UDP_PORT}")

print("Appuie sur Q pour quitter.")


# Mains suivies pendant la frame précédente
previous_tracked_hands = set()


# 7. BOUCLE DE RECONNAISSANCE

try:

    while cap.isOpened():

        success, frame = cap.read()

        if not success:

            print("Erreur webcam.")
            break

        detected_hands = set()

        # Même orientation que pendant la collecte
        frame = cv2.flip(frame, 1)

        # BGR vers RGB
        rgb_frame = cv2.cvtColor(
            frame,
            cv2.COLOR_BGR2RGB
        )

        # Détection des mains
        results = hands.process(rgb_frame)

        
        # TRAITER CHAQUE MAIN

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
                hand_label = (
                    results.multi_handedness[i]
                    .classification[0].label
                )

                detected_hands.add(hand_label)

                # Récupérer les 21 landmarks
                landmarks = np.array([
                    [lm.x, lm.y, lm.z]
                    for lm in hand_landmarks.landmark
                ], dtype=np.float32)

                try:

                    # Normalisation
                    features = normalize_landmarks(
                        landmarks
                    )

                    # Préparer les données pour KNN
                    X = features.reshape(1, -1)

                    
                    # PREDICTION KNN

                    raw_prediction = model.predict(X)[0]

                    
                    # LISSAGE TEMPOREL

                    prediction = smooth_prediction(
                        hand_label,
                        raw_prediction
                    )

                    
                    # CALCUL DU SCORE

                    probabilities = model.predict_proba(X)[0]

                    predicted_index = list(
                        model.classes_
                    ).index(raw_prediction)

                    score = probabilities[predicted_index]

                    
                    # ENVOI UDP VERS UNITY

                    udp_sender.send_gesture(
                        hand=hand_label,
                        gesture=prediction,
                        confidence=score,
                        raw_gesture=raw_prediction,
                        is_tracked=True
                    )

                    # AFFICHAGE OPENCV
                    

                    wrist = hand_landmarks.landmark[0]

                    h, w, _ = frame.shape

                    x = int(wrist.x * w)
                    y = int(wrist.y * h)

                    # Geste lissé
                    cv2.putText(
                        frame,
                        f"{hand_label}: {prediction}",
                        (x, y - 40),
                        cv2.FONT_HERSHEY_SIMPLEX,
                        0.7,
                        (0, 255, 0),
                        2
                    )

                    # Score
                    cv2.putText(
                        frame,
                        f"Score: {score * 100:.1f}%",
                        (x, y - 10),
                        cv2.FONT_HERSHEY_SIMPLEX,
                        0.6,
                        (255, 255, 0),
                        2
                    )

                    # Geste brut
                    cv2.putText(
                        frame,
                        f"Raw: {raw_prediction}",
                        (x, y + 20),
                        cv2.FONT_HERSHEY_SIMPLEX,
                        0.5,
                        (0, 165, 255),
                        2
                    )

                except ValueError as error:

                    print(
                        "Erreur landmarks :",
                        error
                    )

        else:

            cv2.putText(
                frame,
                "No hand detected",
                (20, 40),
                cv2.FONT_HERSHEY_SIMPLEX,
                0.8,
                (0, 0, 255),
                2
            )

        # 8. DETECTER LES MAINS DISPARUES
        

        lost_hands = (
            previous_tracked_hands - detected_hands
        )

        for hand_label in lost_hands:

            # Informer Unity que la main n'est plus suivie
            udp_sender.send_gesture(
                hand=hand_label,
                gesture="None",
                confidence=0.0,
                raw_gesture="None",
                is_tracked=False
            )

            # Supprimer son historique
            if hand_label in gesture_histories:

                del gesture_histories[hand_label]

        # Mettre à jour les mains suivies
        previous_tracked_hands = detected_hands.copy()

        # 9. AFFICHER LA VIDEO
        

        cv2.imshow(
            "Real-Time Hand Gesture Recognition",
            frame
        )

        if cv2.waitKey(1) & 0xFF == ord('q'):
            break


finally:

    
    # 10. LIBERER LES RESSOURCES
    

    # Informer Unity de la perte des mains suivies
    for hand_label in previous_tracked_hands:

        udp_sender.send_gesture(
            hand=hand_label,
            gesture="None",
            confidence=0.0,
            raw_gesture="None",
            is_tracked=False
        )

    cap.release()

    hands.close()

    udp_sender.close()

    cv2.destroyAllWindows()

    print("\nReconnaissance terminée.")
