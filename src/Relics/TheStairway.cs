using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Relics;

public class TheStairway : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("FallbackSoulHearts", 15m)
	};

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		await base.AfterCombatEnd(room);
		if (room.RoomType == RoomType.Elite)
		{
			await GrantAngelRelicOrSoulHearts();
		}
	}

	public override async Task AfterActEntered()
	{
		await GrantAngelRelicOrSoulHearts();
	}

	private async Task GrantAngelRelicOrSoulHearts()
	{
		Flash();
		IsaacAttackVfx.PlayStairwayDescend();
		HashSet<ModelId> owned = new HashSet<ModelId>(base.Owner.Relics.Select((RelicModel r) => r.Id));
		List<ModelId> candidates = IsaacPlugin.BuildAngelPoolSnapshot().Where((ModelId id) => !owned.Contains(id)).ToList();
		if (candidates.Count > 0)
		{
			IRunState? runState = base.Owner?.RunState ?? RunManager.Instance?.DebugOnlyGetState();
			bool isSingle = runState == null || runState.Players.Count <= 1;
			List<ModelId> pickedIds = DevilAngelPoolHelper.PickWeightedRelics(
				candidates,
				isSingle ? System.Math.Min(3, candidates.Count) : 1,
				base.Owner.RunState.Rng.TreasureRoomRelics);
			if (pickedIds.Count > 0)
			{
				RelicModel? chosen = null;
				if (isSingle && LocalContext.IsMe(base.Owner) && pickedIds.Count > 1)
				{
					List<RelicModel> choices = pickedIds.Select((ModelId id) => ModelDb.GetById<RelicModel>(id).ToMutable()).ToList();
					chosen = await RelicChooseOverlay.PickAsync(
						choices,
						"阶梯 · 天使之阶 / The Stairway",
						enableFilters: false,
						subtitleText: "从 3 件天使房遗物中挑选 1 件 / Pick 1 of 3 Angel Room relics");
				}
				chosen ??= ModelDb.GetById<RelicModel>(pickedIds[0]).ToMutable();
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.72f);
				await MegaCrit.Sts2.Core.Commands.RelicCmd.Obtain(chosen, base.Owner);
				return;
			}
		}
		await SoulShieldCommand.GainSoulHeart(base.Owner, base.DynamicVars["FallbackSoulHearts"].IntValue);
	}
}
