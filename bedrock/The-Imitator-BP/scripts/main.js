import { world, system } from "@minecraft/server";

const TICKS_PER_SECOND = 20;
const FIRST_SIGHTING_SECONDS = 75;
const NEXT_SIGHTING_SECONDS = 110;
const MAX_ACTIVE = 1;

const playerTimers = new Map();
let tick = 0;

function distanceSquared(a, b) {
  const dx = a.x - b.x;
  const dy = a.y - b.y;
  const dz = a.z - b.z;
  return dx * dx + dy * dy + dz * dz;
}

function findSafeSpawn(player) {
  const direction = player.getViewDirection();
  const side = Math.random() < 0.5 ? -1 : 1;
  const distance = 22 + Math.floor(Math.random() * 9);
  const position = {
    x: player.location.x - direction.x * distance + direction.z * side * 4,
    y: player.location.y,
    z: player.location.z - direction.z * distance - direction.x * side * 4
  };

  return {
    x: Math.floor(position.x) + 0.5,
    y: Math.floor(position.y),
    z: Math.floor(position.z) + 0.5
  };
}

function createSighting(player) {
  const dimension = player.dimension;
  const existing = dimension.getEntities({ type: "eouser:imitator" });
  if (existing.length >= MAX_ACTIVE) return false;

  const spawnAt = findSafeSpawn(player);
  try {
    const entity = dimension.spawnEntity("eouser:imitator", spawnAt);
    entity.nameTag = "";
    entity.addTag("eouser_imitator");
    entity.addTag("eouser_stalker");
    player.playSound("ambient.cave", { volume: 0.8, pitch: 0.65 });
    return true;
  } catch (error) {
    console.warn("[The Imitator] Could not create a sighting: " + error);
    return false;
  }
}

world.afterEvents.playerSpawn.subscribe((event) => {
  if (!event.initialSpawn) return;
  playerTimers.set(event.player.id, tick + FIRST_SIGHTING_SECONDS * TICKS_PER_SECOND);
});

world.afterEvents.playerLeave.subscribe((event) => {
  playerTimers.delete(event.playerId);
});

system.runInterval(() => {
  tick += 20;

  for (const player of world.getAllPlayers()) {
    if (!playerTimers.has(player.id)) {
      playerTimers.set(player.id, tick + FIRST_SIGHTING_SECONDS * TICKS_PER_SECOND);
      continue;
    }

    const nextSighting = playerTimers.get(player.id);
    if (tick < nextSighting) continue;

    const created = createSighting(player);
    playerTimers.set(
      player.id,
      tick + (created ? NEXT_SIGHTING_SECONDS : 12) * TICKS_PER_SECOND
    );
  }

  for (const dimensionId of ["overworld", "nether", "the_end"]) {
    try {
      const dimension = world.getDimension(dimensionId);
      for (const entity of dimension.getEntities({ type: "eouser:imitator" })) {
        const nearbyPlayers = dimension.getPlayers({
          location: entity.location,
          maxDistance: 48
        });

        if (nearbyPlayers.length === 0) {
          entity.remove();
          continue;
        }

        const closest = nearbyPlayers.reduce((best, current) =>
          distanceSquared(entity.location, current.location) <
          distanceSquared(entity.location, best.location) ? current : best
        );

        if (distanceSquared(entity.location, closest.location) < 16) {
          closest.playSound("mob.endermen.stare", { volume: 0.7, pitch: 0.7 });
        }
      }
    } catch (error) {
      console.warn("[The Imitator] Dimension update: " + error);
    }
  }
}, TICKS_PER_SECOND);
