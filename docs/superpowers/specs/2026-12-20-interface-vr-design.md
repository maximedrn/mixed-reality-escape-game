# Interface spatiale de Tohannic — grimoire

## Intention

Le joueur explore la pièce physique habillée en environnement médiéval horrifique. Les menus prennent la forme d’un grimoire et l’affichage tête haute (ATH) reprend ses matériaux dans trois panneaux compacts qui suivent le joueur pendant la partie. Toutes les actions sont accessibles avec les mains. L’interface doit rester lisible dans le brouillard, sous l’éclairage sombre et dans les moments de tension.

## Direction retenue

Le joueur a choisi **un grimoire flottant** pour les menus avant, pendant et après la partie. Pendant l’exploration, un ATH compact et permanent reprend la direction artistique du grimoire sans afficher sa couverture ni ses pages.

- Esthétique de livre ancien en cuir noirci, parchemin ivoire, encre sombre, ferrures en bronze patiné et bordures en relief. Les actions principales utilisent un rouge profond avec un texte clair. Les informations critiques sont accompagnées d’un symbole et d’un libellé.
- Titres à empattements d’inspiration médiévale, texte courant et boutons dans une police très lisible. Les motifs et les salissures restent en marge des zones de lecture.
- Les pages sont éclairées indépendamment de l’ambiance horrifique. Les éléments interactifs ont un léger relief, un état de survol, un enfoncement à l’appui et un son court de confirmation.
- Le grimoire est un objet spatial unique, avec les mêmes matériaux, boutons et transitions dans tous les écrans. L’animation de changement de page reste brève et peut être réduite dans les paramètres.

Les menus d’accueil et de pause utilisent le livre ancien. L’ATH de jeu présente les informations dans des panneaux distincts aux couleurs du grimoire.

## Écrans et navigation

| Écran | Contenu et actions |
| --- | --- |
| Accueil | Titre du jeu, Jouer, Paramètres, Comment jouer, Quitter. Indication de l’état du recalage de la pièce. |
| Préparation | Sélection parmi les cinq difficultés Paisible, Facile, Normal, Difficile et Hardcore. Description courte de chaque profil. État de la calibration MRUK / ScanSpace, Démarrer et Retour. |
| Partie | Un ATH permanent sans couverture ni pages de livre s’affiche en bas du champ de vision. Trois panneaux séparés présentent la santé ou les vies et la menace, l’objectif actuel, puis le temps écoulé et les actions Indice et Pause. |
| Indices | Indice contextuel disponible pour l’objectif actuel. Le joueur confirme son affichage, puis revient à la fiche. Un compteur est incrémenté uniquement lorsqu’un indice est révélé. Le chronomètre et le monstre continuent pendant la consultation. |
| Pause | Reprendre, Paramètres, Recommencer, Menu principal. Le décor horrifique reste visible. Le temps de jeu, la physique de jeu, le monstre et les interactions de gameplay sont suspendus. |
| Paramètres | Audio, confort de l’interface et accessibilité. Le bouton Retour ramène à l’écran d’origine. |
| Aide | Courte démonstration de la paume, du toucher à l’index, de la visée avec pincement et du recentrage du grimoire. Accessible depuis l’accueil et la pause. |
| Victoire ou défaite | Résultat et raison réelle de fin de partie, difficulté, temps écoulé, progression des énigmes et indices utilisés lorsque ces données sont disponibles. Rejouer et Menu principal. |

Le lancement attend une localisation valide de la pièce physique. Le grimoire reste accessible durant la calibration et présente l’état en cours. En cours de partie, une perte du recalage suspend automatiquement le gameplay et le chronomètre. Après relocalisation, le joueur confirme la reprise. Les actions Recommencer, Menu principal pendant une partie et Quitter demandent une confirmation. Reprendre réactive la partie et réaffiche immédiatement la fiche compacte. Le chronomètre compte le temps réellement joué sans limite fixée et s’arrête lorsque le joueur est en pause ou que la partie se termine.

```mermaid
flowchart TD
  A[Accueil] --> B[Préparation et calibration]
  A --> S[Paramètres et aide]
  B --> C[Partie]
  C --> D[Fiche du grimoire]
  D --> I[Indice]
  I --> D
  D --> P[Pause]
  P --> C
  P --> S
  P --> B
  P --> A
  C --> R[Résultat]
  R --> B
  R --> A
```

## Placement spatial et interactions

Le même grimoire apparaît légèrement sous la ligne de regard, dans une zone libre de la pièce. Le grand menu s’affiche initialement à environ un mètre du joueur pour une interaction à distance. Le joueur peut le rapprocher à environ 42 à 46 cm pour l’utiliser au toucher. La taille angulaire est conservée lorsque la distance change. Le joueur peut le repositionner et le recentrer. Le suivi doux se déclenche lorsqu’il s’éloigne ou tourne suffisamment pour rendre le menu inconfortable à atteindre. Le grimoire conserve sa pose pendant le survol, l’appui, le pincement et la manipulation. Son ancrage est spatial et séparé du contenu de la pièce recalé par MRUK.

- La fiche apparaît dès le début de la partie et reste accessible lorsque le joueur baisse sa main. Un pincement index-pouce paume vers le haut permet d’ouvrir les options complètes. La main de menu peut être configurée.
- Les boutons se sélectionnent par toucher direct de l’index ou par visée de la main suivie d’un pincement à distance. Les deux méthodes utilisent les mêmes actions. Une seule interaction est validée par geste, et la priorité revient au toucher lorsque la main approche du panneau.
- Les zones de sélection ont une taille angulaire d’environ 3 degrés ou plus, avec au moins 12 mm de séparation. En mode proche, les actions principales ont des zones de contact d’environ 4 à 5 cm. La taille est ajustée en fonction de la distance. Les actions fréquentes restent dans la moitié inférieure du grimoire.
- Une perte de suivi annule une interaction en cours avant la sélection. Le suivi de la main peut reprendre normalement lorsque celle-ci redevient visible. Le geste de menu est ignoré lorsque la main manipule un item. La sélection des objets du gameplay continue à utiliser la proximité définie dans le projet.
- L’ATH permanent est une bande basse de panneaux indépendants en cuir sombre, encre claire et bronze. Son suivi spatial est plus réactif que celui des menus complets, avec stabilisation pendant les interactions. Des indications brèves et contextualisées peuvent apparaître lors d’un changement important de santé, d’objectif ou de menace.

Ces choix s’appuient sur les recommandations de Meta relatives aux [interfaces pour le hand tracking](https://developers.meta.com/vr/design/hands-ui-best-practices/) et au [placement spatial en réalité mixte](https://developers.meta.com/vr/design/mr-design-guideline/).

## Paramètres et accessibilité

Première version proposée avec volume général, ambiance et effets sonores lorsque les canaux correspondants existent. Les réglages de confort comprennent la taille et la distance du grimoire, le recentrage, le choix de la main d’invocation, le contraste renforcé et la réduction des animations. L’aide explique les gestes des deux mains. Les préférences sont conservées localement. Les options de difficulté sont disponibles lors de la préparation d’une partie.

## Intégration dans Unity

La scène combinée MRUK / ScanSpace du Salon sert de point d’intégration initial. Le grimoire reste disponible indépendamment du contenu de la pièce, y compris au démarrage avant localisation. Le module GameFlow possède déjà une session avec les états Ready, Playing, Won et Lost. Le système de pause étend ou pilote ce cycle de vie de manière cohérente, tout en séparant la navigation de l’interface de l’état de la partie. Les transitions du gameplay et les actions destructives passent par une seule autorité de session.

L’interface lit les données d’objectif, d’indices, de santé, de vies, de détection et de résultat à travers les modules du jeu. Lorsque ces mécaniques sont encore en développement, leur intégration est préparée et les informations inexistantes sont masquées ou indiquées comme indisponibles. Le mode Paisible ne présente aucune menace du monstre. La première version ne définit pas de nouvelles règles de dégâts, de victoire ou de score.

La simulation est suspendue lors de la pause, tandis que le rendu, le suivi physique du casque et les interactions de l’interface continuent de fonctionner avec un temps indépendant de la simulation. Les actions sont basées sur Meta XR Interaction SDK pour les mains, avec un Canvas en espace 3D, des composants réutilisables et des textures partagées. Le placement et les transitions sont testables dans l’éditeur, avec validation finale sur le Quest par le toucher et le pincement.

## Validation attendue

- L’accueil apparaît et permet de choisir un profil de difficulté avec les mains. Un mauvais recalage laisse le jeu en préparation.
- La fiche compacte reste visible au début de la partie, après consultation d’un indice et après la reprise. Elle présente les données réellement disponibles et laisse la vision centrale de la pièce dégagée.
- Le toucher et le pincement exécutent les actions une seule fois, avec retour visuel et sonore. Les mains sont testées individuellement et en cas de perte de suivi.
- Le grimoire suit le joueur avec douceur et reste stable lors des interactions, y compris en position assise ou debout.
- Le chronomètre se suspend en pause. Le décor reste visible et la reprise restaure l’état du gameplay.
- Les écrans de victoire et de défaite sont accessibles depuis les événements de session, sans dépendance aux manettes.
- Le texte est lisible sur Quest dans le décor sombre, les actions de confirmation sont accessibles et le recalage des ancres physiques du Salon reste opérationnel.
