using System;
using System.Collections.Generic;
using System.Linq;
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
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class UrnOfSouls : RelicModel, IClickableRelic
{
	private const int MaxSouls = 20;
	private int _soulCount = 4;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override bool ShowCounter => true;

	public override int DisplayAmount => _soulCount;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.Self;

	public bool Activated => CombatManager.Instance.IsInProgress && _soulCount >= 2;

	[SavedProperty]
	public int SoulCount
	{
		get => _soulCount;
		set
		{
			AssertMutable();
			_soulCount = Math.Clamp(value, 0, MaxSouls);
			base.Status = _soulCount >= 2 ? RelicStatus.Active : RelicStatus.Normal;
			InvokeDisplayAmountChanged();
		}
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !CombatManager.Instance.IsInProgress || _soulCount < 2)
		{
			return;
		}
		List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where((Creature e) => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}
		SoulCount -= 2;
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_URN_OPEN, 0.56f);
		foreach (Creature e in enemies)
		{
			if (e.IsAlive)
			{
				IsaacAttackVfx.PlayFlameJet(base.Owner.Creature, e, blueSoulFlame: true);
				await CreatureCmd.Damage(playerChoiceContext, e, 12m, ValueProp.Unblockable | ValueProp.Unpowered, null);
			}
		}
	}

	public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature target, CardModel? cardSource, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (!wasRemovalPrevented && target != null && target.IsEnemy && _soulCount < MaxSouls)
		{
			SoulCount += 2;
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_URN_CLOSE, 0.52f);
		}
		return Task.CompletedTask;
	}
}
