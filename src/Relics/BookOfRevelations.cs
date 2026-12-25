using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class BookOfRevelations : IChargeableRelic, IClickableRelic
{
	private int _sealIndex;
	private int _completedCycles;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public GameActionType GameActionType => GameActionType.Any;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(4m),
		new IntVar("SoulHeart", 6m),
		new IntVar("SealNumber", 1m),
		new IntVar("CompletedCycles", 0m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<WeakPower>(),
		HoverTipFactory.FromPower<PoisonPower>(),
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<VulnerablePower>(),
		HoverTipFactory.FromPower<DexterityPower>()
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
	public int SealIndex
	{
		get => _sealIndex;
		set
		{
			AssertMutable();
			_sealIndex = ((value % 4) + 4) % 4;
			SyncDynamicVars();
		}
	}

	[SavedProperty]
	public int CompletedCycles
	{
		get => _completedCycles;
		set
		{
			AssertMutable();
			_completedCycles = Math.Max(0, value);
			SyncDynamicVars();
		}
	}

	public BookOfRevelations()
	{
		_currentCharge = 4;
	}

	public override async Task BeforeCombatStart()
	{
		SyncDynamicVars();
		if (_completedCycles > 0 && Owner.Creature.IsAlive)
		{
			Flash();
			ThrowingPlayerChoiceContext ctx = new();
			await PowerCmd.Apply<StrengthPower>(ctx, Owner.Creature, _completedCycles, Owner.Creature, null);
			await PowerCmd.Apply<DexterityPower>(ctx, Owner.Creature, _completedCycles, Owner.Creature, null);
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

		ConsumeCharge();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUPERHOLY, 0.7f);
		RelicPresentationHelper.PlayGiantBookOverlay(AudioClipIds.VFX_GIANTBOOK_REVELATIONS);

		await SoulShieldCommand.GainSoulHeart(Owner, DynamicVars["SoulHeart"].IntValue);

		if (!CombatManager.Instance.IsInProgress || Owner.Creature.CombatState == null)
		{
			return;
		}

		List<Creature> enemies = Owner.Creature.CombatState.HittableEnemies.Where(e => e.IsAlive).ToList();
		int currentSeal = _sealIndex % 4;

		switch (currentSeal)
		{
			case 0:
				// ① 饥荒：全体虚弱 2 且本回合力量 -3
				foreach (Creature enemy in enemies)
				{
					await PowerCmd.Apply<WeakPower>(playerChoiceContext, enemy, 2m, Owner.Creature, null);
					await PowerCmd.Apply<DarkShacklesPower>(playerChoiceContext, enemy, 3m, Owner.Creature, null);
				}
				break;

			case 1:
				// ② 瘟疫：全体中毒 6
				foreach (Creature enemy in enemies)
				{
					await PowerCmd.Apply<PoisonPower>(playerChoiceContext, enemy, 6m, Owner.Creature, null);
				}
				break;

			case 2:
				// ③ 战争：力量 +2 并全体 12 伤
				await PowerCmd.Apply<StrengthPower>(playerChoiceContext, Owner.Creature, 2m, Owner.Creature, null);
				if (enemies.Count > 0)
				{
					await CreatureCmd.Damage(playerChoiceContext, enemies, 12m, ValueProp.Unpowered, Owner.Creature);
				}
				break;

			case 3:
				// ④ 死亡：全体 10 穿甲伤并易伤 2
				if (enemies.Count > 0)
				{
					await CreatureCmd.Damage(playerChoiceContext, enemies, 10m, ValueProp.Unblockable | ValueProp.Unpowered, Owner.Creature);
					foreach (Creature enemy in enemies.Where(e => e.IsAlive).ToList())
					{
						await PowerCmd.Apply<VulnerablePower>(playerChoiceContext, enemy, 2m, Owner.Creature, null);
					}
				}
				break;
		}

		_sealIndex = (currentSeal + 1) % 4;
		if (_sealIndex == 0)
		{
			_completedCycles++;
		}
		SyncDynamicVars();

		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}

	private void SyncDynamicVars()
	{
		if (DynamicVars.ContainsKey("SealNumber"))
		{
			DynamicVars["SealNumber"].BaseValue = _sealIndex + 1;
		}
		if (DynamicVars.ContainsKey("CompletedCycles"))
		{
			DynamicVars["CompletedCycles"].BaseValue = _completedCycles;
		}
	}
}
