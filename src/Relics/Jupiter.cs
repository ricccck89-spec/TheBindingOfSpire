using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Jupiter : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override async Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GULP, 0.58f);
		await CreatureCmd.GainMaxHp(base.Owner.Creature, 8m);
		await CreatureCmd.Heal(base.Owner.Creature, 8m);
	}

	public override async Task BeforeCombatStart()
	{
		Flash();
		IsaacAttackVfx.PlayJupiterFartRing(base.Owner?.Creature);
		BlockingPlayerChoiceContext ctx = new BlockingPlayerChoiceContext();
		foreach (Creature e in base.Owner.Creature.CombatState?.HittableEnemies.Where((Creature x) => x.IsAlive).ToList() ?? new List<Creature>())
		{
			await PowerCmd.Apply<PoisonPower>(ctx, e, 6m, base.Owner.Creature, null);
		}
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (!CombatManager.Instance.IsInProgress || target != base.Owner?.Creature || result.UnblockedDamage <= 0)
		{
			return;
		}
		Flash();
		IsaacAttackVfx.PlayJupiterFartRing(base.Owner.Creature);
		foreach (Creature e in base.Owner.Creature.CombatState?.HittableEnemies.Where((Creature x) => x.IsAlive).ToList() ?? new List<Creature>())
		{
			await PowerCmd.Apply<PoisonPower>(choiceContext, e, 3m, base.Owner.Creature, null);
		}
	}
}
