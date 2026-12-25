package br.com.eouser.theimitator.entity;

import br.com.eouser.theimitator.TheImitatorMod;
import net.fabricmc.fabric.api.object.builder.v1.entity.FabricDefaultAttributeRegistry;
import net.minecraft.core.registries.BuiltInRegistries;
import net.minecraft.core.registries.Registries;
import net.minecraft.resources.ResourceKey;
import net.minecraft.resources.Identifier;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.MobCategory;
import net.minecraft.core.Registry;

public final class ModEntityTypes {
    public static final ResourceKey<EntityType<?>> IMITATOR_KEY =
            ResourceKey.create(Registries.ENTITY_TYPE, Identifier.fromNamespaceAndPath("the_imitator", "imitator"));

    public static final EntityType<ImitatorEntity> IMITATOR = Registry.register(
            BuiltInRegistries.ENTITY_TYPE,
            IMITATOR_KEY,
            EntityType.Builder.<ImitatorEntity>of(ImitatorEntity::new, MobCategory.MONSTER)
                    .sized(0.72F, 2.15F)
                    .clientTrackingRange(10)
                    .build(IMITATOR_KEY)
    );

    public static void initialize() {
        FabricDefaultAttributeRegistry.register(IMITATOR, ImitatorEntity.createAttributes());
    }

    private ModEntityTypes() {}
}
