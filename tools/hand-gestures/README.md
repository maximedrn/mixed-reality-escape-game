# Entraînement du KNN des mains

L'application embarque les prototypes normalisés générés par `train.py`.
Le casque fournit les positions des articulations. Le jeu effectue lui-même
la classification, les pressions sur les boutons et les saisies physiques.

## Sources et attribution

- Xiang Li, Wei He et Per Ola Kristensson, *Data supporting "Evaluating the
  Usability of Microgestures for Text Editing Tasks in Virtual Reality"*,
  University of Cambridge, CC BY 4.0, [DOI 10.17863/CAM.115757](https://doi.org/10.17863/CAM.115757).
  Dix participants, Meta Quest Pro, séquences de positions 3D à 72 Hz.
- `travis-moore/egocentric-xr-hand-gestures`, CC BY 4.0,
  [dataset](https://huggingface.co/datasets/travis-moore/egocentric-xr-hand-gestures).
  Le script utilise uniquement les coordonnées métriques MediaPipe et les
  annotations de pointage, sans télécharger les images.

Licence des données source : [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
Les données dérivées ont été normalisées, filtrées, étiquetées et compressées.
Les fichiers originaux ne sont pas inclus dans le jeu.

## Reproduction

Depuis le dossier `Unity` :

```powershell
uv run ../tools/hand-gestures/train.py `
  ../artifacts/hand-gestures/microgext.zip `
  Assets/_Game/Modules/Interactions/Constants/HandGestureTrainingData.cs `
  ../tools/hand-gestures/evaluation.json
```

Les huit caractéristiques sont les distances poignet–doigt et pouce–doigt,
normalisées à l'aide de la longueur moyenne des phalanges distales. Les
prototypes sont sélectionnés parmi des observations réelles. Des exemples
supplémentaires du majeur sont dérivés des pincements de l'annulaire par
permutation des caractéristiques. Les déplacements sont mesurés dans les
séquences et équilibrés par rotations des axes. Le jeu utilise le repère du
casque pour les directions.

## Évaluation

Les participants 9 et 10 ont été exclus de l'entraînement. Le rapport
`evaluation.json` décrit les observations, les exemples dérivés et les taux de
classification. Le pointage bénéficie d'une validation temporelle sur la
seconde source, avec une seule personne. Les pincements d'index et du majeur
ont des étiquettes géométriques dérivées des séquences. Le majeur n'est pas
représenté dans les données de validation du Quest. Les pourcentages mesurent
la classification des caractéristiques du dataset et ne valident pas encore
les interactions avec le grimoire dans une pièce réelle.

## Comparaison avec les captures webcam d’origin/master

Depuis la racine du dépôt, `uv run tools/hand-gestures/compare_webcam.py`
recalcule les huit caractéristiques du Quest à partir des 688 poses de
`tools/knn/dataset/collected_gestures.csv`. Le script regroupe les pincements
parce que le CSV ne précise pas le doigt et utilise les prototypes embarqués
sans les réentraîner. Sur ce lot, le KNN reconnaît 284 poses sur 688, dont
5 poings fermés sur 116 et 42 pincements sur 257. Les captures webcam servent
de point de comparaison. Le jeu continue d’utiliser les prototypes Quest.
