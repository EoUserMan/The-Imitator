package br.com.eouser.theimitator.client;

import br.com.eouser.theimitator.entity.ModEntityTypes;
import net.fabricmc.api.ClientModInitializer;
import net.fabricmc.fabric.api.client.rendering.v1.EntityModelLayerRegistry;
import net.minecraft.client.renderer.entity.EntityRenderers;

public final class TheImitatorClient implements ClientModInitializer {
    @Override
    public void onInitializeClient() {
        EntityModelLayerRegistry.registerModelLayer(
                ImitatorRenderer.MODEL_LAYER,
                ImitatorModel::createBodyLayer
        );
        EntityRenderers.register(ModEntityTypes.IMITATOR, ImitatorRenderer::new);
    }
}
