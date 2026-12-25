using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using BindingOfTheSpire.Cards;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Sol : RelicModel
{
	private const decimal OpeningBurn = 4m;
	private const decimal OpeningVulnerable = 1m;
	private const decimal OpeningStrength = 1m;
	private const decimal EliteHealRatio = 0.30m;
	private const int BossSoulHeartGrant = 8;

	private int _counter;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override bool ShowCounter => true;

	public override int DisplayAmount => _counter;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<BurnPower>(OpeningBurn),
		new PowerVar<VulnerablePower>(OpeningVulnerable),
		new PowerVar<StrengthPower>(OpeningStrength),
		new IntVar("SoulHeart", BossSoulHeartGrant)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<BurnPower>(),
		HoverTipFactory.FromPower<VulnerablePower>(),
		HoverTipFactory.FromPower<StrengthPower>()
	];

	[SavedProperty]
	public int Counter
	{
		get => _counter;
		set
		{
			AssertMutable();
			_counter = value;
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task BeforeCombatStart()
	{
		if (_counter <= 0)
		{
			return;
		}

		Flash([Owner.Creature]);
		await PowerCmd.Apply<StrengthPower>(
			new ThrowingPlayerChoiceContext(),
			Owner.Creature,
			_counter,
			Owner.Creature,
			null);
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || Owner.Creature.CombatState is not { RoundNumber: 1 })
		{
			return;
		}

		Flash();
		IsaacAttackVfx.PlayFamiliarAuraPulse(
			Owner.Creature,
			"SolFlare",
			new Color(1.0f, 0.76f, 0.22f, 0.72f),
			maxScale: 3.1f,
			duration: 0.48f,
			AudioClipIds.SFX_FLAME_BURST,
			0.50f);

		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, OpeningStrength, Owner.Creature, null);

		List<Creature> enemies = Owner.Creature.CombatState.HittableEnemies
			.Where(e => e.IsAlive)
			.ToList();

		foreach (Creature enemy in enemies)
		{
			await PowerCmd.Apply<BurnPower>(choiceContext, enemy, OpeningBurn, Owner.Creature, null);
			await PowerCmd.Apply<VulnerablePower>(choiceContext, enemy, OpeningVulnerable, Owner.Creature, null);
		}
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		if (room.RoomType != RoomType.Elite && room.RoomType != RoomType.Boss)
		{
			return;
		}

		Flash();
		List<CardModel> removableCurses = Owner.Deck.Cards
			.Where(card => card.Type == CardType.Curse && card is not BlackCandleCard)
			.ToList();

		if (room.RoomType == RoomType.Elite)
		{
			decimal eliteHeal = Math.Ceiling(Owner.Creature.MaxHp * EliteHealRatio);
			await CreatureCmd.Heal(Owner.Creature, eliteHeal);

			if (removableCurses.Count > 0)
			{
				CardModel curse = Owner.RunState.Rng.Niche.NextItem(removableCurses);
				await CardPileCmd.RemoveFromDeck(new[] { curse });
			}

			Counter += 1;
			LuckService.AddLuck(Owner, 1f);
			return;
		}

		await CreatureCmd.Heal(Owner.Creature, Owner.Creature.MaxHp);
		await SoulShieldCommand.GainSoulHeart(Owner, BossSoulHeartGrant);

		if (removableCurses.Count > 0)
		{
			await CardPileCmd.RemoveFromDeck(removableCurses);
		}

		Counter += 2;
		LuckService.AddLuck(Owner, 2f);
	}
}
