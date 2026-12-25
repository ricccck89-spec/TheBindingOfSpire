using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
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
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class EpicFetus : IChargeableRelic, IClickableRelic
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
		new RelicChargeVar(2m),
		new DamageVar(34m, ValueProp.Unpowered)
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

	public EpicFetus()
	{
		_currentCharge = 2;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton) => Task.CompletedTask;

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
		Creature target = enemies.OrderByDescending(e => e.CurrentHp).First();
		BombVisualHelper.BombModifiers mods = BombCmd.ResolveEffectiveModifiers(base.Owner);
		await IsaacAttackVfx.PlayEpicFetusStrikeAsync(target, enemies);
		decimal mainDmg = BombCmd.ComputeBlastDamage(base.DynamicVars.Damage.BaseValue, mods, isCardSource: true);
		if (target.IsAlive)
		{
			await CreatureCmd.Damage(playerChoiceContext, target, mainDmg, ValueProp.Unpowered, null);
		}
		foreach (Creature other in enemies.Where(e => e.IsAlive && e != target))
		{
			await CreatureCmd.Damage(playerChoiceContext, other, Math.Round(mainDmg * 0.5m), ValueProp.Unpowered, null);
		}
		await BombCmd.ApplyBombModifiersAfterBlastAsync(base.Owner!, playerChoiceContext, enemies, mods, isCardSource: true);
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
