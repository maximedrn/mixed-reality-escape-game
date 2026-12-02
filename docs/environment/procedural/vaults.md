# Plafonds et voûtes

## 1. Choix du plafond

On couvre le rectangle de la pièce avec un maillage visible depuis le sol. Les trois plafonds utilisent la même grille. Seule la fonction qui donne la hauteur de chaque sommet change.

![Un plafond plat, un berceau et une voûte gothique sur la même emprise](../../diagrams/procedural_vault_types.svg)

| Type           | Construction                                                                 |
| -------------- | ---------------------------------------------------------------------------- |
| `flat`         | Tous les sommets sont à la hauteur du plafond virtuel.                       |
| `barrel_vault` | On prolonge un arc sur toute la longueur du couloir ou de la salle.          |
| `gothic_vault` | On croise deux berceaux perpendiculaires. Les quatre coins servent d'appuis. |

La hauteur de départ des arcs (`wallHeight`) correspond au haut des murs physiques. La hauteur du sommet (`peakHeight`) vaut `max(wallHeight, virtualHeight)`. La différence `vaultRise = peakHeight - wallHeight` donne la montée disponible. Dans un couloir, demander une voûte gothique produit un berceau.

## 2. Profil de l'arc

On construit l'arc avec deux portions de cercle symétriques. Chacune part d'un mur et arrive au sommet de l'arc. Avec `sharpness = 0`, les deux cercles ont le même centre. En augmentant `sharpness`, on écarte les centres. Les deux branches se rejoignent alors en pointe.

![Centres, rayons et sommet des demi-arcs, puis comparaison à hauteur et largeur fixes](../../diagrams/procedural_vault_arch.svg)

On ramène la largeur de la pièce à l'intervalle `[-1, 1]`. Le centre de l'arc est à `0`. Sur la moitié droite, le centre du cercle est à `-d` et le pied de l'arc à `1`. Son rayon vaut donc `1 + d`. À l'abscisse `t`, la hauteur du cercle vaut $\sqrt{(1+d)^2-(t+d)^2}$. On la divise par sa valeur au sommet, $\sqrt{1+2d}$, pour obtenir le profil suivant.

```text
arc(normalizedPosition, sharpness):
    t = clamp(abs(normalizedPosition), 0, 1)
    d = 2 * sharpness
    return sqrt(max(0, (1 - t) * (1 + t + 2*d) / (1 + 2*d)))
```

Le résultat vaut `0` aux appuis et `1` au sommet. On peut donc régler la largeur et la montée indépendamment. Une salle large et basse donnera un arc aplati.

## 3. Voûte en berceau

On oriente le berceau dans le sens du plus grand côté. Si la pièce est plus longue selon `Z`, on calcule une coupe sur `X`. À une même abscisse `x`, tous les sommets ont la même hauteur, quelle que soit leur position sur `Z`.

```text
normalizedX = 2 * (x - floorMinX) / roomWidth - 1
height = wallHeight + vaultRise * arc(normalizedX, sharpness)
```

Si la pièce est plus longue selon `X`, on utilise `normalizedZ`, calculé de la même façon avec `z` et la profondeur de la pièce. Pour un carré, on garde le berceau orienté selon `Z`.

## 4. Voûte gothique

On construit un berceau dans chaque sens. Pour chaque point de la grille, on garde le plus haut des deux profils.

![Deux berceaux perpendiculaires, puis leur enveloppe commune avec les plis diagonaux](../../diagrams/procedural_vault_plan.svg)

```text
heightX = arc(normalizedX, sharpness)
heightZ = arc(normalizedZ, sharpness)
height = wallHeight + vaultRise * max(heightX, heightZ)
```

Sur les diagonales du rectangle, les deux profils ont la même hauteur. Lorsqu'on traverse une diagonale, on passe d'un berceau à l'autre. Le pli qui se forme suit la diagonale du coin de la pièce jusqu'à la clé, au centre. C'est le tracé d'une nervure. Les deux lignes médianes de la pièce restent à `peakHeight`.

## 5. Génération du maillage

On divise chaque côté en `segments` intervalles. Pour chaque sommet de la grille, on conserve ses coordonnées au sol et on calcule sa hauteur avec le profil choisi. On prend un nombre **pair** d'intervalles pour avoir un sommet au centre et des lignes de grille sur les deux médianes.

![Grille relevée puis triangulée le long des plis. En plan, deux découpes possibles d'une case ABCD et le test qui sélectionne chaque triangle.](../../diagrams/procedural_vault_facets.svg)

```text
for j = 0 … segments:
    for i = 0 … segments:
        x = floorMinX + roomWidth * i / segments
        z = floorMinZ + roomDepth * j / segments
        vertex[i, j] = (x, idealHeight(x, z), z)
```

### Choix des diagonales

Pour une case de coin `(i, j)`, on nomme ses sommets `A = (i,j)`, `B = (i+1,j)`, `C = (i+1,j+1)` et `D = (i,j+1)`. Sur une voûte gothique, le côté commun aux deux triangles doit suivre le pli. L'autre découpe ferait passer un triangle d'un pan à l'autre. Ailleurs, on alterne la diagonale d'une case à la suivante.

```text
if gothic and i == j:                diagonal = AC
else if gothic and i+j == segments-1: diagonal = BD
else:                                diagonal = AC if (i+j) is even else BD

if diagonal == AC: emit(ABC, ACD)
else:              emit(ABD, BCD)
```

On oriente les faces vers l'intérieur de la pièce. La coque compte `2 * segments²` triangles.

## 6. Hauteur sur le maillage réel

Les nervures et les pierres doivent toucher la face visible. Entre deux sommets, l'arc théorique est courbe alors que le triangle est plan. Par exemple, pour une portée de 4 m, des murs de 3 m, un sommet à 5 m, `sharpness = 0.5` et quatre segments, à 0,5 m de l'appui dans une coupe de berceau, l'arc atteint **4,12 m**. La face passe à **3,76 m**. Poser une nervure à 4,12 m à cet endroit l'enfoncerait dans la coque.

![Écart entre le profil idéal et les segments du maillage à la même abscisse](../../diagrams/procedural_vault_height.svg)

Pour calculer `surfaceHeight(x, z)`, ramener le point en coordonnées de grille entre `0` et `segments`. Prendre la partie entière pour trouver la case, en limitant son indice à `segments - 1` au dernier bord. Les coordonnées locales `u` et `v` sont les écarts entre les coordonnées de grille et cet indice. On reprend **la diagonale de cette case**. Les poids suivants interpolent les hauteurs `a, b, c, d` de ses quatre coins.

```text
if diagonal == AC:
    if v <= u: return (1-u)*a + (u-v)*b + v*c        # ABC
    else:      return (1-v)*a + u*c + (v-u)*d        # ACD
else:
    if u+v <= 1: return (1-u-v)*a + u*b + v*d        # ABD
    else:        return (1-v)*b + (u+v-1)*c + (1-u)*d # BCD
```

## 7. Nervures

Une nervure est un profil que l'on balaie le long d'un arc. En gothique, on suit les deux diagonales et les quatre bords de la pièce. En berceau, on place des arcs transversaux aux deux extrémités puis à intervalles réguliers. Pour une longueur de 6 m et un espacement demandé de 2,4 m, on obtient `ceil(6 / 2.4) = 3` travées de 2 m. La coque reste continue sur les trois travées.

![Section de nervure, balayage le long de l'arc et assemblage sur la coque](../../diagrams/procedural_vault_connections.svg)

1. Échantillonner le segment en plan entre ses deux appuis en `segments + 1` points. Relever chaque point à `surfaceHeight`. On obtient la ligne centrale de la nervure.
2. À chaque point, calculer la tangente avec le point précédent et le suivant (un seul voisin aux extrémités). Le vecteur latéral `side` est horizontal, unitaire et perpendiculaire au tracé en plan. Le produit vectoriel donne la direction dans laquelle le profil descend.
3. Construire une section à six sommets. En haut, poser trois points sur la coque, à gauche, au centre et à droite. Le point central permet d'épouser le pli. En bas, resserrer les côtés et descendre de `ribDepth`.

```text
tangent = normalize(nextCenter - previousCenter)
down = normalize(cross(tangent, side))
if down.y > 0: down = -down

upper(offset) = pointOnShell(clampToFloor(center.xz + offset * side.xz))
lower(offset):
    p = center + offset * side + ribDepth * down
    p.xz = clampToFloor(p.xz)
    p.y = min(p.y, surfaceHeight(p.x, p.z) - smallGap)
    return p

section = [upper(-halfWidth), center, upper(halfWidth),
           lower(0.72 * halfWidth), lower(0), lower(-0.72 * halfWidth)]
```

`halfWidth` est la demi-largeur de la nervure, limitée à 12 % du petit côté de la salle. `smallGap` maintient le dessous du profil légèrement sous la coque. Entre deux sections successives, relier les points correspondants des flancs et du dessous par des quadrilatères, chacun coupé en deux triangles. La coque couvre le dessus. On ferme les deux extrémités. Au croisement des diagonales, les deux nervures se superposent.

## 8. Raccord aux murs et réglages

Pour fermer l'espace au-dessus du mur physique, on reprend les sommets du **bord de la coque**, dans l'ordre du mur. Entre deux sommets voisins, on monte un panneau depuis `wallHeight` jusqu'à leurs deux hauteurs. Le panneau se trouve dans le plan du mortier. Une bande relie son bord haut au bord de la voûte. Ce même contour borne les pierres du tympan. [Maçonnerie](masonry.md)

| Réglage                                 | Effet sur le décor                                                                                                                                |
| --------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------- |
| `virtual_height`                        | Fixe la hauteur du sommet. Si elle ne dépasse pas le haut du mur, la coque est horizontale et les nervures sont omises.                           |
| `arch_sharpness`                        | De 0 à 1. Accentue la pointe à portée et montée constantes.                                                                                       |
| `segments`                              | Résolution paire, 24 par défaut. L'augmenter affine la courbe, la ligne des nervures et le raccord au mur. Le nombre de triangles croît au carré. |
| `rib_width`, `rib_depth`, `rib_spacing` | Largeur et saillie du profil, espacement des arcs en berceau.                                                                                     |

La construction couvre un rectangle à hauteur de mur uniforme. Une salle gothique forme une seule travée. Le raccord de plusieurs salles et la résolution adaptée au budget du Quest restent à définir pour Unity.
