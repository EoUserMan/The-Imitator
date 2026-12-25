package br.com.eouser.theimitator.client;

import net.minecraft.client.model.EntityModel;
import net.minecraft.client.model.geom.ModelPart;
import net.minecraft.client.model.geom.PartPose;
import net.minecraft.client.model.geom.builders.CubeListBuilder;
import net.minecraft.client.model.geom.builders.LayerDefinition;
import net.minecraft.client.model.geom.builders.MeshDefinition;
import net.minecraft.client.model.geom.builders.PartDefinition;
import net.minecraft.client.renderer.entity.state.ZombieRenderState;
import net.minecraft.util.Mth;

public final class ImitatorModel extends EntityModel<ZombieRenderState> {
    private final ModelPart head;
    private final ModelPart torso;
    private final ModelPart leftArm;
    private final ModelPart rightArm;
    private final ModelPart leftLeg;
    private final ModelPart rightLeg;

    public ImitatorModel(ModelPart root) {
        super(root);
        head = root.getChild("head");
        torso = root.getChild("torso");
        leftArm = root.getChild("left_arm");
        rightArm = root.getChild("right_arm");
        leftLeg = root.getChild("left_leg");
        rightLeg = root.getChild("right_leg");
    }

    public static LayerDefinition createBodyLayer() {
        MeshDefinition mesh = new MeshDefinition();
        PartDefinition root = mesh.getRoot();

        root.addOrReplaceChild("head",
                CubeListBuilder.create().texOffs(0, 0)
                        .addBox(-3.5F, -8.0F, -3.0F, 7.0F, 8.0F, 6.0F)
                        .texOffs(0, 15).addBox(-2.5F, -5.0F, -3.7F, 1.0F, 1.0F, 1.0F)
                        .texOffs(4, 15).addBox(1.5F, -5.0F, -3.7F, 1.0F, 1.0F, 1.0F),
                PartPose.offset(0.0F, 0.0F, 0.0F));

        root.addOrReplaceChild("torso",
                CubeListBuilder.create().texOffs(24, 0)
                        .addBox(-4.0F, 0.0F, -2.0F, 8.0F, 12.0F, 4.0F)
                        .texOffs(24, 17).addBox(-2.0F, 3.0F, -2.4F, 4.0F, 7.0F, 1.0F),
                PartPose.offset(0.0F, 0.0F, 0.0F));

        root.addOrReplaceChild("left_arm",
                CubeListBuilder.create().texOffs(0, 24)
                        .addBox(-1.5F, -1.0F, -1.5F, 3.0F, 15.0F, 3.0F),
                PartPose.offset(-5.0F, 1.0F, 0.0F));

        root.addOrReplaceChild("right_arm",
                CubeListBuilder.create().texOffs(12, 24)
                        .addBox(-1.5F, -1.0F, -1.5F, 3.0F, 15.0F, 3.0F),
                PartPose.offset(5.0F, 1.0F, 0.0F));

        root.addOrReplaceChild("left_leg",
                CubeListBuilder.create().texOffs(36, 0)
                        .addBox(-1.5F, 0.0F, -1.5F, 3.0F, 13.0F, 3.0F),
                PartPose.offset(-2.0F, 12.0F, 0.0F));

        root.addOrReplaceChild("right_leg",
                CubeListBuilder.create().texOffs(48, 0)
                        .addBox(-1.5F, 0.0F, -1.5F, 3.0F, 13.0F, 3.0F),
                PartPose.offset(2.0F, 12.0F, 0.0F));

        return LayerDefinition.create(mesh, 64, 64);
    }

    @Override
    public void setupAnim(ZombieRenderState state) {
        super.setupAnim(state);
        head.xRot = state.xRot * Mth.DEG_TO_RAD;
        head.yRot = state.yRot * Mth.DEG_TO_RAD;
        float swing = state.walkAnimationPos;
        float amount = state.walkAnimationSpeed;
        leftLeg.xRot = Mth.cos(swing * 0.65F + Mth.PI) * 1.25F * amount;
        rightLeg.xRot = Mth.cos(swing * 0.65F) * 1.25F * amount;
        leftArm.xRot = Mth.cos(swing * 0.65F + Mth.PI) * 0.8F * amount - 0.12F;
        rightArm.xRot = Mth.cos(swing * 0.65F) * 0.8F * amount - 0.12F;
        torso.xRot = 0.08F + Mth.sin(state.ageInTicks * 0.045F) * 0.025F;
    }
}
