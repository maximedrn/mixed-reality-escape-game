# Interface spatiale du grimoire — plan d’implémentation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** Construire un grimoire unique et utilisable au suivi des mains dans la scène fixe du Salon.

**Architecture:** GameFlow conserve les transitions de session et le chronomètre. Le module Interface possède la navigation, le rendu du grimoire et les interactions des mains. Le recalage MRUK publie son état et reste indépendant de la pose du grimoire. Un installateur Unity prépare les ressources et configure la scène locale.

**Tech Stack:** Unity 6.3, C#, uGUI world space, Meta XR SDK 207, suivi des mains OVR et MRUK.

**Spec:** `docs/superpowers/specs/2026-12-20-interface-vr-design.md`

## Contraintes

- Un seul grimoire spatial. La fiche de la paume et les pages complètes partagent les mêmes ressources.
- Actions directes à l’index et à distance par pincement, sans manette.
- Simulation suspendue en pause et à la perte de localisation, chronomètre actif pendant les indices.
- Données de gameplay réelles lorsqu’elles existent. Les mécaniques non implémentées restent indisponibles.
- Calibration et affichage de l’interface indépendants du contenu décoratif.

## Tâche 1 — Cycle de session et disponibilité du recalage

- [x] Ajouter l’état `Paused` à `GameState` et les transitions Playing/Paused à `SessionService`.
- [x] Couvrir la pause, la reprise et le refus de terminer une partie suspendue avec les tests existants de session.
- [x] Exposer `FixedRoomAlignment.IsLocalized` et une option de suppression des déplacements aux manettes dans la scène du grimoire.

## Tâche 2 — Grimoire spatial et navigation

- [x] Créer le module `Assets/_Game/Modules/Interface`, ses composants `GrimoireController`, `GrimoireView` et `GrimoireHandInput`.
- [x] Utiliser le grimoire vierge, des polices libres et les couleurs validées. Préparer les pages d’accueil, de préparation, de fiche, d’indices, de pause, de paramètres, d’aide, de confirmation et de résultat.
- [x] Intégrer `GameSession`, le temps écoulé, les cinq difficultés, les préférences locales, les entrées de gameplay et les transitions autorisées. Le rendu conserve un état lisible même si l’alignement est perdu.
- [x] Implémenter l’apparition à la paume, la sélection au toucher et à distance, le suivi doux, le recentrage et la stabilité pendant les sélections. Vérifier les changements d’écran, les confirmations, la perte de suivi et les états de pause.

## Tâche 3 — Intégration dans le Salon et vérification

- [x] Ajouter un installateur d’éditeur qui prépare les deux mains du rig et enregistre le grimoire dans la scène fixe ScanSpace sélectionnée. L’interface ne dépend pas du contenu calibré.
- [x] Compiler et rouvrir la scène, vérifier le grimoire, les deux mains et l’état initial.
- [x] Vérifier les transitions et le chronomètre avec les tests de session et les actions d’interface dans l’éditeur. Produire un APK si la chaîne Android est disponible. Tester sur Quest uniquement si un casque connecté est accessible.


Validation Unity terminée. Les écrans, la navigation et la production de l’APK sont vérifiés. Le contrôle par les mains sur casque physique reste à valider dès qu’un Quest est connecté.
