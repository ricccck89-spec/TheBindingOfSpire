using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Tracks multi-turn temporary Strength / Dexterity grants for Speed Up and I'm Excited!!!,
/// reverting them after N enemy turns.
/// </summary>
public sealed class PillTempStatTrackerPower : PowerModel
{
	private sealed class GrantEntry
	{
		public int TurnsLeft;
		public int Strength;
		public int Dexterity;
	}

	private sealed class Data
	{
		public readonly List<GrantEntry> Grants = new List<GrantEntry>();
	}

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public int MaxTurnsLeft
	{
		get
		{
			List<GrantEntry> grants = GetInternalData<Data>().Grants;
			return grants.Count > 0 ? grants.Max((GrantEntry g) => g.TurnsLeft) : 0;
		}
	}

	protected override object InitInternalData()
	{
		return new Data();
	}

	public void RegisterGrant(int turns, int strength, int dexterity)
	{
		GetInternalData<Data>().Grants.Add(new GrantEntry
		{
			TurnsLeft = turns,
			Strength = strength,
			Dexterity = dexterity
		});
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Enemy || base.Owner == null)
		{
			return;
		}
		List<GrantEntry> grants = GetInternalData<Data>().Grants;
		if (grants.Count == 0)
		{
			await PowerCmd.Remove(this);
			return;
		}
		int expiredStr = 0;
		int expiredDex = 0;
		for (int i = grants.Count - 1; i >= 0; i--)
		{
			grants[i].TurnsLeft--;
			if (grants[i].TurnsLeft <= 0)
			{
				expiredStr += grants[i].Strength;
				expiredDex += grants[i].Dexterity;
				grants.RemoveAt(i);
			}
		}
		if (expiredStr != 0 && base.Owner.IsAlive)
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, base.Owner, -expiredStr, base.Owner, null);
		}
		if (expiredDex != 0 && base.Owner.IsAlive)
		{
			await PowerCmd.Apply<DexterityPower>(choiceContext, base.Owner, -expiredDex, base.Owner, null);
		}
		if (grants.Count == 0)
		{
			await PowerCmd.Remove(this);
			return;
		}
		int maxTurns = grants.Max((GrantEntry g) => g.TurnsLeft);
		if (maxTurns != base.Amount)
		{
			await PowerCmd.ModifyAmount(choiceContext, this, maxTurns - base.Amount, base.Owner, null, silent: true);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		GetInternalData<Data>().Grants.Clear();
		return Task.CompletedTask;
	}
}
