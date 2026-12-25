using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Relics;

public class FourPointFiveVolt : RelicModel
{
	private int _counter;

	public override RelicRarity Rarity => RelicRarity.Shop;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override int DisplayAmount => _counter;

	public override bool ShowCounter => true;

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == base.Owner)
		{
			_counter = 0;
			InvokeDisplayAmountChanged();
		}
		return Task.CompletedTask;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (!CombatManager.Instance.IsInProgress || cardPlay?.Card?.Owner != base.Owner || cardPlay.Card.Type != CardType.Attack)
		{
			return Task.CompletedTask;
		}
		_counter++;
		if (_counter >= 3)
		{
			_counter = 0;
			bool charged = false;
			foreach (RelicModel relic in base.Owner.Relics)
			{
				if (relic is IChargeableRelic cr && (decimal)cr.CurrentCharge < cr.DynamicVars["Charge"].PreviewValue)
				{
					cr.CurrentCharge += 1;
					cr.RefreshCounter();
					charged = true;
				}
			}
			if (charged)
			{
				Flash();
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BATTERY_CHARGE, 0.62f);
			}
		}
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}
}
