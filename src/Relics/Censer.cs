using System.Collections.Generic;
using Godot;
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

public class Censer : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<WeakPower>(2m)
	};

	public override async Task BeforeCombatStart()
	{
		List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where((Creature e) => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}
		Flash();
		IsaacAttackVfx.PlayFamiliarAuraPulse(base.Owner?.Creature, "CenserFamiliar", new Color(1.0f, 0.90f, 0.48f, 0.65f), maxScale: 2.9f, duration: 0.50f, AudioClipIds.RELIC_HOLY, 0.44f);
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
		if (enemies.Count > 0)
		{
			Creature target = enemies[base.Owner.RunState.Rng.CombatTargets.NextInt(enemies.Count)];
			Flash();
			IsaacAttackVfx.PlayFamiliarAuraPulse(base.Owner?.Creature, "CenserFamiliar", new Color(1.0f, 0.92f, 0.55f, 0.52f), maxScale: 2.0f, duration: 0.34f);
			await PowerCmd.Apply<WeakPower>(choiceContext, target, 1m, base.Owner.Creature, null);
		}
	}
}
