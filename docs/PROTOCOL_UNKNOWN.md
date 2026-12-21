# PROTOCOL UNKNOWN — Campaign and Objective Flow

This document defines the mandatory story progression for **AMONG US: THE UNKNOWN**. The player should not reach the chase by waiting or wandering: each chapter is unlocked by completing the current investigation objective.

## Campaign rules

- The campaign runs only in a started solo session hosted by the local player.
- OnePlayer remains responsible for allowing the solo match to start.
- Objectives are sequential. The next objective is not activated until the current one is completed.
- The objective tracker must always show one clear destination and one short instruction.
- Use existing map rooms and consoles where possible. Do not invent inaccessible rooms or require unavailable game assets.
- Horror presentation is local to the host. Do not send messages, movement, damage, sabotage, or state changes to other players.
- Leaving the match, ending the match, or unloading the plugin cancels the campaign and clears temporary effects.
- The campaign must not kill the player or end the match. The chase contact only triggers a local jumpscare and resets the encounter.
- Keep visual flashes brief and provide a setting to reduce or disable intense visual and audio effects.

## Campaign chapters

### Chapter 0 — Routine inspection
**Goal:** establish that this is an ordinary solo session.

1. Start the solo match.
2. Show the normal task list and a neutral objective: **Complete the ship inspection**.
3. Require the player to visit three inspection points selected from rooms available on the current map.
4. After the third point, briefly flicker the lights and show: **INSPECTION COMPLETE**.

**Story beat:** nothing openly supernatural happens yet. The player learns the objective system.

### Chapter 1 — Restore the power
**Objective:** **Investigate the power fluctuation**.

1. Direct the player to Electrical (or the map's equivalent power room).
2. Require interaction with the relevant available console or a simple proximity check if no suitable console interaction can be safely hooked.
3. On completion, briefly dim the local screen and restore it.
4. Add a diagnostic entry: **POWER EVENT: SOURCE UNKNOWN**.

**Story beat:** the ship has registered an unexplained power event.

### Chapter 2 — Check the extra signal
**Objective:** **Verify the additional movement reading**.

1. Direct the player to Admin (or a map-appropriate monitoring room).
2. Present a short-lived reading that suggests one extra movement signature.
3. Require the player to inspect the room's relevant console or area.
4. Clear the reading when the player reaches the objective.
5. Show: **PLAYER COUNT: 1** followed by **MOVEMENT SIGNATURES: 2**.

**Story beat:** the ship's records contradict what the player just saw.

### Chapter 3 — Review the camera feed
**Objective:** **Find the source of the camera anomaly**.

1. Direct the player to Security (or the map's camera room).
2. When the player opens or reaches the camera station, show a brief local camera anomaly.
3. Display a disguised duplicate matching the host's current appearance in one feed.
4. The duplicate disappears when the player leaves the feed or after the short event window.
5. Record: **VISUAL MATCH: 100%**.

**Story beat:** the second presence looks exactly like the host.

### Chapter 4 — Recover the corrupted record
**Objective:** **Recover the damaged communication log**.

1. Direct the player to Communications (or the map's equivalent communications room).
2. Require interaction with the available console or a proximity-based inspection.
3. Reveal fragments in order:
   - **UNREGISTERED ACTIVITY**
   - **PATTERN MATCH: IN PROGRESS**
   - **SUBJECT COPIED**
4. After the final fragment, briefly interrupt the ambient audio and restore it.

**Story beat:** the anomaly is learning the host's behavior.

### Chapter 5 — Trace the signal
**Objective:** **Trace the signal to its last known location**.

1. Direct the player to a final investigation point chosen from rooms available on the current map.
2. On arrival, show the disguised copy at a distance.
3. The copy must remain non-hostile during this chapter.
4. Allow the player to approach a marked investigation point.
5. At the investigation point, lock the campaign into the reveal sequence; do not start the chase yet.

**Story beat:** the player has followed the evidence to the entity.

### Chapter 6 — The face beneath the disguise
**Objective:** **Identify the unknown crewmate**.

1. Show the duplicate with the host's current appearance.
2. Play a short visual corruption transition.
3. Replace its appearance with the true form: distorted Fortegreen, no hat, pet, skin, or accessories.
4. Display its name as **???**.
5. Show the diagnostic label: **ENTITY DESIGNATION: THE IMITATOR**.
6. Give the player a short, readable pause before the chase begins.

**Story beat:** the imitation is no longer pretending to be the host.

### Chapter 7 — The pursuit
**Objective:** **Get away from The Imitator**.

1. Start the chase only after all prior objectives and the reveal are complete.
2. Use a controlled chase duration and clear feedback; do not trap the player in an unavoidable loop.
3. If the entity reaches the host, play a brief local jumpscare.
4. Do not kill the host, end the match, or alter another player's state.
5. After the scare, remove the entity, wait through a cooldown, then restart the encounter from a later stalking beat.

**Story beat:** the session continues, but the entity can repeat what it learned.


## UNKNOWN DEVICE mission tablet

The campaign is guided by an in-game tablet named **UNKNOWN DEVICE**. The tablet is the player's mission control and must be available on the host's HUD during the solo campaign.

- Show the active chapter, exact mission, short instruction, destination room, and objective progress.
- Provide a Guidance page with a room name and, only when supported by verified map APIs, a directional/map marker.
- Provide a Campaign page showing completed, active, and locked chapters.
- Provide a Records page that unlocks evidence only after the corresponding story event.
- Provide brief Alerts when objectives or story events change.
- During pursuit, switch to a minimal **ESCAPE THE IMITATOR** display.
- Opening or closing the tablet never advances the campaign.
- The tablet reads campaign state; it must not own or modify objective progression.
- If the player enters the wrong room or stays inactive, show a reminder without skipping the objective.
- Any temporary route restriction must leave at least one valid route to the current objective.
- Use large touch targets, readable high-contrast text, and an Android-friendly responsive layout.

Detailed UI behavior and implementation constraints are in [docs/UNKNOWN_DEVICE_TABLET.md](UNKNOWN_DEVICE_TABLET.md).

## Current implementation

The current prototype has a campaign controller separate from the tablet. The first six investigation stages require the host to reach the selected room position and press **INSPECT TARGET** on the tablet. The campaign writes story text and evidence records as each stage completes. The camera chapter briefly creates a local duplicate sprite; the final trace starts a local disguise/reveal/chase loop and a non-lethal scare overlay.

This remains a prototype. It uses room-center proximity rather than the game's actual console/task interactions, and the duplicate copies only the host's visible sprite/tint rather than complete cosmetics. See [IMPLEMENTATION_STATUS.md](IMPLEMENTATION_STATUS.md) for the full verified/unfinished list.

## Objective tracker states

Use a small state machine separate from the existing encounter/chase state:

- CampaignInactive
- RoutineInspection
- RestorePower
- CheckSignal
- ReviewCameras
- RecoverRecord
- TraceSignal
- Reveal
- Chase
- Cooldown
- Completed

Each objective should expose:
- a stable objective ID;
- localized display title and instruction;
- destination room or console identifier;
- completion condition;
- one-shot completion callback;
- next objective ID.

Do not advance an objective merely because time passed. Time may control a temporary scare, but progression must depend on the player reaching or interacting with the required investigation point.

## Implementation notes

The current plugin is only a log-driven prototype. Before wiring objectives to Among Us APIs, inspect the exact game assemblies and reference ZIP and verify the correct room, console, task, and camera APIs for the target game version. Prefer narrow Harmony patches and existing game interactions over reflection-based guesses. If an interaction cannot be identified safely, use a map-room proximity objective and clearly log that fallback.

Keep campaign progression and entity encounter logic separate:
- campaign progression decides **when** the story advances;
- encounter logic decides **how** The Imitator appears, follows, scares, and resets.

## Acceptance checklist

- [x] A fresh solo session starts at Routine inspection and the UNKNOWN DEVICE tablet displays the first mission in the current prototype.
- [x] The tablet shows the active objective, destination, instruction, progress, story log, and campaign status in the current prototype.
- [ ] The tablet's guidance never skips or independently completes an objective.
- [x] The player cannot skip investigation objectives by waiting; each requires an explicit tablet inspection action.
- [ ] Each objective points to a valid room on the selected map.
- [x] The camera chapter attempts a brief host-sprite duplicate locally (complete cosmetics are not copied).
- [x] The record chapter reveals the three diagnostic fragments in order.
- [x] The local true-form tint/reveal starts only after Trace signal is completed.
- [x] The local chase starts after the reveal sequence.
- [x] The local jumpscare does not kill the host or end the match.
- [x] The local encounter repeats after cooldown.
- [ ] Leaving the match or unloading the plugin clears campaign state and temporary effects.
- [ ] No event affects other players or public multiplayer sessions.
