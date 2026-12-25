using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class SatanicBible : IChargeableRelic, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.Any;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => (decimal)_currentCharge >= base.DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new RelicChargeVar(6m),
		new IntVar("SoulHeart", 8m),
		new DamageVar(10m, ValueProp.Unpowered)
	};

	[SavedProperty]
	public override int CurrentCharge
	{
		get
		{
			return _currentCharge;
		}
		set
		{
			AssertMutable();
			Log.Info("Saved charge: " + value);
			_currentCharge = (int)Math.Min(value, base.DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	public SatanicBible()
	{
		_currentCharge = 6;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || (decimal)_currentCharge < base.DynamicVars["Charge"].BaseValue)
		{
			return;
		}
		ConsumeCharge();
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_SATANIC_BIBLE, 0.78f);
		RelicPresentationHelper.PlayGiantBookOverlay(AudioClipIds.VFX_GIANTBOOK_SATANICBIBLE);
		await SoulShieldCommand.GainSoulHeart(base.Owner, base.DynamicVars["SoulHeart"].IntValue);
		if (RunManager.Instance.ActionQueueSynchronizer.CombatState != ActionSynchronizerCombatState.NotInCombat
			&& base.Owner?.Creature?.CombatState != null)
		{
			await CreatureCmd.Damage(playerChoiceContext, base.Owner.Creature.CombatState.HittableEnemies, base.DynamicVars.Damage, base.Owner.Creature);
		}
	}
}
