using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Relics;

namespace BindingOfTheSpire.Actions;

/// <summary>
/// 复视（Diplopia）联机同步动作：
/// 由持有者本地采集当前房间/奖励界面的可复制清单并广播，全队按同一份清单与确定性 RNG 同步结算，
/// 保障联机环境下货架白嫖、奖励翻倍、宝箱复制与牌组双复制 100% 锁步一致。
/// </summary>
public class DiplopiaAction : GameAction
{
	public const int ModeRewards = 0;
	public const int ModeShop = 1;
	public const int ModeDevilOrAngelRoom = 2;
	public const int ModeTreasureRoom = 3;
	public const int ModeDeckCopy = 4;

	private readonly Player _owner;
	private readonly Diplopia _relic;
	private readonly int _mode;
	private readonly List<ModelId> _relicIds;
	private readonly List<ModelId> _potionIds;
	private readonly int _treasureRarity;

	public override ulong OwnerId => _owner.NetId;

	public override GameActionType ActionType => GameActionType.NonCombat;

	public DiplopiaAction(
		Player owner,
		Diplopia relic,
		int mode,
		List<ModelId>? relicIds = null,
		List<ModelId>? potionIds = null,
		int treasureRarity = 0)
	{
		_owner = owner;
		_relic = relic;
		_mode = mode;
		_relicIds = relicIds ?? new List<ModelId>();
		_potionIds = potionIds ?? new List<ModelId>();
		_treasureRarity = treasureRarity;
	}

	protected override async Task ExecuteAction()
	{
		PlayerChoiceContext choiceContext = new GameActionPlayerChoiceContext(this);
		await _relic.ExecuteSyncedAsync(choiceContext, _mode, _relicIds, _potionIds, (RelicRarity)_treasureRarity);
		ConsumableManager.RecordLastUsedActiveRelic(_owner, _relic);
	}

	public override INetAction ToNetAction()
	{
		return new NetDiplopiaAction
		{
			relicIndex = _owner.Relics.IndexOf(_relic),
			ownerNetId = _owner.NetId,
			mode = _mode,
			relicIds = new List<ModelId>(_relicIds),
			potionIds = new List<ModelId>(_potionIds),
			treasureRarity = _treasureRarity
		};
	}
}
