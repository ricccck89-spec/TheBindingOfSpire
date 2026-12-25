using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class StopWatch : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Shop;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<WeakPower>(3m)
	};

	public override async Task BeforeCombatStart()
	{
		List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where((Creature e) => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}
		Flash(); RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_HOURGLASS, 0.62f); RelicPresentationHelper.PlayGiantBookOverlay(AudioClipIds.VFX_GIANTBOOK_HOURGLASS);
		BlockingPlayerChoiceContext ctx = new BlockingPlayerChoiceContext();
		foreach (Creature enemy in enemies)
		{
			await PowerCmd.Apply<WeakPower>(ctx, enemy, base.DynamicVars.Weak.BaseValue, base.Owner.Creature, null);
		}
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != base.Owner)
		{
			return;
		}
		List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where((Creature e) => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}
		Flash();
		foreach (Creature enemy in enemies)
		{
			await PowerCmd.Apply<WeakPower>(choiceContext, enemy, 1m, base.Owner.Creature, null);
		}
	}
}
