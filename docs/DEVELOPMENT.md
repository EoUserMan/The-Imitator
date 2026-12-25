# Development notes

## Architecture
- `bedrock/The-Imitator-BP`: entity behavior and JavaScript director.
- `bedrock/The-Imitator-RP`: client entity, geometry, render controller and animation.
- `.github/workflows/build.yml`: JSON validation and .mcaddon packaging.

## Prototype behavior
The script schedules an initial sighting after 75 seconds. It creates at most one Imitator in a dimension near the player's rear-facing direction. The entity then uses native Bedrock target selection, navigation and melee behavior to approach players. If no player remains near it, the script removes it.

## Next development milestones
1. Test import and entity rendering on the target Bedrock release.
2. Replace the temporary vanilla Warden texture with original pixel art.
3. Add proper player-skin mimicry and a controlled reveal phase.
4. Add custom sound assets and more varied world events.
5. Tune spawn timing and pursuit difficulty after in-game testing.

## Important
The first workflow verifies JSON syntax and packages the add-on; it does not replace testing in Minecraft itself. The Script API and entity component support must be checked against the exact Bedrock version used for release.
