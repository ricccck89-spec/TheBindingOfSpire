using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Relics;

public class DeathCertificate : RelicModel, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Ancient;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.NonCombat;

	public TargetType TargetType => TargetType.Self;

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed)
		{
			return;
		}
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_HEAVENS_LIGHT_DOOR, 0.70f);
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_PORTAL_START, 0.65f);
		await RelicPresentationHelper.PlayTeleportOutAsync(base.Owner?.Creature, playSfx: false, restoreVisualsAtEnd: true);

		List<RelicModel> pool = IsaacPlugin.BuildAngelPoolSnapshot()
			.Concat(IsaacPlugin.BuildDevilPoolSnapshot())
			.Concat(IsaacPlanetarium.GetAllPlanetariumRelics())
			.Concat(ModelDb.AllRelics.Where((RelicModel r) => r.GetType().Namespace == "BindingOfTheSpire.Relics").Select((RelicModel r) => r.Id))
			.Distinct()
			.Where((ModelId id) => id != this.Id)
			.Select((ModelId id) => ModelDb.GetByIdOrNull<RelicModel>(id))
			.Where((RelicModel? r) => r != null)
			.Select((RelicModel? r) => r!.ToMutable())
			.ToList();

		if (pool.Count == 0)
		{
			await RelicCmd.Remove(this);
			return;
		}

		RelicModel? chosen = await UI.RelicChooseOverlay.PickAsync(
			pool,
			"死亡证明 / Death Certificate",
			enableFilters: true,
			subtitleText: "从全图鉴中任选 1 件以撒遗物（含已持有） / Choose any 1 Isaac relic (including owned)");
		if (chosen != null)
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUPERHOLY, 0.72f);
			await RelicCmd.Obtain(chosen, base.Owner);
			await RelicCmd.Remove(this);
		}
	}
}
