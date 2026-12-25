# The Imitator — Horizon Android

A separate Horizon `.hmod` implementation for the modern Rust/WASM-based Horizon Android loader. The original Fabric Java project remains in the repository and is not modified by this port.

## Current Horizon build

- Mod ID: `the_imitator`
- Minecraft: Java 26.3 Horizon build
- Package: `.hmod` (WebAssembly + content resources)
- SDK pin: `8c402229c92778294e2a729623355f8427372a3c`
- Commands: `/imitator spawn`, `status`, `pursue`, `clear`, `pause`, `resume`, `reset`

## Encounter

The automatic encounter waits 30 seconds (600 server ticks), places a silent wandering-trader-based watcher behind the player and labels it Steve, moves the watcher during stalking, then replaces it with the custom Imitator entity. The chase lasts up to five minutes. The first appearance sets midnight and clear weather; a distant flash particle and thunder sound simulate a lightning strike without spawning a damaging lightning entity.

The pursuing Imitator is a zombie-based living entity with increased health and movement speed. Its renderer replaces the vanilla zombie model with a tall, narrow custom silhouette.

## Important visual limitation

The watcher is a silent wandering-trader-based humanoid named Steve. This build does **not** copy the active player's exact skin yet: the pinned public Horizon mod API does not expose the local player's skin texture together with a way to apply that runtime texture to this custom mob renderer. The API gap is tracked upstream in [Horizon issue #15865](https://github.com/horizon-rust/horizon/issues/15865). The revealed Imitator uses the custom renderer and texture.

## Build

GitHub Actions workflow: **Build The Imitator - Horizon WASM**. The build uses the Horizon SDK pinned in `Cargo.toml` and produces `target/horizon-mod/the_imitator.hmod`.

## Install

Copy the generated `the_imitator.hmod` to the Horizon instance's `horizon-mods` folder and restart Horizon. Do not put it in a Fabric `mods` folder.

## Testing

Create a disposable creative world with cheats enabled. Try:

- `/imitator spawn` — immediate watcher.
- `/imitator pursue` — immediate reveal and chase.
- `/imitator status` — current encounter phase.
- `/imitator clear` — remove entities for the player.
- `/imitator pause` and `/imitator resume` — control automatic encounters.
- `/imitator reset` — clear and restart the automatic timer.
