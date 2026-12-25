using System;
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
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Pets;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class BloodPuppy : RelicModel
{
	public const int MaxBloodlust = 100;
	public const int BiteBloodlustGain = 8;
	public const int EnemyDeathBloodlustGain = 12;
	public const int Stage2SubdueHeal = 12;
	public const int Stage3SubdueHeal = 22;
	public const int SubdueSoulHeart = 6;

	private int _currentHp = BloodPuppyPet.Stage1Hp;
	private int _bloodlust;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override bool ShowCounter => true;

	public override int DisplayAmount => _bloodlust;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		new HoverTip(Title, new LocString("relics", "BLOOD_PUPPY.hoverTip"))
	];

	[SavedProperty]
	public int CurrentHp
	{
		get => _currentHp;
		set
		{
			AssertMutable();
			_currentHp = Math.Clamp(value, 0, BloodPuppyPet.Stage3Hp);
			Log.Info($"Saved BloodPuppy CurrentHp: {_currentHp}");
		}
	}

	[SavedProperty]
	public int Bloodlust
	{
		get => _bloodlust;
		set
		{
			AssertMutable();
			_bloodlust = Math.Clamp(value, 0, MaxBloodlust);
			Log.Info($"Saved BloodPuppy Bloodlust: {_bloodlust}");
			InvokeDisplayAmountChanged();
		}
	}

	public int ExpectedStage => _bloodlust >= MaxBloodlust ? 3 : _bloodlust >= BloodPuppyPet.Stage2BloodlustThreshold ? 2 : 1;

	public override async Task BeforeCombatStart()
	{
		Creature petCreature = await PlayerCmd.AddPet<BloodPuppyPet>(Owner);
		BloodPuppyPet puppy = (BloodPuppyPet)petCreature.Monster;
		puppy.relic = this;
		await petCreature.Monster.AfterAddedToRoom();
	}

	public override async Task AfterDeath(
		PlayerChoiceContext choiceContext,
		Creature target,
		CardModel? cardSource,
		bool wasRemovalPrevented,
		float deathAnimLength)
	{
		if (wasRemovalPrevented || target == null || !target.IsEnemy)
		{
			return;
		}

		BloodPuppyPet? puppy = GetAlivePuppy();
		if (puppy == null)
		{
			return;
		}

		await AddBloodlustAsync(EnemyDeathBloodlustGain);
	}

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (creature.PetOwner == Owner && creature.Monster is BloodPuppyPet puppy)
		{
			await CheckAndGrantPendingSubdueRewardAsync(puppy);
		}
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		BloodPuppyPet? puppy = GetAlivePuppy();
		if (puppy != null)
		{
			await CheckAndGrantPendingSubdueRewardAsync(puppy);
		}
	}

	public async Task AddBloodlustAsync(int amount)
	{
		if (amount <= 0)
		{
			return;
		}

		int next = Math.Clamp(_bloodlust + amount, 0, MaxBloodlust);
		if (next != _bloodlust)
		{
			_bloodlust = next;
			InvokeDisplayAmountChanged();
		}

		BloodPuppyPet? puppy = GetAlivePuppy();
		if (puppy != null)
		{
			await puppy.SyncStageFromBloodlustAsync();
		}
	}

	public void ResetBloodlust()
	{
		_bloodlust = 0;
		_currentHp = BloodPuppyPet.Stage1Hp;
		InvokeDisplayAmountChanged();
	}

	public async Task CheckAndGrantPendingSubdueRewardAsync(BloodPuppyPet puppy)
	{
		if (!puppy.TryConsumeSubdueRewardStage(out int subduedStage))
		{
			return;
		}

		int healAmount = subduedStage >= 3 ? Stage3SubdueHeal : Stage2SubdueHeal;
		Flash([Owner.Creature]);
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.65f);
		await CreatureCmd.Heal(Owner.Creature, healAmount);
		await SoulShieldCommand.GainSoulHeart(Owner, SubdueSoulHeart);
		await puppy.RefreshVisualsAndIntentAsync();
	}

	private BloodPuppyPet? GetAlivePuppy()
	{
		return Owner?.Creature?.Pets
			.Where(pet => pet is { IsAlive: true, Monster: BloodPuppyPet })
			.Select(pet => (BloodPuppyPet)pet.Monster!)
			.FirstOrDefault();
	}
}
