using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class AnarchistCookbook : IChargeableRelic, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.AllEnemies;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(3m),
		new IntVar("PickupBombs", 2m),
		new IntVar("Bombs", 4m),
		new IntVar("BombDamage", 6m),
		new IntVar("SelfDamage", 6m)
	];

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			Log.Info($"Saved charge: {value}");
			_currentCharge = (int)Math.Min(value, DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	public AnarchistCookbook()
	{
		_currentCharge = 3;
	}

	public override Task AfterObtained()
	{
		Flash();
		BombCmd.AddBombs(Owner, DynamicVars["PickupBombs"].IntValue, playFeedback: true);
		return Task.CompletedTask;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated || !CombatManager.Instance.IsInProgress)
		{
			return;
		}

		List<Creature> initialEnemies = Owner.Creature.CombatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? [];
		if (initialEnemies.Count == 0)
		{
			return;
		}

		ConsumeCharge();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOMB_FUSE, 0.72f);
		RelicPresentationHelper.PlayGiantBookOverlay(AudioClipIds.VFX_GIANTBOOK_ANARCHY);

		BombVisualHelper.BombModifiers mods = BombCmd.ResolveEffectiveModifiers(Owner);
		decimal perBombDamage = BombCmd.ComputeBlastDamage(DynamicVars["BombDamage"].BaseValue, mods, isCardSource: true);
		int bombCount = DynamicVars["Bombs"].IntValue;

		HashSet<Creature> hitEnemies = new();
		for (int i = 0; i < bombCount; i++)
		{
			List<Creature> alive = Owner.Creature.CombatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? [];
			if (alive.Count == 0)
			{
				break;
			}

			Creature target = alive[Owner.RunState.Rng.CombatCardSelection.NextInt(alive.Count)];
			hitEnemies.Add(target);

			await IsaacAttackVfx.PlayIsaacPlacedBombAsync(
				Owner.Creature,
				new List<Creature> { target },
				mods,
				sizeOverride: mods.MrMega ? 2 : 1);

			if (target.IsAlive)
			{
				await CreatureCmd.Damage(playerChoiceContext, target, perBombDamage, ValueProp.Unpowered, Owner.Creature);
			}
		}

		if (hitEnemies.Count > 0)
		{
			await BombCmd.ApplyBombModifiersAfterBlastAsync(
				Owner,
				playerChoiceContext,
				hitEnemies.ToList(),
				mods,
				isCardSource: true);
		}

		if (Owner.Creature.IsAlive && !CombatManager.Instance.IsOverOrEnding)
		{
			bool negated = await BombCmd.TryNegateExplosionSelfDamageAsync(Owner);
			if (!negated)
			{
				await CreatureCmd.Damage(
					playerChoiceContext,
					Owner.Creature,
					DynamicVars["SelfDamage"].BaseValue,
					ValueProp.Unpowered,
					Owner.Creature);
			}
		}

		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
