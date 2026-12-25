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
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Patches;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class BookOfBelial : IChargeableRelic, IClickableRelic
{
	public const float RoomChanceBonus = 15f;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(3m),
		new IntVar("ChanceBonus", 15m),
		new IntVar("StrAmount", 3m),
		new IntVar("VulnAmount", 1m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<VulnerablePower>(),
		HoverTipFactory.FromPower<BelialFuryPower>()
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

	public BookOfBelial()
	{
		_currentCharge = 3;
	}

	public override Task AfterObtained()
	{
		NTopBarDevilAngelPatch.Refresh(force: true);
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

		ConsumeCharge();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_DEVIL_CARD, 0.72f);

		await PowerCmd.Apply<StrengthPower>(playerChoiceContext, Owner.Creature, DynamicVars["StrAmount"].BaseValue, Owner.Creature, null);

		List<Creature> enemies = Owner.Creature.CombatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? [];
		foreach (Creature enemy in enemies)
		{
			await PowerCmd.Apply<VulnerablePower>(playerChoiceContext, enemy, DynamicVars["VulnAmount"].BaseValue, Owner.Creature, null);
		}

		await PowerCmd.Apply<BelialFuryPower>(playerChoiceContext, Owner.Creature, 1m, Owner.Creature, null);
	}
}
