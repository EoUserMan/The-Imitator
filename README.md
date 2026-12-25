# The Imitator — Minecraft Bedrock

**A horror add-on by EoUser. Brazilian project.**

The Imitator is an original Minecraft Bedrock horror experience inspired by the creature concept from the original Among Us project. It first appears as a distant Steve-like stranger, watches the player, then reveals its corrupted form and hunts.

## Features in this build
- A custom humanoid model with two original textures: a Steve-style disguise and a corrupted reveal form.
- A synced entity property switches the appearance when the creature awakens.
- Idle and walking animations.
- A scripted director that schedules distant sightings and checks for safe spawn positions in loaded chunks.
- Behavior Pack AI that remains still while watching, then targets and pursues players.
- Creepy ambient cues and short Darkness effects when it gets very close.
- Manual testing commands for immediate spawning, pausing, resuming and cleanup.
- GitHub Actions validation and packaging into an importable `.mcaddon`.

## Build
Every push to `main` starts the **Build The Imitator - Bedrock** workflow. You can also start it manually from the Actions tab.

Download the artifact named **The-Imitator-Bedrock**. It contains `The-Imitator-Bedrock.mcaddon`.

## Install
1. Download the `The-Imitator-Bedrock` artifact from the latest successful workflow.
2. Extract the artifact ZIP and open `The-Imitator-Bedrock.mcaddon` with Minecraft.
3. Create a test world. Enable both **The Imitator BP** and **The Imitator RP** in the world’s pack settings.
4. Enable cheats for the test commands. Automatic sightings work without commands after both packs are active.
5. Enter the world. The first automatic sighting is scheduled roughly one minute after the player joins.

## Test commands
With cheats enabled, use these commands in the world:

- `/scriptevent eouser:help` — show the available commands.
- `/scriptevent eouser:spawn` — request an immediate sighting behind the player.
- `/scriptevent eouser:clear` — remove The Imitator from loaded dimensions.
- `/scriptevent eouser:pause` — pause automatic sightings.
- `/scriptevent eouser:resume` — resume automatic sightings.
- `/scriptevent eouser:reset` — clear the creature and schedule a new early sighting.

## Compatibility
The behavior pack uses stable `@minecraft/server` 1.17.0 and declares Minecraft Bedrock 1.21.60 as its minimum engine version. Microsoft’s Script API versioning table maps this module to Bedrock 1.21.60. Newer versions may continue to support it, but the exact release/device still needs an in-game test.

## Skin imitation limitation
The disguise is a generic Steve-style skin, not a live copy of the current player's custom skin. The add-on changes from its generic disguise to its corrupted texture using a client-synced entity property.

## Project
Created by **EoUser**.
