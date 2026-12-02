# Données d'entrée

## 1. Repère de la pièce

On travaille en mètres dans le repère local de la salle. Le sol est à `y = 0`, l'axe `Y` monte et les points au sol s'écrivent `[x, z]`. La hauteur du plafond virtuel se règle séparément de la hauteur des murs physiques.

`floor` contient les quatre coins du sol dans l'ordre du contour. En partant du coin `[minX, minZ]`, on longe d'abord `+X`, puis `+Z`, `−X` et `−Z`. On peut démarrer à un autre coin en conservant cet ordre. Chaque paire de coins consécutifs définit un mur. Le mur 3 relie le dernier coin au premier.

| Donnée                    | Utilisation                                                                                                                                                                                                                                                                 |
| ------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `type`, `floor`, `height` | Salle (`room`) ou couloir (`corridor`), contour rectangulaire et hauteur physique commune aux quatre murs.                                                                                                                                                                  |
| `openings`                | Chaque porte ou fenêtre appartient à un `wall`. `offset` et `width` donnent sa position et sa largeur le long du mur. `bottom` et `height` donnent sa base et sa hauteur au-dessus du sol.                                                                                  |
| `obstacles`               | Tables, obstacles fixes et piliers physiques. `position` est le centre de l'emprise au sol. `size` donne les dimensions complètes dans l'ordre largeur, hauteur, profondeur. `rotation` est l'angle en degrés autour de `Y`. À +90°, l'axe de largeur passe de `+X` à `−Z`. |
| `spawn`, `interactions`   | Point de départ et zones à garder accessibles. Chaque zone est un rectangle orienté au sol.                                                                                                                                                                                 |

## 2. Exemple de salle

```json
{
  "name": "Salle d'alchimie",
  "type": "room",
  "floor": [[0, 0], [6, 0], [6, 4], [0, 4]],
  "height": 2.8,
  "spawn": [1.5, 1.2],
  "openings": [
    {"type": "door", "wall": 0, "offset": 1.0, "width": 1.0, "bottom": 0, "height": 2.1},
    {"type": "window", "wall": 2, "offset": 2.0, "width": 1.2, "bottom": 1.1, "height": 1.0}
  ],
  "obstacles": [
    {"id": "table-1", "type": "table", "position": [3.8, 2.0], "size": [1.2, 0.8, 0.7], "rotation": 15}
  ],
  "interactions": [
    {"id": "accès-établi", "position": [4.8, 2.8], "size": [0.8, 0.6], "rotation": 0}
  ]
}
```

Le mur 0 part de `[0, 0]`. La porte s'étend donc de 1 à 2 m sur l'axe X. Sur le mur opposé, la mesure part de `[6, 4]` vers `−X`. La fenêtre commence à 4 m sur X et finit à 2,8 m. Cette convention permet d'utiliser la même découpe sur les quatre murs.

## 3. Réglages de génération

La description de la salle reste indépendante du décor. Le fichier `settings.json` règle la seed, le plafond, les pierres, le dallage et la densité de placement. Par exemple, ces réglages couvrent la salle d'une voûte gothique à 5 m et activent les pierres de Voronoï sur les murs et le plafond.

```json
{
  "seed": 42,
  "walls": {"algorithm": "voronoi"},
  "ceiling": {"type": "gothic_vault", "virtual_height": 5, "segments": 24, "algorithm": "voronoi"}
}
```

Le catalogue `assets.json` fournit les dimensions et les modes de placement des objets virtuels. [Placement](placement.md)

## 4. Géométrie prise en charge

- Une entrée décrit une salle ou un couloir rectangulaire, aligné sur les axes locaux, avec un seul niveau de sol.
- Les ouvertures doivent tenir dans leur mur et ne peuvent pas se recouvrir. Une porte commence au sol.
- Les obstacles reposent au sol. Leur emprise orientée doit tenir dans la pièce, sans empiéter sur un autre obstacle. Le point de départ doit être à l'intérieur de la pièce et dégagé.
- En Adaptive, il faudra ramener le relevé MRUK dans ce repère et rattacher chaque baie à son mur. Le traitement d'un contour irrégulier ou d'une pièce à plusieurs niveaux reste à définir.
