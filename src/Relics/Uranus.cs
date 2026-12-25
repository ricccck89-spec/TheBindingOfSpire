using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Uranus : RelicModel
{
	private bool _shatteredThisTurn;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override async Task BeforeCombatStart()
	{
		_shatteredThisTurn = false;
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FREEZE, 0.58f);
		BlockingPlayerChoiceContext ctx = new BlockingPlayerChoiceContext();
		foreach (Creature e in base.Owner.Creature.CombatState?.HittableEnemies.Where((Creature x) => x.IsAlive).ToList() ?? new List<Creature>())
		{
			await PowerCmd.Apply<WeakPower>(ctx, e, 2m, base.Owner.Creature, null);
		}
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == base.Owner)
		{
			_shatteredThisTurn = false;
		}
		return Task.CompletedTask;
	}

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (_shatteredThisTurn || !CombatManager.Instance.IsInProgress || dealer != base.Owner?.Creature || cardSource?.Type != CardType.Attack || result.TotalDamage <= 0 || target == null || !target.IsEnemy)
		{
			return;
		}
		_shatteredThisTurn = true;
		Flash();
		IsaacAttackVfx.PlayIceFreezeShatter(target);
		List<Creature> others = base.Owner?.Creature?.CombatState?.HittableEnemies.Where((Creature x) => x.IsAlive && x != target).ToList() ?? new List<Creature>();
		foreach (Creature o in others)
		{
			if (o.IsAlive)
			{
				await CreatureCmd.Damage(choiceContext, o, 4m, ValueProp.Unblockable | ValueProp.Unpowered, null);
			}
		}
	}
}
