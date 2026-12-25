using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Actions;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Suplex : IChargeableRelic, IClickableRelic
{
	private const int GhostPoolSize = 12;
	private const string CaptureViewportName = "CaptureViewport";

	private const string AfterimageShaderCode = """
		shader_type canvas_item;
		uniform float white_blend : hint_range(0, 1) = 0.0;
		uniform float alpha_blend : hint_range(0, 1) = 1.0;
		void fragment() {
			vec4 tex = texture(TEXTURE, UV);
			vec3 mixed = mix(tex.rgb, vec3(1.0, 1.0, 1.0), white_blend);
			COLOR = vec4(mixed, tex.a * alpha_blend);
		}
		""";

	private sealed class GhostAfterimage
	{
		public required Sprite2D Sprite { get; init; }
		public required ShaderMaterial Material { get; init; }
		public Tween? Tween { get; set; }
		public bool IsActive { get; set; }
	}

	private readonly List<GhostAfterimage> _ghostPool = [];
	private int _nextGhostIndex;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.AnyEnemy;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(4m),
		new IntVar("BaseDamage", 24m),
		new IntVar("HpPercent", 12m),
		new IntVar("BossHpCap", 45m),
		new IntVar("DebuffAmount", 2m),
		new IntVar("SplashPercent", 50m),
		new IntVar("BlockPercent", 25m),
		new IntVar("MaxBlock", 20m),
		new IntVar("KillRefund", 2m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.Static(StaticHoverTip.Block),
		HoverTipFactory.FromPower<VulnerablePower>(),
		HoverTipFactory.FromPower<WeakPower>()
	];

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			Log.Info($"Saved charge: {value}");
			_currentCharge = (int)Math.Min(value, DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	public Suplex()
	{
		_currentCharge = 4;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton) =>
		Task.CompletedTask;

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated)
		{
			return;
		}

		var actionContext = (GameActionPlayerChoiceContext)playerChoiceContext;
		var clickAction = (ActivateRelicCmdAction)actionContext.Action;
		Creature? target = clickAction.TargetCreature;
		if (target == null || !target.IsAlive)
		{
			return;
		}

		ConsumeCharge();

		NCombatRoom? combatRoom = NCombatRoom.Instance;
		NCreature? ownerNode = combatRoom?.GetCreatureNode(Owner.Creature);
		NCreature? targetNode = combatRoom?.GetCreatureNode(target);
		bool playAnimation = combatRoom != null && ownerNode != null && targetNode != null
			&& GodotObject.IsInstanceValid(combatRoom)
			&& GodotObject.IsInstanceValid(ownerNode)
			&& GodotObject.IsInstanceValid(targetNode);

		Vector2 originalPosition = Vector2.Zero;
		Vector2 targetPosition = Vector2.Zero;
		Vector2 ownerScale = Vector2.One;
		Vector2 targetScale = Vector2.One;
		SubViewport? captureViewport = null;
		NCreatureVisuals? visualsCopy = null;
		Timer? afterimageTimer = null;

		try
		{
			if (playAnimation)
			{
				originalPosition = ownerNode!.GlobalPosition;
				targetPosition = targetNode!.GlobalPosition;
				ownerScale = ownerNode.Scale;
				targetScale = targetNode.Scale;

				captureViewport = new SubViewport
				{
					Name = CaptureViewportName,
					Size = new Vector2I(
						Math.Max(1, (int)ownerNode.Visuals.Bounds.Size.X),
						Math.Max(1, (int)ownerNode.Visuals.Bounds.Size.Y)),
					TransparentBg = true,
					RenderTargetUpdateMode = SubViewport.UpdateMode.Always
				};
				combatRoom!.AddChild(captureViewport);

				visualsCopy = Owner.Creature.CreateVisuals();
				captureViewport.AddChild(visualsCopy);
				visualsCopy.Position = new Vector2(visualsCopy.Bounds.Size.X / 2f, visualsCopy.Bounds.Size.Y);

				for (int i = 0; i < GhostPoolSize; i++)
				{
					var shader = new Shader { Code = AfterimageShaderCode };
					var material = new ShaderMaterial { Shader = shader };
					var sprite = new Sprite2D
					{
						Visible = false,
						ZIndex = -1,
						Centered = true,
						Material = material
					};
					combatRoom.AddChild(sprite);
					_ghostPool.Add(new GhostAfterimage
					{
						Sprite = sprite,
						Material = material
					});
				}

				afterimageTimer = new Timer { WaitTime = 0.03 };
				afterimageTimer.Timeout += SpawnAfterimage;
				combatRoom.AddChild(afterimageTimer);
				afterimageTimer.Start();

				AudioPlaybackService.Instance?.PlaySound(AudioClipIds.RELIC_SUPLEX_RUSH, 0.5f);
				Tween rushTween = combatRoom.CreateTween().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Linear);
				rushTween.TweenProperty(ownerNode, "global_position:x", targetPosition.X, 0.3);
				await rushTween.AwaitFinished(combatRoom);

				afterimageTimer.Paused = true;
				AudioPlaybackService.Instance?.PlaySound(AudioClipIds.RELIC_SUPLEX_LIFT, 0.5f);
				await Cmd.Wait(0.5f, ignoreCombatEnd: true);

				NCreature? currentTargetNode = combatRoom.GetCreatureNode(target);
				Tween squashTween = combatRoom.CreateTween().SetEase(Tween.EaseType.Out);
				squashTween.SetParallel().SetTrans(Tween.TransitionType.Expo);
				squashTween.TweenProperty(ownerNode, "scale", new Vector2(ownerScale.X * 2.5f, ownerScale.Y * 0.4f), 0.5);
				if (currentTargetNode != null)
				{
					squashTween.TweenProperty(currentTargetNode, "scale", new Vector2(targetScale.X * 2.5f, targetScale.Y * 0.4f), 0.5);
				}
				await squashTween.AwaitFinished(combatRoom);

				currentTargetNode = combatRoom.GetCreatureNode(target);
				Tween launchTween = combatRoom.CreateTween().SetEase(Tween.EaseType.Out);
				launchTween.SetParallel().SetTrans(Tween.TransitionType.Expo);
				launchTween.TweenProperty(ownerNode, "scale", new Vector2(ownerScale.X * 0.4f, ownerScale.Y * 2.5f), 0.5);
				launchTween.TweenProperty(ownerNode, "global_position:y", targetPosition.Y - 1500f, 0.5);
				if (currentTargetNode != null)
				{
					launchTween.TweenProperty(currentTargetNode, "scale", new Vector2(targetScale.X * 0.4f, targetScale.Y * 2.5f), 0.5);
					launchTween.TweenProperty(currentTargetNode, "global_position:y", targetPosition.Y - 1500f, 0.5);
				}
				await launchTween.AwaitFinished(combatRoom);

				ownerNode.Scale = new Vector2(ownerScale.X * 0.4f, ownerScale.Y * -2.5f);
				currentTargetNode = combatRoom.GetCreatureNode(target);
				if (currentTargetNode != null)
				{
					currentTargetNode.Scale = new Vector2(targetScale.X * 0.4f, targetScale.Y * -2.5f);
				}

				Tween slamTween = combatRoom.CreateTween().SetEase(Tween.EaseType.In);
				slamTween.SetParallel().SetTrans(Tween.TransitionType.Expo);
				slamTween.TweenProperty(ownerNode, "scale", ownerScale * new Vector2(2.5f, -0.4f), 0.5);
				slamTween.TweenProperty(ownerNode, "global_position:y", targetPosition.Y, 0.5);
				if (currentTargetNode != null)
				{
					slamTween.TweenProperty(currentTargetNode, "scale", targetScale * new Vector2(2.5f, -0.4f), 0.5);
					slamTween.TweenProperty(currentTargetNode, "global_position:y", targetPosition.Y, 0.5);
				}
				await slamTween.AwaitFinished(combatRoom);
			}

			NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short);
			AudioPlaybackService.Instance?.PlaySound(AudioClipIds.RELIC_SUPLEX_SMASH, 0.5f);

			// 1. 击碎目标全部格挡
			int brokenBlock = target.Block;
			if (brokenBlock > 0)
			{
				await CreatureCmd.LoseBlock(playerChoiceContext, target, brokenBlock, Owner.Creature);
			}

			// 2. 计算主目标背摔伤害：max(24 + 碎盾值, floor(12% 最大生命，Boss 封顶 45))
			bool isBoss = target.CombatState?.Encounter?.RoomType == RoomType.Boss && !target.HasPower<MinionPower>();
			int pctDamage = (int)Math.Floor(target.MaxHp * (DynamicVars["HpPercent"].BaseValue / 100m));
			if (isBoss)
			{
				pctDamage = Math.Min(pctDamage, DynamicVars["BossHpCap"].IntValue);
			}
			int slamDamage = Math.Max(DynamicVars["BaseDamage"].IntValue + brokenBlock, pctDamage);

			IEnumerable<DamageResult> mainResults = await CreatureCmd.Damage(
				playerChoiceContext,
				target,
				slamDamage,
				ValueProp.Unpowered,
				Owner.Creature,
				null,
				null);

			int actualDamage = 0;
			bool killedTarget = false;
			foreach (DamageResult result in mainResults)
			{
				actualDamage += result.UnblockedDamage;
				if (result.WasTargetKilled)
				{
					killedTarget = true;
				}
			}
			if (!killedTarget && !target.IsAlive)
			{
				killedTarget = true;
			}

			// 3. 若主目标存活，施加 2 层易伤与 2 层虚弱
			if (target.IsAlive)
			{
				decimal debuffAmount = DynamicVars["DebuffAmount"].BaseValue;
				await PowerCmd.Apply<VulnerablePower>(playerChoiceContext, target, debuffAmount, Owner.Creature, null);
				await PowerCmd.Apply<WeakPower>(playerChoiceContext, target, debuffAmount, Owner.Creature, null);
			}

			// 4. 落地冲击波：溅射其余存活敌人 50% 实际伤害
			int splashDamage = (int)Math.Floor(actualDamage * (DynamicVars["SplashPercent"].BaseValue / 100m));
			if (splashDamage > 0 && Owner.Creature.CombatState != null)
			{
				List<Creature> otherEnemies = Owner.Creature.CombatState.HittableEnemies
					.Where(enemy => enemy != target && enemy.IsAlive)
					.ToList();
				if (otherEnemies.Count > 0)
				{
					await CreatureCmd.Damage(
						playerChoiceContext,
						otherEnemies,
						splashDamage,
						ValueProp.Unpowered,
						Owner.Creature,
						null,
						null);
				}
			}

			// 5. 自身获得 25% 实际伤害（上限 20）格挡
			int blockGain = Math.Min(
				DynamicVars["MaxBlock"].IntValue,
				(int)Math.Floor(actualDamage * (DynamicVars["BlockPercent"].BaseValue / 100m)));
			if (blockGain > 0 && Owner.Creature.IsAlive)
			{
				await CreatureCmd.GainBlock(Owner.Creature, blockGain, ValueProp.Unpowered, null);
			}

			// 6. 击杀主目标立即返还 2 点充能
			if (killedTarget)
			{
				IncreaseCharge(DynamicVars["KillRefund"].IntValue);
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BATTERY_CHARGE, 0.65f);
			}

			if (playAnimation && GodotObject.IsInstanceValid(combatRoom) && GodotObject.IsInstanceValid(ownerNode))
			{
				ownerNode!.Scale = ownerScale * new Vector2(-2.5f, 0.4f);
				if (afterimageTimer != null && GodotObject.IsInstanceValid(afterimageTimer))
				{
					afterimageTimer.Paused = false;
				}
				NCreature? survivingTargetNode = combatRoom!.GetCreatureNode(target);
				if (survivingTargetNode != null && GodotObject.IsInstanceValid(survivingTargetNode))
				{
					survivingTargetNode.Scale = targetScale * new Vector2(2.5f, 0.4f);
				}

				if (visualsCopy != null && GodotObject.IsInstanceValid(visualsCopy))
				{
					visualsCopy.Scale *= new Vector2(1f, -1f);
					visualsCopy.Position -= new Vector2(0f, visualsCopy.Bounds.Size.Y);
				}

				Tween returnTween = combatRoom.CreateTween().SetEase(Tween.EaseType.Out);
				returnTween.SetParallel().SetTrans(Tween.TransitionType.Expo);
				returnTween.TweenProperty(ownerNode, "scale", ownerScale * new Vector2(-1f, 1f), 0.2);
				survivingTargetNode = combatRoom.GetCreatureNode(target);
				if (survivingTargetNode != null && GodotObject.IsInstanceValid(survivingTargetNode))
				{
					returnTween.TweenProperty(survivingTargetNode, "scale", targetScale, 0.2);
				}
				returnTween.SetTrans(Tween.TransitionType.Linear);
				returnTween.TweenProperty(ownerNode, "global_position:x", originalPosition.X, 0.3);
				await returnTween.AwaitFinished(combatRoom);

				if (GodotObject.IsInstanceValid(ownerNode))
				{
					ownerNode.Scale = ownerScale;
				}
				await Cmd.Wait(0.35f, ignoreCombatEnd: true);
			}
		}
		finally
		{
			if (afterimageTimer != null && GodotObject.IsInstanceValid(afterimageTimer))
			{
				afterimageTimer.Stop();
				afterimageTimer.QueueFree();
			}
			if (captureViewport != null && GodotObject.IsInstanceValid(captureViewport))
			{
				captureViewport.QueueFree();
			}
			foreach (GhostAfterimage ghost in _ghostPool)
			{
				if (GodotObject.IsInstanceValid(ghost.Sprite))
				{
					ghost.Sprite.QueueFree();
				}
			}
			_ghostPool.Clear();
			if (playAnimation && ownerNode != null && GodotObject.IsInstanceValid(ownerNode))
			{
				ownerNode.Scale = ownerScale;
				ownerNode.GlobalPosition = originalPosition;
			}
		}
	}

	private void SpawnAfterimage()
	{
		NCombatRoom? combatRoom = NCombatRoom.Instance;
		if (combatRoom == null || !GodotObject.IsInstanceValid(combatRoom) || _ghostPool.Count == 0)
		{
			return;
		}
		NCreature? creatureNode = combatRoom.GetCreatureNode(Owner.Creature);
		SubViewport? captureViewport = combatRoom.GetNodeOrNull<SubViewport>(CaptureViewportName);
		if (creatureNode == null || captureViewport == null || !GodotObject.IsInstanceValid(creatureNode))
		{
			return;
		}

		GhostAfterimage ghost = _ghostPool[_nextGhostIndex];
		_nextGhostIndex = (_nextGhostIndex + 1) % _ghostPool.Count;
		if (!GodotObject.IsInstanceValid(ghost.Sprite))
		{
			return;
		}

		if (ghost.Tween is { } existingTween && existingTween.IsRunning())
		{
			existingTween.Kill();
		}

		Image snapshot = captureViewport.GetTexture().GetImage();
		ImageTexture texture = ImageTexture.CreateFromImage(snapshot);

		ghost.Sprite.Texture = texture;
		ghost.Sprite.GlobalPosition = creatureNode.Visuals.GlobalPosition - new Vector2(0f, texture.GetSize().Y / 2f);
		ghost.Sprite.GlobalRotation = creatureNode.Visuals.GlobalRotation;
		ghost.Sprite.Scale = creatureNode.Visuals.Scale;
		ghost.Sprite.Visible = true;
		ghost.Sprite.Modulate = Colors.White;
		ghost.IsActive = true;
		ghost.Material.SetShaderParameter("white_blend", 0f);
		ghost.Material.SetShaderParameter("alpha_blend", 1f);

		Tween fadeTween = ghost.Sprite.CreateTween();
		ghost.Tween = fadeTween;
		fadeTween.SetParallel();
		fadeTween.TweenMethod(
			Callable.From<float>(value =>
			{
				if (GodotObject.IsInstanceValid(ghost.Material))
				{
					ghost.Material.SetShaderParameter("alpha_blend", value);
				}
			}),
			1f,
			0f,
			0.35);
		fadeTween.TweenMethod(
			Callable.From<float>(value =>
			{
				if (GodotObject.IsInstanceValid(ghost.Material))
				{
					ghost.Material.SetShaderParameter("white_blend", value);
				}
			}),
			0f,
			1f,
			0.25);
		fadeTween.Finished += () =>
		{
			if (GodotObject.IsInstanceValid(ghost.Sprite))
			{
				ghost.Sprite.Visible = false;
			}
			ghost.IsActive = false;
		};
	}
}
