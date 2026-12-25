using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Monsters;

public class GeminiSuture : MonsterModel
{
	private const int BaseHp = 50;
	private const int HighAscHp = 56;

	private const int SpitBaseDmg = 4;
	private const int SpitHighDmg = 5;
	private const int SpitHits = 2;

	private const int OrbitBaseDmg = 6;
	private const int OrbitHighDmg = 7;
	private const int OrbitBlockForTwin = 6;

	private const int FrenzyBaseDmg = 5;
	private const int FrenzyHighDmg = 6;
	private const int FrenzyHits = 3;
	private const int SeveredStrengthGain = 3;

	private bool _isSevered;
	private Creature? _twin;
	private Vector2 _homePosition;
	private bool _hasHomePosition;
	private MoveState? _frenzyState;

	private int SpitDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, SpitHighDmg, SpitBaseDmg);
	private int OrbitDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, OrbitHighDmg, OrbitBaseDmg);
	private int FrenzyDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, FrenzyHighDmg, FrenzyBaseDmg);

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, HighAscHp, BaseHp);
	public override int MaxInitialHp => MinInitialHp;
	public override float DeathAnimLengthOverride => 0.6f;
	public override bool ShouldFadeAfterDeath => true;
	protected override string VisualsPath => "res://BindingOfTheSpire/monsters/gemini_suture_procedural";
	public override IEnumerable<string> AssetPaths => Array.Empty<string>();

	private static PlayerChoiceContext Choice => new ThrowingPlayerChoiceContext();

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState spit = new("TETHER_SPIT_MOVE", ExecuteTetherSpitAsync, new MultiAttackIntent(SpitDmg, SpitHits));
		MoveState orbit = new("ORBIT_SUPPORT_MOVE", ExecuteOrbitSupportAsync, new SingleAttackIntent(OrbitDmg), new DefendIntent());
		MoveState frenzy = new("SEVERED_FRENZY_MOVE", ExecuteSeveredFrenzyAsync, new MultiAttackIntent(FrenzyDmg, FrenzyHits));
		_frenzyState = frenzy;

		ConditionalBranchState afterSpit = new("SUTURE_AFTER_SPIT");
		afterSpit.AddState(frenzy, () => _isSevered);
		afterSpit.AddState(orbit, () => true);

		ConditionalBranchState afterOrbit = new("SUTURE_AFTER_ORBIT");
		afterOrbit.AddState(frenzy, () => _isSevered);
		afterOrbit.AddState(spit, () => true);

		spit.FollowUpState = afterSpit;
		orbit.FollowUpState = afterOrbit;
		frenzy.FollowUpState = frenzy;

		return new MonsterMoveStateMachine([spit, orbit, frenzy, afterSpit, afterOrbit], spit);
	}

	public override async Task AfterAddedToRoom()
	{
		NCreature? node = ResolveNode();
		if (node != null)
		{
			_homePosition = node.GlobalPosition;
			_hasHomePosition = true;
		}

		await PowerCmd.Apply<GeminiCordPower>(Choice, Creature, 1m, Creature, null);

		_twin = CombatState.Enemies.FirstOrDefault(e => e.Monster is GeminiContusion);
		if (_twin != null)
		{
			_twin.Died += HandleTwinDied;
			NCreature? twinNode = NCombatRoom.Instance?.GetCreatureNode(_twin);
			ResolveVisualNode()?.BindTether(twinNode);
		}

		Creature.Died += HandleDeath;
	}

	private NCreature? ResolveNode()
	{
		try
		{
			NCreature? node = NCombatRoom.Instance?.GetCreatureNode(Creature);
			return node != null && GodotObject.IsInstanceValid(node) ? node : null;
		}
		catch
		{
			return null;
		}
	}

	private GeminiSutureVisualNode? ResolveVisualNode()
	{
		try
		{
			return ResolveNode()?.Visuals?.GetNodeOrNull<GeminiSutureVisualNode>("%Visuals");
		}
		catch
		{
			return null;
		}
	}

	private void HandleDeath(Creature _)
	{
		if (_twin != null)
		{
			_twin.Died -= HandleTwinDied;
		}
		GeminiSutureVisualNode? visual = ResolveVisualNode();
		visual?.SeverTether();
		visual?.Actor.PlayAnim("Death");
		EmbeddedAssetHelper.PlayEmbeddedWav("monstro_splatter.wav", 0.65f, 1.25f);
		Creature.Died -= HandleDeath;
	}

	private void HandleTwinDied(Creature deadTwin)
	{
		NotifyTwinDied();
	}

	public void NotifyTwinDied()
	{
		if (_twin != null)
		{
			_twin.Died -= HandleTwinDied;
		}
		if (_isSevered || !Creature.IsAlive)
		{
			return;
		}

		_isSevered = true;
		_ = TriggerSeveredRageAsync();
	}

	private async Task TriggerSeveredRageAsync()
	{
		try
		{
			GeminiSutureVisualNode? visual = ResolveVisualNode();
			visual?.SetEnragedVisual(true);
			visual?.Actor.PlayAnim("Rage");
			EmbeddedAssetHelper.PlayEmbeddedWav("gemini_rage.wav", 0.88f);

			GeminiCordPower? cord = Creature.GetPower<GeminiCordPower>();
			if (cord != null)
			{
				await PowerCmd.Remove(cord);
			}

			if (!Creature.IsAlive)
			{
				return;
			}

			await PowerCmd.Apply<GeminiSeveredRagePower>(Choice, Creature, 1m, Creature, null);
			await PowerCmd.Apply<StrengthPower>(Choice, Creature, SeveredStrengthGain, Creature, null);

			if (_frenzyState != null && Creature.IsAlive)
			{
				SetMoveImmediate(_frenzyState);
				NCreature? node = ResolveNode();
				if (node != null && GodotObject.IsInstanceValid(node))
				{
					await node.UpdateIntent(CombatState.Players.Select(p => p.Creature));
				}
			}

			await Cmd.Wait(0.8f);
			if (Creature.IsAlive)
			{
				visual?.Actor.PlayAnim("Walk02");
			}
		}
		catch
		{
		}
	}

	private async Task ExecuteTetherSpitAsync(IReadOnlyList<Creature> _)
	{
		GeminiSutureVisualNode? visual = ResolveVisualNode();
		if (visual != null)
		{
			visual.Actor.ResetCompletionSource();
			visual.Actor.PlayAnim("Attack01");
			await visual.Actor.WaitUntilSpecificEventTriggered("Shoot", 0.9f);
		}

		EmbeddedAssetHelper.PlayEmbeddedWav("gemini_spit.wav", 0.7f);
		await DamageCmd.Attack(SpitDmg).WithHitCount(SpitHits).FromMonster(this).WithNoAttackerAnim().Execute(null);
		visual?.Actor.PlayAnim("Walk01");
	}

	private async Task ExecuteOrbitSupportAsync(IReadOnlyList<Creature> _)
	{
		GeminiSutureVisualNode? visual = ResolveVisualNode();
		visual?.Actor.PlayAnim("Walk01");
		EmbeddedAssetHelper.PlayEmbeddedWav("gemini_spit.wav", 0.58f, 1.15f);
		await DamageCmd.Attack(OrbitDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);

		if (_twin != null && _twin.IsAlive)
		{
			await CreatureCmd.GainBlock(_twin, OrbitBlockForTwin, ValueProp.Move, null);
		}
	}

	private async Task ExecuteSeveredFrenzyAsync(IReadOnlyList<Creature> _)
	{
		NCreature? node = ResolveNode();
		GeminiSutureVisualNode? visual = ResolveVisualNode();
		if (node != null && !_hasHomePosition)
		{
			_homePosition = node.GlobalPosition;
			_hasHomePosition = true;
		}

		visual?.Actor.PlayAnim("Walk02");
		EmbeddedAssetHelper.PlayEmbeddedWav("gemini_rage.wav", 0.72f, 1.12f);

		if (node != null && GodotObject.IsInstanceValid(node))
		{
			Tween dash = node.CreateTween();
			dash.TweenProperty(node, "global_position", _homePosition + new Vector2(-190f, -25f), 0.16f)
				.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
			await Cmd.Wait(0.16f);
		}

		await DamageCmd.Attack(FrenzyDmg).WithHitCount(FrenzyHits).FromMonster(this).WithNoAttackerAnim().Execute(null);

		if (node != null && GodotObject.IsInstanceValid(node) && _hasHomePosition)
		{
			Tween back = node.CreateTween();
			back.TweenProperty(node, "global_position", _homePosition, 0.22f)
				.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
			await Cmd.Wait(0.22f);
		}
	}
}
