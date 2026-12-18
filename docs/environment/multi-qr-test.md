# Test de recalage par marqueur sur Quest 3

Le recalage se fait avec **un seul marqueur A** posé sur un mur vertical. Dès que la pose est stable, le casque joue un **double bip** et affiche **CALIBRATION EFFECTUÉE** en vert. Le marqueur B est facultatif. Il permet de mesurer l’écart après recalage.

## Préparer le coin de test

Prendre un coin avec un mur à gauche et l’autre derrière soi en regardant vers l’intérieur de la pièce. Coller le marqueur A à plat. Mesurer chaque marqueur jusqu’au **centre du symbole**.

| Marqueur | Mur | Distance horizontale depuis le coin | Hauteur du centre |
| --- | --- | --- | --- |
| A | Derrière | 50 cm | 135 cm |
| B (facultatif) | Gauche | 65 cm | 120 cm |

Pour une autre position, déplacer le repère correspondant sous `Room Reference Frame / Measured Marker Centers` dans Unity. Son axe local Z doit pointer dans la pièce. Placer le décor Blender exporté à l’échelle réelle sous `Room Reference Frame / Blender Room Model`, avec la même origine et les mêmes axes que les repères mesurés.

## Faire le test

1. Ouvrir la scène voulue et utiliser le profil **Meta Quest**. Dans la liste des scènes, sélectionner celle du test comme scène de démarrage avant **Build and Run**.
2. À l’arrêt, regarder le marqueur A jusqu’au **double bip** et au message vert. La croix cyan se place sur le centre prévu. La pose du décor reste fixe pendant les déplacements.
3. Si le marqueur B est posé, le regarder et relever l’**écart de contrôle**. Comparer aussi la croix ambre au centre imprimé, à plusieurs distances et angles. Avec le marqueur A seul, utiliser un repère physique connu pour vérifier la superposition loin du marqueur.
4. Appuyer sur **A ou X** pour recalibrer, ou sur **B ou Y** pour effacer le recalage et repartir d’un nouveau relevé.

Le double bip confirme l’acceptation d’une pose stable. Le seuil de **10 mm** se vérifie dans la salle réelle avec les points de contrôle.

## Scène MRUK par QR

`Assets/Scenes/QrCalibration.unity` utilise les QR `qr:test:a` et `qr:test:b`. Autoriser les données spatiales au lancement. Pour générer les pages, lancer la commande suivante. Imprimer la première page en taille réelle à **100 %**. Le carré de 180 mm contient un symbole d’environ 130 mm. La deuxième page est facultative.

```bash
uv run --locked --project tools/qr-markers markers --config assets/markers/config.calibration.toml
```

Le PDF est créé dans `artifacts/multi-qr/markers/labels.pdf`.
