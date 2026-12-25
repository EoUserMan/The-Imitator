package br.com.eouser.theimitator.entity;

import net.minecraft.network.syncher.EntityDataAccessor;
import net.minecraft.network.syncher.EntityDataSerializers;
import net.minecraft.network.syncher.SynchedEntityData;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.monster.zombie.Zombie;
import net.minecraft.world.level.Level;

public final class ImitatorEntity extends Zombie {
    private static final EntityDataAccessor<Integer> TARGET_PLAYER_ID =
            SynchedEntityData.defineId(ImitatorEntity.class, EntityDataSerializers.INT);
    private static final EntityDataAccessor<Boolean> REVEALED =
            SynchedEntityData.defineId(ImitatorEntity.class, EntityDataSerializers.BOOLEAN);

    public ImitatorEntity(EntityType<? extends ImitatorEntity> type, Level level) {
        super(type, level);
    }

    @Override
    protected void defineSynchedData(SynchedEntityData.Builder builder) {
        super.defineSynchedData(builder);
        builder.define(TARGET_PLAYER_ID, -1);
        builder.define(REVEALED, false);
    }

    public void setTargetPlayerId(int playerId) {
        getEntityData().set(TARGET_PLAYER_ID, playerId);
    }

    public int getTargetPlayerId() {
        return getEntityData().get(TARGET_PLAYER_ID);
    }

    public void setRevealed(boolean revealed) {
        getEntityData().set(REVEALED, revealed);
    }

    public boolean isRevealed() {
        return getEntityData().get(REVEALED);
    }
}
