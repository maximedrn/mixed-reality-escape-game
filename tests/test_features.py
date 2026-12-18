
import numpy as np
import sys
from pathlib import Path

# Ajouter src au chemin Python
sys.path.append(str(Path(__file__).resolve().parents[1] / "src"))

from features import normalize_landmarks


# Créer 21 landmarks de test
landmarks = np.random.rand(21, 3)

# Normaliser les landmarks
features = normalize_landmarks(landmarks)

print("Nombre de caractéristiques :", len(features))
print("Forme du vecteur :", features.shape)
print("Valeurs :", features)

assert features.shape == (63,)

print("Test réussi !")
