# Implementation status — 2026-12-21

## Implemented in the current C# build

- Mandatory Protocol UNKNOWN campaign state, separate from the tablet UI.
- Six investigation objectives in sequence: three inspection points, power event, extra movement signal, camera anomaly, corrupted record, and signal tracing.
- Objectives require the host to reach the selected map-room position and press **INSPECT TARGET** on the tablet. Merely waiting or opening the tablet does not advance the campaign.
- Room destination lookup from the active ship's room collection, with a visible map-fallback label when the expected room name is unavailable.
- Tablet mission HUD, touch-openable UNKNOWN DEVICE panel, progress, campaign locks, story log, unlocked ship records, alerts, and screen-edge direction arrow.
- A temporary local duplicate sprite during the camera-anomaly chapter.
- A local host-sprite silhouette for the Imitator encounter, a Fortegreen-inspired color reveal, a local pursuit that follows the host, a local jumpscare overlay, and a cooldown/repeat cycle.
- The jumpscare does not kill the host or end the match. The entity is a separate local visual object, not a networked PlayerControl.
- Cleanup of temporary visuals and campaign state when the solo session ends or the plugin unloads.

## Important limitations — not yet verified in the game

- The duplicate currently copies the host's visible sprite and tint only. It does **not** clone the complete outfit, hat, pet, skin, or accessories.
- The map's room-center positions are used as objective locations. Actual console/task interactions have not been hooked yet; the tablet's explicit inspection action is the current fallback.
- Map-room identifiers vary between Among Us maps and game versions. The fallback keeps an objective reachable but may guide to a generic room.
- The reveal uses a Fortegreen-inspired tint and scale distortion, not a custom animated model.
- The chase is a local sprite movement prototype. It has not been validated against walls, vents, doors, collisions, or map-specific pathfinding.
- The scare is a local screen overlay. Custom audio, camera-feed UI integration, a full jumpscare animation, and the final visual assets are not included.
- The UI and touch hitboxes have compiled, but Android landscape rendering and interaction still need in-game testing.
- GitHub Actions compiled the DLL successfully. This proves C# compilation against the supplied reference archive; it does not prove the mod loads or behaves correctly in Among Us.

## Build artifact

The successful GitHub Actions run is linked from the project README. Download the `TheUnknown-DLL` artifact from that run. The artifact is a plugin DLL, not an APK.
