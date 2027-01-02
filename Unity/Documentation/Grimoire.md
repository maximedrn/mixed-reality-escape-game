# Grimoire de Tohannic

Le grimoire est un Canvas World Space sur le prefab `EnchantedGrimoire`.
Unity 6000.3.27f2 utilise URP 17.3.0, Meta XR SDK 207.0.1 et OpenXR 1.16.1
sur ce projet. Le `GraphicRaycaster` sert au Canvas. En VR, le contrôleur
`GrimoirePointerController` vise les boutons sur le plan de la page et
verrouille la cible quand le pouce et l’index se rejoignent.

## Présentation et jeu

| Fichier ou objet | Responsabilité |
|---|---|
| `Assets/Game/Data/Interface/Grimoire/GrimoireTheme.asset` | Polices SDF, couleurs, taille des textes, visuels et sons optionnels |
| `Assets/Game/Content/Prefabs/Interface/Grimoire/GrimoireAdvice.prefab` | Bloc Conseils partagé entre l’accueil et la préparation |
| `GrimoireOpeningPages` | Accueil, choix de la difficulté et lancement |
| `GrimoireSessionPages` | Pause, victoire ou défaite et trois confirmations |
| `GrimoireController` | Démarrage, pause, reprise, redémarrage, fermeture, abandon, résultat enregistré, temps de jeu et indices |
| `GrimoireButton` | Lueur, taille visuelle et retour audio des boutons |

Dans Unity, **Tohannic: No Way Out → Development → View the Menus** lance
l’atelier sur le Quest.

## Checklist des assets

- **Polices.** Les SDF d’UnifrakturMaguntia, Crimson Text et Cinzel sont
  inclus. Pour remplacer un rôle, importer le TTF ou OTF sous
  `Assets/Game/Art/Interface/Fonts/<Famille>/`, générer un `TMP_FontAsset`
  SDF dans TextMeshPro et l’assigner dans le thème. Vérifier les accents,
  les flèches `‹ ›`, les chiffres et le point médian `·`. Pour les boutons,
  garder un preset du matériau SDF associé à la nouvelle police et régler
  l’outline léger.
- **Logo.** `TohannicWordmark.png` dans
  `Assets/Game/Art/Interface/Textures/Illustrations/`, PNG transparent
  paysage 3:2, cadré près du dessin. L’assigner au champ Logo du thème.
  Le titre textuel traduit reste disponible si le champ est vide.
- **Parchemin et bordure.** Le matériau des feuilles 3D utilise
  `WeatheredParchment.asset`, texture carrée avec alpha de dissolution issue
  de `WeatheredParchment.png`. Le thème reçoit cette texture au champ
  Parchment. Assigner un sprite transparent 3:2 au champ Border, comme
  `ThornPageBorder.png`. Préserver sa zone centrale claire et placer les
  ornements aux marges. La bordure est divisée entre les deux feuilles au
  changement de page.
- **Croquis.** Assigner trois sprites carrés transparents aux champs Pinch,
  Book et Key. L’atlas `MenuEngravings.png` fournit déjà les trois dessins.
  Garder les marges transparentes et la lecture à la lumière du pupitre.
- **Sons.** Les champs Hover Sound, Click Sound, Page Sound et Difficulty
  Sound acceptent des `AudioClip` courts, de préférence mono. Le clic
  existant reste disponible si Click Sound est vide.
