# Retargeting géométrique des animations du monstre

Préparer les prises FreeMoCap pour le squelette de `assets/motion/monster/models/rigged.glb`. Une modification du TOML d’une animation doit suffire pour régler son lissage, corriger une pose ou un appui et reproduire les exports. Le premier lot couvre `walk_start_1`, `walk_1` et `walk_stop_1`.

## Approche retenue

Le traitement part des trajectoires RTMPose brutes et du solveur géométrique de `tools/mocap-retarget`. Le lissage temporel, les limites articulaires et la cinématique inverse fournissent des corrections reproductibles à partir des réglages. Le fondu sur des fenêtres de mouvement a été retenu pour les raccords. Une interpolation entre deux poses seules demanderait moins de travail, mais perdrait l’élan des deux prises. Un fondu exécuté dans Unity faciliterait les changements à la volée, mais laisserait la vérification des appuis au jeu.

Le traitement s’exécute hors ligne sans modèle entraîné. Il réutilise le chargement du squelette, le solveur de jambe à deux os et le format GLB/JSON du projet. Les prises et le GLB d’origine servent d’entrées.

## Un fichier TOML par animation

La configuration du lot référence les fichiers de chaque animation et définit le rig, la cadence d’export et le répertoire de sortie. Chaque fichier indique sa prise et peut déclarer les réglages partagés de sa session, dont les axes, la cadence source et le niveau du sol. Les chemins relatifs sont résolus depuis le fichier qui les contient. Pour ce pilote, le repère vertical vient de la session existante. Le niveau du sol est une estimation tirée des poses immobiles. La cadence source de 30 i/s reste configurable.

Exemple de la structure proposée pour `walk_start.toml`. Les valeurs devront être réglées sur les prises.

```toml
name = "walk_start"
capture = "../capture/raw/walk_start_1"

[smoothing]
position_hz = 6.0
rotation_hz = 5.0

[[smoothing_overrides]]
bone = "Hips"
interval_s = [0.0, 1.5]
rotation_hz = 3.0

[[constraints]]
bone = "Hips"
max_speed_mps = 0.6
max_distance_m = 0.35

[[constraints]]
bone = "RightFoot"
interval_s = [1.2, 1.7]
lock_position = true

[[constraints]]
bone = "Head"
rotation_deg = { x = [-25.0, 25.0] }

[pelvis]
max_adjustment_m = 0.04

[[transitions]]
target = "walk"
exit_window_s = [3.0, 3.9]
entry_window_s = [2.4, 3.4]
duration_s = 0.25
```

- Les intervalles se lisent en secondes sur le clip après découpe. Ils incluent leur début et excluent leur fin. Sans intervalle, le réglage vaut pour tout le clip. Un réglage de lissage par os et par intervalle remplace la valeur correspondante du clip. Deux réglages concurrents de même portée pour la même propriété sont signalés.
- Les limites de rotation portent sur les axes locaux par rapport à la pose de repos, selon la convention `XYZ` intrinsèque. Les angles ne servent qu’à exprimer les bornes. Le lissage et les raccords utilisent les rotations en quaternions.
- La vitesse se mesure dans le repère du sol entre deux images. La distance est mesurée en ligne droite depuis la position de l’os au début de l’intervalle. La limite du bassin mesure la norme du décalage par rapport au bassin lissé à chaque image.
- Les limites actives en même temps s’appliquent ensemble. Une règle de clip peut ainsi borner une règle d’intervalle plus précise. Le rapport identifie l’os, l’intervalle et la limite en cause si les réglages sont incompatibles.
- Les noms d’os sont résolus contre le rig. Les noms inconnus, les intervalles vides ou hors du clip et les valeurs invalides déclenchent un diagnostic avant le calcul.

## Correction d’un clip

1. Réparer les points manquants et les pics isolés, mettre la prise dans le repère du sol, puis l’échantillonner à la cadence de sortie.
2. Lisser les trajectoires de position avec un filtre passe-bas sans déphasage et résoudre la pose sur le rig. Lisser les rotations séparément en conservant la continuité des quaternions. Fondre les changements de lissage près des limites des intervalles.
3. Appliquer les limites de déplacement aux cibles des os dans le repère du sol. Les angles bornés et la cinématique inverse doivent respecter les longueurs du rig. Un appui explicite garde le point de contact de la semelle au sol au même endroit pendant l’intervalle. Résoudre les jambes par cinématique inverse à deux os et ajuster le bassin dans la limite autorisée lorsque l’appui l’exige. Utiliser une chaîne bornée pour les autres cibles de position.
4. Mesurer les contraintes sur les poses finales après cinématique inverse. Un écart hors tolérance est une erreur de validation. Le rapport conserve sa mesure et les images concernées.

## Raccords

Chaque fiche décrit les raccords sortants. Pour chaque paire de fenêtres, chercher automatiquement un passage compatible avec la durée du fondu. Privilégier les appuis communs, puis comparer les écarts de pose et de vitesse, en particulier au bassin et aux pieds. Les appuis déclarés dans le TOML sont prioritaires. À défaut, l’outil détecte les appuis à partir d’une faible vitesse horizontale et de la proximité de la semelle au sol. Ces appuis détectés contribuent au score et peuvent servir de cible de correction. Les contraintes déclarées priment sur ces cibles. En cas d’égalité, choisir la paire la plus tôt dans les fenêtres. Si les deux passages partagent un appui, recaler le cap et la position du clip entrant sur cet appui.

Mélanger les trajectoires qui se chevauchent sur la durée configurée. Le poids du fondu a une pente nulle aux extrémités. Utiliser SLERP pour les rotations et le même poids pour interpoler la translation du bassin. Résoudre à nouveau les appuis et valider les contraintes actives de la transition, y compris aux jonctions avec les clips. Les contraintes déclarées des deux clips restent actives aux instants source correspondants pendant le fondu. Leurs positions de référence sont recalées dans le même repère. Si deux appuis explicites exigent des positions différentes pour le même pied, la paire est écartée. Un raccord sans solution valide est signalé, avec les fenêtres inspectées et l’écart mesuré. Les clips et raccords indépendants qui passent la validation restent exportables.

Dans la séquence complète, les deux raccords doivent laisser un segment de marche dans le bon ordre entre le départ et l’arrêt. Une animation déclarée en boucle utilise la même recherche entre sa fenêtre de fin et sa fenêtre de début. [Documentation SciPy sur SLERP](https://docs.scipy.org/doc/scipy/reference/generated/scipy.spatial.transform.Slerp.html) · [Correction des appuis par Kovar et al.](https://graphics.cs.wisc.edu/Papers/2002/KSG02/)

## Exports et vérification

- **Clips et raccords séparés.** Un GLB et son JSON par animation et par raccord. Les exports sont sur place. Le rapport donne les plages source du fondu, la dernière image à jouer avant le raccord et la première à reprendre après, ainsi que sa durée. Il conserve le recalage appliqué au clip entrant (rotation en lacet et translation horizontale) et la trajectoire horizontale du bassin qui a servi au calcul des appuis. Ces données permettent de synchroniser le déplacement et les clips en jeu.
- **Séquence continue.** Un GLB enchaîne le départ, la marche et l’arrêt avec le déplacement horizontal. Les deux raccords réutilisent les mêmes images sélectionnées et sont intégrés dans la séquence sans dupliquer les images des fenêtres superposées.
- **Validation.** Vérifier les bornes de vitesse et de distance, les limites de rotation, la position des appuis et la continuité aux raccords. Tester les contraintes incompatibles et le choix automatique des fenêtres. Vérifier la signature du rig et l’accord entre le GLB et le JSON. Importer les trois clips, les raccords et la séquence dans Blender pour examiner le résultat sur le maillage animé.
