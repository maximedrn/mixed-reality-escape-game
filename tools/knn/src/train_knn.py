
import pandas as pd
import matplotlib.pyplot as plt
from pathlib import Path
import joblib

from sklearn.model_selection import train_test_split
from sklearn.preprocessing import StandardScaler
from sklearn.neighbors import KNeighborsClassifier
from sklearn.pipeline import Pipeline
from sklearn.metrics import (
    accuracy_score,
    precision_score,
    recall_score,
    f1_score,
    classification_report,
    confusion_matrix,
    ConfusionMatrixDisplay
)

# 1. Charger le dataset
project_dir = Path(__file__).resolve().parents[1]
csv_path = project_dir / "dataset" / "collected_gestures.csv"

df = pd.read_csv(csv_path)

X = df[[f"f{i}" for i in range(63)]]
y = df["gesture"]

print("Forme de X :", X.shape)
print("Forme de y :", y.shape)

# 2. Séparation Train / Test
X_train, X_test, y_train, y_test = train_test_split(
    X,
    y,
    test_size=0.2,
    random_state=42,
    stratify=y
)

print("\nTrain :", len(X_train))
print("Test :", len(X_test))

# 3. Tester K de 1 à 10
results = []
models = {}

for k in range(1, 11):

    model = Pipeline([
        ("scaler", StandardScaler()),
        ("knn", KNeighborsClassifier(
            n_neighbors=k,
            weights="distance"
        ))
    ])

    # Entraînement
    model.fit(X_train, y_train)

    # Prédiction
    y_pred = model.predict(X_test)

    # Calcul des métriques
    accuracy = accuracy_score(y_test, y_pred)

    precision = precision_score(
        y_test, y_pred, average="weighted", zero_division=0
    )

    recall = recall_score(
        y_test, y_pred, average="weighted", zero_division=0
    )

    f1 = f1_score(
        y_test, y_pred, average="weighted", zero_division=0
    )

    results.append({
        "K": k,
        "Accuracy": accuracy,
        "Precision": precision,
        "Recall": recall,
        "F1-score": f1
    })

    models[k] = model

    print(f"K={k} | Accuracy={accuracy:.4f} | F1={f1:.4f}")


# 4. Tableau comparatif
results_df = pd.DataFrame(results)

print("\n COMPARAISON DES VALEURS DE K")
print(results_df.to_string(index=False))

# 5. Identifier le meilleur K selon le F1-score
best_index = results_df["F1-score"].idxmax()
best_k = int(results_df.loc[best_index, "K"])

print("\nMeilleur K :", best_k)
print("Meilleur F1-score :",
      results_df.loc[best_index, "F1-score"])

# 6. Visualisation des métriques
plt.figure(figsize=(10, 6))

plt.plot(results_df["K"], results_df["Accuracy"],
         marker="o", label="Accuracy")

plt.plot(results_df["K"], results_df["Precision"],
         marker="s", label="Precision")

plt.plot(results_df["K"], results_df["Recall"],
         marker="^", label="Recall")

plt.plot(results_df["K"], results_df["F1-score"],
         marker="d", label="F1-score")

plt.xlabel("Nombre de voisins K")
plt.ylabel("Score")
plt.title("Comparaison des performances du KNN selon K")
plt.xticks(range(1, 11))
plt.ylim(0, 1.05)
plt.grid(True)
plt.legend()
plt.tight_layout()
plt.show()

# 7. Graphique Accuracy
plt.figure(figsize=(8, 5))

plt.plot(results_df["K"], results_df["Accuracy"],
         marker="o")

plt.xlabel("K")
plt.ylabel("Accuracy")
plt.title("Accuracy en fonction de K")
plt.xticks(range(1, 11))
plt.grid(True)
plt.tight_layout()
plt.show()

# 8. Graphique F1-score
plt.figure(figsize=(8, 5))

plt.plot(results_df["K"], results_df["F1-score"],
         marker="o")

plt.xlabel("K")
plt.ylabel("F1-score")
plt.title("F1-score en fonction de K")
plt.xticks(range(1, 11))
plt.grid(True)
plt.tight_layout()
plt.show()

# 9. Évaluation détaillée du meilleur modèle
best_model = models[best_k]
y_pred_best = best_model.predict(X_test)

print("\nMEILLEUR MODÈLE ")
print("K =", best_k)

print("\nRapport de classification :")
print(classification_report(y_test, y_pred_best))

print("\nMatrice de confusion :")

ConfusionMatrixDisplay.from_predictions(
    y_test,
    y_pred_best,
    labels=best_model.classes_,
    display_labels=best_model.classes_,
    cmap="Blues",
    xticks_rotation=45
)

plt.title(f"Matrice de confusion - KNN (K={best_k})")
plt.tight_layout()
plt.show()

# 10. Sauvegarder le meilleur modèle
model_dir = project_dir / "models"
model_dir.mkdir(exist_ok=True)

joblib.dump(
    best_model,
    model_dir / "knn_gesture_model.joblib"
)

# Sauvegarder les résultats
results_df.to_csv(
    model_dir / "knn_comparison_results.csv",
    index=False
)

print("\nMeilleur modèle sauvegardé avec succès !")
