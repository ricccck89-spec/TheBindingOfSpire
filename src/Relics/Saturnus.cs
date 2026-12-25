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
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Saturnus : RelicModel
{
	private bool _busy;
	private bool _firedThisTurn;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == base.Owner)
		{
			_firedThisTurn = false;
		}
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext c, CardPlay cp)
	{
		if (_busy || _firedThisTurn || !CombatManager.Instance.IsInProgress || cp?.Card?.Owner != base.Owner || cp.Card.Type != CardType.Attack)
		{
			return;
		}
		List<Creature>? es = base.Owner?.Creature?.CombatState?.HittableEnemies.Where((Creature x) => x.IsAlive).ToList();
		if (es == null || es.Count == 0)
		{
			return;
		}
		_busy = true;
		_firedThisTurn = true;
		try
		{
			Flash();
			IsaacAttackVfx.PlaySaturnusOrbitBarrage(base.Owner?.Creature);
			foreach (Creature e in es)
			{
				if (e.IsAlive)
				{
					await CreatureCmd.Damage(c, e, 5m, ValueProp.Unblockable | ValueProp.Unpowered, null);
				}
			}
		}
		finally
		{
			_busy = false;
		}
	}
}
