
import cv2
import mediapipe as mp

# 1. Initialiser MediaPipe
mp_hands = mp.solutions.hands
mp_draw = mp.solutions.drawing_utils

# 2. Initialiser le détecteur
hands = mp_hands.Hands(
    static_image_mode=False,
    max_num_hands=2,
    min_detection_confidence=0.5,
    min_tracking_confidence=0.5
)

# 3. Ouvrir la webcam
cap = cv2.VideoCapture(0)

while cap.isOpened():

    # Lire une image de la webcam
    success, frame = cap.read()

    if not success:
        print("Impossible de lire la webcam")
        break

    # Inverser l'image horizontalement
    frame = cv2.flip(frame, 1)

    # Convertir BGR en RGB
    rgb_frame = cv2.cvtColor(
        frame,
        cv2.COLOR_BGR2RGB
    )

    # Détecter les mains
    results = hands.process(rgb_frame)

    # Vérifier si une main est détectée
    if results.multi_hand_landmarks:

        for hand_landmarks in results.multi_hand_landmarks:

            # Dessiner les 21 landmarks
            mp_draw.draw_landmarks(
                frame,
                hand_landmarks,
                mp_hands.HAND_CONNECTIONS
            )

            # Récupérer les coordonnées
            print("Main détectée : 21 landmarks")
            print("Premier landmark :", hand_landmarks.landmark[0])

    # Afficher la vidéo
    cv2.imshow("Hand Tracking Test", frame)

    # Quitter avec Q
    if cv2.waitKey(1) & 0xFF == ord('q'):
        break

# Libérer les ressources
cap.release()
hands.close()
cv2.destroyAllWindows()
