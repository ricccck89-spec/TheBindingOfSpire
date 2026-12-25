using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Cards;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Monsters;

/// <summary>
/// Act 3 (Glory) Boss: Dogma (教条)
/// Phase 1 (TV Form): 260 HP (Ascension 290 HP) - Static status cards &amp; rotating 1-turn Broadcast Commandments.
/// Transition: Shattering the TV purges all Static cards and grants "Living in the Light" (+12 HP, 2 Flight, +1 Strength).
/// Phase 2 (Angel Form): 380 HP (Ascension 420 HP) - +3/4 initial Strength (+2/cycle), Spin Dash + 4 Afterimage,
/// 2-hit Feather Barrage (Vulnerable + Weak), and interruptible Holy Light (75/85 Block -&gt; 65/72 dmg; breaking Block stuns 1 turn).
/// </summary>
public class Dogma : MonsterModel
{
	private const string TvBroadcastMoveId = "TV_BROADCAST_MOVE";
	private const string StaticBarrageMoveId = "STATIC_BARRAGE_MOVE";
	private const string TelevangelismBeamMoveId = "TELEVANGELISM_BEAM_MOVE";

	internal const string SpinDashMoveId = "SPIN_DASH_MOVE";
	private const string FeatherBarrageMoveId = "FEATHER_BARRAGE_MOVE";
	private const string HolyLightChargeMoveId = "HOLY_LIGHT_CHARGE_MOVE";
	private const string HolyLightFireMoveId = "HOLY_LIGHT_FIRE_MOVE";

	private const int Phase1HpNormal = 260;
	private const int Phase1HpAscension = 290;
	private const int Phase2HpNormal = 380;
	private const int Phase2HpAscension = 420;

	private const int CommandmentGreedBlock = 6;
	private const int CommandmentCowardiceStrength = 4;
	private const int CommandmentVanityBlock = 6;

	private const int LivingInTheLightHeal = 12;
	private const int LivingInTheLightFlight = 2;

	private const int Phase2CycleStrength = 2;
	private const int SpinDashHitCount = 4;
	private const int AfterimageStacks = 4;
	private const int FeatherBarrageHitCount = 2;
	private const int FeatherBarrageVulnerable = 2;
	private const int FeatherBarrageWeak = 1;

	private bool _isPhase2;
	private bool _transitioning;
	private int _commandmentIndex;

	private MoveState? _phase2SpinDashState;

	private DogmaVisualController? _visualController;
	private DogmaAnm2Actor? _tvActor;
	private DogmaAnm2Actor? _fetusActor;
	private DogmaAnm2Actor? _angelActor;

	public bool IsPhase2 => _isPhase2;

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, Phase1HpAscension, Phase1HpNormal);

	public override int MaxInitialHp => MinInitialHp;

	private int Phase2BaseHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, Phase2HpAscension, Phase2HpNormal);

	private int BroadcastDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 21, 18);

	private int StaticBarrageHitDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 10, 9);

	private int TelevangelismDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 30, 26);

	private int Phase2InitialStrength => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 4, 3);

	private int SpinDashHitDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 10, 9);

	private int FeatherBarrageHitDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 14, 12);

	private int HolyLightChargeBlockBase => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 85, 75);

	private int HolyLightFireDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 72, 65);

	protected override string VisualsPath => "res://BindingOfTheSpire/monsters/dogma_procedural";

	public override IEnumerable<string> AssetPaths => Array.Empty<string>();

	public override float DeathAnimLengthOverride => 1.6f;

	public override bool ShouldFadeAfterDeath => false;

	public override bool ShouldDisappearFromDoom => false;

	private PlayerChoiceContext Choice => new ThrowingPlayerChoiceContext();

	public override async Task AfterAddedToRoom()
	{
		_isPhase2 = false;
		_transitioning = false;
		_commandmentIndex = 0;

		CacheActors();
		DogmaVfxHelper.AttachHomeBackground();

		_tvActor?.PlayAnim("Idle");
		_fetusActor?.PlayAnim("Idle");
		if (_angelActor?.AnimationPlayer != null && GodotObject.IsInstanceValid(_angelActor.AnimationPlayer))
		{
			_angelActor.AnimationPlayer.Stop();
		}

		base.Creature.Died += OnFinalDeath;

		await PowerCmd.Apply<DogmaBroadcastPower>(Choice, base.Creature, 1m, base.Creature, null);
		EmbeddedAssetHelper.PlayEmbeddedWav("dogma_appear.wav", 0.65f);
	}

	public override void BeforeRemovedFromRoom()
	{
		if (base.Creature != null)
		{
			base.Creature.Died -= OnFinalDeath;
		}
	}

	public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target == base.Creature && (result.TotalDamage > 0 || result.BlockedDamage > 0))
		{
			CacheActors();
			_visualController?.TriggerHitReaction(Math.Max(1, result.TotalDamage + result.BlockedDamage));
		}
		return Task.CompletedTask;
	}

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		List<MonsterState> states = new List<MonsterState>();

		// Phase 1 (TV Form)
		MoveState tvBroadcast = new MoveState(
			TvBroadcastMoveId,
			TvBroadcastMove,
			new SingleAttackIntent(BroadcastDamage),
			new StatusIntent(2),
			new BuffIntent());

		MoveState staticBarrage = new MoveState(
			StaticBarrageMoveId,
			StaticBarrageMove,
			new MultiAttackIntent(StaticBarrageHitDamage, 3),
			new StatusIntent(1));

		MoveState televangelismBeam = new MoveState(
			TelevangelismBeamMoveId,
			TelevangelismBeamMove,
			new SingleAttackIntent(TelevangelismDamage),
			new BuffIntent());

		tvBroadcast.FollowUpState = staticBarrage;
		staticBarrage.FollowUpState = televangelismBeam;
		televangelismBeam.FollowUpState = tvBroadcast;

		// Phase 2 (Angel Form)
		MoveState spinDash = new MoveState(
			SpinDashMoveId,
			SpinDashMove,
			new MultiAttackIntent(SpinDashHitDamage, SpinDashHitCount),
			new BuffIntent());

		MoveState featherBarrage = new MoveState(
			FeatherBarrageMoveId,
			FeatherBarrageMove,
			new MultiAttackIntent(FeatherBarrageHitDamage, FeatherBarrageHitCount),
			new DebuffIntent());

		MoveState holyLightCharge = new MoveState(
			HolyLightChargeMoveId,
			HolyLightChargeMove,
			new DefendIntent(),
			new BuffIntent());

		MoveState holyLightFire = new MoveState(
			HolyLightFireMoveId,
			HolyLightFireMove,
			new SingleAttackIntent(HolyLightFireDamage),
			new BuffIntent());

		spinDash.FollowUpState = featherBarrage;
		featherBarrage.FollowUpState = holyLightCharge;
		holyLightCharge.FollowUpState = holyLightFire;
		holyLightFire.FollowUpState = spinDash;

		_phase2SpinDashState = spinDash;

		states.Add(tvBroadcast);
		states.Add(staticBarrage);
		states.Add(televangelismBeam);
		states.Add(spinDash);
		states.Add(featherBarrage);
		states.Add(holyLightCharge);
		states.Add(holyLightFire);

		return new MonsterMoveStateMachine(states, tvBroadcast);
	}

	// =========================================================================
	// Phase 1 Moves (TV Form)
	// =========================================================================

	private async Task TvBroadcastMove(IReadOnlyList<Creature> targets)
	{
		CacheActors();
		_visualController?.SetAttackFocus(true);
		_fetusActor?.PlayAnim("Scream");
		EmbeddedAssetHelper.PlayEmbeddedWav("dogma_static.wav", 0.7f);
		SayLine("DOGMA.talk.broadcast", VfxColor.White, VfxDuration.Short);

		Vector2 origin = GetActiveOrigin();
		List<Vector2> targetPos = DogmaVfxHelper.GetCreaturePositions(targets);
		DogmaVfxHelper.PlayBroadcastWaveVfx(origin, targetPos);

		await Cmd.Wait(0.38f);
		await DamageCmd.Attack(BroadcastDamage).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await AddStaticCardsToAllPlayers(2);
		await ApplyNextCommandment();

		await Cmd.Wait(0.30f);
		_fetusActor?.PlayAnim("Idle");
		_visualController?.SetAttackFocus(false);
	}

	private async Task StaticBarrageMove(IReadOnlyList<Creature> targets)
	{
		CacheActors();
		_visualController?.SetAttackFocus(true);
		_fetusActor?.PlayAnim("GodheadStart");
		await Cmd.Wait(0.30f);

		_fetusActor?.PlayAnim("GodheadShoot");
		EmbeddedAssetHelper.PlayEmbeddedWav("dogma_godhead.wav", 0.72f);
		DogmaVfxHelper.PlayGodheadTearsVfx(GetActiveOrigin(), DogmaVfxHelper.GetCreaturePositions(targets));

		await Cmd.Wait(0.22f);
		await DamageCmd.Attack(StaticBarrageHitDamage).WithHitCount(3).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await AddStaticCardsToAllPlayers(1);

		_fetusActor?.PlayAnim("GodheadEnd");
		await Cmd.Wait(0.32f);
		_fetusActor?.PlayAnim("Idle");
		_visualController?.SetAttackFocus(false);
	}

	private async Task TelevangelismBeamMove(IReadOnlyList<Creature> targets)
	{
		CacheActors();
		_visualController?.SetAttackFocus(true);
		_fetusActor?.PlayAnim("BrimstoneStartRight");
		await Cmd.Wait(0.38f);

		_fetusActor?.PlayAnim("BrimstoneLoopRight");
		EmbeddedAssetHelper.PlayEmbeddedWav("dogma_tv_laser.wav", 0.75f);
		DogmaVfxHelper.PlayStaticBeamVfx(GetActiveOrigin(), DogmaVfxHelper.GetCreaturePositions(targets));

		await Cmd.Wait(0.16f);
		await DamageCmd.Attack(TelevangelismDamage).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await ApplyNextCommandment();

		_fetusActor?.PlayAnim("BrimstoneEndRight");
		await Cmd.Wait(0.30f);
		_fetusActor?.PlayAnim("Idle");
		_visualController?.SetAttackFocus(false);
	}

	private async Task AddStaticCardsToAllPlayers(int countPerPlayer)
	{
		if (base.CombatState == null)
		{
			return;
		}
		foreach (Player player in base.CombatState.Players)
		{
			if (player?.Creature == null || !player.Creature.IsAlive)
			{
				continue;
			}
			List<CardModel> generated = new List<CardModel>(countPerPlayer);
			for (int i = 0; i < countPerPlayer; i++)
			{
				CardModel card = base.CombatState.CreateCard<DogmaStaticCard>(player);
				generated.Add(card);
			}
			await CardPileCmd.AddGeneratedCardsToCombat(generated, PileType.Discard, player, CardPilePosition.Random);
		}
	}

	private async Task ApplyNextCommandment()
	{
		await RemoveAllCommandments();
		int idx = _commandmentIndex % 3;
		_commandmentIndex++;

		switch (idx)
		{
			case 0:
				SayLine("DOGMA.talk.commandment_greed", VfxColor.Gold, VfxDuration.Short);
				await PowerCmd.Apply<DogmaCommandmentGreedPower>(Choice, base.Creature, CommandmentGreedBlock, base.Creature, null);
				break;
			case 1:
				SayLine("DOGMA.talk.commandment_cowardice", VfxColor.Red, VfxDuration.Short);
				await PowerCmd.Apply<DogmaCommandmentCowardicePower>(Choice, base.Creature, CommandmentCowardiceStrength, base.Creature, null);
				break;
			default:
				SayLine("DOGMA.talk.commandment_vanity", VfxColor.Cyan, VfxDuration.Short);
				await PowerCmd.Apply<DogmaCommandmentVanityPower>(Choice, base.Creature, CommandmentVanityBlock, base.Creature, null);
				break;
		}
	}

	private async Task RemoveAllCommandments()
	{
		PowerModel? greed = base.Creature.GetPower<DogmaCommandmentGreedPower>();
		if (greed != null)
		{
			await PowerCmd.Remove(greed);
		}
		PowerModel? cowardice = base.Creature.GetPower<DogmaCommandmentCowardicePower>();
		if (cowardice != null)
		{
			await PowerCmd.Remove(cowardice);
		}
		PowerModel? vanity = base.Creature.GetPower<DogmaCommandmentVanityPower>();
		if (vanity != null)
		{
			await PowerCmd.Remove(vanity);
		}
	}

	// =========================================================================
	// Phase Transition (Shatter TV -> Living in the Light -> Angel Phase 2)
	// =========================================================================

	internal async Task TransitionToPhase2Async(DogmaBroadcastPower guardianPower)
	{
		if (_isPhase2 || _transitioning)
		{
			return;
		}
		_transitioning = true;
		_isPhase2 = true;

		try
		{
			CacheActors();

			// Remove Phase 1 guardian & active commandments
			await PowerCmd.Remove(guardianPower);
			await RemoveAllCommandments();
			if (base.Creature.Block > 0)
			{
				await CreatureCmd.LoseBlock(Choice, base.Creature, base.Creature.Block, base.Creature);
			}

			// Shatter TV, sever dynamic cord, explode TV debris, flash screen & swap background
			EmbeddedAssetHelper.PlayEmbeddedWav("dogma_tv_break.wav", 0.85f);
			_visualController?.SetPhase2Mode();
			_tvActor?.PlayAnim("Destroyed");
			_fetusActor?.PlayAnim("Transition");
			SayLine("DOGMA.talk.phase2", VfxColor.Gold, VfxDuration.Long);

			List<Creature> livingPlayers = base.CombatState?.Players
				.Select((Player p) => p.Creature)
				.Where((Creature c) => c != null && c.IsAlive)
				.ToList() ?? new List<Creature>();
			Vector2 tvOrigin = _visualController != null && GodotObject.IsInstanceValid(_visualController)
				? _visualController.GetTvGlobalPosition()
				: GetActiveOrigin();
			DogmaVfxHelper.PlayPhaseTransitionVfx(tvOrigin, DogmaVfxHelper.GetCreaturePositions(livingPlayers));
			DogmaVfxHelper.SwitchToPhase2Background();

			// Purge every Static card across all players' combat piles
			await PurgeAllStaticCards();

			await Cmd.Wait(0.85f);

			// Swap visuals to Angel Form (toggle outer pivots so Anm2 .:visible tracks never re-show fetus)
			_visualController?.RevealAngelHideFetus();
			_angelActor?.PlayAnim("Appear");
			EmbeddedAssetHelper.PlayEmbeddedWav("dogma_transform.wav", 0.8f);

			// Rebuild Phase 2 HP (300 / Ascension 330, scaled identically for multiplayer)
			int playerCount = base.CombatState?.Players.Count ?? 1;
			int actIndex = base.CombatState?.RunState?.CurrentActIndex ?? 2;
			decimal phase2Hp = Creature.ScaleHpForMultiplayer(Phase2BaseHp, base.CombatState?.Encounter, playerCount, actIndex);
			await CreatureCmd.SetMaxAndCurrentHp(base.Creature, phase2Hp);

			// Phase 2 initial +2 Strength
			await PowerCmd.Apply<StrengthPower>(Choice, base.Creature, Phase2InitialStrength, base.Creature, null);

			// Mid-fight blessing: "Living in the Light" (+12 HP and 2 Flight to all living players)
			await GrantLivingInTheLightBlessing();

			// Switch intent immediately to Phase 2 opener (Spin Dash)
			if (_phase2SpinDashState != null)
			{
				SetMoveImmediate(_phase2SpinDashState, forceTransition: true);
				RefreshIntentUi();
			}

			await Cmd.Wait(0.55f);
			_angelActor?.PlayAnim("Idle");
		}
		catch (Exception ex)
		{
			Log.Error($"[IsaacPlugin][Dogma] TransitionToPhase2Async failed: {ex}");
		}
		finally
		{
			_transitioning = false;
		}
	}

	private async Task PurgeAllStaticCards()
	{
		if (base.CombatState == null)
		{
			return;
		}
		foreach (Player player in base.CombatState.Players)
		{
			PlayerCombatState? pcs = player?.PlayerCombatState;
			if (pcs == null)
			{
				continue;
			}
			List<CardModel> statics = pcs.AllCards
				.Where((CardModel c) => c is DogmaStaticCard)
				.ToList();
			if (statics.Count > 0)
			{
				await CardPileCmd.RemoveFromCombat(statics, skipVisuals: false);
			}
		}
	}

	private async Task GrantLivingInTheLightBlessing()
	{
		if (base.CombatState == null)
		{
			return;
		}
		EmbeddedAssetHelper.PlayEmbeddedWav(AudioClipIds.RELIC_SUPERHOLY, 0.72f);
		foreach (Player player in base.CombatState.Players)
		{
			if (player?.Creature == null || !player.Creature.IsAlive)
			{
				continue;
			}
			DogmaRelic? existing = player.Relics.OfType<DogmaRelic>().FirstOrDefault();
			if (existing == null)
			{
				// Obtain DogmaRelic directly; its AfterObtained() grants +12 HP, 2 Flight, and 1 Strength!
				await RelicCmd.Obtain<DogmaRelic>(player);
			}
			else
			{
				existing.Flash();
				await CreatureCmd.Heal(player.Creature, LivingInTheLightHeal);
				await PowerCmd.Apply<FlightPower>(Choice, player.Creature, LivingInTheLightFlight, base.Creature, null);
			}
		}
	}

	// =========================================================================
	// Phase 2 Moves (Angel Form)
	// =========================================================================

	private async Task SpinDashMove(IReadOnlyList<Creature> targets)
	{
		CacheActors();
		_angelActor?.PlayAnim("RingStart");
		await Cmd.Wait(0.28f);
		_angelActor?.PlayAnim("RingLoop");
		EmbeddedAssetHelper.PlayEmbeddedWav("dogma_spin.wav", 0.78f);

		Task dashVfx = DogmaVfxHelper.PlaySpinDashVfxAsync(_visualController, GetActiveOrigin(), DogmaVfxHelper.GetCreaturePositions(targets));
		await DamageCmd.Attack(SpinDashHitDamage).WithHitCount(SpinDashHitCount).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await dashVfx;

		// Refresh Afterimage to 3 stacks (50% damage reduction until hit 3 times)
		PowerModel? existingAfterimage = base.Creature.GetPower<DogmaAfterimagePower>();
		if (existingAfterimage != null)
		{
			await PowerCmd.Remove(existingAfterimage);
		}
		await PowerCmd.Apply<DogmaAfterimagePower>(Choice, base.Creature, AfterimageStacks, base.Creature, null);

		_angelActor?.PlayAnim("RingEnd");
		await Cmd.Wait(0.32f);
		_angelActor?.PlayAnim("Idle");
	}

	private async Task FeatherBarrageMove(IReadOnlyList<Creature> targets)
	{
		CacheActors();
		_angelActor?.PlayAnim("SpreadAttack");
		EmbeddedAssetHelper.PlayEmbeddedWav("dogma_feathers.wav", 0.75f);
		DogmaVfxHelper.PlayFeatherBarrageVfx(GetActiveOrigin(), DogmaVfxHelper.GetCreaturePositions(targets));
		await Cmd.Wait(0.28f);

		await DamageCmd.Attack(FeatherBarrageHitDamage).WithHitCount(FeatherBarrageHitCount).FromMonster(this).WithNoAttackerAnim().Execute(null);

		if (base.CombatState != null)
		{
			foreach (Player player in base.CombatState.Players)
			{
				if (player?.Creature != null && player.Creature.IsAlive)
				{
					await PowerCmd.Apply<VulnerablePower>(Choice, player.Creature, FeatherBarrageVulnerable, base.Creature, null);
					await PowerCmd.Apply<WeakPower>(Choice, player.Creature, FeatherBarrageWeak, base.Creature, null);
				}
			}
		}

		await Cmd.Wait(0.30f);
		_angelActor?.PlayAnim("Idle");
	}

	private async Task HolyLightChargeMove(IReadOnlyList<Creature> targets)
	{
		CacheActors();
		_angelActor?.PlayAnim("NukeStart");
		EmbeddedAssetHelper.PlayEmbeddedWav("dogma_light_charge.wav", 0.78f);
		SayLine("DOGMA.talk.holy_charge", VfxColor.Gold, VfxDuration.Standard);
		DogmaVfxHelper.PlayHolyChargeVfx(GetActiveOrigin());
		await Cmd.Wait(0.42f);
		_angelActor?.PlayAnim("NukeLoop");

		// Solo: 75/85 Block. Multiplayer scales moderately (+35 per extra player) so breaking shield remains meaningful.
		int playerCount = Math.Max(1, base.CombatState?.Players.Count ?? 1);
		decimal chargeBlock = HolyLightChargeBlockBase + (playerCount - 1) * 35;
		await CreatureCmd.GainBlock(base.Creature, chargeBlock, ValueProp.Move, null);
		await PowerCmd.Apply<DogmaHolyChargePower>(Choice, base.Creature, 1m, base.Creature, null);
	}

	private async Task HolyLightFireMove(IReadOnlyList<Creature> targets)
	{
		CacheActors();
		PowerModel? chargePower = base.Creature.GetPower<DogmaHolyChargePower>();
		if (chargePower != null)
		{
			await PowerCmd.Remove(chargePower);
		}

		_angelActor?.PlayAnim("NukeLoop");
		EmbeddedAssetHelper.PlayEmbeddedWav("dogma_light_fire.wav", 0.85f);
		DogmaVfxHelper.PlayHolyLightBeamVfx(DogmaVfxHelper.GetCreaturePositions(targets));
		await Cmd.Wait(0.22f);

		await DamageCmd.Attack(HolyLightFireDamage).FromMonster(this).WithNoAttackerAnim().Execute(null);

		// +1 Strength per full Phase 2 cycle
		await PowerCmd.Apply<StrengthPower>(Choice, base.Creature, Phase2CycleStrength, base.Creature, null);

		await Cmd.Wait(0.32f);
		_angelActor?.PlayAnim("Idle");
	}

	internal async Task InterruptHolyLightAsync(DogmaHolyChargePower chargePower)
	{
		if (base.Creature == null || !base.Creature.IsAlive)
		{
			return;
		}
		CacheActors();
		await PowerCmd.Remove(chargePower);
		EmbeddedAssetHelper.PlayEmbeddedWav("dogma_tv_break.wav", 0.65f);
		SayLine("DOGMA.talk.holy_interrupted", VfxColor.Cyan, VfxDuration.Short);
		_visualController?.TriggerHitReaction(30);
		DogmaVfxHelper.PlayHolyInterruptVfx(GetActiveOrigin());
		_angelActor?.PlayAnim("Glitch0");

		// Interrupt Holy Light Fire and Stun for 1 turn, resuming at Spin Dash (+1 Strength on next cycle)
		await CreatureCmd.Stun(base.Creature, StunRecoveryMove, SpinDashMoveId);
	}

	private async Task StunRecoveryMove(IReadOnlyList<Creature> targets)
	{
		CacheActors();
		// Complete the cycle with +1 Strength even after recovering from stun
		await PowerCmd.Apply<StrengthPower>(Choice, base.Creature, Phase2CycleStrength, base.Creature, null);
		_angelActor?.PlayAnim("Idle");
	}

	// =========================================================================
	// Visual & Audio Helpers
	// =========================================================================

	private void OnFinalDeath(Creature creature)
	{
		if (!_isPhase2)
		{
			return;
		}
		base.Creature.Died -= OnFinalDeath;
		CacheActors();
		EmbeddedAssetHelper.PlayEmbeddedWav("dogma_death.wav", 0.85f);
		_visualController?.TriggerHitReaction(40);
		_angelActor?.PlayAnim("Death");
	}

	private Vector2 GetActiveOrigin()
	{
		CacheActors();
		if (_visualController != null && GodotObject.IsInstanceValid(_visualController))
		{
			return _visualController.GetActiveBodyGlobalPosition();
		}
		NCreature? node = NCombatRoom.Instance?.GetCreatureNode(base.Creature);
		return node != null && GodotObject.IsInstanceValid(node)
			? node.GlobalPosition + new Vector2(0f, -180f)
			: new Vector2(1300f, 520f);
	}

	private void CacheActors()
	{
		if (_visualController != null && GodotObject.IsInstanceValid(_visualController)
			&& _tvActor != null && GodotObject.IsInstanceValid(_tvActor)
			&& _fetusActor != null && GodotObject.IsInstanceValid(_fetusActor)
			&& _angelActor != null && GodotObject.IsInstanceValid(_angelActor))
		{
			return;
		}
		try
		{
			NCreature? node = NCombatRoom.Instance?.GetCreatureNode(base.Creature);
			Node2D? visuals = node?.Visuals?.GetNodeOrNull<Node2D>("%Visuals");
			if (visuals == null)
			{
				return;
			}
			_visualController = visuals as DogmaVisualController;
			_tvActor = visuals.GetNodeOrNull<DogmaAnm2Actor>("TvPivot/TvActor");
			_fetusActor = visuals.GetNodeOrNull<DogmaAnm2Actor>("FetusPivot/FetusActor");
			_angelActor = visuals.GetNodeOrNull<DogmaAnm2Actor>("AngelPivot/AngelActor");
		}
		catch
		{
			// Headless / test mode has no visual node
		}
	}

	private void RefreshIntentUi()
	{
		try
		{
			NCreature? node = NCombatRoom.Instance?.GetCreatureNode(base.Creature);
			if (node != null && GodotObject.IsInstanceValid(node))
			{
				TaskHelper.RunSafely(node.RefreshIntents());
			}
		}
		catch
		{
			// Safe fallback if UI node unavailable
		}
	}

	private void SayLine(string locKey, VfxColor color, VfxDuration duration)
	{
		try
		{
			TalkCmd.Play(new LocString("monsters", locKey), base.Creature, color, duration);
		}
		catch
		{
			// Non-critical presentation
		}
	}
}
