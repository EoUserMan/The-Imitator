# The Imitator — Minecraft Bedrock

**A horror add-on by EoUser. Brazilian project.**

The Imitator is an original Minecraft Bedrock horror experience inspired by the creature concept from the original Among Us project. It first appears as a distant Steve-like stranger, watches the player, quietly changes position when unseen, then reveals its corrupted form and hunts.

## Behavior progression

1. **Watching:** The first appearance is 24–32 blocks behind the player. It remains disguised as Steve and does not attack.
2. **Stalking:** After roughly 30–45 seconds, it may quietly reposition behind the player when it is outside the player's view. It stays disguised and may create distant ambient cues.
3. **Pursuit:** Only after the stalking phase (at least about 2 minutes after the sighting) can it reveal its corrupted form and activate its chase AI. Getting close during the first two phases does not trigger the chase.

The timing is randomized so every encounter is not identical. The creature eventually disappears if the encounter runs too long.

## Features in this build
- A custom humanoid model with a Steve-style disguise and a corrupted reveal form.
- A synced entity property switches the appearance only when pursuit starts.
- Idle and walking animations.
- A scripted director that schedules distant sightings and checks safe positions in loaded chunks.
- A hidden shadow-step that only runs when the creature is outside the player's view.
- Behavior Pack AI remains still during watching and stalking, then targets and pursues players.
- Ambient cues during stalking and short Darkness effects only at close range during pursuit.
- Test commands for spawning, checking the current phase, forcing pursuit, pausing, resuming and cleanup.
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
- `/scriptevent eouser:spawn` — request an immediate watching encounter.
- `/scriptevent eouser:status` — show whether the entity is watching, stalking or in pursuit.
- `/scriptevent eouser:pursue` — force the reveal and chase immediately (testing only).
- `/scriptevent eouser:clear` — remove The Imitator from loaded dimensions.
- `/scriptevent eouser:pause` — pause automatic sightings.
- `/scriptevent eouser:resume` — resume automatic sightings.
- `/scriptevent eouser:reset` — clear the creature and schedule a new early sighting.

## Compatibility
The behavior pack uses stable `@minecraft/server` 1.17.0 and declares Minecraft Bedrock 1.21.60 as its minimum engine version. Newer versions may continue to support it, but the exact release/device still needs an in-game test.

## Skin imitation limitation
The disguise is a generic Steve-style skin, not a live copy of the current player's custom skin. The add-on changes from its generic disguise to its corrupted texture using a client-synced entity property.

## Project
Created by **EoUser**.
