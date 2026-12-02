# Génération procédurale de l'environnement

On construit la salle d'alchimie à partir du plan de la pièce réelle. Le sol, les murs, les portes et les tables gardent leur position et leur échelle. On peut en revanche prolonger les murs au-dessus de leur hauteur physique pour donner de la hauteur à la voûte. Le mobilier virtuel doit laisser libres les passages et les zones d'interaction.

## 1. Prebuild et Adaptive

| Méthode             | Préparation du décor dans Unity                                                                                                                                                      |
| ------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| **Prebuild**        | Générer à l'avance l'architecture et le décor fixe à partir d'un relevé. En début de partie, recaler l'ensemble dans la pièce, relever la pose des tables et adapter les placements. |
| **Adaptive (MRUK)** | Construire la description de la pièce à partir des données de scène MRUK, puis générer l'architecture et le décor dans ce repère.                                                    |

Les deux méthodes utilisent les mêmes algorithmes. Ils fonctionnent dans le prototype C++ à partir d'un fichier JSON. On peut y déplacer une table pour comparer les modes. Prebuild réutilise la coque tant que les murs et les ouvertures sont identiques, puis revérifie les placements. Adaptive relance la génération complète. L'acquisition MRUK et le portage des générateurs en C# restent à réaliser.

La salle du MVP est modélisée dans Blender. Les tables ont leur propre recalage avant le début de la partie. [Environnement du MVP](../README.md) · [Recalage de la salle et des tables](../../architecture.md)

## 2. Pipeline

```mermaid
flowchart TD
    P[Relevé de référence] --> S[Description locale de la pièce]
    A[Relevé MRUK] --> S
    S --> G[Sol, murs et voûte]
    G --> M[Parement de pierre]
    G --> D[Placement du décor et des items]
    S -->|Obstacles et zones libres| D
```

| Module                          | Données produites                                                                   |
| ------------------------------- | ----------------------------------------------------------------------------------- |
| [Entrées](input.md)             | Rectangle au sol, murs, ouvertures et obstacles dans un repère commun.              |
| [Architecture](architecture.md) | Dallage, panneaux muraux, piliers, encadrements et volumes à réserver.              |
| [Voûtes](vaults.md)             | Coque triangulée et nervures ajustées au plafond.                                   |
| [Maçonnerie](masonry.md)        | Pierres découpées autour des ouvertures et projetées sur les murs et la voûte.      |
| [Placement](placement.md)       | Positions et orientations des assets compatibles avec les supports et les passages. |

Dans Unity, le moteur prendra en charge le rendu, les GameObjects, le chargement des assets, les collisions, la physique et la génération du NavMesh. [Navigation du monstre](../../monster/ai/navigation.md)
