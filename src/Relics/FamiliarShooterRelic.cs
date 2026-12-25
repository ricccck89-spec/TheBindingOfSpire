using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

/// <summary>
/// Unified base class for autonomous per-turn (or multi-turn) Isaac familiar relics.
/// </summary>
public abstract class FamiliarShooterRelic : RelicModel
{
	private int _turnCounter;

	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	public abstract string FamiliarNodeName { get; }
	public abstract string EmbeddedTextureFile { get; }
	public virtual int Damage => 4;
	public virtual int Shots => 1;
	public virtual int TurnInterval => 1;
	public virtual bool Unblockable => false;
	public virtual bool HitLowestHp => false;
	public virtual bool AoeAll => false;
	public virtual int PoisonOnHit => 0;
	public virtual int WeakOnHit => 0;
	public virtual int VulnerableOnHit => 0;
	public virtual int WeakChancePercent => 100;
	public virtual int KillHeal => 0;
	public virtual int SelfBlockOnTurn => 0;
	public virtual int VictoryGold => 0;
	public virtual int VictoryHeal => 0;
	public virtual int VictorySoulHearts => 0;
	public virtual int CombatStartCharge => 0;
	public virtual int BossVulnerableOnStart => 0;
	public virtual bool UsesOrbitalSlot => false;
	public virtual bool IsDamageRetaliate => false;
	public virtual int RetaliateDamage => 0;
	public virtual int RetaliatePoison => 0;
	public virtual int RetaliateStrength => 0;
	public virtual int RetaliateMaxTriggers => 0;
	public virtual Color TearColor => new Color(0.65f, 0.88f, 1.0f, 0.96f);

	private int _retaliateTriggers;

	public override bool ShowCounter => TurnInterval > 1;
	public override int DisplayAmount => _turnCounter;

	public override async Task BeforeCombatStart()
	{
		_turnCounter = 0;
		_retaliateTriggers = 0;
		if (ShowCounter) InvokeDisplayAmountChanged();

		if (CombatStartCharge > 0 && base.Owner?.Relics != null)
		{
			foreach (var r in base.Owner.Relics)
			{
				if (r is IChargeableRelic cr && cr.CurrentCharge < (int)cr.DynamicVars["Charge"].BaseValue)
				{
					cr.CurrentCharge += CombatStartCharge;
					Flash();
					break;
				}
			}
		}

		if (BossVulnerableOnStart > 0 && base.Owner?.Creature?.CombatState != null)
		{
			var enemies = base.Owner.Creature.CombatState.HittableEnemies.Where(x => x.IsAlive).ToList();
			if (enemies.Count > 0)
			{
				Flash(enemies);
				var ctx = new BlockingPlayerChoiceContext();
				foreach (var e in enemies)
				{
					await PowerCmd.Apply<VulnerablePower>(ctx, e, BossVulnerableOnStart, base.Owner.Creature, null);
				}
			}
		}
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != CombatSide.Player || !CombatManager.Instance.IsInProgress || base.Owner?.Creature == null)
		{
			return;
		}
		var cs = base.Owner.Creature.CombatState;
		if (cs == null) return;

		if (SelfBlockOnTurn > 0)
		{
			Flash();
			await CreatureCmd.GainBlock(base.Owner.Creature, SelfBlockOnTurn, ValueProp.Unpowered, null);
		}

		if (Damage <= 0) return;

		if (TurnInterval > 1)
		{
			_turnCounter++;
			if (_turnCounter < TurnInterval)
			{
				InvokeDisplayAmountChanged();
				return;
			}
			_turnCounter = 0;
			InvokeDisplayAmountChanged();
		}

		ValueProp props = Unblockable ? (ValueProp.Unblockable | ValueProp.Unpowered) : ValueProp.Unpowered;
		FamiliarVfxStyle vfxStyle = FamiliarSpriteCatalog.ResolveVfxStyle(this);

		if (AoeAll)
		{
			var enemies = cs.HittableEnemies.Where(x => x.IsAlive).ToList();
			if (enemies.Count == 0) return;
			Flash(enemies);
			if (vfxStyle == FamiliarVfxStyle.AuraPulse)
			{
				IsaacAttackVfx.PlayFamiliarAuraPulse(base.Owner.Creature, FamiliarNodeName, new Color(TearColor.R, TearColor.G, TearColor.B, 0.72f), maxScale: 2.6f, duration: 0.40f, AudioClipIds.SFX_BLOOD_FIRE, 0.45f);
			}
			else if (vfxStyle == FamiliarVfxStyle.DarkBrimstoneRing)
			{
				IsaacAttackVfx.PlayFamiliarAttackByStyle(base.Owner.Creature, enemies[0], FamiliarNodeName, vfxStyle, TearColor, shotIndex: 0, totalShots: 1);
			}
			else
			{
				for (int idx = 0; idx < enemies.Count; idx++)
				{
					IsaacAttackVfx.PlayFamiliarAttackByStyle(base.Owner.Creature, enemies[idx], FamiliarNodeName, vfxStyle, TearColor, shotIndex: idx, totalShots: enemies.Count);
				}
			}
			await Cmd.Wait(0.14f, ignoreCombatEnd: true);
			foreach (var e in enemies)
			{
				if (e.IsAlive)
				{
					await ApplyHitEffectsAsync(choiceContext, e, props);
				}
			}
		}
		else
		{
			for (int i = 0; i < Shots; i++)
			{
				var alive = cs.HittableEnemies.Where(x => x.IsAlive).ToList();
				if (alive.Count == 0) break;
				Creature target = HitLowestHp
					? alive.OrderBy(x => x.CurrentHp).First()
					: alive[base.Owner.RunState.Rng.CombatTargets.NextInt(alive.Count)];
				Flash(new[] { target });
				IsaacAttackVfx.PlayFamiliarAttackByStyle(base.Owner.Creature, target, FamiliarNodeName, vfxStyle, TearColor, shotIndex: i, totalShots: Shots);
				await Cmd.Wait(Shots > 1 ? 0.08f : 0.14f, ignoreCombatEnd: true);
				await ApplyHitEffectsAsync(choiceContext, target, props);
			}
		}

		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}

	private async Task ApplyHitEffectsAsync(PlayerChoiceContext context, Creature target, ValueProp props)
	{
		bool wasAlive = target.IsAlive;
		await CreatureCmd.Damage(context, target, Damage, props, null);
		if (KillHeal > 0 && wasAlive && target.IsDead && base.Owner?.Creature != null)
		{
			await CreatureCmd.Heal(base.Owner.Creature, KillHeal);
		}
		if (!target.IsAlive || base.Owner?.Creature == null) return;
		if (PoisonOnHit > 0)
			await PowerCmd.Apply<PoisonPower>(context, target, PoisonOnHit, base.Owner.Creature, null);
		if (WeakOnHit > 0 && (WeakChancePercent >= 100 || base.Owner.RunState.Rng.CombatTargets.NextInt(100) < WeakChancePercent))
			await PowerCmd.Apply<WeakPower>(context, target, WeakOnHit, base.Owner.Creature, null);
		if (VulnerableOnHit > 0)
			await PowerCmd.Apply<VulnerablePower>(context, target, VulnerableOnHit, base.Owner.Creature, null);
	}

	public override async Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult result,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (!IsDamageRetaliate || target != base.Owner?.Creature || dealer == null || dealer == base.Owner.Creature || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		if (RetaliateMaxTriggers > 0 && _retaliateTriggers >= RetaliateMaxTriggers)
		{
			return;
		}
		_retaliateTriggers++;
		Flash();
		if (RetaliateStrength > 0)
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, base.Owner.Creature, RetaliateStrength, base.Owner.Creature, null);
		}
		if (RetaliatePoison > 0)
		{
			var enemies = base.Owner.Creature.CombatState?.HittableEnemies.Where(x => x.IsAlive).ToList() ?? [];
			if (RetaliateDamage <= 0 && enemies.Count > 0)
			{
				FamiliarVfxStyle retalStyle = FamiliarSpriteCatalog.ResolveVfxStyle(this);
				IsaacAttackVfx.PlayFamiliarAttackByStyle(base.Owner.Creature, dealer.IsAlive ? dealer : enemies[0], FamiliarNodeName, retalStyle, TearColor, shotIndex: 0, totalShots: 1);
			}
			foreach (var e in enemies)
			{
				await PowerCmd.Apply<PoisonPower>(choiceContext, e, RetaliatePoison, base.Owner.Creature, null);
			}
		}
		if (RetaliateDamage > 0 && dealer.IsAlive)
		{
			FamiliarVfxStyle retalStyle = FamiliarSpriteCatalog.ResolveVfxStyle(this);
			IsaacAttackVfx.PlayFamiliarAttackByStyle(base.Owner.Creature, dealer, FamiliarNodeName, retalStyle, TearColor, shotIndex: 0, totalShots: 1);
			await Cmd.Wait(0.12f, ignoreCombatEnd: true);
			await CreatureCmd.Damage(choiceContext, dealer, RetaliateDamage, ValueProp.Unpowered, null);
			await CombatManager.Instance.CheckWinCondition();
		}
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		await base.AfterCombatVictory(room);
		if (base.Owner == null) return;
		if (VictoryGold > 0)
		{
			Flash();
			await PlayerCmd.GainGold(VictoryGold, base.Owner);
		}
		if (VictoryHeal > 0 && base.Owner.Creature != null)
		{
			Flash();
			await CreatureCmd.Heal(base.Owner.Creature, VictoryHeal);
		}
		if (VictorySoulHearts > 0)
		{
			Flash();
			await SoulShieldCommand.GainSoulHeart(base.Owner, VictorySoulHearts);
		}
	}
}
