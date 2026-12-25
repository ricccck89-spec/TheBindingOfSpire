using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Relics;

public class Pisces : RelicModel
{
	private int _attackCount;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override bool ShowCounter => CombatManager.Instance?.IsInProgress == true;

	public override int DisplayAmount => _attackCount;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("AttacksNeeded", 3m),
		new PowerVar<WeakPower>(1m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<WeakPower>()
	};

	public override Task BeforeCombatStart()
	{
		_attackCount = 0;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (!CombatManager.Instance.IsInProgress || cardPlay?.Card?.Owner != base.Owner || cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}
		_attackCount++;
		if (_attackCount >= base.DynamicVars["AttacksNeeded"].IntValue)
		{
			_attackCount = 0;
			InvokeDisplayAmountChanged();
			ICombatState? combatState = base.Owner?.Creature?.CombatState;
			if (combatState == null || !combatState.HittableEnemies.Any((Creature e) => e.IsAlive))
			{
				return;
			}
			Flash();
			await CardPileCmd.Draw(context, 1, base.Owner);
			List<Creature> alive = combatState.HittableEnemies.Where((Creature e) => e.IsAlive).ToList();
			if (alive.Count == 0)
			{
				return;
			}
			Creature target = alive[base.Owner!.RunState.Rng.CombatTargets.NextInt(alive.Count)];
			await PowerCmd.Apply<WeakPower>(context, target, base.DynamicVars["WeakPower"].BaseValue, base.Owner.Creature, null);
		}
		else
		{
			InvokeDisplayAmountChanged();
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_attackCount = 0;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}
}
