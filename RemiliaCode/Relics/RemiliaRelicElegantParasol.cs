using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Remilia.RemiliaCode.Relics;

namespace Remilia.RemiliaCode.Relics;

public class RemiliaRelicElegantParasol() : RemiliaRelic
{
    public override RelicRarity Rarity =>
        RelicRarity.Uncommon;

    public override decimal ModifyPowerAmountGivenAdditive(PowerModel power, Creature giver, decimal amount, Creature? target, CardModel? cardSource)
    {
        if (power.GetTypeForAmount(amount) != PowerType.Debuff)
        {
            return 0;
        }
        if (giver != base.Owner.Creature)
        {
            return 0;
        }
        if (target == null || target.Side == base.Owner.Creature.Side)
        {
            return 0;
        }
        return amount < 0m ? -1m : 1m;
    }

    public override Task AfterModifyingPowerAmountGiven(PowerModel power)
    {
        Flash();
        return Task.CompletedTask;
    }
}