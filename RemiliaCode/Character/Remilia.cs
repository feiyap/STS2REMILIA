using Remilia.RemiliaCode.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using Remilia.RemiliaCode.Cards.Basic;
using Remilia.RemiliaCode.Relics;
using Remilia.RemiliaCode.Settings;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Characters;

namespace Remilia.RemiliaCode.Character;

[RegisterCharacter]
public class Remilia : ModCharacterTemplate<RemiliaCardPool, RemiliaRelicPool, RemiliaPotionPool>
{
    public const string CharacterId = "Remilia";

    public static readonly Color Color = new("FF3030");

    public override Color NameColor => Color;
    public override Color MapDrawingColor => Color;
    public override CharacterGender Gender => CharacterGender.Feminine;
    public override int StartingHp => 85;
    public override int StartingGold => 99;
    public override float AttackAnimDelay => 0.15f;
    public override float CastAnimDelay => 0.25f;

    // 未注册时间线/纪元时跳过原版 Act 通关后的纪元授予，避免击败 Boss 后战斗结束流程异常中断。
    public override bool RequiresEpochAndTimeline => false;

    public override List<string> GetArchitectAttackVfx() =>
    [
        "vfx/vfx_attack_blunt",
        "vfx/vfx_heavy_blunt",
        "vfx/vfx_attack_slash",
        "vfx/vfx_bloody_impact",
        "vfx/vfx_rock_shatter"
    ];

    protected override IEnumerable<CardModel> LocalStartingDeck =>
    [
        ModelDb.Card<StrikeRemilia>(),
        ModelDb.Card<StrikeRemilia>(),
        ModelDb.Card<StrikeRemilia>(),
        ModelDb.Card<StrikeRemilia>(),
        ModelDb.Card<DefendRemilia>(),
        ModelDb.Card<DefendRemilia>(),
        ModelDb.Card<DefendRemilia>(),
        ModelDb.Card<DefendRemilia>(),
        ModelDb.Card<ScarletFigure>(),
        ModelDb.Card<BloodSucking>()
    ];

    protected override IEnumerable<RelicModel> LocalStartingRelics =>
    [
        ModelDb.Relic<RemiliaRelicScarletBlood>()
    ];

    public override string? CustomVisualsPath =>
        (RemiliaModSettingsStore.UseStaticInGameArt ? "remilia_character_static.tscn" : "remilia_character.tscn").CharacterUiPath();
    public override string? CustomCharacterSelectBgPath =>
        (RemiliaModSettingsStore.UseStaticCharacterSelectArt ? "remilia_background_static.tscn" : "remilia_background.tscn").CharacterUiPath();
    public override string? CustomIconTexturePath => "character_icon_char_name.png".CharacterUiPath();
    public override string? CustomCharacterSelectIconPath =>
        (RemiliaModSettingsStore.UseStaticCharacterSelectArt ? "char_select_char_name_static.png" : "char_select_char_name.png").CharacterUiPath();
    public override string? CustomCharacterSelectLockedIconPath =>
        (RemiliaModSettingsStore.UseStaticCharacterSelectArt ? "char_select_char_name_locked_static.png" : "char_select_char_name_locked.png").CharacterUiPath();
    public override string? CustomMapMarkerPath => "map_marker_char_name.png".CharacterUiPath();
    public override string? CustomIconPath => "character_icon_char.tscn".CharacterUiPath();
    public override string? CustomMerchantAnimPath =>
        (RemiliaModSettingsStore.UseStaticInGameArt ? "character_merchant_static.tscn" : "character_merchant.tscn").CharacterUiPath();
    public override string? CustomRestSiteAnimPath =>
        (RemiliaModSettingsStore.UseStaticInGameArt ? "remilia_rest_site_static.tscn" : "remilia_rest_site.tscn").CharacterUiPath();
    public override string? CustomArmPointingTexturePath => "multiplayer_hand_remilia_point.png".CharacterUiPath();
    public override string? CustomArmRockTexturePath => "multiplayer_hand_remilia_rock.png".CharacterUiPath();
    public override string? CustomArmPaperTexturePath => "multiplayer_hand_remilia_paper.png".CharacterUiPath();
    public override string? CustomArmScissorsTexturePath => "multiplayer_hand_remilia_scissors.png".CharacterUiPath();

    // 动态立绘模式绑定战斗 Spine 动画状态；静态立绘模式回退原版非 Spine 处理。
    // 死亡采用 die -> die_loop 持续倒地循环，不再回到站立姿势；并补齐 Revive 起身分支。
    protected override CreatureAnimator? SetupCustomCreatureAnimator(MegaSprite controller)
    {
        if (RemiliaModSettingsStore.UseStaticInGameArt)
        {
            return null;
        }

        var idle = new AnimState("101_Neutral", isLooping: true);
        var die = new AnimState("die", isLooping: false);
        var dieLoop = new AnimState("die_loop", isLooping: true);
        die.NextState = dieLoop;

        var revive = new AnimState("revive", isLooping: false) { NextState = idle };
        die.AddBranch("Revive", revive);
        dieLoop.AddBranch("Revive", revive);

        var hit = new AnimState("110_Damage", isLooping: false) { NextState = idle };
        var attack = new AnimState("120_Attack", isLooping: false) { NextState = idle };
        var cast = new AnimState("201_Skill", isLooping: false) { NextState = idle };
        var relaxed = new AnimState("305_Victory", isLooping: true);
        relaxed.AddBranch("Idle", idle);

        var animator = new CreatureAnimator(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Dead", die);
        animator.AddAnyState("Hit", hit);
        animator.AddAnyState("Attack", attack);
        animator.AddAnyState("Cast", cast);
        animator.AddAnyState("Relaxed", relaxed);
        animator.AddAnyState("Revive", revive);
        return animator;
    }
}
