using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Remilia.RemiliaCode.Relics;
using Remilia.RemiliaCode.Resources;
using STS2RitsuLib.Interop.AutoRegistration;

namespace Remilia.RemiliaCode.Relics;

[RegisterTouchOfOrobasRefinement(typeof(RemiliaRelicRedBlood))]
public class RemiliaRelicScarletBlood() : RemiliaRelic
{
    public override bool ShowCounter => true;
    private int _savedBlood;

    [SavedProperty]
    private int SavedBlood
    {
        get => _savedBlood;
        set
        {
            AssertMutable();
            _savedBlood = value;
            InvokeDisplayAmountChanged();
        }
    }
    
    public override RelicRarity Rarity =>
        RelicRarity.Starter;
    
    public override int DisplayAmount => SavedBlood;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("HpLossReduction", 100m), new DynamicVar("BloodPoolLift", 50m)];
    
    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == base.Owner.Creature && result.UnblockedDamage > 0)
        {
            int count = (int)base.DynamicVars["HpLossReduction"].BaseValue * result.UnblockedDamage / 100;
            if (count > 0)
            {
                Flash();
                await RemiliaBloodPool.Gain(base.Owner, count, this);
            }
        }
    }

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == base.Owner.Creature.Side && combatState.RoundNumber <= 1 && SavedBlood > 0)
        {
            Flash();
            int amount = SavedBlood;
            SavedBlood = 0;
            await RemiliaBloodPool.Gain(base.Owner, amount, this);
        }
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        if (!base.Owner.Creature.IsDead)
        {
            int count = RemiliaBloodPool.Get(base.Owner);
            int saved = (int)((base.DynamicVars["BloodPoolLift"].BaseValue * count) / 100);
            SavedBlood = saved;
            if (saved > 0)
                Flash();
        }

        return Task.CompletedTask;
    }
}
