using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class MagicSkin : IChargeableRelic, IClickableRelic
{
	public const int BaseMaxHpCost = 5;
	public const int CostStepPerWish = 3;
	public const int CrackDamagePerStack = 2;

	private int _wishCount;

	public override RelicRarity Rarity => RelicRarity.Event;

	public GameActionType GameActionType => GameActionType.NonCombat;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public override int MerchantCost => 150;

	public bool Activated =>
		_currentCharge >= DynamicVars["Charge"].BaseValue
		&& Owner?.Creature != null
		&& Owner.Creature.MaxHp > GetNextMaxHpCost();

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(4m),
		new HpLossVar(BaseMaxHpCost),
		new IntVar("Cracks", 0m),
		new IntVar("CrackDamage", 0m),
		new PowerVar<VulnerablePower>(1m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<VulnerablePower>()
	];

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			Log.Info($"Saved charge: {value}");
			_currentCharge = (int)Math.Min(value, DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	[SavedProperty]
	public int WishCount
	{
		get => _wishCount;
		set
		{
			AssertMutable();
			_wishCount = Math.Max(0, value);
			SyncVars();
		}
	}

	public MagicSkin()
	{
		_currentCharge = 4;
	}

	public int GetNextMaxHpCost() => BaseMaxHpCost + _wishCount * CostStepPerWish;

	private void SyncVars()
	{
		if (DynamicVars.ContainsKey("HpLoss"))
		{
			DynamicVars.HpLoss.BaseValue = GetNextMaxHpCost();
		}
		if (DynamicVars.ContainsKey("Cracks"))
		{
			DynamicVars["Cracks"].BaseValue = _wishCount;
		}
		if (DynamicVars.ContainsKey("CrackDamage"))
		{
			DynamicVars["CrackDamage"].BaseValue = _wishCount * CrackDamagePerStack;
		}
	}

	public override async Task BeforeCombatStart()
	{
		if (_wishCount <= 0 || Owner?.Creature == null || !Owner.Creature.IsAlive)
		{
			return;
		}

		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_UNHOLY, 0.48f);

		int rawLoss = _wishCount * CrackDamagePerStack;
		int safeLoss = Math.Min(rawLoss, Math.Max(0, Owner.Creature.CurrentHp - 1));
		if (safeLoss > 0)
		{
			await CreatureCmd.Damage(
				new BlockingPlayerChoiceContext(),
				Owner.Creature,
				safeLoss,
				ValueProp.Unblockable | ValueProp.Unpowered,
				null);
		}

		if (Owner.Creature.IsAlive)
		{
			await PowerCmd.Apply<VulnerablePower>(
				new BlockingPlayerChoiceContext(),
				Owner.Creature,
				DynamicVars["VulnerablePower"].BaseValue,
				Owner.Creature,
				null);
		}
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

		int maxHpCost = GetNextMaxHpCost();
		ConsumeCharge();
		WishCount = _wishCount + 1;

		RelicModel rewardRelic = PickRoomTargetedRelic(_wishCount);
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_MAGIC_SKIN, 0.8f);

		await CreatureCmd.SetMaxHp(Owner.Creature, Math.Max(Owner.Creature.MaxHp - maxHpCost, 1));
		await RelicCmd.Obtain(rewardRelic, Owner);
	}

	private RelicModel PickRoomTargetedRelic(int wishNumber)
	{
		AbstractRoom? room = Owner.RunState?.CurrentRoom;
		HashSet<ModelId> ownedIds = new(Owner.Relics.Select(r => r.Id));
		ownedIds.Add(ModelDb.GetId<MagicSkin>());

		// 3rd wish onwards: guaranteed Rare or Devil Pool (unless in Angel Room where Angel Pool applies)
		if (wishNumber >= 3)
		{
			if (room is EventRoom { CanonicalEvent: IsaacAngelRoom } && TryPickFromAngelPool(ownedIds, out RelicModel? angelRelic))
			{
				return angelRelic!;
			}

			bool preferDevil = room is EventRoom { CanonicalEvent: IsaacDevilRoom } || Owner.PlayerRng.Rewards.NextBool();
			if (preferDevil && TryPickFromDevilPool(ownedIds, out RelicModel? devilRelic))
			{
				return devilRelic!;
			}

			return RelicFactory.PullNextRelicFromBack(Owner, RelicRarity.Rare, r => r is not MagicSkin).ToMutable();
		}

		// Wishes 1-2: pool determined by current room type
		switch (room)
		{
			case EventRoom { CanonicalEvent: IsaacDevilRoom }:
				if (TryPickFromDevilPool(ownedIds, out RelicModel? devilRoomRelic))
				{
					return devilRoomRelic!;
				}
				return RelicFactory.PullNextRelicFromBack(Owner, RelicRarity.Rare, r => r is not MagicSkin).ToMutable();

			case EventRoom { CanonicalEvent: IsaacAngelRoom }:
				if (TryPickFromAngelPool(ownedIds, out RelicModel? angelRoomRelic))
				{
					return angelRoomRelic!;
				}
				return RelicFactory.PullNextRelicFromBack(Owner, RelicRarity.Rare, r => r is not MagicSkin).ToMutable();

			case MerchantRoom:
				return RelicFactory.PullNextRelicFromBack(Owner, RelicRarity.Shop, r => r is not MagicSkin).ToMutable();

			case RestSiteRoom:
				if (TryPickFromAngelPool(ownedIds, out RelicModel? restAngelRelic))
				{
					return restAngelRelic!;
				}
				return RelicFactory.PullNextRelicFromBack(Owner, RelicRarity.Uncommon, r => r is not MagicSkin).ToMutable();

			case TreasureRoom:
			{
				RelicRarity treasureRarity = Owner.PlayerRng.Rewards.NextBool() ? RelicRarity.Rare : RelicRarity.Uncommon;
				return RelicFactory.PullNextRelicFromBack(Owner, treasureRarity, r => r is not MagicSkin).ToMutable();
			}

			case EventRoom:
				if (Owner.PlayerRng.Rewards.NextBool() && TryPickFromDevilPool(ownedIds, out RelicModel? eventDevilRelic))
				{
					return eventDevilRelic!;
				}
				return RelicFactory.PullNextRelicFromBack(Owner, RelicRarity.Uncommon, r => r is not MagicSkin).ToMutable();

			default:
			{
				RelicRarity rolled = RelicFactory.RollRarity(Owner.PlayerRng.Rewards);
				return RelicFactory.PullNextRelicFromBack(Owner, rolled, r => r is not MagicSkin).ToMutable();
			}
		}
	}

	private bool TryPickFromDevilPool(HashSet<ModelId> ownedIds, out RelicModel? relic)
	{
		List<ModelId> candidates = IsaacPlugin.BuildDevilPoolSnapshot()
			.Where(id => !ownedIds.Contains(id))
			.ToList();
		if (candidates.Count == 0)
		{
			relic = null;
			return false;
		}

		List<ModelId> picked = DevilAngelPoolHelper.PickWeightedRelics(candidates, 1, Owner.PlayerRng.Rewards);
		ModelId chosenId = picked.Count > 0 ? picked[0] : Owner.PlayerRng.Rewards.NextItem(candidates);
		IsaacPlugin.modSave.DevilRelicPool?.Remove(chosenId);
		relic = ModelDb.GetById<RelicModel>(chosenId).ToMutable();
		return true;
	}

	private bool TryPickFromAngelPool(HashSet<ModelId> ownedIds, out RelicModel? relic)
	{
		List<ModelId> candidates = IsaacPlugin.BuildAngelPoolSnapshot()
			.Where(id => !ownedIds.Contains(id))
			.ToList();
		if (candidates.Count == 0)
		{
			relic = null;
			return false;
		}

		List<ModelId> picked = DevilAngelPoolHelper.PickWeightedRelics(candidates, 1, Owner.PlayerRng.Rewards);
		ModelId chosenId = picked.Count > 0 ? picked[0] : Owner.PlayerRng.Rewards.NextItem(candidates);
		IsaacPlugin.modSave.AngelRelicPool?.Remove(chosenId);
		relic = ModelDb.GetById<RelicModel>(chosenId).ToMutable();
		return true;
	}
}
