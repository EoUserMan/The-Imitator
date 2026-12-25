# The Imitator — Minecraft Java Edition

**A horror mod by EoUser. Brazilian project.**

The active project is now a **Java Edition Fabric mod** for Minecraft **26.3**. The previous Bedrock add-on sources remain in the `bedrock/` folder as an archive and are no longer part of the active build.

## Horror progression

1. **First sighting:** about 60 seconds after entering the world, the Imitator can appear behind the player.
2. **Watching:** it stays still and keeps the name `Steve` for 30–45 seconds.
3. **Stalking:** it can silently reposition when the player is not looking at it. Distant cave ambience may play.
4. **Pursuit:** after a further 95–125 seconds, it reveals itself and activates its zombie AI when the player is within range.

At the first appearance, the Overworld changes to night, the weather is cleared, and a visual-only lightning bolt strikes at a random nearby location away from the player. This effect does not intentionally damage the player or set blocks on fire.

The timing is randomized. Encounters end after five minutes.

## Commands

- `/imitator spawn` — spawn an immediate watching encounter.
- `/imitator status` — show the current phase.
- `/imitator pursue` — force the reveal and chase for testing.
- `/imitator clear` — remove your active encounter.
- `/imitator pause` — pause your automatic sightings.
- `/imitator resume` — resume automatic sightings.
- `/imitator reset` — clear your encounter and schedule a new sighting soon.

Commands require cheats/operator permission in single-player or on a server.

## Build

The active Java project uses:
- Minecraft Java Edition 26.3
- Java 25
- Fabric Loader 0.20.1
- Fabric API 0.170.0+26.3
- Gradle 9.6.0 and Fabric Loom 1.17

Pushes to `main` start **Build The Imitator - Java Fabric**. Download the artifact named **The-Imitator-Fabric-Java**; it contains the compiled mod JAR.

## Install

Install the matching Fabric Loader and Fabric API for Minecraft 26.3, then put the JAR in the instance's `mods` folder. Back up worlds before testing mods.

## Horizon Android compatibility

**This Fabric JAR does not run in the current Horizon Android client.** Horizon's own documentation says it does not include the Java runtime required by Fabric/NeoForge JAR mods. Horizon supports its own `.hmod` formats instead. This repository's Java/Fabric build is for a standard Minecraft Java + Fabric environment, not Horizon Android.

Sources:
- [Horizon mod installation documentation](https://github.com/MocLG/horizon-android/blob/main/docs/modding/src/start/installing.md)
- [Fabric 26.3 release guidance](https://fabricmc.net/2026/09/15/263.html)

## Current visual limitation

The first Java prototype currently uses a vanilla Zombie entity with the visible name `Steve` while it watches. Its AI is held still during the watching/stalking phases and activated for pursuit. A true player-model disguise and custom corrupted model/texture still need a dedicated renderer and assets; the current prototype does not copy the player's custom skin.

## Project

Created by **EoUser**.
