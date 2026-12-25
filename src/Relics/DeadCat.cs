using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using BindingOfTheSpire.Pets;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class DeadCat : RelicModel
{
	private const int MaxLives = 9;
	private const int TargetMaxHp = 16;

	private int _livesRemaining = MaxLives;
	private bool _wasUsed;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override bool ShowCounter => true;

	public override int MerchantCost => 450;

	public override int DisplayAmount => _livesRemaining;

	public override bool IsUsedUp => _wasUsed;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new MaxHpVar(TargetMaxHp),
		new HealVar(50m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<IntangiblePower>()
	];

	[SavedProperty]
	public int Counter
	{
		get => _livesRemaining;
		set
		{
			AssertMutable();
			Log.Info($"Saved counter: {value}");
			_livesRemaining = Math.Clamp(value, 0, MaxLives);
			if (_livesRemaining <= 0)
			{
				_wasUsed = true;
				Status = RelicStatus.Disabled;
			}
			InvokeDisplayAmountChanged();
		}
	}

	[SavedProperty]
	public bool WasUsed
	{
		get => _wasUsed;
		set
		{
			AssertMutable();
			_wasUsed = value;
			if (IsUsedUp)
			{
				Status = RelicStatus.Disabled;
			}
		}
	}

	public override async Task AfterObtained()
	{
		Flash();
		if (Owner.Creature.MaxHp > TargetMaxHp)
		{
			await CreatureCmd.SetMaxHp(Owner.Creature, TargetMaxHp);
		}
	}

	public override bool ShouldDieLate(Creature creature)
	{
		return creature != Owner.Creature || WasUsed || _livesRemaining <= 0;
	}

	public override async Task AfterPreventingDeath(Creature creature)
	{
		Flash();
		RelicPresentationHelper.PlayPckSfx(AudioClipIds.ONE_UP_THEREMIN, 0.7f);

		_livesRemaining = Math.Max(0, _livesRemaining - 1);
		InvokeDisplayAmountChanged();
		WasUsed = _livesRemaining <= 0;

		decimal healAmount = Math.Max(1m, Math.Floor(creature.MaxHp * (DynamicVars.Heal.BaseValue / 100m)));
		await CreatureCmd.Heal(creature, healAmount);

		if (CombatManager.Instance.IsInProgress)
		{
			await PowerCmd.Apply<IntangiblePower>(
				new ThrowingPlayerChoiceContext(),
				creature,
				1m,
				creature,
				null);

			Creature fly = await PlayerCmd.AddPet<Fly>(Owner);
			await fly.Monster.AfterAddedToRoom();
		}
	}

	[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.GainMaxHp))]
	private static class HalveMaxHpGainWhileLivesRemainPatch
	{
		private static void Prefix(Creature creature, ref decimal amount)
		{
			if (creature?.Player == null || amount <= 0m)
			{
				return;
			}

			DeadCat? deadCat = creature.Player.Relics
				.OfType<DeadCat>()
				.FirstOrDefault(relic => !relic.IsUsedUp && relic.Counter > 0);
			if (deadCat == null)
			{
				return;
			}

			decimal halved = Math.Floor(amount / 2m);
			if (halved < 1m && amount >= 1m)
			{
				halved = 1m;
			}

			if (halved != amount)
			{
				amount = halved;
				deadCat.Flash();
			}
		}
	}
}
