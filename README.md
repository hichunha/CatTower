# CatTower - Tower Defense Game

A 2D tower defense game built with Unity featuring cat towers defending against rat enemies.

## Requirements

- Unity 2022.3 LTS or newer
- Unity 2D Animation package (16.0.0)
- Universal Render Pipeline (17.6.0)
- Input System (1.20.0)

## Setup

1. Clone the repository
2. Open the project in Unity Hub
3. Install required packages via Package Manager
4. Open `Assets/Scenes/Main.unity` to play

## Project Structure

- `Assets/Scripts/` - Game logic (Core, Enemies, Towers, Combat, UI, Editor)
- `Assets/Data/` - ScriptableObject data (enemy stats, tower stats, wave configs)
- `Assets/Prefabs/` - Enemy, projectile, and tower prefabs
- `Assets/Animations/` - Animation controllers and generated anim clips
- `Assets/Art/` - SVG and PNG art assets
- `Assets/Resources/` - Runtime-loaded assets

## Build

Use the Android builder script via Unity Editor menu: `CatDog TD > Build Android`