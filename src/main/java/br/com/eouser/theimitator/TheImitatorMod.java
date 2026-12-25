package br.com.eouser.theimitator;

import com.mojang.brigadier.CommandDispatcher;
import net.fabricmc.api.ModInitializer;
import net.fabricmc.fabric.api.command.v2.CommandRegistrationCallback;
import net.fabricmc.fabric.api.event.lifecycle.v1.ServerTickEvents;
import net.minecraft.commands.CommandDispatcher;
import net.minecraft.commands.CommandSourceStack;
import net.minecraft.commands.Commands;
import net.minecraft.core.BlockPos;
import net.minecraft.network.chat.Component;
import net.minecraft.server.MinecraftServer;
import net.minecraft.server.level.ServerLevel;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.effect.MobEffectInstance;
import net.minecraft.world.effect.MobEffects;
import net.minecraft.world.entity.EntitySpawnReason;
import net.minecraft.world.entity.EntityTypes;
import br.com.eouser.theimitator.entity.ImitatorEntity;
import br.com.eouser.theimitator.entity.ModEntityTypes;
import net.minecraft.world.entity.LightningBolt;
import net.minecraft.world.level.Level;
import net.minecraft.world.level.levelgen.Heightmap;
import net.minecraft.world.phys.Vec3;

import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.Map;
import java.util.Set;
import java.util.UUID;

public final class TheImitatorMod implements ModInitializer {
    private static final String TAG = "eouser_imitator";
    private static final long FIRST_SIGHTING_TICKS = 20L * 60L;
    private static final long ENTITY_LIFETIME_TICKS = 20L * 300L;
    private static final double MAX_TRACK_DISTANCE = 68.0;

    private static final Map<UUID, Encounter> ENCOUNTERS = new HashMap<>();
    private static final Map<UUID, Long> NEXT_AUTOMATIC_SIGHTING = new HashMap<>();
    private static final Set<UUID> PAUSED_PLAYERS = new HashSet<>();

    private static long serverTicks;

    @Override
    public void onInitialize() {
        ModEntityTypes.initialize();
        CommandRegistrationCallback.EVENT.register((dispatcher, registryAccess, environment) ->
                registerCommands(dispatcher));
        ServerTickEvents.END_SERVER_TICK.register(TheImitatorMod::tick);
    }

    private static void registerCommands(CommandDispatcher<CommandSourceStack> dispatcher) {
        dispatcher.register(Commands.literal("imitator")
                .then(Commands.literal("spawn").executes(context -> {
                    ServerPlayer player = context.getSource().getPlayerOrException();
                    boolean spawned = spawn(player);
                    context.getSource().sendSuccess(
                            () -> Component.literal(spawned
                                    ? "§8Você sente que não está sozinho..."
                                    : "§cNão foi possível criar a aparição. Confira se já existe uma criatura ou tente em uma área aberta."),
                            false);
                    return spawned ? 1 : 0;
                }))
                .then(Commands.literal("status").executes(context -> {
                    ServerPlayer player = context.getSource().getPlayerOrException();
                    Encounter encounter = ENCOUNTERS.get(player.getUUID());
                    String phase = encounter == null ? "nenhuma aparição ativa" : encounter.phase;
                    context.getSource().sendSuccess(
                            () -> Component.literal("§8The Imitator — fase: §f" + phase), false);
                    return 1;
                }))
                .then(Commands.literal("pursue").executes(context -> {
                    ServerPlayer player = context.getSource().getPlayerOrException();
                    Encounter encounter = ENCOUNTERS.get(player.getUUID());
                    if (encounter == null) {
                        context.getSource().sendFailure(Component.literal("Nenhuma aparição ativa. Use /imitator spawn."));
                        return 0;
                    }
                    beginPursuit(encounter);
                    context.getSource().sendSuccess(
                            () -> Component.literal("§cPerseguição ativada para teste."), false);
                    return 1;
                }))
                .then(Commands.literal("clear").executes(context -> {
                    ServerPlayer player = context.getSource().getPlayerOrException();
                    clear(player.getUUID());
                    context.getSource().sendSuccess(
                            () -> Component.literal("§aAparição removida."), false);
                    return 1;
                }))
                .then(Commands.literal("pause").executes(context -> {
                    ServerPlayer player = context.getSource().getPlayerOrException();
                    PAUSED_PLAYERS.add(player.getUUID());
                    context.getSource().sendSuccess(
                            () -> Component.literal("§eAparições automáticas pausadas."), false);
                    return 1;
                }))
                .then(Commands.literal("resume").executes(context -> {
                    ServerPlayer player = context.getSource().getPlayerOrException();
                    PAUSED_PLAYERS.remove(player.getUUID());
                    NEXT_AUTOMATIC_SIGHTING.put(player.getUUID(), serverTicks + FIRST_SIGHTING_TICKS);
                    context.getSource().sendSuccess(
                            () -> Component.literal("§aAparições automáticas retomadas."), false);
                    return 1;
                }))
                .then(Commands.literal("reset").executes(context -> {
                    ServerPlayer player = context.getSource().getPlayerOrException();
                    clear(player.getUUID());
                    PAUSED_PLAYERS.remove(player.getUUID());
                    NEXT_AUTOMATIC_SIGHTING.put(player.getUUID(), serverTicks + 160L);
                    context.getSource().sendSuccess(
                            () -> Component.literal("§8O silêncio voltou... por enquanto."), false);
                    return 1;
                })));
    }

    private static void tick(MinecraftServer server) {
        serverTicks++;

        for (ServerPlayer player : server.getPlayerList().getPlayers()) {
            UUID playerId = player.getUUID();
            if (!NEXT_AUTOMATIC_SIGHTING.containsKey(playerId)) {
                NEXT_AUTOMATIC_SIGHTING.put(playerId, serverTicks + FIRST_SIGHTING_TICKS);
            }

            if (!PAUSED_PLAYERS.contains(playerId)
                    && !ENCOUNTERS.containsKey(playerId)
                    && serverTicks >= NEXT_AUTOMATIC_SIGHTING.get(playerId)) {
                boolean created = spawn(player);
                long delay = created ? randomTicks(100, 155) : 18L * 20L;
                NEXT_AUTOMATIC_SIGHTING.put(playerId, serverTicks + delay);
            }
        }

        for (Encounter encounter : new ArrayList<>(ENCOUNTERS.values())) {
            updateEncounter(server, encounter);
        }
    }

    private static boolean spawn(ServerPlayer player) {
        UUID playerId = player.getUUID();
        if (ENCOUNTERS.containsKey(playerId)) return false;

        ServerLevel level = (ServerLevel) player.level();
        BlockPos spawnPos = findSafePosition(level, player, 12, 24);
        if (spawnPos == null) return false;

        ImitatorEntity imitator = ModEntityTypes.IMITATOR.create(level, EntitySpawnReason.TRIGGERED);
        if (imitator == null) return false;

        imitator.setTargetPlayerId(player.getId());
        imitator.setPos(spawnPos.getX() + 0.5, spawnPos.getY(), spawnPos.getZ() + 0.5);
        imitator.setYRot(yawToward(
                spawnPos.getX() + 0.5, spawnPos.getZ() + 0.5,
                player.getX(), player.getZ()
        ));
        imitator.setXRot(0.0F);
        imitator.setNoAi(true);
        imitator.setSilent(true);
        imitator.setPersistenceRequired();
        imitator.setCustomName(Component.literal("Steve"));
        imitator.setCustomNameVisible(false);
        imitator.addTag(TAG);

        if (!level.addFreshEntity(imitator)) return false;

        Encounter encounter = new Encounter(playerId, level, imitator, serverTicks);
        ENCOUNTERS.put(playerId, encounter);
        arrivalAtmosphere(level, player);
        return true;
    }

    private static BlockPos findSafePosition(ServerLevel level, ServerPlayer player,
                                             int minDistance, int maxDistance) {
        Vec3 look = player.getLookAngle();
        double horizontal = Math.sqrt(look.x * look.x + look.z * look.z);
        if (horizontal < 0.001) horizontal = 1.0;
        double backX = -look.x / horizontal;
        double backZ = -look.z / horizontal;
        double sideX = -backZ;
        double sideZ = backX;

        int[] distances = {maxDistance, (minDistance + maxDistance) / 2, minDistance, 8, 6};
        int[] offsets = {0, 3, -3, 6, -6, 9, -9, 12, -12};

        for (int distance : distances) {
            for (int offset : offsets) {
                int x = (int) Math.floor(player.getX() + backX * distance + sideX * offset);
                int z = (int) Math.floor(player.getZ() + backZ * distance + sideZ * offset);
                if (!level.hasChunkAt(new BlockPos(x, player.blockPosition().getY(), z))) continue;

                int topY = level.getHeight(Heightmap.Types.MOTION_BLOCKING_NO_LEAVES, x, z);
                for (int dy = 3; dy >= -5; dy--) {
                    BlockPos feet = new BlockPos(x, topY + dy, z);
                    BlockPos floor = feet.below();
                    BlockPos head = feet.above();
                    if (!level.hasChunkAt(head)) continue;

                    boolean floorSolid = !level.getBlockState(floor)
                            .getCollisionShape(level, floor).isEmpty()
                            && level.getFluidState(floor).isEmpty();
                    boolean feetClear = level.getBlockState(feet)
                            .getCollisionShape(level, feet).isEmpty()
                            && level.getFluidState(feet).isEmpty();
                    boolean headClear = level.getBlockState(head)
                            .getCollisionShape(level, head).isEmpty()
                            && level.getFluidState(head).isEmpty();

                    if (floorSolid && feetClear && headClear) return feet;
                }
            }
        }
        return null;
    }

    private static void arrivalAtmosphere(ServerLevel level, ServerPlayer player) {
        if (level.dimension() != Level.OVERWORLD) return;

        level.getServer().getCommands().performPrefixedCommand(
                player.createCommandSourceStack().withLevel(level).withSuppressedOutput(),
                "time set midnight"
        );
        level.getServer().setWeatherParameters(12000, 0, false, false);

        for (int attempt = 0; attempt < 12; attempt++) {
            double angle = Math.random() * Math.PI * 2.0;
            int distance = randomInt(16, 30);
            int x = (int) Math.floor(player.getX() + Math.cos(angle) * distance);
            int z = (int) Math.floor(player.getZ() + Math.sin(angle) * distance);
            BlockPos column = new BlockPos(x, player.blockPosition().getY(), z);
            if (!level.hasChunkAt(column)) continue;

            int y = level.getHeight(Heightmap.Types.MOTION_BLOCKING_NO_LEAVES, x, z);
            BlockPos strikePos = new BlockPos(x, y, z);
            if (level.getFluidState(strikePos.below()).isEmpty()
                    && !level.getBlockState(strikePos.below())
                    .getCollisionShape(level, strikePos.below()).isEmpty()) {
                LightningBolt bolt = EntityTypes.LIGHTNING_BOLT.create(level, EntitySpawnReason.TRIGGERED);
                if (bolt != null) {
                    bolt.setVisualOnly(true);
                    bolt.setPos(x + 0.5, y, z + 0.5);
                    level.addFreshEntity(bolt);
                    return;
                }
            }
        }
    }

    private static void updateEncounter(MinecraftServer server, Encounter encounter) {
        ServerPlayer player = server.getPlayerList().getPlayer(encounter.playerId);
        ImitatorEntity entity = encounter.entity;

        if (player == null || !entity.isAlive()
                || serverTicks - encounter.bornAt > ENTITY_LIFETIME_TICKS) {
            entity.discard();
            ENCOUNTERS.remove(encounter.playerId);
            return;
        }

        double distance = entity.distanceTo(player);

        if (!encounter.revealed && serverTicks >= encounter.watchingEndsAt) {
            encounter.phase = "stalking";
            if (serverTicks >= encounter.nextShadowStepAt && distance > 34.0
                    && !isPlayerLookingAt(player, entity)) {
                BlockPos nextPos = findSafePosition(encounter.level, player, 24, 30);
                if (nextPos != null) {
                    entity.teleportTo(nextPos.getX() + 0.5, nextPos.getY(), nextPos.getZ() + 0.5);
                    entity.setYRot(yawToward(entity.getX(), entity.getZ(), player.getX(), player.getZ()));
                }
                encounter.nextShadowStepAt = serverTicks + randomTicks(18, 28);
            }

            if (distance < 27.0 && serverTicks >= encounter.nextWhisperAt) {
                encounter.level.playSound(null, player, SoundEvents.AMBIENT_CAVE,
                        SoundSource.AMBIENT, 0.45F, 0.72F);
                encounter.nextWhisperAt = serverTicks + randomTicks(24, 38);
            }

            if (serverTicks >= encounter.pursuitAt && distance <= 48.0) {
                beginPursuit(encounter);
            }
        }

        if (encounter.revealed && distance < 5.0 && serverTicks >= encounter.nextScareAt) {
            player.addEffect(new MobEffectInstance(MobEffects.DARKNESS, 28, 0, false, false, false));
            encounter.level.playSound(null, player.blockPosition(), SoundEvents.WARDEN_HEARTBEAT,
                    SoundSource.HOSTILE, 0.8F, 0.75F);
            encounter.nextScareAt = serverTicks + 9L * 20L;
        }
    }

    private static void beginPursuit(Encounter encounter) {
        if (encounter.revealed) return;
        encounter.revealed = true;
        encounter.phase = "pursuit";
        encounter.entity.setRevealed(true);
        encounter.entity.setNoAi(false);
        encounter.entity.setSilent(false);
        encounter.entity.setCustomName(null);
        ServerPlayer player = encounter.level.getServer().getPlayerList().getPlayer(encounter.playerId);
        if (player != null) encounter.entity.setTarget(player);
    }

    private static boolean isPlayerLookingAt(ServerPlayer player, ImitatorEntity entity) {
        Vec3 view = player.getLookAngle();
        Vec3 toward = new Vec3(entity.getX() - player.getX(),
                entity.getEyeY() - player.getEyeY(),
                entity.getZ() - player.getZ());
        if (toward.lengthSqr() < 0.0001) return true;
        return view.normalize().dot(toward.normalize()) > 0.78;
    }

    private static float yawToward(double fromX, double fromZ, double toX, double toZ) {
        return (float) (Math.atan2(-(toX - fromX), toZ - fromZ) * 180.0 / Math.PI);
    }

    private static void clear(UUID playerId) {
        Encounter encounter = ENCOUNTERS.remove(playerId);
        if (encounter != null) encounter.entity.discard();
    }

    private static long randomTicks(int minSeconds, int maxSeconds) {
        return (long) randomInt(minSeconds, maxSeconds) * 20L;
    }

    private static int randomInt(int min, int max) {
        return min + (int) (Math.random() * (max - min + 1));
    }

    private static final class Encounter {
        private final UUID playerId;
        private final ServerLevel level;
        private final ImitatorEntity entity;
        private final long bornAt;
        private final long watchingEndsAt;
        private final long pursuitAt;
        private long nextShadowStepAt;
        private long nextWhisperAt;
        private long nextScareAt;
        private String phase = "watching";
        private boolean revealed;

        private Encounter(UUID playerId, ServerLevel level, ImitatorEntity entity, long now) {
            this.playerId = playerId;
            this.level = level;
            this.entity = entity;
            this.bornAt = now;
            this.watchingEndsAt = now + randomTicks(30, 45);
            this.pursuitAt = watchingEndsAt + randomTicks(95, 125);
            this.nextShadowStepAt = watchingEndsAt + randomTicks(12, 20);
            this.nextWhisperAt = watchingEndsAt + randomTicks(18, 28);
            this.nextScareAt = now + 8L * 20L;
        }
    }
}
