using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class MidasTouch : RelicModel
{
	private readonly HashSet<Creature> _gildedEnemies = new HashSet<Creature>();

	public override RelicRarity Rarity => RelicRarity.Shop;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<WeakPower>(2m),
		new IntVar("GoldBonus", 20m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<WeakPower>()
	};

	public override Task BeforeCombatStart()
	{
		_gildedEnemies.Clear();
		return Task.CompletedTask;
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target != base.Owner?.Creature || result.UnblockedDamage <= 0 || dealer == null || !dealer.IsEnemy || !dealer.IsAlive)
		{
			return;
		}
		if (_gildedEnemies.Add(dealer))
		{
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GOLD_TURN, 0.62f);
			await PowerCmd.Apply<WeakPower>(choiceContext, dealer, base.DynamicVars.Weak.BaseValue, base.Owner.Creature, null);
		}
	}

	public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature target, CardModel? cardSource, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (!wasRemovalPrevented && _gildedEnemies.Remove(target))
		{
			Flash();
			IsaacAttackVfx.PlayCoinShower(target, 6, goldTurnSfx: true);
			await PlayerCmd.GainGold(base.DynamicVars["GoldBonus"].BaseValue, base.Owner);
		}
	}
}
