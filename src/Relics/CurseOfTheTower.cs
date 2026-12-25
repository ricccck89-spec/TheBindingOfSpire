using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class CurseOfTheTower : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(12m, ValueProp.Unpowered)
	};

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target != base.Owner?.Creature || result.UnblockedDamage <= 0 || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		List<Creature> enemies = base.Owner.Creature.CombatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.ExplosionWavs, 0.72f, 1.12f, 60);
		BombVisualHelper.BombModifiers mods = BombCmd.ResolveEffectiveModifiers(base.Owner);
		decimal dmg = BombCmd.ComputeBlastDamage(base.DynamicVars.Damage.BaseValue, mods, isCardSource: true);
		foreach (Creature enemy in enemies)
		{
			if (enemy.IsAlive)
			{
				RelicPresentationHelper.PlayExplosionVfx(enemy, mods.MrMega ? 2.9f : 2.2f);
				await CreatureCmd.Damage(choiceContext, enemy, dmg, ValueProp.Unpowered, null);
			}
		}
		await BombCmd.ApplyBombModifiersAfterBlastAsync(base.Owner, choiceContext, enemies, mods, isCardSource: true);
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
