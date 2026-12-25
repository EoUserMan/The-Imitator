import { world, system } from "@minecraft/server";

const ENTITY_ID = "eouser:imitator";
const DIMENSION_IDS = ["overworld", "nether", "the_end"];
const TICKS_PER_SECOND = 20;

const FIRST_SIGHTING_SECONDS = 60;
const NEXT_SIGHTING_MIN = 100;
const NEXT_SIGHTING_MAX = 155;
const ENTITY_LIFETIME_SECONDS = 300;
const ENTITY_MAX_DISTANCE = 68;

const WATCHING_MIN_SECONDS = 30;
const WATCHING_MAX_SECONDS = 45;
const STALKING_MIN_SECONDS = 95;
const STALKING_MAX_SECONDS = 125;
const SHADOW_STEP_MIN_SECONDS = 18;
const SHADOW_STEP_MAX_SECONDS = 28;

const playerTimers = new Map();
const entityStates = new Map();

let elapsedSeconds = 0;
let directorEnabled = true;

function distanceSquared(a, b) {
  const dx = a.x - b.x;
  const dy = a.y - b.y;
  const dz = a.z - b.z;
  return dx * dx + dy * dy + dz * dz;
}

function randomInt(min, max) {
  return Math.floor(Math.random() * (max - min + 1)) + min;
}

function getDimensions() {
  return DIMENSION_IDS.map((id) => {
    try {
      return world.getDimension(id);
    } catch {
      return undefined;
    }
  }).filter(Boolean);
}

function findSafeSpawn(player, minDistance = 12, maxDistance = 24) {
  const dimension = player.dimension;
  const view = player.getViewDirection();
  const flatLength = Math.sqrt(view.x * view.x + view.z * view.z) || 1;
  const backX = -view.x / flatLength;
  const backZ = -view.z / flatLength;
  const sideX = -backZ;
  const sideZ = backX;
  const baseY = Math.floor(player.location.y);

  // Try several distances and side offsets so small hills or vegetation
  // do not make the encounter impossible to spawn.
  const distances = [maxDistance, Math.floor((minDistance + maxDistance) / 2), minDistance, 8, 6];
  const offsets = [0, 3, -3, 6, -6, 9, -9, 12, -12];

  for (const distance of distances) {
    for (const offset of offsets) {
      const x = Math.floor(player.location.x + backX * distance + sideX * offset);
      const z = Math.floor(player.location.z + backZ * distance + sideZ * offset);

      try {
        if (!dimension.isChunkLoaded({ x, y: baseY, z })) continue;

        // Search a wider vertical range to handle uneven terrain.
        for (let deltaY = 8; deltaY >= -16; deltaY -= 1) {
          const y = baseY + deltaY;
          const floor = dimension.getBlock({ x, y: y - 1, z });
          const feet = dimension.getBlock({ x, y, z });
          const head = dimension.getBlock({ x, y: y + 1, z });

          // Tall grass, flowers and other passable plants are not air,
          // but they are safe to spawn through. Only solid/liquid blocks
          // should disqualify the body space.
          if (
            floor &&
            floor.isSolid &&
            !floor.isLiquid &&
            feet &&
            !feet.isSolid &&
            !feet.isLiquid &&
            head &&
            !head.isSolid &&
            !head.isLiquid
          ) {
            return { x: x + 0.5, y, z: z + 0.5 };
          }
        }
      } catch {
        // Ignore unloaded or out-of-bounds candidate blocks and try another spot.
      }
    }
  }

  return undefined;
}

function isPlayerLookingAt(player, entity) {
  const view = player.getViewDirection();
  const toEntity = {
    x: entity.location.x - player.location.x,
    y: entity.location.y + 1 - player.location.y,
    z: entity.location.z - player.location.z
  };
  const length = Math.sqrt(
    toEntity.x * toEntity.x +
    toEntity.y * toEntity.y +
    toEntity.z * toEntity.z
  );

  if (length === 0) return true;

  const dot = (
    view.x * toEntity.x +
    view.y * toEntity.y +
    view.z * toEntity.z
  ) / length;

  return dot > 0.78;
}

function playPlayerCue(player, soundId, location, volume, pitch) {
  try {
    player.playSound(soundId, {
      location,
      volume,
      pitch
    });
  } catch (error) {
    console.warn("[The Imitator] Sound cue failed: " + error);
  }
}

function createEntityState() {
  const watchingEndsAt = elapsedSeconds + randomInt(
    WATCHING_MIN_SECONDS,
    WATCHING_MAX_SECONDS
  );

  return {
    bornAt: elapsedSeconds,
    watchingEndsAt,
    pursuitAt: watchingEndsAt + randomInt(
      STALKING_MIN_SECONDS,
      STALKING_MAX_SECONDS
    ),
    nextShadowStepAt: watchingEndsAt + randomInt(12, 20),
    nextWhisperAt: watchingEndsAt + randomInt(18, 28),
    nextScareAt: elapsedSeconds + 8,
    phase: "watching",
    awakened: false
  };
}

function triggerArrivalAtmosphere(player) {
  const dimension = player.dimension;

  // The scripted night and clear sky are an Overworld-only scene effect.
  if (dimension.id !== "minecraft:overworld" && dimension.id !== "overworld") {
    return;
  }

  try {
    world.setTimeOfDay(18000);
    dimension.setWeather("Clear", 6000);
  } catch (error) {
    console.warn("[The Imitator] Could not set night/clear weather: " + error);
  }

  // Pick a random loaded surface away from the player so the strike is a
  // distant visual cue, not a direct hit on the player.
  for (let attempt = 0; attempt < 12; attempt += 1) {
    const angle = Math.random() * Math.PI * 2;
    const distance = randomInt(16, 30);
    const x = Math.floor(player.location.x + Math.cos(angle) * distance);
    const z = Math.floor(player.location.z + Math.sin(angle) * distance);

    try {
      if (!dimension.isChunkLoaded({ x, y: Math.floor(player.location.y), z })) {
        continue;
      }

      const surface = dimension.getTopmostBlock({ x, z });
      if (!surface || !surface.isSolid || surface.isLiquid) continue;

      const strikeAt = {
        x: x + 0.5,
        y: surface.location.y + 1,
        z: z + 0.5
      };

      dimension.spawnEntity("minecraft:lightning_bolt", strikeAt);
      return;
    } catch (error) {
      console.warn("[The Imitator] Random lightning attempt failed: " + error);
    }
  }

  console.warn("[The Imitator] No loaded surface found for the arrival lightning.");
}

let lastSpawnFailureReason = "unknown";

function createSighting(player) {
  const dimension = player.dimension;

  try {
    if (dimension.getEntities({ type: ENTITY_ID }).length > 0) {
      lastSpawnFailureReason = "already_exists";
      return false;
    }

    const spawnAt = findSafeSpawn(player, 12, 24);
    if (!spawnAt) {
      lastSpawnFailureReason = "no_safe_position";
      console.warn("[The Imitator] No safe loaded spawn position was found.");
      return false;
    }

    const entity = dimension.spawnEntity(ENTITY_ID, spawnAt);
    entity.nameTag = "Steve";
    entity.addTag("eouser_imitator");
    entity.addTag("eouser_watching");
    entityStates.set(entity.id, createEntityState());
    triggerArrivalAtmosphere(player);
    lastSpawnFailureReason = "none";

    // The first appearance is deliberately quiet: no reveal and no chase.
    return true;
  } catch (error) {
    lastSpawnFailureReason = "spawn_error: " + String(error);
    console.warn("[The Imitator] Spawn failed: " + error);
    return false;
  }
}

function startPursuit(entity, state, player) {
  if (state.awakened) return;

  try {
    entity.triggerEvent("eouser:awaken");
    entity.nameTag = "";
    entity.removeTag("eouser_watching");
    entity.removeTag("eouser_stalking");
    entity.addTag("eouser_awake");
    state.awakened = true;
    state.phase = "pursuit";
    playPlayerCue(player, "mob.warden.heartbeat", entity.location, 0.75, 0.65);
  } catch (error) {
    console.warn("[The Imitator] Could not start pursuit: " + error);
  }
}

function tryShadowStep(entity, state, player, distance) {
  if (
    state.phase !== "stalking" ||
    distance < 34 ||
    elapsedSeconds < state.nextShadowStepAt
  ) {
    return;
  }

  // It only changes position while outside the player's view.
  if (isPlayerLookingAt(player, entity)) {
    state.nextShadowStepAt = elapsedSeconds + 3;
    return;
  }

  const nextPosition = findSafeSpawn(player, 24, 30);
  if (!nextPosition) {
    state.nextShadowStepAt = elapsedSeconds + 8;
    return;
  }

  try {
    entity.teleport(nextPosition, {
      facingLocation: player.location,
      checkForBlocks: true
    });
    state.nextShadowStepAt = elapsedSeconds + randomInt(
      SHADOW_STEP_MIN_SECONDS,
      SHADOW_STEP_MAX_SECONDS
    );
  } catch (error) {
    state.nextShadowStepAt = elapsedSeconds + 10;
    console.warn("[The Imitator] Shadow step failed: " + error);
  }
}

function clearEntities() {
  for (const dimension of getDimensions()) {
    try {
      for (const entity of dimension.getEntities({ type: ENTITY_ID })) {
        entity.remove();
        entityStates.delete(entity.id);
      }
    } catch (error) {
      console.warn("[The Imitator] Cleanup failed: " + error);
    }
  }
  entityStates.clear();
}

function findNearestPlayer(dimension, entity) {
  const players = dimension.getPlayers({
    location: entity.location,
    maxDistance: ENTITY_MAX_DISTANCE
  });

  if (players.length === 0) return undefined;

  return players.reduce((nearest, player) => {
    return distanceSquared(entity.location, player.location) <
      distanceSquared(entity.location, nearest.location)
      ? player
      : nearest;
  });
}

function updateEntities() {
  for (const dimension of getDimensions()) {
    let entities = [];
    try {
      entities = dimension.getEntities({ type: ENTITY_ID });
    } catch (error) {
      console.warn("[The Imitator] Could not read entities: " + error);
      continue;
    }

    for (const entity of entities) {
      try {
        let state = entityStates.get(entity.id);
        if (!state) {
          entity.nameTag = entity.hasTag("eouser_awake") ? "" : "Steve";
          state = createEntityState();
          state.awakened = entity.hasTag("eouser_awake");
          state.phase = state.awakened ? "pursuit" : "watching";
          entityStates.set(entity.id, state);
        }

        const player = findNearestPlayer(dimension, entity);
        if (!player || elapsedSeconds - state.bornAt > ENTITY_LIFETIME_SECONDS) {
          entity.remove();
          entityStates.delete(entity.id);
          continue;
        }

        const distance = Math.sqrt(distanceSquared(entity.location, player.location));

        if (!state.awakened) {
          if (elapsedSeconds >= state.watchingEndsAt && state.phase === "watching") {
            state.phase = "stalking";
            entity.removeTag("eouser_watching");
            entity.addTag("eouser_stalking");
          }

          if (state.phase === "stalking") {
            tryShadowStep(entity, state, player, distance);

            if (distance < 27 && elapsedSeconds >= state.nextWhisperAt) {
              playPlayerCue(player, "ambient.cave", entity.location, 0.38, 0.72);
              state.nextWhisperAt = elapsedSeconds + randomInt(24, 38);
            }
          }

          // Proximity alone never starts the chase. The full stalking phase must finish.
          if (elapsedSeconds >= state.pursuitAt && distance <= 48) {
            startPursuit(entity, state, player);
          }
        }

        if (state.awakened && distance < 5 && elapsedSeconds >= state.nextScareAt) {
          try {
            player.addEffect("darkness", 28, { showParticles: false });
          } catch (error) {
            console.warn("[The Imitator] Darkness effect failed: " + error);
          }
          playPlayerCue(player, "mob.warden.heartbeat", entity.location, 0.8, 0.75);
          state.nextScareAt = elapsedSeconds + 9;
        }
      } catch (error) {
        // A removed entity can become invalid between ticks.
        entityStates.delete(entity.id);
        console.warn("[The Imitator] Entity update skipped: " + error);
      }
    }
  }
}

function schedulePlayer(player, delaySeconds) {
  playerTimers.set(player.id, elapsedSeconds + delaySeconds);
}

function handlePlayerTimers() {
  if (!directorEnabled) return;

  for (const player of world.getAllPlayers()) {
    if (!playerTimers.has(player.id)) {
      schedulePlayer(player, FIRST_SIGHTING_SECONDS);
      continue;
    }

    if (elapsedSeconds < playerTimers.get(player.id)) continue;

    const created = createSighting(player);
    schedulePlayer(
      player,
      created ? randomInt(NEXT_SIGHTING_MIN, NEXT_SIGHTING_MAX) : 18
    );
  }
}

function getCommandPlayer(event) {
  if (event.sourceEntity && event.sourceEntity.typeId === "minecraft:player") {
    return event.sourceEntity;
  }
  return world.getAllPlayers()[0];
}

function getActiveEntity() {
  for (const dimension of getDimensions()) {
    try {
      const entities = dimension.getEntities({ type: ENTITY_ID });
      if (entities.length > 0) return entities[0];
    } catch {
      // Continue to the next dimension.
    }
  }
  return undefined;
}

system.afterEvents.scriptEventReceive.subscribe((event) => {
  if (!event.id.startsWith("eouser:")) return;

  const player = getCommandPlayer(event);
  if (!player) return;

  switch (event.id) {
    case "eouser:help":
      player.sendMessage("§cThe Imitator §7— comandos:");
      player.sendMessage("§f/scriptevent eouser:spawn §7— iniciar uma aparição");
      player.sendMessage("§f/scriptevent eouser:status §7— consultar a fase atual");
      player.sendMessage("§f/scriptevent eouser:pursue §7— forçar perseguição (teste)");
      player.sendMessage("§f/scriptevent eouser:clear §7— remover a entidade");
      player.sendMessage("§f/scriptevent eouser:pause §7— pausar aparições automáticas");
      player.sendMessage("§f/scriptevent eouser:resume §7— retomar aparições");
      player.sendMessage("§f/scriptevent eouser:reset §7— reiniciar o evento");
      break;

    case "eouser:spawn": {
      const created = createSighting(player);
      player.sendMessage(
        created
          ? "§8Você sente que não está sozinho..."
          : lastSpawnFailureReason === "already_exists"
            ? "§eJá existe uma aparição ativa neste mundo. Use /scriptevent eouser:clear para removê-la."
            : lastSpawnFailureReason === "no_safe_position"
              ? "§cNão achei um espaço livre por perto. Ande alguns blocos para uma área aberta e tente novamente."
              : "§cFalha ao criar a entidade: " + lastSpawnFailureReason
      );
      break;
    }

    case "eouser:status": {
      const entity = getActiveEntity();
      if (!entity) {
        player.sendMessage("§7Nenhuma aparição ativa.");
        break;
      }
      const state = entityStates.get(entity.id);
      const phase = state ? state.phase : "watching";
      player.sendMessage("§8The Imitator — fase atual: §f" + phase);
      break;
    }

    case "eouser:pursue": {
      const entity = getActiveEntity();
      if (!entity) {
        player.sendMessage("§cNenhuma entidade ativa. Use eouser:spawn primeiro.");
        break;
      }
      const state = entityStates.get(entity.id);
      if (!state) {
        player.sendMessage("§cEstado da entidade ainda não foi inicializado. Tente novamente.");
        break;
      }
      startPursuit(entity, state, player);
      player.sendMessage("§cModo de perseguição ativado para teste.");
      break;
    }

    case "eouser:clear":
      clearEntities();
      player.sendMessage("§aThe Imitator foi removido das dimensões carregadas.");
      break;

    case "eouser:pause":
      directorEnabled = false;
      player.sendMessage("§eAparições automáticas pausadas.");
      break;

    case "eouser:resume":
      directorEnabled = true;
      playerTimers.clear();
      player.sendMessage("§aAparições automáticas retomadas.");
      break;

    case "eouser:reset":
      clearEntities();
      playerTimers.clear();
      schedulePlayer(player, 8);
      directorEnabled = true;
      player.sendMessage("§8O silêncio voltou... por enquanto.");
      break;

    default:
      player.sendMessage("§cComando desconhecido. Use /scriptevent eouser:help");
  }
});

world.afterEvents.playerSpawn.subscribe((event) => {
  if (event.initialSpawn) {
    schedulePlayer(event.player, FIRST_SIGHTING_SECONDS);
  }
});

world.afterEvents.playerLeave.subscribe((event) => {
  playerTimers.delete(event.playerId);
});

system.runTimeout(() => {
  for (const player of world.getAllPlayers()) {
    if (!playerTimers.has(player.id)) {
      schedulePlayer(player, FIRST_SIGHTING_SECONDS);
    }
  }
}, 40);

system.runInterval(() => {
  elapsedSeconds += 1;
  handlePlayerTimers();
  updateEntities();
}, TICKS_PER_SECOND);
