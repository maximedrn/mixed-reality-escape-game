
import numpy as np


def normalize_landmarks(landmarks):
    """
    Normalise les 21 landmarks d'une main.

    Entrée : (21, 3)
    Sortie : (63,)
    """

    points = np.asarray(landmarks, dtype=np.float32)

    if points.shape != (21, 3):
        raise ValueError("Il faut exactement 21 landmarks en 3D")

    if not np.isfinite(points).all():
        raise ValueError("Coordonnées invalides")

    # Prendre le poignet comme origine
    wrist = points[0].copy()
    points = points - wrist

    # Calculer la taille de référence
    scale = np.linalg.norm(points[9])

    if scale < 1e-6:
        raise ValueError("Taille de main invalide")

    # Normaliser
    points = points / scale

    # Transformer en vecteur de 63 valeurs
    features = points.flatten()

    return features
