using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Powers;

namespace BindingOfTheSpire.Relics;

public class Venus : RelicModel
{
	private bool _firstCharmHealTriggered;

	public override RelicRarity Rarity => RelicRarity.Event;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new MaxHpVar(6m),
		new IntVar("Interval", 3m),
		new IntVar("MaxAllyDamage", VenusCharmPower.MaxRedirectDamage),
		new IntVar("SelfRecoil", VenusCharmPower.SoloRecoilDamage),
		new PowerVar<WeakPower>(VenusCharmPower.SoloWeakStacks),
		new BlockVar(VenusCharmPower.SoloPlayerBlock, ValueProp.Unpowered),
		new HealVar(4m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<VenusCharmPower>(),
		HoverTipFactory.FromPower<WeakPower>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		int hpBefore = Owner.Creature.CurrentHp;
		decimal gain = DynamicVars.MaxHp.BaseValue;
		await CreatureCmd.GainMaxHp(Owner.Creature, gain);
		int expectedHp = hpBefore + (int)gain;
		if (Owner.Creature.CurrentHp < expectedHp && Owner.Creature.CurrentHp < Owner.Creature.MaxHp)
		{
			await CreatureCmd.Heal(Owner.Creature, expectedHp - Owner.Creature.CurrentHp);
		}
	}

	public override async Task BeforeCombatStart()
	{
		_firstCharmHealTriggered = false;
		await ApplyCharmToLowestHpEnemyAsync(new ThrowingPlayerChoiceContext(), Owner.Creature.CombatState);
	}

	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side != CombatSide.Player || combatState == null)
		{
			return;
		}

		int interval = DynamicVars["Interval"].IntValue;
		if (combatState.RoundNumber >= interval && combatState.RoundNumber % interval == 0)
		{
			await ApplyCharmToLowestHpEnemyAsync(new ThrowingPlayerChoiceContext(), combatState);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_firstCharmHealTriggered = false;
		return Task.CompletedTask;
	}

	internal async Task NotifyCharmTriggeredAsync()
	{
		if (_firstCharmHealTriggered || Owner?.Creature == null || !Owner.Creature.IsAlive)
		{
			return;
		}

		_firstCharmHealTriggered = true;
		Flash();
		await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
	}

	private async Task ApplyCharmToLowestHpEnemyAsync(PlayerChoiceContext choiceContext, ICombatState? combatState)
	{
		if (combatState == null || Owner?.Creature == null || !Owner.Creature.IsAlive)
		{
			return;
		}

		List<Creature> aliveEnemies = combatState.HittableEnemies
			.Where(enemy => enemy.IsAlive)
			.ToList();
		if (aliveEnemies.Count == 0)
		{
			return;
		}

		List<Creature> uncharmed = aliveEnemies
			.Where(enemy => !enemy.HasPower<VenusCharmPower>())
			.ToList();
		List<Creature> pool = uncharmed.Count > 0 ? uncharmed : aliveEnemies;

		Creature target = pool
			.OrderBy(enemy => enemy.CurrentHp)
			.ThenBy(enemy => enemy.Name)
			.First();

		Flash([target]);
		await PowerCmd.Apply<VenusCharmPower>(choiceContext, target, 1m, Owner.Creature, null);
	}
}
