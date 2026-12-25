using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Entities;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.Patches;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class GoatHead : RelicModel
{
	public const float DevilCostDiscountFactor = 0.75f;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Discount", 25m),
		new PowerVar<VulnerablePower>(1m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<VulnerablePower>()
	};

	public override async Task AfterObtained()
	{
		Flash(); RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_UNHOLY, 0.56f);
		NTopBarDevilAngelPatch.Refresh(force: true);
		RefreshCurrentDevilRoomPrices();
		if (base.Owner?.Creature?.CombatState != null)
		{
			await ApplyOpeningVulnerable();
		}
	}

	public override async Task BeforeCombatStart()
	{
		await ApplyOpeningVulnerable();
	}

	private async Task ApplyOpeningVulnerable()
	{
		ICombatState? combatState = base.Owner?.Creature?.CombatState;
		if (combatState == null)
		{
			return;
		}
		List<Creature> enemies = combatState.HittableEnemies.Where((Creature e) => e.IsAlive).ToList();
		if (enemies.Count > 0)
		{
			Flash();
			await PowerCmd.Apply<VulnerablePower>(new ThrowingPlayerChoiceContext(), enemies, base.DynamicVars["VulnerablePower"].BaseValue, base.Owner.Creature, null);
		}
	}

	private static void RefreshCurrentDevilRoomPrices()
	{
		SanctumOfferBoard? inv = IsaacDevilRoom.Instance?.Inventory;
		if (inv == null)
		{
			return;
		}
		foreach (PactRelicOffer entry in inv.DevilRelicEntries)
		{
			if (entry.IsStocked)
			{
				entry.CalcCost();
			}
		}
	}
}
