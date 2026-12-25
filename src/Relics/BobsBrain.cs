using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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

public class BobsBrain : RelicModel
{
	private int _attackCount;

	public override RelicRarity Rarity => RelicRarity.Common;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(12m, ValueProp.Unpowered),
		new PowerVar<PoisonPower>(4m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<PoisonPower>()
	};

	public override Task BeforeCombatStart()
	{
		_attackCount = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (!CombatManager.Instance.IsInProgress || cardPlay?.Card?.Owner != base.Owner || cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}
		_attackCount++;
		if (_attackCount % 3 != 1)
		{
			return;
		}
		List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}
		Creature target = (cardPlay.Target != null && cardPlay.Target.IsEnemy && cardPlay.Target.IsAlive)
			? cardPlay.Target
			: enemies[0];
		Flash();
		BombVisualHelper.BombModifiers mods = BindingOfTheSpire.Commands.BombCmd.ResolveEffectiveModifiers(base.Owner);
		decimal dmg = BindingOfTheSpire.Commands.BombCmd.ComputeBlastDamage(base.DynamicVars.Damage.BaseValue, mods, isCardSource: true);
		await IsaacAttackVfx.PlayBobsBrainLaunchAsync(base.Owner?.Creature, target);
		if (target.IsAlive)
		{
			await CreatureCmd.Damage(context, target, dmg, ValueProp.Unpowered, null);
			if (target.IsAlive)
			{
				await PowerCmd.Apply<PoisonPower>(context, target, base.DynamicVars.Poison.BaseValue, base.Owner.Creature, null);
			}
		}
		await BindingOfTheSpire.Commands.BombCmd.ApplyBombModifiersAfterBlastAsync(base.Owner!, context, new[] { target }, mods, isCardSource: true);
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
