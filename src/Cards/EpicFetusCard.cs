using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Cards;

/// <summary>
/// Epic Fetus special Attack card: marks the target enemy's feet with a red crosshair,
/// locks on briefly, then drops an authentic Isaac missile from above dealing massive
/// blast damage + 50% splash damage to all other enemies and triggering bomb synergies.
/// </summary>
public class EpicFetusCard : CardModel
{
	public override string PortraitPath => "res://BindingOfTheSpire/cards/epic_fetus_card.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(28m, ValueProp.Move)
	};

	public EpicFetusCard()
		: base(2, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int shotCount = MultiShotHelper.GetShotCount(base.Owner);
		ICombatState? combatState = base.CombatState ?? base.Owner?.Creature?.CombatState;
		List<Creature> enemies = combatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}

		Creature? target = cardPlay.Target;
		if (target == null || !target.IsAlive)
		{
			target = enemies.OrderByDescending(e => e.CurrentHp).First();
		}

		BombVisualHelper.BombModifiers mods = BombCmd.ResolveEffectiveModifiers(base.Owner);
		await IsaacAttackVfx.PlayEpicFetusStrikeAsync(target, enemies, shotCount);

		decimal mainDmg = BombCmd.ComputeBlastDamage(base.DynamicVars.Damage.BaseValue, mods, isCardSource: true);
		await DamageCmd.Attack(mainDmg)
			.WithHitCount(1)
			.WithNoAttackerAnim()
			.FromCard(this, cardPlay)
			.Targeting(target)
			.Execute(choiceContext);

		decimal splashDmg = Math.Max(1m, Math.Round(mainDmg * 0.5m));
		foreach (Creature other in enemies.Where(e => e.IsAlive && e != target))
		{
			await CreatureCmd.Damage(choiceContext, other, splashDmg, ValueProp.Unpowered, null);
		}

		await BombCmd.ApplyBombModifiersAfterBlastAsync(base.Owner, choiceContext, enemies, mods, isCardSource: true);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(10m);
	}
}
