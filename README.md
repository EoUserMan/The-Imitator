# AMONG US: THE UNKNOWN

A host-only psychological-horror mod concept for Among Us, built around a solo session powered by the OnePlayer foundation.

> **Current status:** initial C# scaffold committed. The OnePlayer solo-start/end-check logic and a log-only horror phase prototype are present. The visual entity, pathfinding, disguise/reveal animation, audio, jumpscare assets, and Android testing are not implemented yet.

## Core concept

The host starts a solo match using the OnePlayer base. At first, an unfamiliar crewmate appears with the exact appearance of the host. It behaves like a harmless duplicate. When the encounter escalates, the copy reveals its real form: a distorted Fortegreen crewmate with no hat, pet, skin, or accessories. Its in-game name is shown as `???`.

The entity is known in the project as **The Imitator**.

The experience combines psychological horror, environmental unease, and chase sequences. Horror events are local to the host's screen; the mod must not alter other players or affect public multiplayer sessions.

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

The first sign was not a monster. It was a duplicate.

During a routine solo systems check, the ship began receiving a signal from an unlisted source. The signal contained fragments of the host's movement data: small details, repeated with near-perfect accuracy. At first, the ship treated it as a harmless echo.

Then the echo began appearing on the cameras.

It wore the host's exact colors and accessories. It stood in rooms the host had already left. Whenever the host approached, the figure disappeared, leaving the ship's systems to report that nobody had been there.

The crew records contained no entry for a second player. The ship's systems insisted the host was alone.

On a later encounter, the copy stopped imitating. Its familiar appearance broke into shifting, corrupted colors. The figure was now Fortegreen, stripped of every accessory. Its name field contained only three question marks:

`???`

The ship could not identify it. The signal had no registered sender, no player ID, and no valid origin. The only label that remained in the corrupted diagnostic log was:

**THE IMITATOR**

The signal still returns. It watches first. Then it follows.

No one knows whether it is copying the host, learning from the host, or trying to replace the empty space where the host should be.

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
- [ ] Add settings and test on the target Among Us/Android version.

## Build requirement\n\nThe GitHub Actions workflow expects the OnePlayer reference archive at the repository root as `OnePlayer-refs.zip`, containing `refs/runtime/*.dll` and `refs/interop/*.dll`. The workflow cannot compile until that archive is added.\n\n## Credits

Project by **EoUser**.

Brazilian project. Android / PC support is a goal; platform support depends on the available game and mod-loader APIs.
