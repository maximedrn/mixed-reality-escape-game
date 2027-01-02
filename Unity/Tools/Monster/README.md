# Apparence du monstre

Le FBX du jeu reprend le rig et les UV du monstre d’origine. Les trois
fichiers d’animation utilisés par Unity restent les sources des mouvements.

Les deux scripts s’exécutent sous Blender en arrière-plan depuis le dossier
`Unity`. Écrire dans un dossier de préparation et vérifier le rendu avant de
remplacer un asset. `appearance.toml` contient les budgets de triangles,
les zones à protéger, la palette et les marques peintes.

```powershell
blender -b --factory-startup --python Tools/Monster/geometry.py -- `
  Builds/Quest/Captures/Monster/Monster-Original.fbx `
  Builds/Quest/Captures/Monster/Monster-Mobile.fbx
blender -b --factory-startup --python Tools/Monster/surface.py -- `
  Builds/Quest/Captures/Monster/Monster-Original.fbx `
  Assets/Game/Art/Monster/Textures/Monster_BaseColor.png `
  Builds/Quest/Captures/Monster/Sculpt
blender -b --factory-startup --python Tools/Monster/sculpt.py -- `
  Builds/Quest/Captures/Monster/Monster-Mobile.fbx `
  Builds/Quest/Captures/Monster/Monster-Sculpted.fbx
```

`Monster-Original.fbx` désigne le FBX de référence avant réduction. Sa pose
donne les coordonnées des yeux et des cicatrices. Le script de sculpture
attache les globes à l’os de la tête et projette les cicatrices sur la peau.
Les reliefs reprennent les poids des triangles qui les portent. Le FBX
sculpté et les trois textures du dossier `Sculpt` vont ensemble.

Pour contrôler le résultat, comparer les noms, la hiérarchie et la pose de
repos des os. Vérifier ensuite les épaules, les mains et les pieds pendant
la marche et les attaques dans les scènes d’animation Unity.

Les repères de pas du bloc `monster.sound.gait` de `game-settings.jsonc`
viennent des courbes de pied et d’orteil des clips importés dans Unity.
Le gauche sonne quand l’orteil redescend vers le sol. Le droit sonne à la
reprise de sa glissade vers l’avant. Si les clips sont réédités, reprendre
ces mesures avant de changer les repères.
