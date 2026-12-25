using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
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

public class Aries : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Common;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<DexterityPower>(2m),
		new DamageVar(8m, ValueProp.Unpowered)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<DexterityPower>()
	};

	public override async Task BeforeCombatStart()
	{
		Flash();
		await PowerCmd.Apply<DexterityPower>(new ThrowingPlayerChoiceContext(), base.Owner.Creature, base.DynamicVars["DexterityPower"].BaseValue, base.Owner.Creature, null);
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (!CombatManager.Instance.IsInProgress
			|| target != base.Owner.Creature
			|| dealer == null
			|| !dealer.IsEnemy
			|| !dealer.IsAlive
			|| props.HasFlag(ValueProp.Unpowered))
		{
			return;
		}

		// 有格挡抵御了攻击（或受击时仍保留格挡）即触发冲撞反伤
		if (result.BlockedDamage > 0 || base.Owner.Creature.Block > 0)
		{
			Flash(new Creature[] { dealer });
			await CreatureCmd.Damage(choiceContext, dealer, base.DynamicVars.Damage, base.Owner.Creature);
		}
	}
}
