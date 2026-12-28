# Préparer les animations du monstre

Les commandes se lancent depuis la racine du dépôt. Les chemins dans
un TOML sont relatifs au dossier du fichier qui les contient. Blender
et le projet Unity se règlent dans le profil choisi.

## Modifier un geste puis le regarder

1. Ouvrir [direction.toml](direction.toml). Pour déplacer le couvercle,
   modifier `lid_side` en mètres du modèle. Pour retoucher les griffes,
   modifier les trois angles du doigt concerné dans `[fingers]`.
2. Charger le profil rapide. Il reprend les poses déjà préparées dans
   `artifacts/animation-audit/avant-direction`. Sur une nouvelle machine,
   utiliser d’abord le profil complet décrit plus bas.
3. Ouvrir le [résultat interactif](../../../../../../artifacts/motion/preview/evaluated/Animations-Monstre.html)
   ou le [rig Blender](../../../../../../artifacts/motion/preview/directed/MonsterContacts.blend).
   Les FBX du projet Unity restent inchangés.

```powershell
$dir = 'assets/motion/monster/animation/capture/pipeline'
$quick = "$dir/from-poses.toml"
uv run --locked --project tools/motion motion pipeline --config $quick
```

Le déport par défaut de 0,105 m donne environ 23,5 cm après application
de `prefab_scale`. La synchronisation calcule
`lidCarry` à partir de `lid_side × prefab_scale` et copie `release` dans
`lidRelease`.
La vitesse de déplacement et les paramètres IK du jeu restent dans
[game-settings.jsonc](../../../../../../Unity/Assets/_Game/Modules/Persistence/Resources/Configuration/game-settings.jsonc).

## Adapter un seul clip aux objets et au joueur

[ik.toml](ik.toml) contient les limites de portée, les temps de prise
et les hauteurs à essayer. Chaque action reste unique dans le rig.
La taille mesurée des meubles et la position du casque sont lues en jeu.
Les coordonnées de [direction.toml](direction.toml) décrivent la pose
de référence. Une nouvelle taille ne crée aucune action supplémentaire.

Depuis la racine du dépôt, ces commandes vérifient le profil puis mettent
à jour les seuls paramètres concernés dans `game-settings.jsonc`.
`--sync-ik` inclut les valeurs de `lid_side` et de `release`.
La publication conserve les commentaires et ne relance aucun export.
Le jeu charge ces valeurs par son mécanisme de configuration habituel.

```powershell
$dir = 'assets/motion/monster/animation/capture/pipeline'
$quick = "$dir/from-poses.toml"
uv run --locked --project tools/motion motion pipeline `
    --config $quick --sync-ik --plan
uv run --locked --project tools/motion motion pipeline `
    --config $quick --sync-ik
```

Pour tester seulement le rig et les FBX déjà produits dans le même
dossier de travail, utiliser `--stage validation`. La reconstruction
normale exécute aussi ces contrôles. Les essais ne touchent pas aux
fichiers du jeu. Le [rapport Blender](../../../../../../artifacts/motion/preview/directed/ik.json)
contient les cibles en mètres, la position obtenue et la dérive des pieds.

- `ok` signifie que la pose échantillonnée respecte les seuils.
- `blocked` identifie une prise hors plage ou un linteau trop bas.
- `limited` signale un écart excessif et fait échouer la validation.

[Le contrôle Blender](../../../../../../tools/motion/src/validation/contacts.py)
évalue le rig à une phase caractéristique du clip, face à la cible.
Les essais ne couvrent pas les collisions avec tous les objets voisins.
[Les tests PlayMode](../../../../../../Unity/Assets/_Game/Tests/PlayMode/MonsterBehaviorTests.cs)
évaluent séparément les FBX importés, les pieds, la peau de la main sur
le plateau et le suivi de la tête du joueur.

### Contrôler les attaques et l'appui dans le casque

Les trois frappes `attack_backhand`, `attack_down` et `attack_up` visent
la position courante du casque pendant la fenêtre de frappe. Seule
`attack_final` descend de `attacks.neck_offset` (10 cm par défaut) selon
la verticale du monde. Le cou est estimé depuis le casque. La prise
continue à suivre le joueur jusqu'à la fin de l'action. Le calcul du
contact visuel ne déclenche pas les dégâts.

Dans Unity, ouvrir
[MonsterTable.unity](../../../../../../Unity/Assets/_Game/Scenes/MonsterTable.unity)
et passer en mode Jeu. Pour produire l'APK de test, utiliser
`Tohannic/Monster/Build Quest Table IK`. La commande écrit
`artifacts/motion/quest/Tohannic-Table-IK.apk`. L'application
`Tohannic - Table IK` a son propre identifiant Android et ne charge
ni le salon ni le grimoire.

Regarder devant soi au démarrage. La table virtuelle reste à la
position choisie au premier suivi du casque. Le même clip
`look_under_table` se répète devant un plateau à 71,5 cm, 101,5 cm,
puis 58 cm. Il change de hauteur entre les inspections. Pour modifier
cette série ou la durée du repos, sélectionner `Table inspection` dans
la scène et ajuster `Heights` ou `Rest Seconds` dans l'inspecteur.
Les hauteurs sont exprimées en mètres. Pour observer une seule
hauteur, conserver une seule entrée. Utiliser une durée positive.

La scène réserve 64 cm entre le pivot du monstre et le bord du plateau.
En partie, `table_stance` règle cette distance et `table_space` réserve
le dégagement autour du monstre avant la descente. Un meuble voisin
dans ce rayon empêche l'inspection. Le plafond de rotation des genoux,
`table_turn`, s'applique à la flexion totale des jambes, capture et IK.
Les pieds restent ancrés. Le bord mesuré protège le crâne, le torse
et le bras gauche pendant que la main droite s'appuie. Le test
`CyclesTablePreview` contrôle les distances pendant la lecture du clip
et échantillonne le maillage de la main d'appui au milieu de la pose.

La main libre accompagne le genou. Le solveur prend le sol mesuré sous
les pieds comme limite pour les paumes et les griffes. Il plie le coude
avant de tester les rotations d'épaule. À la fin du geste, il conserve
la rotation précédente pour rejoindre progressivement la pose de repos.
Le test fixe le pas à 1/72 s. Il mesure le déplacement du poignet entre
deux images, y compris pendant le raccord à `idle`, et la hauteur des
sommets déformés près de la main gauche quand elle approche du sol.

### Préparer une pièce Unity

Le [raccord des meubles](../../../../../../Unity/Assets/_Game/Modules/Monster/Animation/Controller/MonsterRoomContacts.cs)
précède la construction du graphe de navigation. Les dimensions du
`BoxCollider` restent la référence de la pièce. Pour une table,
le nom du collider doit contenir `table`. L'appui utilise sa face
supérieure et l'épaisseur estimée pour un volume plein.

| Objet | Référence utilisée |
| --- | --- |
| Cabinet, Locker | Face avant locale −Z, hauteur relative de la poignée |
| Crate_Wooden, Chest | Bord avant du plateau, charnière arrière |
| Barrel | Bord du couvercle, levée verticale puis repose ou lâcher |
| CurtainLeft, CurtainRight | Bord du tissu, déplacement sur X local |
| Doorway | Volume libre marqué explicitement par un BoxCollider déclencheur, origine au seuil |

La liaison automatique reconnaît le nom exact ou le suffixe entre
parenthèses de l'importeur. Elle suppose une échelle positive et un
maillage lisible sur le même objet pour les panneaux. Les deux parties
réutilisent les triangles et les matériaux du modèle. La séparation
géométrique est une estimation. Vérifier la face avant, la charnière,
les chants et l'ouverture avec le modèle réel. Pour un modèle complexe,
placer `MonsterOpening` sur la poignée de la partie mobile et renseigner
sa pose ouverte dans le même repère. Cette liaison explicite a priorité.
Un cadre fermé ou une porte avec battant requiert `MonsterDoorway` avec
son état et son collider de battant. Un mur plein ne crée aucun passage.

## Repartir des captures

[pipeline.toml](pipeline.toml) utilise les FBX dans
`raw/<prise>/3d_models/` et le modèle du jeu. Les résultats sont dans
`artifacts/motion/raw`. Changer `workspace` pour conserver des variantes.
Relancer une étape réécrit ses propres résultats dans ce répertoire.

```powershell
$dir = 'assets/motion/monster/animation/capture/pipeline'
$full = "$dir/pipeline.toml"
uv run --locked --project tools/motion motion pipeline --config $full --plan
uv run --locked --project tools/motion motion pipeline --config $full
```

`--plan` vérifie les paramètres et affiche les commandes prévues.
`--stage` remplace la liste `steps` pour cette exécution. Les étapes
choisies utilisent les sorties déjà présentes des étapes précédentes.

```powershell
uv run --locked --project tools/motion motion pipeline --config $full `
    --stage direction --stage baking --stage export `
    --stage validation --stage gallery
```

Pour isoler deux prises, définir `takes = ["walk_1", "barrel_open_1"]`
dans une copie du profil complet avec un autre `workspace`. Limiter
`steps` à `["cleaning", "retargeting", "rigging", "sampling"]`.
Les étapes suivantes ont besoin des prises du catalogue, dont
`idle_1`, `walk_1` et les neuf interactions de la sélection.

## Où intervenir

| Étape dans [src/](../../../../../../tools/motion/src) | Réglages | Résultat dans le dossier de travail |
| --- | --- | --- |
| [cleaning](../../../../../../tools/motion/src/cleaning) | [Lissage, seuils et appuis](cleaning.toml) | `corrected/` et premiers états de `takes/` |
| [retargeting](../../../../../../tools/motion/src/retargeting) | [Posture, limites des articulations et foulée](retargeting.toml) | `retargeted/`, journal et rendu de chaque prise |
| [rigging](../../../../../../tools/motion/src/rigging) | [Contraintes IK et tolérance](rigging.toml) | `poses/ik/MonsterContacts.blend` et `neutral.json` |
| [sampling](../../../../../../tools/motion/src/sampling) | Modèle du jeu et rig généré | `poses/view.json`, squelette et poses binaires |
| [direction](../../../../../../tools/motion/src/direction) | [Prises retenues](selection.toml) et [mouvements](direction.toml) | `directed/selection.json` et matrices `.npy` |
| [baking](../../../../../../tools/motion/src/baking) | Poses dirigées | Rig final et `MonsterPerformance.fbx` |
| [export](../../../../../../tools/motion/src/export) | Sélection enregistrée lors de la direction | `MonsterAttacks.fbx`, `MonsterOpenings.fbx` et leurs manifestes |
| [validation](../../../../../../tools/motion/src/validation) | [Tolérances et références](validation.toml) | `directed/mesures.json` et poses réimportées dans `evaluated/` |
| [gallery](../../../../../../tools/motion/src/gallery) | [Fichiers de la visionneuse](gallery.toml) et [textes](labels.toml) | `evaluated/Animations-Monstre.html` |

La direction combine les prises FreeMoCap et les clips de `Monster.fbx`.
`look_under_table` est issu du clip Unity. `barrel_drop` et
`barrel_close` utilisent la prise choisie pour `barrel_open`.
Le classeur des contraintes et les vidéos historiques restent séparés
des nouvelles sorties.

## Traçabilité

- Chaque étape produit des journaux dans `logs/`. Les fichiers JSON
  y conservent les réglages numériques utilisés.
- Chaque prise brute possède un `takes/<prise>/history.json`. Ses
  14 entrées relient le FBX brut aux transformations puis au rendu.
- Dans `directed/mesures.json`, les champs `input_file`, `directed_file`
  et `evaluated_file` désignent les fichiers de poses avant correction,
  après direction et après réimport du FBX. Les champs `source`,
  `directed` et `evaluated` en donnent les empreintes SHA-256.
- Les chemins `gait`, `turn` et `previous` de [validation.toml](validation.toml)
  activent les comparaisons historiques. Sans ces archives, retirer les
  trois lignes. Les mesures de la version courante restent actives.
- Pour préparer les dépendances WebGL sur une autre machine, voir
  [la reconstruction de la galerie](../review/galerie/Reproduction.md).
  Pour consulter la version initiale et ses preuves, ouvrir
  [le guide de fabrication](../review/direction/Du-raw-au-final.md).
