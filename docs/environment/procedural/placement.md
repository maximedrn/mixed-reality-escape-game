# Placement du décor et des items

## 1. Choisir les objets et leurs supports

On place d'abord le mobilier et les décorations au sol ou au mur. On connaît alors les surfaces disponibles pour poser les accessoires et les items. Une table physique conserve la pose fournie en entrée et sert à la fois d'obstacle et de support.

| Mode du catalogue | Position candidate                                                                                                                                                                                                  |
| ----------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `on_floor`        | Tirer un point et une orientation dans le rectangle au sol.                                                                                                                                                         |
| `against_wall`    | Choisir un mur, aligner la largeur du meuble sur le mur et poser sa base au sol.                                                                                                                                    |
| `on_wall`         | Choisir un mur, puis une abscisse et une hauteur de fixation compatibles avec les dimensions de l'objet.                                                                                                            |
| `on_surface`      | Choisir une table accessible, un dessus de meuble ou une étagère. Retirer l'emprise de l'objet et sa marge des dimensions disponibles. Tirer le centre dans la zone restante et reprendre l'orientation du support. |

Pour chaque passe, la densité règle le nombre de demandes en fonction de la surface au sol, du périmètre mural ou du nombre de supports. On tire les modèles avec leur poids `weight`, dans la limite de `max_count`. On essaie ensuite les objets les plus encombrants en premier, par aire d'emprise décroissante.

```text
for asset in selectedAssets:
    for attempt in range(maxPlacementAttempts):
        candidate = generateCandidate(asset, availableSurfaces)
        if candidate exists and isValidPlacement(asset, candidate):
            place(asset, candidate)
            registerSurfacesProvidedBy(asset, candidate)
            break
```

Si tous les essais échouent, on passe à l'objet suivant. Un espace encombré peut donc recevoir moins de décor que le quota demandé.

## 2. Valider une position

- **Gabarit.** L'objet doit tenir dans la pièce, sous le haut des murs physiques. Sur un support, il faut aussi vérifier la hauteur disponible jusqu'à la tablette suivante.
- **Volumes.** Tester l'emprise orientée et la hauteur contre les obstacles physiques, les piliers, les encadrements et les objets déjà placés. Un objet mural doit laisser les portes et les fenêtres dégagées.
- **Passages.** Garder libres le départ, le devant des portes et les zones d'interaction. Avant d'accepter un meuble bloquant, vérifier qu'il préserve les trajets de référence et que les portes, tables et zones accessibles le restent avec la largeur de passage prévue. Les meubles qui fournissent un support doivent conserver une approche libre.

Le prototype vérifie les accès sur une grille au sol. Dans Unity, la génération du NavMesh relève du moteur. [Navigation du monstre](../../monster/ai/navigation.md)

## 3. Session et seed

En Prebuild, on revérifie les placements fixes avec la pose des tables de la partie. Un meuble devenu incompatible est écarté pour cette session, ainsi que les supports qu'il aurait fournis. On tire ensuite les objets à poser sur les supports restants.

La `seed` initialise des tirages séparés pour le mobilier, le décor et les items. Avec la même description de salle, les mêmes réglages et le même catalogue dans le même ordre, on retrouve les mêmes placements dans le prototype. Reproduire exactement sa séquence en C# demanderait aussi de reproduire son générateur aléatoire et ses lois de tirage.
