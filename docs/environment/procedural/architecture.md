# Sol, murs et éléments d'architecture

## 1. Construire les murs

On part du contour au sol. Pour chaque mur, le premier coin donne l'origine, la direction vers le coin suivant donne la tangente et un quart de tour dans le plan `XZ` donne la normale vers l'intérieur. On peut alors travailler sur le mur comme sur un plan 2D. L'abscisse `u` avance le long du mur et l'ordonnée `v` donne la hauteur.

```text
tangent = normalize(endXZ - startXZ)
inward = (-tangent.z, tangent.x)

wallPoint(u, v, depth):
    p = startXZ + u * tangent + depth * inward
    return (p.x, v, p.z)
```

À `depth = 0`, on est sur le plan physique. Le fond de mortier recule derrière ce plan. Les encadrements avancent à l'intérieur de la salle.

### Découper les ouvertures

On part d'un panneau rectangulaire de la longueur et de la hauteur du mur. Pour chaque porte ou fenêtre, on remplace les panneaux qu'elle touche par les rectangles pleins qui l'entourent.

```text
panels = [wallRectangle]
for opening in wall.openings:
    nextPanels = []
    for panel in panels:
        cut = intersection(panel, opening)
        if cut has no area:
            nextPanels.add(panel)
        else:
            nextPanels.addNonEmpty(leftOf(cut, panel), rightOf(cut, panel))
            nextPanels.addNonEmpty(below(cut, panel), above(cut, panel))
    panels = nextPanels
```

Les bandes gauche et droite occupent toute la hauteur du panneau. Les bandes basse et haute occupent seulement la largeur de l'intersection. Pour une porte qui commence au sol, il reste deux montants et un linteau.

On place le mortier sur ces panneaux. Le long d'un bord de baie qui touche un panneau plein, une bande relie le fond de mortier au plan physique. On garde ainsi l'épaisseur du mur visible autour de la fenêtre et le seuil libre sous la porte. Les mêmes panneaux servent à découper les pierres. [Découpe du parement autour d'une porte](masonry.md#portes-fenêtres-et-tympans)

## 2. Fermer le sol et le haut des murs

- **Sol.** On couvre l'emprise de mortier puis on la parcourt par cases de `tile_width × tile_depth`. On coupe les dernières cases au bord de la pièce et on retire un demi-joint sur chaque côté. Chaque rectangle restant donne une dalle de deux triangles à `y = 0`.
- **Haut des murs.** Là où le plafond virtuel dépasse le mur physique, on ferme l'espace avec des panneaux dont le bord supérieur suit les sommets de la voûte. La pierre peut continuer sur cette partie du mur, le **tympan**. [Raccord de la voûte aux murs](vaults.md#8-raccord-aux-murs-et-réglages)

## 3. Ajouter les appuis et les encadrements

| Élément            | Construction                                                                                                                                                                                        |
| ------------------ | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Piliers gothiques  | À chaque coin, extruder un quart de disque du sol jusqu'au départ des arcs.                                                                                                                         |
| Piliers du berceau | Placer un demi-disque contre chaque mur au pied des arcs transversaux intérieurs, si la largeur de la pièce laisse le passage prévu.                                                                |
| Entablements       | Terminer le fût du pilier par une courte section élargie qui reprend son contour.                                                                                                                   |
| Encadrements       | Poser deux montants et une traverse au-dessus de la baie. Ajouter une traverse basse pour une fenêtre. Couper les bandes aux limites du mur et retirer toute partie qui empiète sur une autre baie. |

Avant de générer un pilier, on teste l'emprise de son chapiteau contre les ouvertures, les obstacles physiques, le départ et les zones d'interaction. Si l'espace manque, on omet le pilier. La nervure suit toujours son arc. Les piliers et les encadrements retenus fournissent des volumes à exclure lors du [placement du mobilier](placement.md).
