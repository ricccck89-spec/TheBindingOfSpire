using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Kamikaze : RelicModel, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.AllEnemies;

	public bool Activated => CombatManager.Instance?.IsInProgress == true && base.Owner?.Creature?.CombatState?.CurrentSide == CombatSide.Player;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[2]
	{
		new HpLossVar(10m),
		new DamageVar(20m, ValueProp.Unpowered)
	};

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
		ICombatState? combatState = base.Owner.Creature.CombatState;
		if (combatState == null)
		{
			return;
		}
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.ExplosionWavs, 0.78f);
		RelicPresentationHelper.PlayExplosionVfx(base.Owner.Creature);
		NGame.Instance.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short);
		await CreatureCmd.Damage(playerChoiceContext, base.Owner.Creature, base.DynamicVars.HpLoss.BaseValue, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, base.Owner.Creature);
		if (base.Owner.Creature.IsAlive && !CombatManager.Instance.IsOverOrEnding)
		{
			await CreatureCmd.Damage(playerChoiceContext, combatState.HittableEnemies, base.DynamicVars.Damage, base.Owner.Creature);
		}
	}
}
