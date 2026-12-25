using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Patches;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BindingOfTheSpire.Relics;

public class DadsKey : IChargeableRelic, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.Any;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => (decimal)_currentCharge >= base.DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new RelicChargeVar(2m) };

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			_currentCharge = (int)Math.Min(value, base.DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	public DadsKey()
	{
		_currentCharge = 2;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated)
		{
			return;
		}
		ConsumeCharge();
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_UNLOCK, 0.72f);
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_DOOR_HEAVY_OPEN, 0.65f);

		bool inCombat = CombatManager.Instance?.IsInProgress == true
			&& RunManager.Instance?.ActionQueueSynchronizer?.CombatState != ActionSynchronizerCombatState.NotInCombat;
		if (inCombat)
		{
			foreach (Creature enemy in base.Owner?.Creature?.CombatState?.HittableEnemies.Where((Creature e) => e.IsAlive).ToList() ?? new List<Creature>())
			{
				if (enemy.Block > 0)
				{
					await CreatureCmd.LoseBlock(playerChoiceContext, enemy, enemy.Block, base.Owner.Creature);
				}
			}
			await CardPileCmd.Draw(playerChoiceContext, 2m, base.Owner);
		}
		else
		{
			float d = Math.Max(0f, IsaacPlugin.modSave.DevilRoomOpenRate);
			float a = Math.Max(0f, IsaacPlugin.modSave.AngelRoomOpenRate);
			float total = d + a;
			if (total > 0.01f)
			{
				IsaacPlugin.modSave.DevilRoomOpenRate = 100f * (d / total);
				IsaacPlugin.modSave.AngelRoomOpenRate = 100f * (a / total);
			}
			else if (IsaacPlugin.modSave.DealWithDevil.Values.Any((bool v) => v))
			{
				IsaacPlugin.modSave.DevilRoomOpenRate = 100f;
				IsaacPlugin.modSave.AngelRoomOpenRate = 0f;
			}
			else
			{
				IsaacPlugin.modSave.DevilRoomOpenRate = 50f;
				IsaacPlugin.modSave.AngelRoomOpenRate = 50f;
			}
			IsaacPlugin.BroadcastRunStateIfHost();
			NTopBarDevilAngelPatch.Refresh(force: true);
		}
	}
}
