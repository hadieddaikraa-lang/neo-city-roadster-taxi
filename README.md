# NEO CITY 2099 — Tesla Roadster Taxi (3 Étage Open-World)

🎮 **Jouer directement dans le navigateur (GitHub Pages) :**
👉 **https://hadieddaikraa-lang.github.io/neo-city-roadster-taxi/**

---

## Présentation du projet

Projet réalisé dans le cadre de **L1 MI — *tesla voiture volante*** : un jeu vidéo d'arcade 3D inspiré de *Crazy Taxi* et *GTA* où le joueur pilote une **Tesla Roadster 2026 volante** dans la métropole ensoleillée **NEO CITY 2099** construite sur **3 étages complets partout dans la carte**.

### Fonctionnalités principales
- **3 étages partout dans la ville** :
  - **Étage 0 (`Y = 0 m`)** : réseau complet d'avenues asymétriques, boulevard diagonal, bord de mer & plage avec cabanas et jetée, Parc Central avec lac, Spatioport avec fusée Starship de 55 m.
  - **Étage 1 (`Y = 18 m`)** : réseau aérien cyan complet sur toute la ville + Sky-Plazas et rampes d'accès latérales exactes sans accroc.
  - **Étage 2 (`Y = 36 m`)** : réseau express doré au 3ème étage couvrant toute la carte + tremplins de cascade et anneaux de boost.
- **Tesla Roadster 2026 fidèle** : carrosserie blanc perle aérodynamique (ou 5 couleurs en direct dans le Showroom), 4 ports arrière intégrés sans cônes protubérants, et **4 réacteurs verticaux SpaceX sous le châssis** activés uniquement lors de la propulsion (`Espace`).
- **Physique arcade avec gravité permanente** : conduite sur roues, sauts sur rampes, propulsion SpaceX verticale rechargeable (`Espace`), et **Barrel Roll 360° (`A` / `E`)** pour esquiver les obstacles.
- **Obstacles adaptés à la propulsion** : barrières d'énergie à sauter, faisceaux laser oscillants, portiques laser, chantiers et trafic routier sur les 3 étages.
- **Menu d'accueil Showroom 3D en direct** : sélection de peinture en temps réel, Records (PR), Paramètres, Contrôles, Mode Carrière (3 min) & Exploration Libre.
- **Support complet Clavier (AZERTY & QWERTY) · Souris (orbite 360° + 4 vues `V`) · Manette**.

---

## Contenu complet du dépôt GitHub

Ce dépôt contient **l'ensemble des fichiers du projet** :
- [`Assets/Scripts/`](Assets/Scripts/) — Code source C# complet du jeu Unity 6 (contrôleur Tesla Roadster, caméra 360°, générateur procédural 3 étages, missions taxi, HUD/Showroom, audio procédural, obstacles).
- [`Assets/Editor/`](Assets/Editor/) — Outils éditeur Unity 6 (`NeonKoubaSceneBuilder.cs`, importateur FBX `LowPolyModelImporter.cs`, exportateur `.exe` / WebGL `GameExporter.cs`).
- [`Assets/Models/`](Assets/Models/) — **25 modèles 3D low-poly (`.fbx`)** créés sous Blender 5.2 (Tesla Roadster, 6 types d'immeubles, Starship, passerelles, arbres, rampes, obstacles, passagers...).
- [`Assets/Scenes/`](Assets/Scenes/), [`Assets/Materials/`](Assets/Materials/), [`Assets/Settings/`](Assets/Settings/), [`Assets/Generated/`](Assets/Generated/) — Scènes URP, palette de matériaux, profils de rendu et maillages combinés.
- [`BlenderScripts/`](BlenderScripts/) — Scripts Python Blender utilisés pour modéliser et exporter tous les `.fbx`.
- [`Packages/`](Packages/) & [`ProjectSettings/`](ProjectSettings/) — Configuration complète du projet **Unity 6000.6.8f1** (URP + New Input System).
- [`docs/`](docs/) — **Édition Web 3D (Three.js / WebGL)** jouable immédiatement dans le navigateur via GitHub Pages.

---

## Contrôles

| Action | Clavier (AZERTY / QWERTY) | Souris / Manette |
| :--- | :--- | :--- |
| Accélérer / Freiner | `Z` / `S` · `W` / `S` · Flèches | Gâchettes `RT` / `LT` |
| Diriger | `Q` / `D` · `A` / `D` · Flèches | Stick Gauche |
| Propulsion SpaceX | `Espace` | Bouton `A` |
| Barrel Roll 360° | `A` / `E` (`Q` / `E` sur QWERTY) | `LB` / `RB` |
| Turbo Boost | `Shift` | Bouton `X` |
| Changer vue caméra (4 vues) | `V` | Bouton `Y` |
| Caméra libre 360° + Zoom | — | Glisser Souris + Molette / Stick Droit |
| Pause | `Échap` | `Start` |

---

## Ouvrir le projet sous Unity 6

1. Cloner le dépôt : `git clone https://github.com/hadieddaikraa-lang/neo-city-roadster-taxi.git`
2. Ouvrir le dossier avec **Unity Hub** (version **Unity 6 / 6000.6+** avec **Universal RP**).
3. Lancer la scène [`Assets/Scenes/NeonKoubaCity.unity`](Assets/Scenes/NeonKoubaCity.unity) (ou `Taxi Runner > Build City Scene`) et appuyer sur **Play**.
