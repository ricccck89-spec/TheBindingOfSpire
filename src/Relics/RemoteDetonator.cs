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

public class RemoteDetonator : IChargeableRelic, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;
	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;
	public TargetType TargetType => TargetType.AllEnemies;
	public override int DisplayAmount => _currentCharge;
	public bool Activated => (decimal)_currentCharge >= base.DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new RelicChargeVar(1m),
		new DamageVar(10m, ValueProp.Unpowered)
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

	public RemoteDetonator()
	{
		_currentCharge = 1;
	}

	public override Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_REMOTE_BEEP, 0.65f);
		BombCmd.AddBombs(base.Owner, 5);
		return Task.CompletedTask;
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
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_REMOTE_BEEP, 0.70f, 1.15f);
		BombVisualHelper.BombModifiers mods = BombCmd.ResolveEffectiveModifiers(base.Owner);
		decimal dmg = BombCmd.ComputeBlastDamage(base.DynamicVars.Damage.BaseValue, mods, isCardSource: true);
		RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.ExplosionWavs, 0.72f, 1.1f);
		foreach (Creature enemy in enemies)
		{
			if (enemy.IsAlive)
			{
				RelicPresentationHelper.PlayExplosionVfx(enemy, mods.MrMega ? 3.2f : 2.3f);
				await CreatureCmd.Damage(playerChoiceContext, enemy, dmg, ValueProp.Unpowered, null);
			}
		}
		await BombCmd.ApplyBombModifiersAfterBlastAsync(base.Owner!, playerChoiceContext, enemies, mods, isCardSource: true);
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
