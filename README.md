# The Imitator — Minecraft Bedrock

An original horror add-on for Minecraft Bedrock Edition by EoUser.

## What is included
- Behavior Pack with a custom hostile entity and Script API director.
- Resource Pack with a custom humanoid model and idle animation.
- GitHub Actions workflow that validates JSON and packages an importable `.mcaddon`.

## First playable prototype
The Imitator waits before appearing, then spawns behind the player at a distance. It watches, approaches and attacks using Bedrock entity AI. The add-on is intentionally built as a suspense experience: no gore, with eerie ambience and unexpected sightings.

## Build
Push to `main` or run the **Build Bedrock Add-on** workflow manually. Download the `The-Imitator-Bedrock` artifact and open the `.mcaddon` file with Minecraft.

## Install
1. Import the generated `.mcaddon` into Minecraft Bedrock.
2. Create or edit a world and activate **The Imitator BP** under Behavior Packs.
3. Activate **The Imitator RP** under Resource Packs if it is not enabled automatically.
4. Make sure cheats are enabled for the prototype's scripted events.
5. Enter the world and survive. The entity may take a little while to appear.

## Compatibility
Initial target: Minecraft Bedrock 1.21.0 or newer, using the stable `@minecraft/server` 1.17.0 API dependency. Actual compatibility must be verified in the target Bedrock version and device.

## Project identity
Created by EoUser — Brazilian project.
