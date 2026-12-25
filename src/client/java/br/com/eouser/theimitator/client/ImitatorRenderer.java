package br.com.eouser.theimitator.client;

import br.com.eouser.theimitator.entity.ImitatorEntity;
import net.minecraft.client.model.geom.ModelLayerLocation;
import net.minecraft.client.renderer.entity.EntityRendererProvider;
import net.minecraft.client.renderer.entity.MobRenderer;
import net.minecraft.resources.Identifier;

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
    public Identifier getTextureLocation(ImitatorRenderState state) {
        return TEXTURE;
    }
}
