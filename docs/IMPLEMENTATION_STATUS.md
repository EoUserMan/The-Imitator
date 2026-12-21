# Implementation status — 2026-12-21

## Map scope

- The plugin now checks the active map and permits its solo-session behavior only when the map ID resolves to The Skeld (map ID 0).
- The lobby minimum-player override is also gated by the same The Skeld check. If the map ID cannot be read, the check fails closed and the mod does not activate.
- This restriction is implemented in code but still needs in-game confirmation with The Skeld selected and with another map selected.

## Implemented in the current C# prototype

- The Skeld-only activation gate for solo behavior and lobby minimum-player override.
- Mandatory Protocol UNKNOWN campaign controller, separate from the tablet UI.
- Sequential objectives: three routine inspection points, power anomaly, extra movement signature, camera duplicate, corrupted record, signal trace, reveal, and repeatable pursuit.
- Investigation stages require the host to reach the selected room position and press INSPECT TARGET on the tablet. Waiting or opening the tablet does not advance the story.
- Room lookup from the active ship's room collection, with a labeled fallback destination when map room names do not match.
- UNKNOWN DEVICE mission HUD, touch-openable tablet, progress, chapter locks, story log, records, alerts, and screen-edge direction arrow.
- Expanded in-game story text and diagnostic records for each investigation chapter.
- Camera anomaly attempts to copy all enabled child SpriteRenderers from the host, including visible accessory layers when they are children of the player object, and shows a short local Security-feed-style alert panel.
- Disguise encounter copies multiple visible SpriteRenderers and updates their sprites, colors, flips, sorting, and relative positions while the copy is visible.
- Reveal removes the copied layers and keeps a single Fortegreen-tinted body sprite with a ??? name label.
- Local chase movement checks 2D line-of-sight collisions and tests nearby directions to steer around some obstacles.
- The jumpscare only starts when the local entity comes within contact range of the host. It does not kill the host or end the match.
- Original low-volume procedural audio cue, optional jumpscare overlay, adjustable scare duration and visual intensity.
- Temporary objects, camera copy, audio source, campaign state, and encounter state are cleaned up when the solo session ends or the plugin unloads.

## BepInEx configuration

The plugin creates a configuration file under its BepInEx config folder. The following settings are available under the Horror section:

- EnableJumpscare — enables/disables the local screen overlay.
- EnableAudio — enables/disables the original low-volume sound cue.
- ChaseSpeed — local movement speed (recommended 1.0–4.0).
- ScareDuration — overlay duration in seconds.
- VisualIntensity — overlay tint opacity.

## Still incomplete or requiring in-game validation

- The copy clones available child SpriteRenderers. If a hat, pet, skin, or accessory is rendered by a separate object outside the player's child hierarchy, it may not be copied.
- The true form is a tinted version of the host's main body sprite, not a custom Fortegreen model or bespoke animation.
- Collision probing is local obstacle avoidance, not a complete map navigation/pathfinding graph. Some map layouts may still block the entity.
- Objectives use room-center proximity plus the tablet's explicit inspection button. Real task-console activation hooks have not been identified or validated against the target game assemblies.
- The arrow points directly toward a room center; it does not draw a route through corridors.
- The camera event creates a local duplicate at the target position and a separate feed-style alert panel; it is not yet integrated into the actual Security camera monitor UI or camera switching system.
- The procedural audio cue is a simple original tone, not a complete sound design or voice effect.
- Android landscape layout, touch hitboxes, BepInEx IL2CPP object creation, audio playback, collision behavior, and all gameplay timing still require testing inside the target Among Us build.
- GitHub Actions success proves that the DLL compiles against the supplied reference archive. It does not prove runtime compatibility or that every visual behaves correctly in the game.

## Build artifact

The newest successful GitHub Actions run is linked from the project README. Download TheUnknown-DLL from its Artifacts section. It is a plugin DLL, not an APK.
