# ParticleFactory

A 2D falling-sand puzzle game made in Unity. Every grain of sand and drop of water is simulated by a cellular automaton, and you draw particles into the world to guide the flow into the right buckets.

I made this for my A level NEA.

## How to play

Spouts release particles after a short delay. Draw with the particles each level allows to steer them, and fill every bucket with its required particle to move on. There are 7 levels, and you can't draw inside buckets or in no-draw zones.

| Input | Action |
| --- | --- |
| Left mouse | Draw the selected particle |
| Right mouse (drag) | Pan the camera |
| Scroll wheel | Zoom |
| Escape | Open or close the menu |

## Features

- **Particle simulation:** powders (sand, dirt, coal, sawdust), liquids (water, oil, acid), gases (steam, smoke, flammable gas), solids (stone, wood), plus embers and sparks.
- **Chunked updates:** the world is split into 32x32 chunks that track which areas are active.
- **Level editor:** place particles, spouts, buckets, no-draw zones and text, and change the world size and spout settings.
- **Text-based levels:** levels are plain text files in `Assets/StreamingAssets/NEA Levels`.
- **Particle collection:** unlock entries as you come across new particles.

## Running it

1. Install Unity **2021.3.16f1** and Git (one package is downloaded from GitHub).
2. Clone the repo and open the folder from Unity Hub.
3. Open `Assets/Scenes/main menu.unity` and press Play.

## Code overview

| File | Purpose |
| --- | --- |
| `Assets/CellAutoS/CellularAutomaton.cs` | Main game loop, input and camera |
| `Assets/CellAutoS/CellSpace.cs` | The particle grid, chunks, spouts and buckets |
| `Assets/CellAutoS/LevelManager.cs` | Reads level files and tracks progress |
| `Assets/CellAutoS/Particle/` | Particle classes, grouped into solids, liquids and gases |
| `Assets/LevelEditor.cs` | The level editor |
| `Assets/MainMenuController.cs` | Main menu and in-game menu |

## Third-party assets

- Object pooling by Midnite Oil Software (`Assets/MidniteOilSoftware`)
- [Object Pooling for Unity](https://github.com/IntoTheDev/Object-Pooling-for-Unity) by IntoTheDev
- Simple Buttons UI pack (`Assets/Simple Buttons`)
- TextMesh Pro by Unity
- JazzCreate Bubble and pixel fonts
- Sound effects by djgriffin, zapata13, pbimal and qk, plus two music tracks

These belong to their original creators and are covered by their own licences.
