using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Actions;
using BindingOfTheSpire.Pets;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class PokeGo : RelicModel, IClickableRelic
{
	private sealed class CapturedSlot
	{
		public string ModelId { get; }
		public int CurrentHp { get; set; }
		public int MaxHp { get; }

		public CapturedSlot(string modelId, int currentHp, int maxHp)
		{
			ModelId = modelId;
			MaxHp = Math.Clamp(maxHp, 1, MaxCapturedHp);
			CurrentHp = Math.Clamp(currentHp, 1, MaxHp);
		}
	}

	private const int MaxSlots = 2;
	private const int MaxCapturedHp = 60;
	private const int FlatCaptureHpThreshold = 15;
	private const int PercentCaptureThreshold = 25;
	private const decimal BossBounceDamage = 15m;
	private const int FallbackFlyCount = 2;

	private readonly List<CapturedSlot> _slots = [];
	private readonly Dictionary<MonsterWrapperPet, CapturedSlot> _activeSlotMap = [];
	private string _capturedSlotsSave = string.Empty;
	private Creature? _pendingCaptureTarget;
	private bool _usedThisCombat;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override bool ShowCounter => true;

	public override int DisplayAmount => _slots.Count;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.AnyEnemy;

	public bool Activated => !_usedThisCombat && CombatManager.Instance.IsInProgress;

	[SavedProperty]
	public string CapturedSlotsSave
	{
		get => _capturedSlotsSave;
		set
		{
			AssertMutable();
			_capturedSlotsSave = value ?? string.Empty;
			LoadSlotsFromSave(_capturedSlotsSave);
			InvokeDisplayAmountChanged();
		}
	}

	private void LoadSlotsFromSave(string raw)
	{
		_slots.Clear();
		if (string.IsNullOrWhiteSpace(raw))
		{
			return;
		}

		foreach (string token in raw.Split(';', StringSplitOptions.RemoveEmptyEntries))
		{
			if (_slots.Count >= MaxSlots)
			{
				break;
			}

			string[] parts = token.Split('|');
			if (parts.Length == 3
				&& !string.IsNullOrWhiteSpace(parts[0])
				&& int.TryParse(parts[1], out int curHp)
				&& int.TryParse(parts[2], out int maxHp))
			{
				_slots.Add(new CapturedSlot(parts[0], curHp, maxHp));
			}
		}
	}

	private void SyncSlotsSave()
	{
		_capturedSlotsSave = string.Join(";", _slots.Select(slot => $"{slot.ModelId}|{slot.CurrentHp}|{slot.MaxHp}"));
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton) =>
		Task.CompletedTask;

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || _usedThisCombat)
		{
			return;
		}

		var actionContext = (GameActionPlayerChoiceContext)playerChoiceContext;
		var clickAction = (ActivateRelicCmdAction)actionContext.Action;
		Creature? target = clickAction.TargetCreature;
		if (target == null || !target.IsAlive || !target.IsEnemy)
		{
			return;
		}

		bool isBossEncounter = target.CombatState?.Encounter?.RoomType == RoomType.Boss
			|| Owner.RunState?.CurrentRoom is CombatRoom { RoomType: RoomType.Boss };

		if (isBossEncounter)
		{
			_usedThisCombat = true;
			Status = RelicStatus.Disabled;
			Flash();
			PlayCaptureVfx(target, new Color(1.0f, 0.45f, 0.45f, 0.96f));
			await CreatureCmd.Damage(
				playerChoiceContext,
				target,
				BossBounceDamage,
				ValueProp.Unpowered,
				Owner.Creature);
			return;
		}

		bool withinThreshold = target.CurrentHp <= FlatCaptureHpThreshold
			|| (target.MaxHp > 0 && target.CurrentHp * 100 <= target.MaxHp * PercentCaptureThreshold);
		if (!withinThreshold)
		{
			return;
		}

		_usedThisCombat = true;
		Status = RelicStatus.Disabled;
		_pendingCaptureTarget = target;
		PlayCaptureVfx(target, new Color(1.0f, 0.92f, 0.95f, 0.96f));
		await CreatureCmd.Kill(target);
	}

	private static void PlayCaptureVfx(Creature target, Color color)
	{
		try
		{
			if (!TestMode.IsOn && !NonInteractiveMode.IsActive)
			{
				NCreature? targetNode = NCombatRoom.Instance?.GetCreatureNode(target);
				if (targetNode != null && GodotObject.IsInstanceValid(targetNode))
				{
					RelicPresentationHelper.PlayPoofSmallAtPosition(targetNode.VfxSpawnPosition, color, 1.9f);
				}
			}
		}
		catch
		{
		}

		RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.SummonPoofWavs, 0.72f);
	}

	public override async Task BeforeCombatStart()
	{
		_usedThisCombat = false;
		_pendingCaptureTarget = null;
		_activeSlotMap.Clear();
		Status = RelicStatus.Normal;

		if (_slots.Count == 0)
		{
			Flash();
			for (int i = 0; i < FallbackFlyCount; i++)
			{
				Creature fly = await PlayerCmd.AddPet<Fly>(Owner);
				await fly.Monster.AfterAddedToRoom();
			}
			return;
		}

		foreach (CapturedSlot slot in _slots.ToList())
		{
			MonsterModel? canonical = null;
			try
			{
				canonical = ModelDb.GetByIdOrNull<MonsterModel>(ModelId.Deserialize(slot.ModelId));
			}
			catch (Exception ex)
			{
				Log.Warn($"[PokeGo] Failed to deserialize captured monster '{slot.ModelId}': {ex.Message}");
			}

			if (canonical == null)
			{
				_slots.Remove(slot);
				continue;
			}

			var wrapperPet = (MonsterWrapperPet)ModelDb.Monster<MonsterWrapperPet>().ToMutable();
			MonsterModel wrappedMonster = canonical.ToMutable();
			wrapperPet.setMonster(wrappedMonster);
			wrapperPet.RunRng = Owner.RunState.Rng;
			wrapperPet.relicSource = this;

			var petCreature = new Creature(wrapperPet, CombatSide.Player, null);
			petCreature.SetMaxHpInternal(slot.MaxHp);
			petCreature.SetCurrentHpInternal(Math.Clamp(slot.CurrentHp, 1, slot.MaxHp));
			petCreature.CombatState = Owner.Creature.CombatState;
			wrappedMonster.Creature = petCreature;

			_activeSlotMap[wrapperPet] = slot;

			await PlayerCmd.AddPet(petCreature, Owner);
			await wrapperPet.AfterAddedToRoom();
			await PowerCmd.Apply<DieForYouPower>(new ThrowingPlayerChoiceContext(), petCreature, 1m, Owner.Creature, null);
		}

		SyncSlotsSave();
		InvokeDisplayAmountChanged();
	}

	public override Task AfterDeath(
		PlayerChoiceContext choiceContext,
		Creature target,
		CardModel? cardSource,
		bool wasRemovalPrevented,
		float deathAnimLength)
	{
		if (wasRemovalPrevented)
		{
			return Task.CompletedTask;
		}

		if (target is { IsMonster: true, Monster: MonsterWrapperPet wrapperPet } && wrapperPet.relicSource == this)
		{
			if (_activeSlotMap.TryGetValue(wrapperPet, out CapturedSlot? deadSlot))
			{
				_activeSlotMap.Remove(wrapperPet);
				_slots.Remove(deadSlot);
			}
			SyncSlotsSave();
			InvokeDisplayAmountChanged();
			return Task.CompletedTask;
		}

		Creature? capturedTarget = _pendingCaptureTarget;
		_pendingCaptureTarget = null;
		if (target.Side != Owner.Creature.Side && target == capturedTarget)
		{
			Flash();
			int standardizedMaxHp = Math.Clamp((int)Math.Ceiling(target.MaxHp * 0.5m), 1, MaxCapturedHp);
			var newSlot = new CapturedSlot(target.ModelId.ToString(), standardizedMaxHp, standardizedMaxHp);
			if (_slots.Count >= MaxSlots)
			{
				_slots.RemoveAt(0);
			}
			_slots.Add(newSlot);
			SyncSlotsSave();
			InvokeDisplayAmountChanged();
		}

		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_usedThisCombat = false;
		_pendingCaptureTarget = null;
		Status = RelicStatus.Normal;

		foreach (Creature pet in Owner.Creature.Pets)
		{
			if (pet.IsAlive
				&& pet.Monster is MonsterWrapperPet wrapperPet
				&& wrapperPet.relicSource == this
				&& _activeSlotMap.TryGetValue(wrapperPet, out CapturedSlot? slot))
			{
				int regen = Math.Max(1, (int)Math.Ceiling(slot.MaxHp * 0.30m));
				slot.CurrentHp = Math.Clamp(pet.CurrentHp + regen, 1, slot.MaxHp);
			}
		}

		_activeSlotMap.Clear();
		SyncSlotsSave();
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}
}
