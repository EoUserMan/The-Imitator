# UNKNOWN DEVICE — In-Game Mission Tablet

The tablet is the player's mission control and the primary guide for the mandatory Protocol UNKNOWN campaign. It must be readable on Android and must never require the player to guess the next step.

## Current code status

An initial implementation now exists in `src/UnknownTablet.cs` and is connected to the solo-session HUD lifecycle:

- a persistent on-screen mission card;
- an **UNKNOWN DEVICE** touch target that opens the tablet panel;
- campaign list and unlocked diagnostic records;
- a screen-edge direction arrow aimed at a destination room when that room can be found in the active map data;
- initial room-proximity progress for the first investigation objectives;
- cleanup when the solo session ends or the plugin unloads.

This is an early implementation, not a completed or game-verified feature. The current mission sequence is a prototype; console interaction checks, map-by-map destination validation, reveal/chase integration, and Android in-game testing remain outstanding. If the current map does not expose a matching room destination, the arrow is hidden and the tablet reports that the destination is unavailable rather than pointing to a false location.

## Opening and presentation

- [x] Add an initial tablet touch target to the host's HUD during the solo campaign.
- [x] Tapping it opens a compact, dark sci-fi panel named **UNKNOWN DEVICE**.
- The panel can be closed without losing progress.
- Keep the tablet available throughout investigation chapters, reveal, pursuit, and cooldown, but simplify its content during intense chase moments.
- The interface is local to the host. It must not create networked objects or send game messages.
- Use responsive layout and large touch targets suitable for phone screens.

## Tablet pages

### 1. Current mission
Always show:
- chapter number and chapter title;
- one clear current objective;
- a short instruction describing what action completes it;
- destination room or console;
- progress, such as 1/3 inspection points;
- status: ACTIVE, COMPLETED, or LOCKED.

Example:
**CHAPTER 1 — RESTORE THE POWER**
Mission: Investigate the power fluctuation.
Destination: Electrical.
Instruction: Inspect the power station.
Progress: 0/1.

### 2. Guidance
Show one actionable direction at a time:
- destination room name;
- a simple map marker, arrow, or directional hint when supported by the current map APIs;
- a short fallback instruction if map coordinates or minimap integration are unavailable.

Do not claim to have a live navigation arrow until the game map/player-position APIs have been verified. A room name and instruction are the required fallback.

### 3. Campaign progress
Show all chapters in order. Completed chapters are marked complete; the current chapter is active; future chapters are locked. The player may review locked chapter names, but the tablet must not reveal their objectives or allow them to start early.

### 4. Ship records
Show story evidence as it is discovered, including:
- POWER EVENT: SOURCE UNKNOWN
- PLAYER COUNT: 1
- MOVEMENT SIGNATURES: 2
- VISUAL MATCH: 100%
- UNREGISTERED ACTIVITY
- PATTERN MATCH: IN PROGRESS
- SUBJECT COPIED
- ENTITY DESIGNATION: THE IMITATOR

Records are unlocked by campaign events, not all shown at the beginning.

### 5. Alerts
Show short system messages when the current mission changes or a story event is triggered. Alerts must not obscure essential gameplay for long.

## Guidance and anti-skip rules

- The tablet always points to the active objective only.
- Completing the objective is the only way to unlock the next chapter; opening or closing the tablet never advances progress.
- If the player walks into the wrong room, keep the same mission and show a concise reminder.
- If the player remains inactive, show a gentle reminder on the tablet; do not auto-complete or skip the objective.
- If a route is temporarily blocked by the campaign, always preserve at least one valid route to the active objective. Never create a softlock.
- During a chase, the tablet switches to a minimal **ESCAPE THE IMITATOR** status and must not pause the game.
- After a jumpscare, show the cooldown state and the next available instruction without resetting completed campaign chapters.

## State model

Keep tablet presentation separate from campaign progression. The campaign owns the authoritative objective ID and completion state; the tablet only reads that state and presents it.

Suggested view states:
- Hidden
- Mission
- Guidance
- Progress
- Records
- Alert

Suggested data contract for the UI:
- ObjectiveId
- ChapterTitle
- ObjectiveTitle
- Instruction
- DestinationRoom
- CurrentProgress
- RequiredProgress
- CampaignStatus
- UnlockedRecords

## Accessibility and safety

- Provide a setting to reduce or disable flashes and intense audio.
- Use high-contrast text and touch-friendly controls.
- Do not rely on color alone to distinguish locked, active, and completed chapters.
- The tablet must not interfere with emergency controls, tasks, or normal movement.

## Implementation status

This document is a design and integration specification. The current C# plugin is still a log-driven scaffold; the tablet UI, navigation marker, objective interactions, and campaign state machine are **not implemented yet**. Implement only after verifying the target game's Unity/IL2CPP UI and map APIs against the actual reference archive and game assemblies.
