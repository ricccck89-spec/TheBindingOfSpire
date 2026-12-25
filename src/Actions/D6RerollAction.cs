using System.Threading.Tasks;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace BindingOfTheSpire.Actions;

/// <summary>
/// D6 联机同步动作：
/// 全队同步扣除充能并推进对应的共享/玩家 RNG；奖励、商店、恶魔房、天使房 UI 仅在持有者本地刷新，
/// 宝箱房（全队共享）则在全队同步重随。
/// </summary>
public class D6RerollAction : GameAction
{
	public const int ModeRewards = 0;
	public const int ModeShop = 1;
	public const int ModeDevilRoom = 2;
	public const int ModeAngelRoom = 3;
	public const int ModeTreasureRoom = 4;
	public const int ModeCardRewards = 5;

	private readonly Player _owner;
	private readonly D6 _relic;
	private readonly int _mode;
	private readonly int _rewardRelicCount;

	public override ulong OwnerId => _owner.NetId;

	public override GameActionType ActionType => GameActionType.NonCombat;

	public D6RerollAction(Player owner, D6 relic, int mode, int rewardRelicCount = 0)
	{
		_owner = owner;
		_relic = relic;
		_mode = mode;
		_rewardRelicCount = rewardRelicCount;
	}

	protected override async Task ExecuteAction()
	{
		await _relic.ExecuteSyncedRerollAsync(_mode, _rewardRelicCount);
		ConsumableManager.RecordLastUsedActiveRelic(_owner, _relic);
	}

	public override INetAction ToNetAction()
	{
		return new NetD6RerollAction
		{
			relicIndex = _owner.Relics.IndexOf(_relic),
			ownerNetId = _owner.NetId,
			mode = _mode,
			rewardRelicCount = _rewardRelicCount
		};
	}
}
