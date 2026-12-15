using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.ValueProps;
using Remilia.RemiliaCode.Cards.Ancient;
using Remilia.RemiliaCode.Resources;
using STS2RitsuLib.Interop.AutoRegistration;

namespace Remilia.RemiliaCode.Cards.Basic;

[RegisterArchaicToothTranscendence(typeof(RemiliaAncient2))]
public class BloodSucking() : RemiliaCard(1,
    CardType.Attack, CardRarity.Basic,
    TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target, "cardPlay.Target");
        var attackCommand = await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play)
            .Targeting(play.Target)
            .WithHitVfxNode(static t => NScratchVfx.Create(t, goingRight: true))
            .Execute(choiceContext);

        await RemiliaBloodPool.ConsumeAndHeal(Owner, RemiliaBloodPool.SumDealtDamage(attackCommand), this);
    }
    
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
    }
}