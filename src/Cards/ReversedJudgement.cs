using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace BindingOfTheSpire.Cards;

public class ReversedJudgement : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_judgement.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("Threshold", 40m)
	];

	public ReversedJudgement()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target);
		Creature target = cardPlay.Target;

		float targetHpThreshold = DynamicVars["Threshold"].IntValue / 100f * target.MaxHp;
		if (!target.IsAlive || target.CurrentHp <= targetHpThreshold)
		{
			return;
		}

		NDebugAudioManager.Instance?.Play("heavy_attack.mp3");
		target.GetVfxContainer()?.AddChildSafely(NBigSlashVfx.Create(target));
		target.GetVfxContainer()?.AddChildSafely(NBigSlashImpactVfx.Create(target));
		await CreatureCmd.SetCurrentHp(target, (decimal)targetHpThreshold);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Threshold"].UpgradeValueBy(-10m);
	}
}
