using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class DryBaby : RelicModel
{
	private int _hitCounter;

	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;
	public override bool ShowCounter => true;
	public override int DisplayAmount => _hitCounter;

	public override Task BeforeCombatStart()
	{
		_hitCounter = 0;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override async Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult result,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (target != base.Owner?.Creature || dealer == null || dealer == base.Owner.Creature || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		_hitCounter++;
		Flash();
		await CreatureCmd.GainBlock(base.Owner.Creature, 4m, ValueProp.Unpowered, null);

		if (_hitCounter >= 3)
		{
			_hitCounter = 0;
			var enemies = base.Owner.Creature.CombatState?.HittableEnemies.Where(x => x.IsAlive).ToList() ?? new System.Collections.Generic.List<Creature>();
			IsaacAttackVfx.PlayFamiliarAuraPulse(base.Owner.Creature, "DryBabyFamiliar", new Color(0.95f, 0.92f, 0.85f, 0.78f), maxScale: 3.4f, duration: 0.55f, AudioClipIds.RELIC_DEVIL_CARD, 0.55f);
			foreach (var e in enemies)
			{
				if (e.IsAlive)
				{
					await CreatureCmd.Damage(choiceContext, e, 18m, ValueProp.Unblockable | ValueProp.Unpowered, null);
				}
			}
			if (CombatManager.Instance.IsInProgress)
			{
				await CombatManager.Instance.CheckWinCondition();
			}
		}
		InvokeDisplayAmountChanged();
	}
}
