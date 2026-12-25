using System.Collections.Generic;
using Godot;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class GuardianAngel : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new BlockVar(10m, ValueProp.Unpowered),
		new IntVar("TurnBlock", 4m),
		new IntVar("Thorns", 2m)
	};

	public override async Task BeforeCombatStart()
	{
		Flash();
		IsaacAttackVfx.PlayFamiliarAuraPulse(base.Owner?.Creature, "GuardianAngelFamiliar", new Color(1.0f, 0.94f, 0.62f, 0.68f), maxScale: 2.4f, duration: 0.44f, AudioClipIds.RELIC_HOLY, 0.50f);
		await CreatureCmd.GainBlock(base.Owner.Creature, base.DynamicVars.Block, null);
		await PowerCmd.Apply<ThornsPower>(new BlockingPlayerChoiceContext(), base.Owner.Creature, base.DynamicVars["Thorns"].BaseValue, base.Owner.Creature, null);
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == base.Owner)
		{
			Flash();
			IsaacAttackVfx.PlayFamiliarAuraPulse(base.Owner?.Creature, "GuardianAngelFamiliar", new Color(1.0f, 0.95f, 0.72f, 0.52f), maxScale: 1.9f, duration: 0.34f);
			await CreatureCmd.GainBlock(base.Owner.Creature, base.DynamicVars["TurnBlock"].BaseValue, ValueProp.Unpowered, null);
		}
	}
}
