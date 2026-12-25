using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class SanguineBond : RelicModel, IClickableRelic
{
	private bool _usedThisCombat;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.Any;

	public TargetType TargetType => TargetType.Self;

	public bool Activated => !_usedThisCombat && base.Owner?.Creature != null && base.Owner.Creature.CurrentHp > 6;

	[SavedProperty]
	public bool UsedThisCombat
	{
		get => _usedThisCombat;
		set
		{
			AssertMutable();
			_usedThisCombat = value;
			base.Status = _usedThisCombat ? RelicStatus.Normal : RelicStatus.Active;
		}
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated || base.Owner?.Creature == null || base.Owner.Creature.CurrentHp <= 6)
		{
			return;
		}
		UsedThisCombat = true;
		Flash();
		IsaacAttackVfx.PlayPentagramRitual(base.Owner.Creature);
		IsaacAttackVfx.PlayBloodSplash(base.Owner.Creature);
		await CreatureCmd.Damage(playerChoiceContext, base.Owner.Creature, 6m, ValueProp.Unblockable | ValueProp.Unpowered, null);
		if (!base.Owner.Creature.IsAlive)
		{
			return;
		}
		int roll = base.Owner.PlayerRng.Rewards.NextInt(0, 4);
		switch (roll)
		{
			case 0:
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.65f);
				await SoulShieldCommand.GainSoulHeart(base.Owner, 12);
				break;
			case 1:
				IsaacAttackVfx.PlayCoinShower(base.Owner.Creature, 7, goldTurnSfx: true);
				await PlayerCmd.GainGold(80m, base.Owner);
				break;
			case 2:
				await CreatureCmd.GainMaxHp(base.Owner.Creature, 2m);
				if (CombatManager.Instance.IsInProgress)
				{
					await PowerCmd.Apply<StrengthPower>(playerChoiceContext, base.Owner.Creature, 3m, base.Owner.Creature, null);
				}
				break;
			default:
			{
				HashSet<ModelId> owned = new HashSet<ModelId>(base.Owner.Relics.Select((RelicModel r) => r.Id));
				List<ModelId> cands = IsaacPlugin.BuildDevilPoolSnapshot().Where((ModelId id) => !owned.Contains(id)).ToList();
				if (cands.Count > 0)
				{
					List<ModelId> picked = DevilAngelPoolHelper.PickWeightedRelics(cands, 1, base.Owner.PlayerRng.Rewards);
					if (picked.Count > 0)
					{
						await RelicCmd.Obtain(ModelDb.GetById<RelicModel>(picked[0]).ToMutable(), base.Owner);
						break;
					}
				}
				await SoulShieldCommand.GainSoulHeart(base.Owner, 12);
				break;
			}
		}
	}

	public override Task BeforeCombatStart()
	{
		UsedThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		await base.AfterCombatVictory(room);
		UsedThisCombat = false;
		Flash();
		await PlayerCmd.GainGold(30m, base.Owner);
	}
}
