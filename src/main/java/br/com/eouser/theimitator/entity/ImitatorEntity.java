package br.com.eouser.theimitator.entity;

import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.monster.zombie.Zombie;
import net.minecraft.world.level.Level;

public final class ImitatorEntity extends Zombie {
    public ImitatorEntity(EntityType<? extends ImitatorEntity> type, Level level) {
        super(type, level);
    }
}
