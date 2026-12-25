using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Cards;

/// <summary>
/// Dr. Fetus special Attack card: throws a fuse-lit bomb across all enemies.
/// Synergizes with Pyro (+4 damage) and Hot Bombs (+3 Burn).
/// </summary>
public class DrFetusCard : CardModel
{
	public override string PortraitPath => "res://BindingOfTheSpire/cards/dr_fetus_card.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(14m, ValueProp.Move)
	};

	public DrFetusCard()
		: base(1, CardType.Attack, CardRarity.Ancient, TargetType.AllEnemies)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int shotCount = MultiShotHelper.GetShotCount(base.Owner);
		ICombatState? combatState = base.CombatState ?? base.Owner?.Creature?.CombatState;
		List<Creature> enemies = combatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? new List<Creature>();
		BombVisualHelper.BombModifiers mods = BindingOfTheSpire.Commands.BombCmd.ResolveEffectiveModifiers(base.Owner);

		if (await IsaacWeaponSynergyResolver.TryResolveSynergyAsync(
			base.Owner, this, cardPlay, choiceContext, IsaacWeaponTag.DrFetus, null, shotCount))
		{
			// Ensure Dr. Fetus bomb-relic synergies (Hot/Sad/Butt/Scatter/Brimstone/Ghost/Nancy/etc.) still trigger on weapon combos!
			List<Creature> surviving = combatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? enemies;
			if (surviving.Count > 0)
			{
				await BindingOfTheSpire.Commands.BombCmd.ApplyBombModifiersAfterBlastAsync(
					base.Owner, choiceContext, surviving, mods, isCardSource: true);
			}
			return;
		}
		if (enemies.Count == 0)
		{
			return;
		}

		await IsaacAttackVfx.PlayDrFetusCardBombAsync(base.Owner.Creature, enemies, shotCount, mods);

		decimal finalDamage = BindingOfTheSpire.Commands.BombCmd.ComputeBlastDamage(
			base.DynamicVars.Damage.BaseValue, mods, isCardSource: true);
		await DamageCmd.Attack(finalDamage)
			.WithHitCount(1)
			.WithNoAttackerAnim()
			.FromCard(this, cardPlay)
			.TargetingAllOpponents(combatState)
			.Execute(choiceContext);

		await BindingOfTheSpire.Commands.BombCmd.ApplyBombModifiersAfterBlastAsync(
			base.Owner, choiceContext, enemies, mods, isCardSource: true);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(6m);
	}
}
