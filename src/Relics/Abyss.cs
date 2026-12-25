using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Abyss : IChargeableRelic, IClickableRelic
{
	private bool _busy;
	private int _locustCount = 1;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.Any;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => (decimal)_currentCharge >= base.DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new RelicChargeVar(4m),
		new IntVar("Locusts", 1m)
	};

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			_currentCharge = (int)Math.Min(value, base.DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	[SavedProperty]
	public int LocustCount
	{
		get => _locustCount;
		set
		{
			AssertMutable();
			_locustCount = Math.Clamp(value, 1, 10);
			try
			{
				base.DynamicVars["Locusts"].BaseValue = _locustCount;
			}
			catch
			{
			}
		}
	}

	public Abyss()
	{
		_currentCharge = 4;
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
		bool inCombat = CombatManager.Instance?.IsInProgress == true
			&& RunManager.Instance?.ActionQueueSynchronizer?.CombatState != ActionSynchronizerCombatState.NotInCombat;
		if (inCombat)
		{
			List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where((Creature e) => e.IsAlive).ToList() ?? new List<Creature>();
			if (enemies.Count == 0)
			{
				return;
			}
			ConsumeCharge();
			Flash();
			Creature target = enemies[0];
			IsaacAttackVfx.PlayAbyssLocustSwarm(base.Owner.Creature, target, _locustCount + 2);
			for (int i = 0; i < _locustCount; i++)
			{
				List<Creature> alive = base.Owner.Creature.CombatState!.HittableEnemies.Where((Creature e) => e.IsAlive).ToList();
				if (alive.Count == 0) break;
				Creature t = alive[base.Owner.RunState.Rng.CombatTargets.NextInt(alive.Count)];
				await CreatureCmd.Damage(playerChoiceContext, t, 8m, ValueProp.Unblockable | ValueProp.Unpowered, null);
			}
			return;
		}

		// Out-of-combat: absorb unclaimed relic rewards into permanent crimson locusts
		if (LocalContext.IsMe(base.Owner) && NOverlayStack.Instance?.Peek() is NRewardsScreen rewardsScreen)
		{
			List<Control>? rewardButtons = AccessTools.FieldRefAccess<NRewardsScreen, List<Control>>(rewardsScreen, "_rewardButtons");
			Control? container = AccessTools.FieldRefAccess<NRewardsScreen, Control>(rewardsScreen, "_rewardsContainer");
			List<Control> toRemove = new List<Control>();
			List<ModelId> absorbedIds = new List<ModelId>();
			if (rewardButtons != null)
			{
				foreach (Control ctrl in rewardButtons)
				{
					if (ctrl is NRewardButton btn && btn.Reward is RelicReward rr && !rr.SuccessfullySelected && rr.Relic != null)
					{
						absorbedIds.Add(rr.Relic.Id);
						RewardSyncHelper.MarkRewardSelected(rr);
						toRemove.Add(btn);
					}
				}
			}
			if (absorbedIds.Count > 0)
			{
				ConsumeCharge();
				LocustCount += absorbedIds.Count;
				Flash();
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_ABYSS_SUCCESS, 0.74f);
				if (container != null && rewardButtons != null)
				{
					foreach (Control btn in toRemove)
					{
						rewardButtons.Remove(btn);
						if (btn.GetParent() == container)
						{
							container.RemoveChild(btn);
						}
						btn.QueueFree();
					}
					AccessTools.Method(typeof(NRewardsScreen), "UpdateScreenState")?.Invoke(rewardsScreen, null);
				}
			}
		}
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext c, CardPlay cp)
	{
		if (_busy || !CombatManager.Instance.IsInProgress || cp?.Card?.Owner != base.Owner || cp.Card.Type != CardType.Attack)
		{
			return;
		}
		ICombatState? cs = base.Owner?.Creature?.CombatState;
		if (cs == null)
		{
			return;
		}
		Creature? t = (cp.Target != null && cp.Target.IsEnemy && cp.Target.IsAlive) ? cp.Target : cs.HittableEnemies.FirstOrDefault((Creature x) => x.IsAlive);
		if (t == null)
		{
			return;
		}
		_busy = true;
		try
		{
			Flash();
			IsaacAttackVfx.PlayAbyssLocustSwarm(base.Owner.Creature, t, _locustCount);
			for (int i = 0; i < _locustCount; i++)
			{
				Creature? cur = t.IsAlive ? t : cs.HittableEnemies.FirstOrDefault((Creature x) => x.IsAlive);
				if (cur == null) break;
				await CreatureCmd.Damage(c, cur, 3m, ValueProp.Unpowered, null);
			}
		}
		finally
		{
			_busy = false;
		}
	}
}
