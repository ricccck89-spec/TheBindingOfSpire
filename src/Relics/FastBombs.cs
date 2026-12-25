using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class FastBombs : RelicModel
{
	private bool _blastReady;
	private bool _drewTurnOne;

	public override RelicRarity Rarity => RelicRarity.Common;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new CardsVar(1),
		new DamageVar(6m, ValueProp.Unpowered)
	};

	public override Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOMB_FUSE, 0.55f);
		BindingOfTheSpire.Commands.BombCmd.AddBombs(base.Owner, 2);
		return Task.CompletedTask;
	}

	public override Task BeforeCombatStart()
	{
		_blastReady = true;
		_drewTurnOne = false;
		return Task.CompletedTask;
	}

	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side != base.Owner?.Creature?.Side || _drewTurnOne)
		{
			return;
		}
		_drewTurnOne = true;
		Flash();
		await CardPileCmd.Draw(new BlockingPlayerChoiceContext(), base.DynamicVars.Cards.BaseValue, base.Owner);
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (!_blastReady || !CombatManager.Instance.IsInProgress || cardPlay?.Card?.Owner != base.Owner || cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}
		Creature? target = (cardPlay.Target != null && cardPlay.Target.IsEnemy && cardPlay.Target.IsAlive)
			? cardPlay.Target
			: base.Owner?.Creature?.CombatState?.HittableEnemies.FirstOrDefault(e => e.IsAlive);
		if (target == null)
		{
			return;
		}
		_blastReady = false;
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOMB_FUSE, 0.56f);
		BombVisualHelper.BombModifiers mods = BindingOfTheSpire.Commands.BombCmd.ResolveEffectiveModifiers(base.Owner);
		decimal dmg = BindingOfTheSpire.Commands.BombCmd.ComputeBlastDamage(base.DynamicVars.Damage.BaseValue, mods, isCardSource: true);
		IsaacAttackVfx.PlayDrFetusBombThrow(base.Owner?.Creature, target, mods);
		await CreatureCmd.Damage(context, target, dmg, ValueProp.Unpowered, null);
		await BindingOfTheSpire.Commands.BombCmd.ApplyBombModifiersAfterBlastAsync(base.Owner!, context, new[] { target }, mods, isCardSource: true);
	}
}
