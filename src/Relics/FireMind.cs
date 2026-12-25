using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class FireMind : RelicModel
{
	private readonly TearProcHelper.PerCardGuard _guard = new();
	private bool _busy;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Chance", 20m),
		new DamageVar(8m, ValueProp.Unblockable | ValueProp.Unpowered),
		new PowerVar<BurnPower>(2m),
		new IntVar("SelfDamage", 2m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<BurnPower>()
	};

	public override Task BeforeCombatStart()
	{
		_guard.Reset();
		_busy = false;
		return Task.CompletedTask;
	}

	public override async Task AfterDamageGiven(
		PlayerChoiceContext choiceContext,
		Creature? dealer,
		DamageResult result,
		ValueProp props,
		Creature target,
		CardModel? cardSource)
	{
		if (_busy || dealer != base.Owner?.Creature || cardSource?.Type != CardType.Attack || result.TotalDamage <= 0)
		{
			return;
		}
		float chance = base.DynamicVars["Chance"].IntValue / 100f;
		if (!TearProcHelper.TryRollOncePerCard(base.Owner, _guard, target, cardSource, chance, luckScale: 0.06f))
		{
			return;
		}
		List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where(x => x.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}
		_busy = true;
		try
		{
			Flash();
			RelicPresentationHelper.PlayExplosionVfx(target, 2.1f);
			IsaacAttackVfx.PlayFlameJet(base.Owner?.Creature, target, blueSoulFlame: false);
			decimal dmg = base.DynamicVars.Damage.BaseValue;
			decimal burnAmt = base.DynamicVars["BurnPower"].BaseValue;
			foreach (Creature enemy in enemies)
			{
				if (enemy.IsAlive)
				{
					await CreatureCmd.Damage(choiceContext, enemy, dmg, ValueProp.Unblockable | ValueProp.Unpowered, null);
				}
				if (enemy.IsAlive)
				{
					await PowerCmd.Apply<BurnPower>(choiceContext, enemy, burnAmt, base.Owner?.Creature, null);
				}
			}
			int selfAmt = base.DynamicVars["SelfDamage"].IntValue;
			if (base.Owner?.Creature != null && base.Owner.Creature.IsAlive)
			{
				bool hasPyromaniac = base.Owner.Relics.Any(r => r is Pyromaniac);
				if (hasPyromaniac)
				{
					await CreatureCmd.Heal(base.Owner.Creature, selfAmt);
				}
				else
				{
					await CreatureCmd.Damage(choiceContext, base.Owner.Creature, selfAmt, ValueProp.Unblockable | ValueProp.Unpowered, null);
				}
			}
		}
		finally
		{
			_busy = false;
		}
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner == base.Owner)
		{
			_guard.Reset();
		}
		return Task.CompletedTask;
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		await base.AfterCombatEnd(room);
		_guard.Reset();
		_busy = false;
	}
}
