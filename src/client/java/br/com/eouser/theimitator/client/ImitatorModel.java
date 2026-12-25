package br.com.eouser.theimitator.client;

import net.minecraft.client.model.EntityModel;
import net.minecraft.client.model.geom.ModelPart;
import net.minecraft.client.model.geom.PartPose;
import net.minecraft.client.model.geom.builders.CubeDeformation;
import net.minecraft.client.model.geom.builders.CubeListBuilder;
import net.minecraft.client.model.geom.builders.LayerDefinition;
import net.minecraft.client.model.geom.builders.MeshDefinition;
import net.minecraft.client.model.geom.builders.PartDefinition;
import net.minecraft.client.model.player.PlayerModel;
import net.minecraft.util.Mth;
import net.minecraft.world.entity.player.PlayerModelType;

public final class ImitatorModel extends EntityModel<ImitatorRenderState> {
    private final ModelPart widePlayerRoot;
    private final ModelPart slimPlayerRoot;
    private final PlayerModel widePlayer;
    private final PlayerModel slimPlayer;

    private final ModelPart monsterRoot;
    private final ModelPart head;
    private final ModelPart torso;
    private final ModelPart leftArm;
    private final ModelPart rightArm;
    private final ModelPart leftLeg;
    private final ModelPart rightLeg;

    public ImitatorModel(ModelPart root) {
        super(root);

        widePlayerRoot = root.getChild("player_wide");
        slimPlayerRoot = root.getChild("player_slim");
        widePlayer = new PlayerModel(widePlayerRoot, false);
        slimPlayer = new PlayerModel(slimPlayerRoot, true);

        monsterRoot = root.getChild("monster");
        head = monsterRoot.getChild("head");
        torso = monsterRoot.getChild("torso");
        leftArm = monsterRoot.getChild("left_arm");
        rightArm = monsterRoot.getChild("right_arm");
        leftLeg = monsterRoot.getChild("left_leg");
        rightLeg = monsterRoot.getChild("right_leg");
    }

    public static LayerDefinition createBodyLayer() {
        MeshDefinition mesh = new MeshDefinition();
        PartDefinition root = mesh.getRoot();

        root.addOrReplaceChild(
                "player_wide",
                PlayerModel.createMesh(CubeDeformation.NONE, false).getRoot(),
                PartPose.ZERO
        );
        root.addOrReplaceChild(
                "player_slim",
                PlayerModel.createMesh(CubeDeformation.NONE, true).getRoot(),
                PartPose.ZERO
        );

        PartDefinition monster = root.addOrReplaceChild(
                "monster",
                new MeshDefinition().getRoot(),
                PartPose.ZERO
        );

        monster.addOrReplaceChild("head",
                CubeListBuilder.create().texOffs(0, 0)
                        .addBox(-3.5F, -8.0F, -3.0F, 7.0F, 8.0F, 6.0F)
                        .texOffs(0, 15).addBox(-2.5F, -5.0F, -3.7F, 1.0F, 1.0F, 1.0F)
                        .texOffs(4, 15).addBox(1.5F, -5.0F, -3.7F, 1.0F, 1.0F, 1.0F),
                PartPose.offset(0.0F, 0.0F, 0.0F));

        monster.addOrReplaceChild("torso",
                CubeListBuilder.create().texOffs(24, 0)
                        .addBox(-4.0F, 0.0F, -2.0F, 8.0F, 12.0F, 4.0F)
                        .texOffs(24, 17).addBox(-2.0F, 3.0F, -2.4F, 4.0F, 7.0F, 1.0F),
                PartPose.offset(0.0F, 0.0F, 0.0F));

        monster.addOrReplaceChild("left_arm",
                CubeListBuilder.create().texOffs(0, 24)
                        .addBox(-1.5F, -1.0F, -1.5F, 3.0F, 15.0F, 3.0F),
                PartPose.offset(-5.0F, 1.0F, 0.0F));

        monster.addOrReplaceChild("right_arm",
                CubeListBuilder.create().texOffs(12, 24)
                        .addBox(-1.5F, -1.0F, -1.5F, 3.0F, 15.0F, 3.0F),
                PartPose.offset(5.0F, 1.0F, 0.0F));

        monster.addOrReplaceChild("left_leg",
                CubeListBuilder.create().texOffs(36, 0)
                        .addBox(-1.5F, 0.0F, -1.5F, 3.0F, 13.0F, 3.0F),
                PartPose.offset(-2.0F, 12.0F, 0.0F));

        monster.addOrReplaceChild("right_leg",
                CubeListBuilder.create().texOffs(48, 0)
                        .addBox(-1.5F, 0.0F, -1.5F, 3.0F, 13.0F, 3.0F),
                PartPose.offset(2.0F, 12.0F, 0.0F));

        return LayerDefinition.create(mesh, 64, 64);
    }

    @Override
    public void setupAnim(ImitatorRenderState state) {
        boolean disguised = state.disguised;
        boolean slim = state.skin.model() == PlayerModelType.SLIM;

        widePlayerRoot.visible = disguised && !slim;
        slimPlayerRoot.visible = disguised && slim;
        monsterRoot.visible = !disguised;

        if (disguised) {
            if (slim) {
                slimPlayer.setupAnim(state);
            } else {
                widePlayer.setupAnim(state);
            }
            return;
        }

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
