using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Actions;

/// <summary>
/// 弯折的硬币（CrookedPenny）联机同步动作：
/// 由持有者本地收集待复制的商品列表并广播，全队按同一份随机结果与商品清单同步扣充能、发奖励或给 1 金币，
/// 且仅在持有者本地修改奖励界面或清空商店/恶魔房/天使房货架，绝不篡改队友界面。
/// </summary>
public class CrookedPennyAction : GameAction
{
	public const int ModeRewards = 0;
	public const int ModeShop = 1;
	public const int ModeDevilOrAngelRoom = 2;

	private readonly Player _owner;
	private readonly CrookedPenny _relic;
	private readonly int _mode;
	private readonly List<ModelId> _relicIds;
	private readonly List<ModelId> _potionIds;
	private readonly List<ModelId> _cardIds;
	private readonly List<int> _cardUpgrades;

	public override ulong OwnerId => _owner.NetId;

	public override GameActionType ActionType => GameActionType.NonCombat;

	public CrookedPennyAction(
		Player owner,
		CrookedPenny relic,
		int mode,
		List<ModelId>? relicIds = null,
		List<ModelId>? potionIds = null,
		List<ModelId>? cardIds = null,
		List<int>? cardUpgrades = null)
	{
		_owner = owner;
		_relic = relic;
		_mode = mode;
		_relicIds = relicIds ?? new List<ModelId>();
		_potionIds = potionIds ?? new List<ModelId>();
		_cardIds = cardIds ?? new List<ModelId>();
		_cardUpgrades = cardUpgrades ?? new List<int>();
	}

	protected override async Task ExecuteAction()
	{
		await _relic.ExecuteSyncedAsync(_mode, _relicIds, _potionIds, _cardIds, _cardUpgrades);
		ConsumableManager.RecordLastUsedActiveRelic(_owner, _relic);
	}

	public override INetAction ToNetAction()
	{
		return new NetCrookedPennyAction
		{
			relicIndex = _owner.Relics.IndexOf(_relic),
			ownerNetId = _owner.NetId,
			mode = _mode,
			relicIds = new List<ModelId>(_relicIds),
			potionIds = new List<ModelId>(_potionIds),
			cardIds = new List<ModelId>(_cardIds),
			cardUpgrades = new List<int>(_cardUpgrades)
		};
	}
}
