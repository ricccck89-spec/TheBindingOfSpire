using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Actions;

/// <summary>
/// 虚空（VoidRelic）战斗外吞噬遗物的联机同步动作：
/// 由持有者本地收集待吞噬遗物 ID 列表及对应的商店金币/恶魔房最大生命消耗并广播，
/// 全队按同一份数据同步扣费、结算属性强化与主动吸收，且仅在持有者本地清理对应界面。
/// </summary>
public class VoidConsumeAction : GameAction
{
	private readonly Player _owner;
	private readonly VoidRelic _voidRelic;
	private readonly List<ModelId> _consumedRelicIds;
	private readonly int _goldCost;
	private readonly int _maxHpCost;
	private readonly bool _isDevilDeal;

	public override ulong OwnerId => _owner.NetId;

	public override GameActionType ActionType => GameActionType.NonCombat;

	public VoidConsumeAction(
		Player owner,
		VoidRelic voidRelic,
		List<ModelId> consumedRelicIds,
		int goldCost = 0,
		int maxHpCost = 0,
		bool isDevilDeal = false)
	{
		_owner = owner;
		_voidRelic = voidRelic;
		_consumedRelicIds = consumedRelicIds ?? new List<ModelId>();
		_goldCost = goldCost;
		_maxHpCost = maxHpCost;
		_isDevilDeal = isDevilDeal;
	}

	protected override async Task ExecuteAction()
	{
		GameActionPlayerChoiceContext choiceContext = new GameActionPlayerChoiceContext(this);
		await _voidRelic.ExecuteSyncedOutOfCombatConsumeAsync(choiceContext, _consumedRelicIds, _goldCost, _maxHpCost, _isDevilDeal);
	}

	public override INetAction ToNetAction()
	{
		return new NetVoidConsumeAction
		{
			relicIndex = _owner.Relics.IndexOf(_voidRelic),
			ownerNetId = _owner.NetId,
			consumedRelicIds = new List<ModelId>(_consumedRelicIds),
			goldCost = _goldCost,
			maxHpCost = _maxHpCost,
			isDevilDeal = _isDevilDeal
		};
	}
}
