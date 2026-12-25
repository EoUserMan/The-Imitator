# Development and testing

## Architecture
- `bedrock/The-Imitator-BP`: entity behavior, stable Script API, and horror director.
- `bedrock/The-Imitator-RP`: entity model, custom texture, animation controller, animations, and localized name.
- `tools/validate_and_package.py`: validates JSON and pack cross-references, then packages two .mcpack files inside the final .mcaddon.
- `.github/workflows/build.yml`: checks JavaScript syntax and uploads the packaged artifact.

## Gameplay loop
1. When a player joins, the director schedules a first sighting after about 60 seconds.
2. It searches for a safe surface location behind the player within loaded chunks.
3. The creature appears in its watching state and remains almost still.
4. After a short delay, or when a player gets close, the script activates its Bedrock AI.
5. The active entity selects a nearby player and uses native navigation and melee behavior.
6. The director manages proximity audio, a brief Darkness effect, cleanup, and future sightings.

## Manual testing
Use `/scriptevent eouser:spawn` to test immediately. Use `/scriptevent eouser:clear` to remove it. If the creature does not appear, check that both packs are active, cheats are enabled for commands, and the world is using a supported Bedrock version.

## Compatibility design
The behavior pack uses the stable Script API module `@minecraft/server` 1.17.0. It does not require Beta APIs or the Beta APIs experiment. The declared minimum engine version is 1.21.60.

## Known limitations and next upgrades
- Actual player custom-skin copying is not implemented; the creature has its own fixed humanoid skin.
- Custom recorded audio, a full reveal/jumpscare sequence, better path-selection logic, and more world events can be added after the first in-game test.
- GitHub Actions validates syntax, JSON, cross-file references, and archive structure. It cannot run Minecraft Bedrock itself; import and gameplay still require a real Bedrock client.
