using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Pyro : IChargeableRelic, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.AllEnemies;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => (decimal)_currentCharge >= base.DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new RelicChargeVar(3m),
		new DamageVar(16m, ValueProp.Unpowered),
		new PowerVar<VulnerablePower>(2m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<VulnerablePower>()
	};

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			_currentCharge = (int)Math.Min(value, base.DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	public Pyro()
	{
		_currentCharge = 3;
	}

	public override Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOMB_FUSE, 0.65f);
		BindingOfTheSpire.Commands.BombCmd.AddBombs(base.Owner, 10);
		return Task.CompletedTask;
	}

	public override Task AfterCombatVictory(MegaCrit.Sts2.Core.Rooms.CombatRoom room)
	{
		if (room.RoomType == MegaCrit.Sts2.Core.Rooms.RoomType.Elite || room.RoomType == MegaCrit.Sts2.Core.Rooms.RoomType.Boss)
		{
			Flash();
			BindingOfTheSpire.Commands.BombCmd.AddBombs(base.Owner, 1);
		}
		return base.AfterCombatVictory(room);
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}
		ConsumeCharge();
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOMB_FUSE, 0.62f);
		BombVisualHelper.BombModifiers mods = BindingOfTheSpire.Commands.BombCmd.ResolveEffectiveModifiers(base.Owner);
		decimal dmg = BindingOfTheSpire.Commands.BombCmd.ComputeBlastDamage(base.DynamicVars.Damage.BaseValue, mods, isCardSource: true);
		await IsaacAttackVfx.PlayDrFetusCardBombAsync(base.Owner?.Creature, enemies, 1, mods);
		foreach (Creature enemy in enemies)
		{
			if (!enemy.IsAlive)
			{
				continue;
			}
			await CreatureCmd.Damage(playerChoiceContext, enemy, dmg, ValueProp.Unpowered, null);
			if (enemy.IsAlive)
			{
				await PowerCmd.Apply<VulnerablePower>(playerChoiceContext, enemy, base.DynamicVars.Vulnerable.BaseValue, base.Owner.Creature, null);
			}
		}
		await BindingOfTheSpire.Commands.BombCmd.ApplyBombModifiersAfterBlastAsync(base.Owner!, playerChoiceContext, enemies, mods, isCardSource: true);
	}
}
