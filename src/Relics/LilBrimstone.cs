using System.Collections.Generic;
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
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class LilBrimstone : RelicModel
{
	private int _turnCounter;

	public override RelicRarity Rarity => RelicRarity.Event;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;
	public override bool ShowCounter => true;
	public override int DisplayAmount => _turnCounter;

	public override Task BeforeCombatStart()
	{
		_turnCounter = 0;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != CombatSide.Player || !CombatManager.Instance.IsInProgress) return;
		_turnCounter++;
		if (_turnCounter < 2)
		{
			InvokeDisplayAmountChanged();
			return;
		}
		_turnCounter = 0;
		InvokeDisplayAmountChanged();

		var cs = base.Owner?.Creature?.CombatState;
		if (cs == null) return;
		var enemies = cs.HittableEnemies.Where(x => x.IsAlive).ToList();
		if (enemies.Count == 0) return;

		Flash(enemies);
		CharacterCostumeOverlay.PulseFamiliar(base.Owner, "LilBrimstoneFamiliar", 1.55f, new Color(1f, 0.30f, 0.30f, 1f), 0.32f);
		Vector2 origin = CharacterCostumeOverlay.GetFamiliarGlobalPosition(base.Owner, "LilBrimstoneFamiliar")
			?? (IsaacAttackVfx.GetCreatureCenter(base.Owner?.Creature, new Vector2(460f, 520f)) + new Vector2(48f, -24f));
		BrimstoneLaserVfx.FireBeamFromOrigin(
			origin,
			enemies,
			pixelScale: 2.35f,
			holdMs: 260,
			tint: Colors.White,
			playSfx: true,
			sfxVolume: 0.64f,
			extendToViewport: true,
			shake: true);
		await Task.Delay(150);
		foreach (var e in enemies)
		{
			if (e.IsAlive)
			{
				await CreatureCmd.Damage(choiceContext, e, 12m, ValueProp.Unblockable | ValueProp.Unpowered, null);
			}
		}
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
