using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class TheRelic : RelicModel
{
	private const int ChargeThreshold = 3;
	private const int HighSoulThreshold = 20;
	private const int NormalSoulGrant = 15;
	private const int HighSoulHealGrant = 10;
	private const int HighSoulGrant = 8;
	private const decimal RetaliationDamage = 5m;

	private int _counter;
	private int _soulBeforeDamage;
	private bool _retaliatedThisTurn;
	private bool _retaliating;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override bool ShowCounter => true;

	public override int DisplayAmount => _counter;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("SoulHeart", NormalSoulGrant),
		new DamageVar(RetaliationDamage, ValueProp.Unblockable | ValueProp.Unpowered)
	];

	[SavedProperty]
	public int Counter
	{
		get => _counter;
		set
		{
			AssertMutable();
			_counter = value;
			Status = _counter >= ChargeThreshold - 1 ? RelicStatus.Active : RelicStatus.Normal;
			InvokeDisplayAmountChanged();
		}
	}

	private int GetCurrentSoulHearts()
	{
		if (Owner == null)
		{
			return 0;
		}

		IsaacPlugin.modSave.SoulHeart.TryGetValue(Owner.NetId, out int soul);
		return soul;
	}

	public override Task BeforeCombatStart()
	{
		_retaliatedThisTurn = false;
		_retaliating = false;
		_soulBeforeDamage = GetCurrentSoulHearts();
		return Task.CompletedTask;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == Owner)
		{
			_retaliatedThisTurn = false;
		}

		return Task.CompletedTask;
	}

	public override Task BeforeDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (target == Owner?.Creature)
		{
			_soulBeforeDamage = GetCurrentSoulHearts();
		}

		return Task.CompletedTask;
	}

	public override async Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult result,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (!CombatManager.Instance.IsInProgress
			|| _retaliating
			|| _retaliatedThisTurn
			|| target != Owner?.Creature
			|| Owner.Creature.IsDead)
		{
			return;
		}

		int soulAfter = GetCurrentSoulHearts();
		if (soulAfter >= _soulBeforeDamage)
		{
			return;
		}

		_retaliatedThisTurn = true;
		_soulBeforeDamage = soulAfter;

		List<Creature> enemies = Owner.Creature.CombatState.HittableEnemies
			.Where(e => e.IsAlive)
			.ToList();

		if (enemies.Count == 0)
		{
			return;
		}

		_retaliating = true;
		try
		{
			Flash();
			IsaacAttackVfx.PlayFamiliarAuraPulse(
				Owner.Creature,
				"TheRelicPulse",
				new Color(0.55f, 0.86f, 1.0f, 0.72f),
				maxScale: 2.8f,
				duration: 0.40f,
				AudioClipIds.RELIC_HOLY,
				0.55f);

			await CreatureCmd.Damage(
				choiceContext,
				enemies,
				DynamicVars.Damage.BaseValue,
				ValueProp.Unblockable | ValueProp.Unpowered,
				Owner.Creature);
		}
		finally
		{
			_retaliating = false;
		}
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		int gain = room.RoomType is RoomType.Elite or RoomType.Boss ? 2 : 1;
		int next = _counter + gain;

		if (next < ChargeThreshold)
		{
			Counter = next;
			return;
		}

		Counter = 0;
		Flash();
		IsaacAttackVfx.PlayFamiliarAuraPulse(
			Owner?.Creature,
			"TheRelic",
			new Color(0.55f, 0.85f, 1.0f, 0.72f),
			maxScale: 2.6f,
			duration: 0.46f,
			AudioClipIds.RELIC_SUPERHOLY,
			0.62f);

		if (GetCurrentSoulHearts() >= HighSoulThreshold)
		{
			await CreatureCmd.Heal(Owner.Creature, HighSoulHealGrant);
			await SoulShieldCommand.GainSoulHeart(Owner, HighSoulGrant);
		}
		else
		{
			await SoulShieldCommand.GainSoulHeart(Owner, NormalSoulGrant);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_retaliatedThisTurn = false;
		_retaliating = false;
		return Task.CompletedTask;
	}
}
