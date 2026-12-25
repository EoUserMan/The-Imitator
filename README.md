# The Imitator — Minecraft Bedrock

**A horror add-on by EoUser. Brazilian project.**

The Imitator is an original Minecraft Bedrock horror experience inspired by the creature concept from the original Among Us project. It begins as a distant watcher, then awakens and hunts the player.

## Prototype features
- A custom humanoid creature with its own texture, model, idle animation and walking animation.
- A behavior pack AI that initially watches, then targets and pursues players.
- A scripted director that schedules distant sightings and manages the creature.
- Creepy ambient cues and short Darkness effects when it gets very close.
- Manual testing commands for immediate spawning and cleanup.
- A GitHub Actions build that validates the packs and packages an importable `.mcaddon`.

## Build
Every push to `main` starts the **Build The Imitator - Bedrock** workflow. You can also start it manually from the Actions tab.

Download the artifact named **The-Imitator-Bedrock**. It contains `The-Imitator-Bedrock.mcaddon`.

## Install
1. Download `The-Imitator-Bedrock.mcaddon` from the workflow artifact.
2. Open the file on your device and choose Minecraft to import it.
3. Create a test world. Enable both **The Imitator BP** and **The Imitator RP** in the world’s pack settings.
4. Enable cheats for the test commands. The automatic director does not require commands once the packs are active.
5. Enter the world. The first automatic sighting is scheduled roughly one minute after the player joins.

## Test commands
With cheats enabled, use these commands in the world:

- `/scriptevent eouser:help` — show the available commands.
- `/scriptevent eouser:spawn` — request an immediate sighting behind the player.
- `/scriptevent eouser:clear` — remove The Imitator from the loaded dimensions.
- `/scriptevent eouser:pause` — pause automatic sightings.
- `/scriptevent eouser:resume` — resume automatic sightings.
- `/scriptevent eouser:reset` — clear the creature and schedule a new early sighting.

## Compatibility
The behavior pack uses stable `@minecraft/server` 1.17.0 and declares Minecraft Bedrock 1.21.60 as its minimum engine version. Microsoft’s Script API versioning table maps this module to Bedrock 1.21.60. Newer versions may continue to support it, but the exact release/device still needs an in-game test.

## Current limitation
The creature uses an original, fixed humanoid skin. The add-on does not currently copy a player's actual custom Marketplace or uploaded skin onto the creature. The supported stable Script API used here does not provide a simple public skin-texture getter/setter workflow for arbitrary custom entities.

## Project
Created by **EoUser**.
