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

public class Mars : RelicModel
{
	private bool _dashedThisTurn;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override async Task BeforeCombatStart()
	{
		_dashedThisTurn = false;
		Flash();
		BlockingPlayerChoiceContext ctx = new BlockingPlayerChoiceContext();
		await PowerCmd.Apply<StrengthPower>(ctx, base.Owner.Creature, 2m, base.Owner.Creature, null);
		await PowerCmd.Apply<ThornsPower>(ctx, base.Owner.Creature, 2m, base.Owner.Creature, null);
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == base.Owner)
		{
			_dashedThisTurn = false;
		}
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (_dashedThisTurn || !CombatManager.Instance.IsInProgress || cardPlay?.Card?.Owner != base.Owner || cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}
		Creature? target = (cardPlay.Target != null && cardPlay.Target.IsEnemy && cardPlay.Target.IsAlive)
			? cardPlay.Target
			: base.Owner?.Creature?.CombatState?.HittableEnemies.FirstOrDefault((Creature x) => x.IsAlive);
		if (target == null)
		{
			return;
		}
		_dashedThisTurn = true;
		Flash();
		IsaacAttackVfx.PlayMarsDashImpact(base.Owner.Creature, target);
		await CreatureCmd.Damage(context, target, 6m, ValueProp.Unblockable | ValueProp.Unpowered, null);
		if (target.IsAlive)
		{
			await PowerCmd.Apply<VulnerablePower>(context, target, 1m, base.Owner.Creature, null);
		}
	}
}
