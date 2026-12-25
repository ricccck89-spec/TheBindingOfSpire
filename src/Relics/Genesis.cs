using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Relics;

public class Genesis : RelicModel, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Event;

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
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_PORTAL_START, 0.68f);
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUPERHOLY, 0.74f);
		RelicPresentationHelper.PlayGiantBookOverlay(AudioClipIds.VFX_GIANTBOOK_BIBLE);
		await RelicPresentationHelper.PlayTeleportOutAsync(base.Owner?.Creature, playSfx: false, restoreVisualsAtEnd: true);

		List<RelicModel> toReplace = base.Owner.Relics.Where((RelicModel r) => r != this && !(r is Genesis)).ToList();
		List<RelicRarity> rarities = toReplace.Select((RelicModel r) => r.Rarity).ToList();
		foreach (RelicModel old in toReplace)
		{
			await RelicCmd.Remove(old);
		}

		IRunState? runState = base.Owner?.RunState ?? RunManager.Instance?.DebugOnlyGetState();
		bool isSingle = runState == null || runState.Players.Count <= 1;
		var rng = base.Owner!.RunState.Rng.TreasureRoomRelics;

		HashSet<ModelId> excludedIds = new HashSet<ModelId>(base.Owner.Relics.Select((RelicModel r) => r.Id))
		{
			this.Id,
			ModelDb.GetId<Genesis>()
		};

		int total = rarities.Count;
		for (int i = 0; i < total; i++)
		{
			RelicRarity rarity = rarities[i];
			List<RelicModel> choices = PickCandidateRelics(rarity, 3, excludedIds, rng);
			if (choices.Count == 0)
			{
				RelicModel fallback = RelicFactory.PullNextRelicFromFront(base.Owner, rarity);
				if (!fallback.IsMutable)
				{
					fallback = fallback.ToMutable();
				}
				await RelicCmd.Obtain(fallback, base.Owner);
				excludedIds.Add(fallback.Id);
				continue;
			}

			RelicModel? chosen = null;
			if (isSingle && LocalContext.IsMe(base.Owner) && choices.Count > 1)
			{
				chosen = await RelicChooseOverlay.PickAsync(
					choices,
					$"创世纪 ({i + 1}/{total}) / Genesis ({i + 1}/{total})",
					enableFilters: false,
					subtitleText: $"从 {choices.Count} 件遗物中选择 1 件（原稀有度：{rarity}） / Pick 1 of {choices.Count} relics ({rarity})");
			}
			chosen ??= choices[0];
			if (!chosen.IsMutable)
			{
				chosen = chosen.ToMutable();
			}
			await RelicCmd.Obtain(chosen, base.Owner);
			excludedIds.Add(chosen.Id);
		}

		await CreatureCmd.Heal(base.Owner.Creature, base.Owner.Creature.MaxHp);
		await RelicCmd.Remove(this);
	}

	private static List<RelicModel> PickCandidateRelics(
		RelicRarity rarity,
		int count,
		HashSet<ModelId> excludedIds,
		MegaCrit.Sts2.Core.Random.Rng rng)
	{
		List<RelicModel> sameRarity = ModelDb.AllRelics
			.Where((RelicModel r) => r.Rarity == rarity && !excludedIds.Contains(r.Id) && !(r is Genesis))
			.ToList();

		List<RelicModel> picked = new List<RelicModel>(count);
		HashSet<ModelId> pickedIds = new HashSet<ModelId>();

		while (picked.Count < count && sameRarity.Count > 0)
		{
			int idx = rng.NextInt(sameRarity.Count);
			RelicModel candidate = sameRarity[idx];
			sameRarity.RemoveAt(idx);
			if (pickedIds.Add(candidate.Id))
			{
				picked.Add(candidate.ToMutable());
			}
		}

		if (picked.Count < count)
		{
			List<RelicModel> fallbackPool = ModelDb.AllRelics
				.Where((RelicModel r) => !excludedIds.Contains(r.Id) && !pickedIds.Contains(r.Id) && !(r is Genesis))
				.ToList();
			while (picked.Count < count && fallbackPool.Count > 0)
			{
				int idx = rng.NextInt(fallbackPool.Count);
				RelicModel candidate = fallbackPool[idx];
				fallbackPool.RemoveAt(idx);
				if (pickedIds.Add(candidate.Id))
				{
					picked.Add(candidate.ToMutable());
				}
			}
		}

		return picked;
	}
}
