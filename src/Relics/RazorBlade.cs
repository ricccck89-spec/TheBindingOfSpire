using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class RazorBlade : RelicModel, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.Self;

	public bool Activated => CombatManager.Instance.IsInProgress && base.Owner?.Creature != null && base.Owner.Creature.CurrentHp > 4;

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !CombatManager.Instance.IsInProgress || base.Owner?.Creature == null || base.Owner.Creature.CurrentHp <= 4)
		{
			return;
		}
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_RAZOR_BLADE, 0.72f);
		IsaacAttackVfx.PlayBloodSplash(base.Owner.Creature);
		await CreatureCmd.Damage(playerChoiceContext, base.Owner.Creature, 4m, ValueProp.Unblockable | ValueProp.Unpowered, null);
		if (base.Owner.Creature.IsAlive)
		{
			await PowerCmd.Apply<StrengthPower>(playerChoiceContext, base.Owner.Creature, 4m, base.Owner.Creature, null);
		}
	}
}
