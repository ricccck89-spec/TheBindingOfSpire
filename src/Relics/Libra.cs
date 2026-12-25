using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Relics;

/// <summary>
/// 天秤座（Libra，ID 304）— 方案 C：溢出资源平衡
/// 拾起时获得 60 金币与 3 魂心；回合结束每剩余 1 点未消耗能量，下回合开始获得 +1 力量、+1 敏捷并多抽 1 张牌。
/// </summary>
public class Libra : RelicModel
{
	private int _storedEnergy;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override bool ShowCounter => CombatManager.Instance?.IsInProgress == true && _storedEnergy > 0;

	public override int DisplayAmount => _storedEnergy;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new GoldVar(60),
		new IntVar("SoulHeart", 3m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>()
	};

	public override async Task AfterObtained()
	{
		Flash();
		await PlayerCmd.GainGold(base.DynamicVars.Gold.BaseValue, base.Owner);
		await SoulShieldCommand.GainSoulHeart(base.Owner, base.DynamicVars["SoulHeart"].IntValue);
	}

	public override Task BeforeCombatStart()
	{
		_storedEnergy = 0;
		base.Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != CombatSide.Player || base.Owner?.PlayerCombatState == null)
		{
			return Task.CompletedTask;
		}
		int leftover = base.Owner.PlayerCombatState.Energy;
		_storedEnergy = leftover > 0 ? leftover : 0;
		base.Status = _storedEnergy > 0 ? RelicStatus.Active : RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != base.Owner || _storedEnergy <= 0)
		{
			return;
		}
		int bonus = _storedEnergy;
		_storedEnergy = 0;
		base.Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		Flash();
		await PowerCmd.Apply<StrengthPower>(choiceContext, base.Owner.Creature, bonus, base.Owner.Creature, null);
		await PowerCmd.Apply<DexterityPower>(choiceContext, base.Owner.Creature, bonus, base.Owner.Creature, null);
		await CardPileCmd.Draw(choiceContext, bonus, base.Owner);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_storedEnergy = 0;
		base.Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}
}
