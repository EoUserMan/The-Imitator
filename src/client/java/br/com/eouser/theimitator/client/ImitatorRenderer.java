package br.com.eouser.theimitator.client;

import br.com.eouser.theimitator.entity.ImitatorEntity;
import net.minecraft.client.Minecraft;
import net.minecraft.client.multiplayer.PlayerInfo;
import net.minecraft.client.renderer.entity.EntityRendererProvider;
import net.minecraft.client.renderer.entity.MobRenderer;
import net.minecraft.resources.Identifier;
import net.minecraft.world.entity.Entity;
import net.minecraft.world.entity.player.Player;

public final class ImitatorRenderer extends MobRenderer<ImitatorEntity, ImitatorRenderState, ImitatorModel> {
    public static final ModelLayerLocation MODEL_LAYER =
            new ModelLayerLocation(Identifier.fromNamespaceAndPath("the_imitator", "imitator"), "main");
    private static final Identifier TEXTURE =
            Identifier.fromNamespaceAndPath("the_imitator", "textures/entity/imitator.png");

    public ImitatorRenderer(EntityRendererProvider.Context context) {
        super(context, new ImitatorModel(context.bakeLayer(MODEL_LAYER)), 0.45F);
    }

    @Override
    public ImitatorRenderState createRenderState() {
        return new ImitatorRenderState();
    }

    @Override
    public void extractRenderState(ImitatorEntity entity, ImitatorRenderState state, float partialTick) {
        super.extractRenderState(entity, state, partialTick);
        state.disguised = !entity.isRevealed();

        if (!state.disguised) {
            return;
        }

        Minecraft minecraft = Minecraft.getInstance();
        if (minecraft.level == null || minecraft.getConnection() == null) {
            return;
        }

        Entity target = minecraft.level.getEntity(entity.getTargetPlayerId());
        if (target instanceof Player player) {
            PlayerInfo info = minecraft.getConnection().getPlayerInfo(player.getUUID());
            if (info != null) {
                state.skin = info.getSkin();
            }
        }
    }

    @Override
    public Identifier getTextureLocation(ImitatorRenderState state) {
        return state.disguised && state.skin != null
                ? state.skin.body().texturePath()
                : TEXTURE;
    }
}
