using System.Collections.Generic;
using Godot;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class DarkBum : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("NormalSoulHearts", 5m),
		new IntVar("LowHpSoulHearts", 10m)
	};

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		await base.AfterCombatVictory(room);
		Flash();
		IsaacAttackVfx.PlayFamiliarAuraPulse(base.Owner?.Creature, "DarkBumFamiliar", new Color(0.72f, 0.35f, 0.92f, 0.68f), maxScale: 2.2f, duration: 0.45f);
		RelicPresentationHelper.PlayEmbeddedSfxVariant(new[] { AudioClipIds.SFX_DARK_BUM_PAYOUT_1, AudioClipIds.SFX_DARK_BUM_PAYOUT_2 }, 0.60f);
		int amount = base.Owner.Creature.CurrentHp <= base.Owner.Creature.MaxHp / 2
			? base.DynamicVars["LowHpSoulHearts"].IntValue
			: base.DynamicVars["NormalSoulHearts"].IntValue;
		await SoulShieldCommand.GainSoulHeart(base.Owner, amount);
	}
}
