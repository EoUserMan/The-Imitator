# AMONG US: THE UNKNOWN

A host-only psychological-horror mod for Among Us, scoped to solo sessions on The Skeld and built around the OnePlayer foundation.

> **Map scope:** The mod is designed to activate only on **The Skeld**. On other maps, the solo campaign, tablet, and Imitator encounter remain inactive.
>
> **Current status:** the mandatory Protocol UNKNOWN campaign, touch-driven UNKNOWN DEVICE tablet, room guidance, local duplicate-sprite event, and an initial local Imitator disguise/reveal/chase/jumpscare loop are implemented as prototypes. GitHub Actions successfully compiles the plugin DLL. The project has **not** yet been tested inside Among Us on Android; full cosmetics, map-aware pathfinding, real console hooks, custom audio, and final scare assets remain unfinished. See [docs/IMPLEMENTATION_STATUS.md](docs/IMPLEMENTATION_STATUS.md).

## Core concept

The host starts a solo match using the OnePlayer base. At first, an unfamiliar crewmate appears with the exact appearance of the host. It behaves like a harmless duplicate. When the encounter escalates, the copy reveals its real form: a distorted Fortegreen crewmate with no hat, pet, skin, or accessories. Its in-game name is shown as `???`.

The entity is known in the project as **The Imitator**.

The experience combines psychological horror, environmental unease, and chase sequences. Horror events are local to the host's screen; the mod must not alter other players or affect public multiplayer sessions.

## Campaign progression — Protocol UNKNOWN

The story now has a mandatory objective-based campaign before the first chase. The player must investigate the ship in sequence: routine inspection, power fluctuation, extra movement signal, camera anomaly, corrupted communications record, signal tracing, true-form reveal, and only then the pursuit. Waiting alone cannot skip objectives.

The full chapter flow, objective states, fallback rules for map interactions, and acceptance checklist are documented in [docs/PROTOCOL_UNKNOWN.md](docs/PROTOCOL_UNKNOWN.md). The **UNKNOWN DEVICE** tablet displays the current mission, destination, progress, story log, campaign chapters, and unlocked ship records. Its UI specification is in [docs/UNKNOWN_DEVICE_TABLET.md](docs/UNKNOWN_DEVICE_TABLET.md). Current implementation limits are listed in [docs/IMPLEMENTATION_STATUS.md](docs/IMPLEMENTATION_STATUS.md).

## The Imitator

### Disguise form
- Copies the host's current color and cosmetics.
- Appears briefly when the host is alone.
- Uses subtle behavior differences to make the player question whether it is really a duplicate.

### True form
- Fortegreen body with visibly distorted/corrupted colors.
- No hat, pet, skin, or accessories.
- Normal crewmate silhouette, with visual distortion used to distinguish it.
- Display name: `???`.

### Encounter loop
1. **Unease:** the disguised copy appears at a distance when the host is alone.
2. **Suspicion:** it behaves inconsistently and may vanish when approached.
3. **Reveal:** the disguise changes to the distorted Fortegreen form.
4. **Chase:** The Imitator pursues the host in a controlled, readable sequence.
5. **Jumpscare event:** if it reaches the host, a brief visual/audio scare plays locally.
6. **Reset:** the entity withdraws, a cooldown begins, and a later encounter can start again.

The jumpscare is a fictional game effect only. It does not kill the host, end the match, or modify game state.

## Lore — The Unknown Signal

### Prologue: A ship built for routine

The ship had completed this route dozens of times.

Every system had a purpose. Every corridor had a camera. Every room had a name, every task had a checklist, and every crewmate was supposed to appear in the ship's records. Nothing aboard the vessel was meant to be unexplained.

On this particular trip, the host was alone.

The OnePlayer launch system had started a solo session for a routine systems check. The ship powered up normally: lights, doors, consoles, navigation, and the familiar low hum of the engines. The task list appeared. The cameras reported no faults. The player began moving through the rooms, checking each station one by one.

Then a second movement appeared on a monitor.

It lasted less than a second.

The camera showed the host standing in a corridor. A second crewmate stood several steps behind. It had the same color, the same hat, and the same accessories. It looked exactly like the host.

The host turned around.

The corridor was empty.

The camera feed returned to normal, and the system registered no additional player. There was no second name, no extra ID, and no record of another crewmate joining the session. The ship's computer classified the image as a brief visual error.

The host continued the inspection.

### Chapter 1: The extra crewmate

The duplicate appeared again in another room.

This time, it was not on a camera. It was standing at the far end of the corridor, facing the host. Its appearance was perfect. Even the smallest cosmetic details matched.

It did not wave. It did not approach. It simply stood there.

When the host moved, the duplicate remained still. When the host looked away and looked back, it was gone.

The ship's records still showed one player.

A diagnostic scan found a short burst of unknown data in the camera system. The signal had no recognized source and did not match any registered device. Most of the data was unreadable, but one detail appeared repeatedly: a copy of the host's recent movement pattern.

The ship had not detected another crewmate.

It had detected an imitation.

### Chapter 2: Learning the pattern

Over the next few minutes, the sightings became harder to dismiss.

The duplicate appeared in places the host had just visited. Sometimes it stood near a doorway. Sometimes it could be seen at the edge of a camera feed. It always wore the host's appearance, but its timing was wrong.

It would turn a moment too late.

It would stand still after the host had started walking.

Once, it appeared to repeat a movement the host had made several seconds earlier, as if it were studying a recording instead of sharing the same moment.

The ship's computer continued to insist that the host was alone. No second player had connected. No new identity had been registered. The duplicate did not appear in the task list or player records.

A new line appeared in a damaged diagnostic log:

`UNREGISTERED ACTIVITY — SOURCE UNKNOWN`

Below it, another line appeared and disappeared before it could be saved:

`PATTERN MATCH: IN PROGRESS`

The host tried to return to the main room. The lights flickered once. A nearby monitor briefly displayed the same corridor from a different angle.

The duplicate was there again.

This time, it was closer.

### Chapter 3: The face beneath the disguise

The next sighting was different.

The duplicate stood in the corridor, wearing the host's exact appearance. For a moment, nothing seemed unusual. Then its colors began to break apart.

The familiar outfit vanished from its body. The accessories were gone. Its shape remained that of an ordinary crewmate, but its color had become Fortegreen — distorted by shifting, corrupted shades that moved across its surface like a damaged image.

The name above it did not show the host's username.

It showed:

`???`

The ship tried to identify the figure. The name field returned no valid result. The player ID was missing. The system could not associate it with a connected client, a crew record, or any known entry.

The figure took a step.

The host moved away.

It followed.

The imitation had stopped pretending to be the host. Whatever stood in the corridor had finally revealed the only appearance the ship could not explain.

The diagnostic log saved one final label before the feed failed:

`ENTITY DESIGNATION: THE IMITATOR`

### Chapter 4: The pursuit

The Imitator no longer waited at a distance.

When it appeared in its true form, it began following the host through the ship. At first, its movements were measured. It kept its distance, appearing at the end of corridors and beyond doorways. The host could briefly lose sight of it, but the silence never lasted.

Then the pace changed.

The Imitator began pursuing the host.

The ship's familiar rooms became part of an unfamiliar route. The sound of the engines seemed quieter beneath the approaching footsteps. Lights and visual signals could become unreliable, and the host could no longer be certain whether a glimpse of Fortegreen was a real encounter or another false sighting.

The entity did not need to speak. Its appearance was enough: a distorted Fortegreen crewmate, stripped of every accessory, with the unreadable name `???`.

When it finally reached the host, the ship's display was overwhelmed by a brief burst of corrupted imagery and sound. The encounter ended, but the session did not. The Imitator vanished, leaving the host in the same ship, with the same task list and the same impossible player count.

After a pause, the signal returned.

The pursuit could begin again.

### Chapter 5: The records that should not exist

After the first pursuit, the host checked the ship's records.

The session summary showed one player from beginning to end. No extra crewmate had joined. No player had disconnected. No emergency event had been recorded. The ship's systems showed no evidence that anything unusual had happened.

But the diagnostic log was different.

Several entries had been added. Their timestamps did not line up with the session clock. Some described camera activity in rooms the host had never entered. Others contained fragments of movement data that belonged to the host.

One entry was repeated many times:

`SUBJECT OBSERVED`

Another appeared beneath it:

`SUBJECT COPIED`

The last entry contained only three question marks.

The host attempted to erase the log. The system accepted the command, paused, and then displayed a confirmation message:

`NO RECORDS FOUND`

For a moment, the screen was clear.

Then a new line appeared:

`YOU ARE NOT THE ONLY ONE IN THIS SESSION`

The message vanished before the host could capture it.

### Chapter 6: The meaning of the name

The name **The Imitator** was not found in the ship's database. It was assigned after the corrupted diagnostic log was recovered.

Nobody knows whether the entity is a creature, a signal, a copy created by the ship, or something that learned how to imitate a crewmate by observing one. Its first appearance suggests that it studies the host before revealing itself. Its repeated behavior suggests that each encounter teaches it something new.

The Fortegreen form may not be its original body. It may simply be the first shape the ship's systems could display after the disguise failed.

Even the question marks above its head remain unexplained. They could mean the ship cannot identify it. They could mean the entity has no name. Or they could be the only part of its identity that it allows the host to see.

The ship has no answer.

The host is still alone according to every official record.

And somewhere beyond the cameras, something is still learning how to look like them.

### Epilogue: Session still active

The next solo session begins normally.

The ship powers up. The task list appears. The cameras show empty corridors. The player count remains exactly what it should be.

For several minutes, nothing happens.

Then, on a monitor, the host sees a familiar crewmate standing in the distance.

Same color.

Same hat.

Same accessories.

Same appearance.

The figure does not move.

A quiet diagnostic message appears:

`UNKNOWN SIGNAL DETECTED`

The host turns toward the corridor.

It is empty.

The monitor goes dark.

A final line appears:

**IT REMEMBERS YOUR SHAPE.**

The session continues.

## Design rules

- Solo start is provided through the OnePlayer foundation.
- Horror presentation and entity events are host-local.
- No attacks, kills, sabotage, or changes to other players.
- No network messages or gameplay effects should be sent to unrelated players.
- Cancel active events cleanly when the match ends, the player leaves, or the mod is disabled.
- Prevent overlapping chase and jumpscare states.
- Include configurable event frequency and a way to disable intense visual/audio effects.

## Planned implementation

- [x] Reuse the OnePlayer solo-start and solo end-check logic in the plugin scaffold.
- [x] Add the initial BepInEx IL2CPP project and GitHub Actions workflow.
- [x] Add solo-session detection and basic lifecycle cleanup.
- [ ] Validate the project against the exact OnePlayer reference ZIP and current game assemblies.
- [ ] Implement the disguised host-copy appearance.
- [ ] Implement the distorted Fortegreen true form and `???` name.
- [x] Add a log-only prototype of the stalking/reveal/chase/jumpscare/cooldown state sequence.
- [ ] Connect the state sequence to actual in-game entity visuals and movement.
- [ ] Implement a brief local jumpscare and cooldown/restart loop.
- [ ] Add original sound and visual assets.
- [x] Add the first UNKNOWN DEVICE tablet UI, mission HUD, and map-room direction arrow prototype.
- [ ] Validate tablet rendering, touch input, room lookup, and navigation in the target Android game build.
- [ ] Add settings and test on the target Among Us/Android version.

## Latest build

**Build successful — latest campaign/entity prototype**

The current plugin DLL compiled successfully with GitHub Actions on the implementation commit. Open the [successful build run](https://github.com/EoUserMan/The-Imitator/actions/runs/50861844666), expand **Artifacts**, and download **TheUnknown-DLL**. This is a BepInEx plugin DLL, not an APK. Android in-game testing is still required.

## Build requirement\n\nThe GitHub Actions workflow expects the OnePlayer reference archive at the repository root as `OnePlayer-refs.zip`, containing `refs/runtime/*.dll` and `refs/interop/*.dll`. The workflow cannot compile until that archive is added.\n\n## Credits

Project by **EoUser**.

Brazilian project. Android / PC support is a goal; platform support depends on the available game and mod-loader APIs.
