using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class HotBombs : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Common;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(6m, ValueProp.Unpowered),
		new PowerVar<BurnPower>(3m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<BurnPower>()
	};

	public override Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOMB_FUSE, 0.55f);
		BindingOfTheSpire.Commands.BombCmd.AddBombs(base.Owner, 2);
		return Task.CompletedTask;
	}

	public override async Task BeforeCombatStart()
	{
		List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}
		Flash();
		Creature center = enemies[0];
		IsaacAttackVfx.PlayFlameJet(base.Owner?.Creature, center, blueSoulFlame: false);
		RelicPresentationHelper.PlayExplosionVfx(center, 2.0f);
		BlockingPlayerChoiceContext ctx = new();
		foreach (Creature enemy in enemies)
		{
			if (!enemy.IsAlive)
			{
				continue;
			}
			await CreatureCmd.Damage(ctx, enemy, base.DynamicVars.Damage.BaseValue, ValueProp.Unpowered, null);
			if (enemy.IsAlive)
			{
				await PowerCmd.Apply<BurnPower>(ctx, enemy, base.DynamicVars["BurnPower"].BaseValue, base.Owner.Creature, null);
			}
		}
	}
}
