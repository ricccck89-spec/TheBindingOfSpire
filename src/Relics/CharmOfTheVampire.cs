using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BindingOfTheSpire.Relics;

public class CharmOfTheVampire : RelicModel
{
	private int _killCount;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override bool ShowCounter => true;

	public override int DisplayAmount => _killCount;

	[SavedProperty]
	public int KillCount
	{
		get
		{
			return _killCount;
		}
		set
		{
			AssertMutable();
			_killCount = Math.Max(0, value);
			InvokeDisplayAmountChanged();
		}
	}

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Kills", 13m),
		new HealVar(12m)
	};

	public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature target, CardModel? cardSource, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (target == null || !target.IsEnemy || wasRemovalPrevented || base.Owner?.Creature == null || !base.Owner.Creature.IsAlive)
		{
			return;
		}
		KillCount++;
		int threshold = base.DynamicVars["Kills"].IntValue;
		if (KillCount >= threshold)
		{
			KillCount -= threshold;
			Flash(new Creature[] { base.Owner.Creature });
			RelicPresentationHelper.PlayPckSfx(AudioClipIds.VAMP, 0.65f);
			await CreatureCmd.Heal(base.Owner.Creature, base.DynamicVars.Heal.BaseValue);
		}
	}
}
