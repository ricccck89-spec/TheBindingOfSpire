using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

/// <summary>
/// 黄道十二宫（Zodiac，ID 392）：
/// 每场战斗开始时，随机激活 12 星座之一（优先选择当前未持有的星座），
/// 本场战斗内完整获得该星座的战斗效果，悬停可查看当前激活的星座卡片。
/// </summary>
public class Zodiac : RelicModel
{
	private static readonly Func<RelicModel>[] AllSignFactories = new Func<RelicModel>[]
	{
		() => ModelDb.Relic<Taurus>(),
		() => ModelDb.Relic<Aries>(),
		() => ModelDb.Relic<Cancer>(),
		() => ModelDb.Relic<Leo>(),
		() => ModelDb.Relic<Virgo>(),
		() => ModelDb.Relic<Libra>(),
		() => ModelDb.Relic<Scorpio>(),
		() => ModelDb.Relic<Sagittarius>(),
		() => ModelDb.Relic<Capricorn>(),
		() => ModelDb.Relic<Aquarius>(),
		() => ModelDb.Relic<Pisces>(),
		() => ModelDb.Relic<Gemini>()
	};

	private RelicModel? _activeSign;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override bool ShowCounter => _activeSign != null && _activeSign.ShowCounter;

	public override int DisplayAmount => _activeSign?.DisplayAmount ?? 0;

	protected override IEnumerable<IHoverTip> ExtraHoverTips
	{
		get
		{
			if (_activeSign != null)
			{
				return HoverTipFactory.FromRelic(_activeSign);
			}
			return Array.Empty<IHoverTip>();
		}
	}

	public override async Task BeforeCombatStart()
	{
		try
		{
			List<RelicModel> allCanonicals = AllSignFactories.Select((Func<RelicModel> f) => f()).ToList();
			List<RelicModel> unowned = allCanonicals
				.Where((RelicModel sign) => !base.Owner.Relics.Any((RelicModel r) => r.Id.Equals(sign.Id)))
				.ToList();
			List<RelicModel> pool = unowned.Count > 0 ? unowned : allCanonicals;

			RelicModel picked = pool[base.Owner.RunState.Rng.Niche.NextInt(pool.Count)];
			RelicModel mutableSign = (RelicModel)picked.ToMutable();
			AccessTools.PropertySetter(typeof(RelicModel), nameof(RelicModel.Owner))?.Invoke(mutableSign, new object[] { base.Owner });
			_activeSign = mutableSign;
			base.Status = RelicStatus.Active;
			Flash();
			Log.Info($"[IsaacPlugin] Zodiac activated sign for combat: {_activeSign.Id}");
			await _activeSign.BeforeCombatStart();
			InvokeDisplayAmountChanged();
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Zodiac BeforeCombatStart failed: {ex.Message}");
		}
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (_activeSign != null)
		{
			await _activeSign.AfterPlayerTurnStart(choiceContext, player);
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (_activeSign != null)
		{
			await _activeSign.BeforeSideTurnEnd(choiceContext, side, participants);
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (_activeSign != null)
		{
			await _activeSign.AfterCardPlayed(context, cardPlay);
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		if (_activeSign != null)
		{
			await _activeSign.AfterAttack(choiceContext, command);
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (_activeSign != null)
		{
			await _activeSign.AfterDamageReceived(choiceContext, target, result, props, dealer, cardSource);
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task AfterBlockBroken(PlayerChoiceContext choiceContext, Creature target, Creature? breaker)
	{
		if (_activeSign != null)
		{
			await _activeSign.AfterBlockBroken(choiceContext, target, breaker);
		}
	}

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		return _activeSign != null
			? _activeSign.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay)
			: 1m;
	}

	public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
	{
		return _activeSign != null
			? _activeSign.ModifyHpLostAfterOsty(target, amount, props, dealer, cardSource, timing)
			: amount;
	}

	public override decimal ModifyHandDraw(Player player, decimal cardsToDraw)
	{
		return _activeSign != null
			? _activeSign.ModifyHandDraw(player, cardsToDraw)
			: cardsToDraw;
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		if (_activeSign != null)
		{
			await _activeSign.AfterCombatEnd(room);
			_activeSign = null;
		}
		base.Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
	}
}
