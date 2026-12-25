using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class No2 : RelicModel
{
	private int _cardsPlayed;

	public override RelicRarity Rarity => RelicRarity.Common;
	public override string PackedIconPath => "res://images/relics/no2.png";
	protected override string PackedIconOutlinePath => "res://images/relics/no2.png";
	protected override string BigIconPath => "res://images/relics/no2.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(8m, ValueProp.Unpowered),
		new PowerVar<WeakPower>(1m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<WeakPower>()
	};

	public override Task BeforeCombatStart()
	{
		_cardsPlayed = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (!CombatManager.Instance.IsInProgress || cardPlay?.Card?.Owner != base.Owner)
		{
			return;
		}
		_cardsPlayed++;
		if (_cardsPlayed % 4 != 0)
		{
			return;
		}
		List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}
		Flash();
		BombVisualHelper.BombModifiers mods = BombCmd.ResolveEffectiveModifiers(base.Owner);
		decimal dmg = BombCmd.ComputeBlastDamage(base.DynamicVars.Damage.BaseValue, mods, isCardSource: true);
		await IsaacAttackVfx.PlayNo2ButtBombAsync(base.Owner?.Creature, enemies, mods);
		await IsaacAttackVfx.PlayButtBombFartAsync(enemies[0], enemies);
		foreach (Creature enemy in enemies)
		{
			if (enemy.IsAlive)
			{
				await CreatureCmd.Damage(context, enemy, dmg, ValueProp.Unpowered, null);
				if (enemy.IsAlive)
				{
					await PowerCmd.Apply<WeakPower>(context, enemy, base.DynamicVars.Weak.BaseValue, base.Owner.Creature, null);
				}
			}
		}
		await BombCmd.ApplyBombModifiersAfterBlastAsync(base.Owner, context, enemies, mods, isCardSource: true, suppressButtSfx: true);
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
