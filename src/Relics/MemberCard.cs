using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Relics;

public class MemberCard : RelicModel
{
	private int _lastActGranted = -1;

	public override RelicRarity Rarity => RelicRarity.Shop;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("BonusGold", 60m)
	};

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		await base.AfterRoomEntered(room);
		if (room is MerchantRoom)
		{
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_TRAPDOOR_JUMP, 0.60f);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_CASH_REGISTER, 0.65f);
			await PlayerCmd.GainGold(base.DynamicVars["BonusGold"].BaseValue, base.Owner);
			int currentAct = base.Owner.RunState.CurrentActIndex;
			if (_lastActGranted != currentAct)
			{
				_lastActGranted = currentAct;
				HashSet<ModelId> owned = new HashSet<ModelId>(base.Owner.Relics.Select((RelicModel r) => r.Id));
				List<ModelId> pool = IsaacPlugin.BuildAngelPoolSnapshot()
					.Concat(IsaacPlugin.BuildDevilPoolSnapshot())
					.Distinct()
					.Where((ModelId id) => !owned.Contains(id))
					.ToList();
				if (pool.Count > 0)
				{
					IRunState? runState = base.Owner?.RunState ?? RunManager.Instance?.DebugOnlyGetState();
					bool isSingle = runState == null || runState.Players.Count <= 1;
					List<ModelId> pickedIds = DevilAngelPoolHelper.PickWeightedRelics(
						pool,
						isSingle ? System.Math.Min(3, pool.Count) : 1,
						base.Owner.PlayerRng.Shops);
					if (pickedIds.Count > 0)
					{
						RelicModel? bonus = null;
						if (isSingle && LocalContext.IsMe(base.Owner) && pickedIds.Count > 1)
						{
							List<RelicModel> choices = pickedIds.Select((ModelId id) => ModelDb.GetById<RelicModel>(id).ToMutable()).ToList();
							bonus = await RelicChooseOverlay.PickAsync(
								choices,
								"会员卡 · 地下密室 / Member Card VIP Basement",
								enableFilters: false,
								subtitleText: "挑选 1 件精选密室遗物 / Choose 1 secret basement relic");
						}
						bonus ??= ModelDb.GetById<RelicModel>(pickedIds[0]).ToMutable();
						await RelicCmd.Obtain(bonus, base.Owner);
					}
				}
			}
		}
	}
}
