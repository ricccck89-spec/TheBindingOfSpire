using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Revelation : RelicModel
{
	private int _savedEnergy;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("SoulHearts", 10m),
		new IntVar("FlightAmount", 2m),
		new IntVar("BaseBeam", 18m),
		new IntVar("PerEnergy", 6m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<FlightPower>() };

	public override async Task AfterObtained()
	{
		Flash();
		await SoulShieldCommand.GainSoulHeart(base.Owner, base.DynamicVars["SoulHearts"].IntValue);
	}

	public override async Task BeforeCombatStart()
	{
		_savedEnergy = 0;
		Flash();
		await PowerCmd.Apply<FlightPower>(new BlockingPlayerChoiceContext(), base.Owner.Creature, base.DynamicVars["FlightAmount"].BaseValue, base.Owner.Creature, null);
	}

	public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side == CombatSide.Player && base.Owner?.PlayerCombatState != null)
		{
			_savedEnergy = base.Owner.PlayerCombatState.Energy;
		}
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != base.Owner || _savedEnergy <= 0 || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		ICombatState? combatState = base.Owner?.Creature?.CombatState;
		if (combatState == null)
		{
			return;
		}
		int energy = _savedEnergy;
		_savedEnergy = 0;

		List<Creature> enemies = combatState.HittableEnemies.Where((Creature e) => e.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		decimal dmg = base.DynamicVars["BaseBeam"].IntValue + energy * base.DynamicVars["PerEnergy"].IntValue;
		Flash();
		IsaacAttackVfx.PlayRevelationBeam(enemies);
		foreach (Creature enemy in enemies)
		{
			if (enemy.IsAlive)
			{
				await CreatureCmd.Damage(new BlockingPlayerChoiceContext(), enemy, dmg, ValueProp.Unblockable | ValueProp.Unpowered, null);
			}
		}
	}
}
