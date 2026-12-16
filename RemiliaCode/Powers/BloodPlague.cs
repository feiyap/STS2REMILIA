using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;
using Remilia.RemiliaCode.Powers;

namespace Remilia.RemiliaCode.Powers;

public class BloodPlague : RemiliaPower
{
    private bool _isTriggering;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool AllowNegative => false;
    
    private int TriggerCount
    {
        get
        {
            var combatState = base.Owner.CombatState;
            if (combatState == null)
                return 1;

            IEnumerable<Creature> source = from c in combatState.GetOpponentsOf(base.Owner)
                where c.IsAlive
                select c;
            return 1 + source.Sum((Creature a) => a.GetPowerAmount<RemiliaRare26Power>());
        }
    }


    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (_isTriggering)
            return;
        if (!(amount == 0m) && power.GetTypeForAmount(amount) == PowerType.Debuff && power.Owner == base.Owner && !(power is ITemporaryPower))
        {
            _isTriggering = true;
            try
            {
                Flash();
                int iterations = TriggerCount;
                for (int i = 0; i < iterations; i++)
                {
                    if (!power.Owner.IsAlive)
                        break;

                    await CreatureCmd.Damage(choiceContext, power.Owner, base.Amount, ValueProp.Unpowered, applier ?? base.Applier, null, null);
                }
            }
            finally
            {
                _isTriggering = false;
            }
        }
    }
}