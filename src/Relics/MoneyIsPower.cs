using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class MoneyIsPower : RelicModel
{
	private int _appliedGoldStrength;
	private int _appliedGoldDexterity;
	private bool _firstKillGoldAwarded;
	private bool _isSyncingStats;
	private bool _syncRequestedAgain;

	public override RelicRarity Rarity => RelicRarity.Common;

	public override bool ShowCounter => true;

	public override int DisplayAmount => Owner == null ? 0 : CalculateGoldStrength(Owner.Gold);

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("PickupGold", 60m),
		new IntVar("GoldPerStrength", 100m),
		new IntVar("DexThreshold", 400m),
		new IntVar("BonusDex", 1m),
		new IntVar("KillGold", 15m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_COINS_FALLING, 0.65f);
		await PlayerCmd.GainGold(DynamicVars["PickupGold"].BaseValue, Owner);
		InvokeDisplayAmountChanged();

		if (CombatManager.Instance.IsInProgress)
		{
			SubscribeGoldChanged();
			await SyncCombatStatsAsync();
		}
	}

	public override async Task BeforeCombatStart()
	{
		_appliedGoldStrength = 0;
		_appliedGoldDexterity = 0;
		_firstKillGoldAwarded = false;
		SubscribeGoldChanged();
		InvokeDisplayAmountChanged();
		await SyncCombatStatsAsync();
	}

	public override async Task AfterGoldGained(Player player)
	{
		if (player != Owner)
		{
			return;
		}

		InvokeDisplayAmountChanged();
		if (CombatManager.Instance.IsInProgress)
		{
			await SyncCombatStatsAsync();
		}
	}

	public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (!CombatManager.Instance.IsInProgress
			|| _firstKillGoldAwarded
			|| wasRemovalPrevented
			|| creature == null
			|| !creature.IsEnemy
			|| creature.IsPet
			|| creature.HasPower<MinionPower>())
		{
			return;
		}

		_firstKillGoldAwarded = true;
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_PENNY_PICKUP, 0.65f);
		await PlayerCmd.GainGold(DynamicVars["KillGold"].BaseValue, Owner);
		await SyncCombatStatsAsync(choiceContext);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		UnsubscribeGoldChanged();
		_appliedGoldStrength = 0;
		_appliedGoldDexterity = 0;
		_firstKillGoldAwarded = false;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override Task AfterRemoved()
	{
		UnsubscribeGoldChanged();
		return Task.CompletedTask;
	}

	private int CalculateGoldStrength(int gold)
	{
		if (gold <= 0)
		{
			return 0;
		}

		int step = Math.Max(1, DynamicVars["GoldPerStrength"].IntValue);
		return Math.Max(1, gold / step);
	}

	private void SubscribeGoldChanged()
	{
		if (Owner == null)
		{
			return;
		}
		Owner.GoldChanged -= OnOwnerGoldChanged;
		Owner.GoldChanged += OnOwnerGoldChanged;
	}

	private void UnsubscribeGoldChanged()
	{
		if (Owner == null)
		{
			return;
		}
		Owner.GoldChanged -= OnOwnerGoldChanged;
	}

	private void OnOwnerGoldChanged()
	{
		InvokeDisplayAmountChanged();
		if (CombatManager.Instance.IsInProgress)
		{
			TaskHelper.RunSafely(SyncCombatStatsAsync());
		}
	}

	private async Task SyncCombatStatsAsync(PlayerChoiceContext? choiceContext = null)
	{
		if (!CombatManager.Instance.IsInProgress || Owner?.Creature == null || !Owner.Creature.IsAlive)
		{
			return;
		}

		if (_isSyncingStats)
		{
			_syncRequestedAgain = true;
			return;
		}

		_isSyncingStats = true;
		try
		{
			do
			{
				_syncRequestedAgain = false;
				PlayerChoiceContext ctx = choiceContext ?? new ThrowingPlayerChoiceContext();

				int targetStrength = CalculateGoldStrength(Owner.Gold);
				int strengthDelta = targetStrength - _appliedGoldStrength;
				if (strengthDelta != 0)
				{
					_appliedGoldStrength += strengthDelta;
					Flash();
					await PowerCmd.Apply<StrengthPower>(ctx, Owner.Creature, strengthDelta, Owner.Creature, null);
				}

				int targetDexterity = Owner.Gold >= DynamicVars["DexThreshold"].IntValue
					? DynamicVars["BonusDex"].IntValue
					: 0;
				int dexterityDelta = targetDexterity - _appliedGoldDexterity;
				if (dexterityDelta != 0)
				{
					_appliedGoldDexterity += dexterityDelta;
					await PowerCmd.Apply<DexterityPower>(ctx, Owner.Creature, dexterityDelta, Owner.Creature, null);
				}
			}
			while (_syncRequestedAgain && CombatManager.Instance.IsInProgress && Owner?.Creature?.IsAlive == true);
		}
		finally
		{
			_isSyncingStats = false;
		}
	}
}
