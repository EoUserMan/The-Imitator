import { world, system } from "@minecraft/server";

const ENTITY_ID = "eouser:imitator";
const DIMENSION_IDS = ["overworld", "nether", "the_end"];
const TICKS_PER_SECOND = 20;
const FIRST_SIGHTING_SECONDS = 60;
const NEXT_SIGHTING_MIN = 90;
const NEXT_SIGHTING_MAX = 145;
const ENTITY_LIFETIME_SECONDS = 240;
const ENTITY_MAX_DISTANCE = 68;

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

function findSafeSpawn(player) {
  const dimension = player.dimension;
  const view = player.getViewDirection();
  const flatLength = Math.sqrt(view.x * view.x + view.z * view.z) || 1;
  const backX = -view.x / flatLength;
  const backZ = -view.z / flatLength;
  const sideX = -backZ;
  const sideZ = backX;
  const distance = randomInt(14, 20);
  const offsets = [0, 4, -4, 7, -7];
  const baseY = Math.floor(player.location.y);

  for (const offset of offsets) {
    const x = Math.floor(player.location.x + backX * distance + sideX * offset);
    const z = Math.floor(player.location.z + backZ * distance + sideZ * offset);

    if (!dimension.isChunkLoaded({ x, y: baseY, z })) continue;

    for (let deltaY = 5; deltaY >= -9; deltaY -= 1) {
      const y = baseY + deltaY;
      try {
        const floor = dimension.getBlock({ x, y: y - 1, z });
        const feet = dimension.getBlock({ x, y, z });
        const head = dimension.getBlock({ x, y: y + 1, z });

        if (
          floor &&
          floor.isSolid &&
          !floor.isLiquid &&
          feet &&
          feet.isAir &&
          !feet.isLiquid &&
          head &&
          head.isAir &&
          !head.isLiquid
        ) {
          return { x: x + 0.5, y, z: z + 0.5 };
        }
      } catch {
        // Ignore unloaded or out-of-bounds candidate blocks and try another spot.
      }
    }
  }

  return undefined;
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

function createSighting(player) {
  const dimension = player.dimension;

  try {
    if (dimension.getEntities({ type: ENTITY_ID }).length > 0) {
      return false;
    }

    const spawnAt = findSafeSpawn(player);
    if (!spawnAt) {
      console.warn("[The Imitator] No safe loaded spawn position was found.");
      return false;
    }

    const entity = dimension.spawnEntity(ENTITY_ID, spawnAt);
    entity.nameTag = "Steve";
    entity.addTag("eouser_imitator");
    entity.addTag("eouser_watching");

    entityStates.set(entity.id, {
      bornAt: elapsedSeconds,
      awakenAt: elapsedSeconds + 9,
      nextWhisperAt: elapsedSeconds + 18,
      nextScareAt: elapsedSeconds + 24,
      awakened: false
    });

    playPlayerCue(player, "ambient.cave", spawnAt, 0.55, 0.65);
    return true;
  } catch (error) {
    console.warn("[The Imitator] Spawn failed: " + error);
    return false;
  }
}

function awaken(entity, state, player) {
  if (state.awakened) return;

  try {
    entity.triggerEvent("eouser:awaken");
    entity.nameTag = "";
    entity.removeTag("eouser_watching");
    entity.addTag("eouser_awake");
    state.awakened = true;
    playPlayerCue(player, "mob.warden.heartbeat", entity.location, 0.65, 0.65);
  } catch (error) {
    console.warn("[The Imitator] Could not awaken entity: " + error);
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
          entity.nameTag = "Steve";
          state = {
            bornAt: elapsedSeconds,
            awakenAt: elapsedSeconds + 7,
            nextWhisperAt: elapsedSeconds + 18,
            nextScareAt: elapsedSeconds + 22,
            awakened: entity.hasTag("eouser_awake")
          };
          entityStates.set(entity.id, state);
        }

        const player = findNearestPlayer(dimension, entity);
        if (!player || elapsedSeconds - state.bornAt > ENTITY_LIFETIME_SECONDS) {
          entity.remove();
          entityStates.delete(entity.id);
          continue;
        }

        const distance = Math.sqrt(distanceSquared(entity.location, player.location));

        if (!state.awakened && (elapsedSeconds >= state.awakenAt || distance < 12)) {
          awaken(entity, state, player);
        }

        if (distance < 24 && elapsedSeconds >= state.nextWhisperAt) {
          playPlayerCue(player, "ambient.cave", entity.location, 0.45, 0.7);
          state.nextWhisperAt = elapsedSeconds + randomInt(24, 38);
        }

        if (distance < 5 && elapsedSeconds >= state.nextScareAt) {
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

system.afterEvents.scriptEventReceive.subscribe((event) => {
  if (!event.id.startsWith("eouser:")) return;

  const player = getCommandPlayer(event);
  if (!player) return;

  switch (event.id) {
    case "eouser:help":
      player.sendMessage("§cThe Imitator §7— comandos:");
      player.sendMessage("§f/scriptevent eouser:spawn §7— aparição imediata");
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
          : "§cNão foi possível criar uma aparição. Verifique se já existe uma entidade ou tente em uma área carregada."
      );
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
