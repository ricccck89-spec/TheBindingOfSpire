using System;
using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Succubus : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	public override async Task BeforeCombatStart()
	{
		Flash();
		BindingOfTheSpire.UI.CharacterCostumeOverlay.EnsureSuccubusRoamer(base.Owner);
		IsaacAttackVfx.PlayFamiliarAuraPulse(base.Owner?.Creature, "SuccubusFamiliar", new Color(1.0f, 0.22f, 0.32f, 0.65f), maxScale: 3.1f, duration: 0.52f);
		IsaacAttackVfx.PlayPentagramRitual(base.Owner?.Creature);
		var ctx = new BlockingPlayerChoiceContext();
		await PowerCmd.Apply<StrengthPower>(ctx, base.Owner.Creature, 2m, base.Owner.Creature, null);
		foreach (var e in base.Owner.Creature.CombatState?.HittableEnemies.Where(x => x.IsAlive).ToList() ?? new List<Creature>())
		{
			await PowerCmd.Apply<WeakPower>(ctx, e, 1m, base.Owner.Creature, null);
		}
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != CombatSide.Player || !CombatManager.Instance.IsInProgress || base.Owner?.Creature == null)
		{
			return;
		}
		var cs = base.Owner.Creature.CombatState;
		if (cs == null)
		{
			return;
		}

		BindingOfTheSpire.UI.CharacterCostumeOverlay.EnsureSuccubusRoamer(base.Owner);
		bool playerInAura = BindingOfTheSpire.UI.CharacterCostumeOverlay.IsCreatureInSuccubusAura(base.Owner.Creature);
		var enemies = cs.HittableEnemies.Where(x => x.IsAlive).ToList();
		var enemiesInAura = enemies.Where(e => BindingOfTheSpire.UI.CharacterCostumeOverlay.IsCreatureInSuccubusAura(e)).ToList();

		if (playerInAura || enemiesInAura.Count > 0)
		{
			Flash();
			IsaacAttackVfx.PlayFamiliarAuraPulse(base.Owner.Creature, "SuccubusFamiliar", new Color(1.0f, 0.20f, 0.30f, 0.70f), maxScale: 3.2f, duration: 0.48f);
		}

		if (playerInAura)
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, base.Owner.Creature, 1m, base.Owner.Creature, null);
		}

		if (enemiesInAura.Count > 0)
		{
			foreach (var e in enemiesInAura)
			{
				if (e.IsAlive)
				{
					await CreatureCmd.Damage(choiceContext, e, 6m, ValueProp.Unblockable | ValueProp.Unpowered, null);
				}
			}
		}
		else if (enemies.Count > 0)
		{
			// Fallback pulse if the roamer is momentarily between the player and enemies
			var succPos = BindingOfTheSpire.UI.CharacterCostumeOverlay.GetSuccubusGlobalPosition();
			Creature target = succPos.HasValue
				? enemies.OrderBy(e =>
				{
					var node = MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(e);
					return node != null && GodotObject.IsInstanceValid(node) ? node.VfxSpawnPosition.DistanceTo(succPos.Value) : float.MaxValue;
				}).First()
				: enemies[0];
			IsaacAttackVfx.PlayFamiliarTearShot(base.Owner.Creature, target, "SuccubusFamiliar", new Color(1.0f, 0.22f, 0.32f, 0.96f), scale: 1.95f, playSfx: false);
			await CreatureCmd.Damage(choiceContext, target, 3m, ValueProp.Unblockable | ValueProp.Unpowered, null);
		}

		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
