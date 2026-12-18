import pandas as pd

df = pd.read_csv("dataset/collected_gestures.csv")

print("Nombre total :", len(df))
print("\nObservations par geste :")
print(df["gesture"].value_counts())
print("\nDimensions du dataset :", df.shape)

print("\nValeurs manquantes :", df.isnull().sum().sum())

print("\nTypes des colonnes :")
print(df.dtypes.value_counts())