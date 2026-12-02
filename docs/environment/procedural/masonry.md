# Maçonnerie

On habille les murs et le dessous de la voûte avec des pierres qui laissent apparaître le mortier dans les joints. On construit d'abord les contours en 2D. Chaque contour donne une face avant et un chanfrein. On découpe ensuite ces faces aux limites du support avant de placer leurs sommets en 3D.

Le mode `voronoi` est le seul mode de génération des pierres des murs et du plafond. Il s'applique par défaut.

## 1. Répartir les points

On place un point, appelé **site**, dans chaque case d'une grille. Pour casser l'alignement des pierres, on décale chaque site indépendamment sur les deux axes. On effectue le calcul en unités de grille, où une case mesure `1 × 1`.

![Même grille avec les sites centrés, après déplacement aléatoire et après construction des cellules](../../diagrams/procedural_masonry_sites.svg)

```text
site.x = column + 0.5 + random(-jitter, jitter)
site.y = row    + 0.5 + random(-jitter, jitter)
```

Sur le mur, on divise le périmètre par la largeur moyenne de pierre demandée, et la hauteur jusqu'au sommet du plafond par la hauteur moyenne demandée. On arrondit pour obtenir le nombre de colonnes et de lignes, avec au moins trois colonnes et une ligne. Pour calculer `jitter`, on exprime `vertex_variation` en fraction du petit côté d'une case, puis on prend `0.20 + min(0.10, fraction)`. Au plafond, on utilise `segments × segments` cases sur le plan du sol et un déplacement maximal de 0,30 case.

On génère aussi une rangée de sites de garde au-delà de chaque bord libre. Un site extérieur peut avoir une partie de sa cellule à l'intérieur du support. Sur la bande des murs, les voisins de gauche et de droite proviennent du raccord périodique décrit plus bas.

## 2. Construire une cellule par découpes successives

Dans un diagramme de Voronoï, chaque point de la surface appartient à la cellule du site le plus proche. Pour construire une cellule, on part d'un rectangle autour du site et on enlève les parties plus proches de ses voisins. La frontière entre deux sites est leur **médiatrice**. Elle passe à mi-distance et sa normale pointe d'un site vers l'autre.

![Un même polygone après plusieurs coupes par les médiatrices des sites voisins](../../diagrams/procedural_masonry_voronoi.svg)

```text
polygon = boxAround(site, halfSize = 1.2)
polygon = clipToFreeBorders(polygon)

for neighbor in nearbySites(site, radiusInCells = 3):
    if neighbor == site: continue
    normal = neighbor - site
    midpoint = (site + neighbor) / 2
    polygon = clip(polygon, midpoint, normal)
```

`clip` garde le côté où `dot(point - midpoint, normal) <= 0`. Le site courant est toujours de ce côté. Avec un site dans les 60 % centraux de chaque case, tout point de la case est à moins de 1,2 unité de son propre site. Une cellule tient donc dans la boîte initiale. Un écart de quatre cases sur un axe place le site voisin trop loin pour couper cette boîte. On visite au plus **48 voisins** (un carré de `7 × 7` autour du site, centre exclu).

### Couper le polygone par une droite

Parcourir les arêtes du contour fermé, y compris celle du dernier sommet au premier. Le signe du produit scalaire indique de quel côté de la droite se trouve chaque extrémité. Si le signe change, on ajoute le point de passage à la frontière. On ajoute ensuite l'extrémité si elle est du côté conservé.

```text
clip(polygon, pointOnLine, normal):
    result = []
    for (a, b) in edges(polygon):
        da = dot(a - pointOnLine, normal)
        db = dot(b - pointOnLine, normal)
        if (da <= 0) != (db <= 0):
            t = da / (da - db)
            appendDistinct(result, lerp(a, b, t))
        if db <= 0:
            appendDistinct(result, b)
    return removeRepeatedClosingVertex(result)
```

La cellule reste convexe après chaque coupe. On convertit enfin ses sommets en mètres par `origin + (point.x * cellWidth, point.y * cellHeight)`. Une grille dont les cases sont plus larges que hautes donne ainsi des pierres allongées. Les distances qui ont servi à comparer les sites étaient mesurées **avant** cet étirement.

## 3. Ouvrir les joints

Deux cellules voisines partagent exactement un bord. On déplace ce bord d'une demi-largeur de joint vers l'intérieur de chaque cellule. Avec un joint de 16 mm, chaque pierre recule de 8 mm, même le long d'un bord oblique. Pour garder une largeur constante, on mesure le recul perpendiculairement à l'arête.

```text
inset(contour, distance):
    result = contour
    for (a, b) in edges(contour):             # contour parcouru en sens antihoraire
        edge = b - a
        outward = normalize((edge.y, -edge.x))
        result = clip(result, a - distance * outward, outward)
    return result

stone = inset(cellInMeters, jointWidth / 2)
```

On écarte les contours devenus trop petits. Le fond de mortier couvre les intervalles laissés libres. Au plafond, la largeur du joint est proportionnelle au plus petit côté de la maille projetée.

## 4. Donner du relief à la pierre

On garde le contour obtenu après le joint pour le bord arrière de la pierre. Un deuxième retrait de largeur `bevel` donne sa face avant. Entre les deux, le chanfrein monte du mortier jusqu'à la face. Sur le mur, `backDepth = -stone_depth` place le mortier derrière le plan physique. On tire le recul de la face avant entre 0 et `min(vertex_variation, 0.24 * stone_depth)`. Sa profondeur `frontDepth` est l'opposé de ce recul.

![Un même contour, sa face en retrait puis le maillage 3D de la pierre avec chanfrein](../../diagrams/procedural_masonry_relief.svg)

Pour former chaque bande de chanfrein, on prend les points du contour qui sont **plus proches de son arête que de toute autre**. Au coin d'une pierre, les deux bandes voisines se rejoignent là où les distances sont égales.

```text
distanceToEdge(p, edge) = dot(p - edge.start, edge.inwardUnitNormal)

front = inset(stone, bevel)
bands = []
for edge in edges(stone):
    band = stone
    for other in otherEdges(stone, edge):
        band = keepWhere(band, distanceToEdge(p, edge) <= distanceToEdge(p, other))
    band = keepWhere(band, distanceToEdge(p, edge) <= bevel)
    depthAt(p) = lerp(backDepth, frontDepth, clamp(distanceToEdge(p, edge) / bevel, 0, 1))
    bands.add(Region(band, depthAt))
```

`keepWhere` utilise la même découpe que `clip`. Pour comparer deux arêtes, on prend comme valeur signée **la différence de leurs deux distances** aux extrémités du segment. On retrouve directement `da / (da - db)` à l'intersection.

Sur une pierre étroite, on limite `bevel` à 65 % de la distance entre la moyenne de ses sommets et l'arête la plus proche. Si le retrait efface la face ou si le biseau est nul, on garde la face entière. Dans ce cas, sur un mur, on relie ses bords d'origine au mortier par des flancs.

### Émettre les triangles

Pour chaque panneau de support que la pierre recouvre, découper séparément la face et chaque bande par les arêtes du panneau. Un panneau et une bande étant convexes, leur intersection se triangule en éventail. On évalue la profondeur aux **nouveaux sommets** avec la fonction de la bande d'origine. Une coupe au milieu d'un chanfrein conserve ainsi sa pente.

```text
frontFace = Region(front, depthAt = (p) => frontDepth)
for region in [frontFace, ...bands]:
    patch = clipByConvexPolygon(region.contour, supportPanel)
    vertices = [project(p, region.depthAt(p)) for p in patch]
    for i = 1 … length(vertices) - 2:
        emitTriangle(vertices[0], vertices[i], vertices[i+1])
```

La profondeur est constante sur `front`. On oriente chaque face vers l'intérieur de la salle. Le mur et le plafond emploient deux projections différentes.

## 5. Dérouler les murs, puis les replier

On déroule les quatre murs sur une seule bande 2D. L'abscisse avance le long du périmètre et l'ordonnée donne la hauteur. Pour trouver le début d'un mur sur la bande, on additionne les longueurs des murs précédents.

![Quatre murs sur une bande continue, puis le même parement replié aux angles de la pièce](../../diagrams/procedural_masonry_fold.svg)

1. Construire les cellules sur toute la bande. À gauche de la première colonne, utiliser les sites de la dernière, translatés d'une largeur de bande vers la gauche. Faire l'inverse au bord droit. La dernière pierre peut ainsi se poursuivre sur le premier mur.
2. Pour chaque mur, découper la pierre par ses panneaux pleins, en tenant aussi compte des copies décalées d'un périmètre au passage de la couture. Conserver le même relief et la même teinte pour tous les fragments d'une pierre.
3. Replier chaque fragment dans le repère de son mur. À profondeur nulle, les fragments de deux murs voisins se rejoignent sur leur angle. Pour faire coïncider aussi les surfaces en retrait, on réalise un raccord en **onglet**.

```text
u = stripX - wallStart
leftWeight  = max(0, 1 - u / leftRun)
rightWeight = max(0, 1 - (wallLength - u) / rightRun)
along = u + depth * (leftWeight - rightWeight)
worldXZ = wallOrigin + along * wallTangent + depth * inwardNormal
position = (worldXZ.x, stripY, worldXZ.z)
```

`depth` est négatif derrière le plan physique. À l'angle gauche, le décalage longitudinal vaut `depth`. À l'angle droit, il vaut `-depth`. Les deux morceaux atteignent ainsi la même position 3D. `leftRun` et `rightRun` sont de courtes distances de transition, limitées par la longueur du mur et le bord d'ouverture le plus proche. Au-delà, il suffit de projeter perpendiculairement au mur.

### Portes, fenêtres et tympans

![Apparition des joints et découpe des pierres au bord d'une ouverture](../../diagrams/procedural_masonry_cutout.svg)

On construit le joint et le chanfrein **avant** de rencontrer la porte. L'ouverture supprime la partie de la pierre qui dépasse dans le passage. Le fragment restant garde son relief jusqu'au bord de la baie. Découper d'abord la pierre et recalculer son chanfrein créerait un nouveau liseré tout autour de la porte.

Sous le haut du mur physique, les panneaux sont les rectangles laissés par la soustraction des ouvertures. Au-dessus, ils suivent le contour échantillonné de la voûte. Une même pierre peut donc traverser la limite entre le mur et son tympan. [Construction des panneaux](architecture.md)

## 6. Projeter les pierres sur la voûte

On génère un second diagramme dans le rectangle `XZ` de la salle. Une pierre peut traverser plusieurs triangles du plafond, y compris les deux côtés d'un pli gothique. Si on relève seulement ses sommets d'origine, une face risque de couper à travers le pli.

![Contour en plan découpé par les triangles de la voûte et pierre projetée sur les deux pentes](../../diagrams/procedural_masonry_vault.svg)

On utilise les triangles de la coque comme panneaux de découpe. Pour chaque sommet obtenu, on reprend la hauteur interpolée sur **ce triangle** et on descend verticalement de la valeur du relief. Sur le bord arrière, le relief est nul. Sur la face avant, il vaut 11 % du petit côté de la maille au sol, plafonné à 2,5 cm.

```text
for gridCell in gridCellsOverlapping(bounds(stone)):
    for triangle in vaultTriangles(gridCell):
        emitClippedStone(stone, triangle.xz,
            project = (p, relief) => (p.x, surfaceHeight(p.x, p.y) - relief, p.y))
```

Ici `p` est un point 2D du plan du sol, donc sa deuxième composante correspond à `z`. Sur une arête commune, les deux triangles donnent la même hauteur. Comme ils reprennent aussi le même relief de pierre, leurs fragments se rejoignent, sans joint supplémentaire au pli. [Interpolation sur la coque](vaults.md#6-hauteur-sur-le-maillage-réel)

La boîte englobante de la pierre limite les tests aux cases du plafond ou aux panneaux muraux qu'elle peut toucher. Sur une voûte très pentue, les pierres et les joints s'étirent en 3D puisque leur taille a été définie en plan. Le raccord périodique relie les quatre murs entre eux. Le plafond garde son propre motif.
