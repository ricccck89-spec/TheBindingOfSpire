using System.Threading.Tasks;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class HolyMantle : RelicModel
{
	private bool _shieldReady = true;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override int DisplayAmount => _shieldReady ? 1 : 0;

	public override bool ShowCounter => true;

	public override Task BeforeCombatStart()
	{
		_shieldReady = true;
		base.Status = RelicStatus.Active;
		InvokeDisplayAmountChanged();
		IsaacAttackVfx.PlayHolyMantleReady(base.Owner?.Creature);
		CharacterCostumeOverlay.RefreshPlayerVisuals(base.Owner);
		return Task.CompletedTask;
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		await base.AfterCombatEnd(room);
		_shieldReady = true;
		base.Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		CharacterCostumeOverlay.RefreshPlayerVisuals(base.Owner);
	}

	public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
	{
		if (timing == DamagePreviewTiming.None
			&& _shieldReady
			&& target == base.Owner?.Creature
			&& amount > 0m
			&& (props & ValueProp.Unblockable) == 0)
		{
			_shieldReady = false;
			base.Status = RelicStatus.Normal;
			InvokeDisplayAmountChanged();
			Flash();
			IsaacAttackVfx.PlayHolyMantleBreak(base.Owner.Creature);
			CharacterCostumeOverlay.RefreshPlayerVisuals(base.Owner);
			return 0m;
		}
		return amount;
	}
}
