using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Cards;

public class BrimstoneCard : CardModel
{
	private readonly record struct BeamVisualState(
		Node2D BeamRoot,
		Sprite2D? BurstRing,
		List<Sprite2D> BodySegments,
		Sprite2D? CapSprite,
		Sprite2D? EndImpact,
		List<Sprite2D> EnemyImpacts,
		CpuParticles2D Spray);

	private static readonly Color BloodRed = new(0.96f, 0.06f, 0.06f, 1.0f);

	private static readonly string[] FireWavs =
	[
		"brimstone_fire1.wav",
		"brimstone_fire2.wav",
		"brimstone_fire3.wav"
	];

	private static readonly Rect2[] LaserBodyFrames =
	[
		new(0, 0, 32, 64),
		new(32, 0, 32, 64),
		new(64, 0, 32, 64),
		new(96, 0, 32, 64)
	];

	private static readonly Rect2[] LaserCapFrames =
	[
		new(128, 0, 32, 32),
		new(160, 0, 32, 32),
		new(128, 32, 32, 32),
		new(160, 32, 32, 32)
	];

	private static readonly Rect2[] ImpactFrames =
	[
		new(0, 16, 64, 48),
		new(64, 16, 64, 48),
		new(0, 80, 64, 48),
		new(64, 80, 64, 48)
	];

	private static readonly Rect2 SwirlVortexRect = new(0, 128, 128, 128);

	private static readonly Rect2[] BallIdleFrames =
	[
		new(0, 0, 80, 80),
		new(80, 0, 80, 80),
		new(160, 0, 80, 80),
		new(240, 0, 80, 80)
	];

	private static readonly Rect2[] BallDisappearFrames =
	[
		new(0, 80, 80, 80),
		new(80, 80, 80, 80),
		new(160, 80, 80, 80),
		new(240, 80, 80, 80)
	];

	public int bonusBaseDamage;

	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		CardKeyword.Exhaust,
		CardKeyword.Ethereal
	];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/brimstone.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(3m, ValueProp.Move),
		new RepeatVar(9)
	];

	public BrimstoneCard()
		: base(2, CardType.Attack, CardRarity.Ancient, TargetType.AllEnemies)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int preShotCount = MultiShotHelper.GetShotCount(Owner);
		if (await IsaacWeaponSynergyResolver.TryResolveSynergyAsync(
			Owner,
			this,
			cardPlay,
			choiceContext,
			IsaacWeaponTag.Brimstone,
			cardPlay.Target,
			preShotCount))
		{
			return;
		}

		Creature ownerCreature = Owner.Creature;
		ICombatState? combatState = CombatState ?? ownerCreature.CombatState;
		List<Creature> aliveEnemies = combatState?.Enemies.Where(enemy => enemy.IsAlive).ToList() ?? [];

		NCombatRoom? room = NCombatRoom.Instance;
		Control? container = room?.CombatVfxContainer;

		if (room == null || container == null || !GodotObject.IsInstanceValid(container) || aliveEnemies.Count == 0)
		{
			await CreatureCmd.TriggerAnim(ownerCreature, "Cast", Owner.Character.CastAnimDelay);
			await ExecuteDamageAsync(choiceContext, cardPlay);
			return;
		}

		Texture2D? laserTexture = EmbeddedAssetHelper.LoadTexture("vfx_brimstone_laser.png");
		Texture2D? impactTexture = EmbeddedAssetHelper.LoadTexture("vfx_brimstone_impact.png");
		Texture2D? ballTexture = EmbeddedAssetHelper.LoadTexture("vfx_brimstone_ball.png");
		Texture2D? swirlTexture = EmbeddedAssetHelper.LoadTexture("vfx_brimstone_swirl.png");

		Vector2 origin = GetEmitterPosition(room, ownerCreature);
		Vector2 viewportSize = container.GetViewportRect().Size;

		List<Vector2> enemyPositions = [];
		float totalEnemyY = 0f;
		float farthestEnemyX = origin.X + 820f;
		foreach (Creature enemy in aliveEnemies)
		{
			NCreature? enemyNode = room.GetCreatureNode(enemy);
			if (enemyNode != null && GodotObject.IsInstanceValid(enemyNode))
			{
				Vector2 enemyPos = enemyNode.VfxSpawnPosition;
				enemyPositions.Add(enemyPos);
				totalEnemyY += enemyPos.Y;
				if (enemyPos.X > farthestEnemyX)
				{
					farthestEnemyX = enemyPos.X;
				}
			}
		}

		float targetY = origin.Y;
		if (enemyPositions.Count > 0)
		{
			float avgEnemyY = totalEnemyY / enemyPositions.Count;
			origin.Y = Mathf.Lerp(origin.Y, avgEnemyY, 0.40f);
			targetY = avgEnemyY;
		}

		float beamEndX = Math.Min(Math.Max(farthestEnemyX + 120f, origin.X + 900f), viewportSize.X - 55f);
		Vector2 beamStart = origin;
		Vector2 beamEnd = new(beamEndX, targetY);
		Vector2 beamDelta = beamEnd - beamStart;
		float beamLength = Math.Max(200f, beamDelta.Length());
		float beamAngle = beamDelta.Angle();

		SceneTree? tree = container.GetTree();

		// Stage 1: Brief blood-orb charge + spinning blood vortex
		await PlayChargePhaseAsync(ownerCreature, container, tree, beamStart, swirlTexture, ballTexture);

		// Stage 2: Fire Repentance 4-frame boiling blood laser(s) with multi-shot spread & SFX
		EmbeddedAssetHelper.PlayEmbeddedWav(
			FireWavs[EmbeddedAssetHelper.NextVisualInt(FireWavs.Length)],
			linearVolume: 0.72f);

		int shotCount = MultiShotHelper.GetShotCount(Owner);
		float[] spreadDegrees = MultiShotHelper.GetSpreadAnglesDegrees(shotCount, maxSpreadDeg: 14f);
		float beamWidthScale = shotCount switch
		{
			<= 1 => 1.0f,
			3 => 0.82f,
			4 => 0.74f,
			_ => 0.68f
		};

		Node2D? laserGroupRoot = null;
		Action? laserUpdate = null;
		try
		{
			laserGroupRoot = new Node2D
			{
				Name = "IsaacRepentanceBrimstoneLaserGroup",
				Position = beamStart,
				ZIndex = 135
			};
			container.AddChild(laserGroupRoot);

			float pixelScale = 3.5f * beamWidthScale;
			float segmentStep = 64f * pixelScale - 2f;
			float effectiveBeamLength = shotCount > 1 ? Math.Max(beamLength, 1180f) : beamLength;

			List<BeamVisualState> beamStates = BuildBeamStates(
				laserGroupRoot,
				beamStart,
				beamAngle,
				spreadDegrees,
				shotCount,
				pixelScale,
				segmentStep,
				effectiveBeamLength,
				enemyPositions,
				laserTexture,
				impactTexture,
				ballTexture);

			int animFrame = 0;
			int burstStep = 0;
			float animAccum = 0f;
			float thicknessMultiplier = 1.18f;

			void StepSprites(bool force)
			{
				if (laserGroupRoot == null || !GodotObject.IsInstanceValid(laserGroupRoot))
				{
					return;
				}
				animAccum += 0.016f;
				if (!force && animAccum < 0.048f)
				{
					return;
				}
				animAccum = 0f;
				animFrame++;

				float jitter = 0.94f + EmbeddedAssetHelper.NextVisualInt(100) / 100f * 0.12f;
				float currentThickness = pixelScale * thicknessMultiplier * jitter;

				for (int beamIndex = 0; beamIndex < beamStates.Count; beamIndex++)
				{
					BeamVisualState state = beamStates[beamIndex];
					for (int segIndex = 0; segIndex < state.BodySegments.Count; segIndex++)
					{
						Sprite2D segment = state.BodySegments[segIndex];
						segment.RegionRect = LaserBodyFrames[(animFrame + segIndex + beamIndex) % 4];
						segment.Scale = new Vector2(currentThickness, segment.Scale.Y);
					}

					if (state.CapSprite != null)
					{
						state.CapSprite.RegionRect = LaserCapFrames[(animFrame + beamIndex) % 4];
						state.CapSprite.Scale = new Vector2(currentThickness, pixelScale);
					}

					if (state.EndImpact != null)
					{
						state.EndImpact.RegionRect = ImpactFrames[(animFrame + beamIndex) % 4];
						state.EndImpact.Scale = Vector2.One * (currentThickness * 1.18f);
					}

					for (int impactIndex = 0; impactIndex < state.EnemyImpacts.Count; impactIndex++)
					{
						Sprite2D enemyImpact = state.EnemyImpacts[impactIndex];
						enemyImpact.RegionRect = ImpactFrames[(animFrame + impactIndex + beamIndex + 1) % 4];
						enemyImpact.Scale = Vector2.One * (currentThickness * 0.85f);
					}

					if (state.BurstRing != null && GodotObject.IsInstanceValid(state.BurstRing))
					{
						if (burstStep < BallDisappearFrames.Length)
						{
							state.BurstRing.RegionRect = BallDisappearFrames[burstStep];
							state.BurstRing.Scale = Vector2.One * (2.4f + burstStep * 0.35f);
							burstStep++;
						}
						else
						{
							state.BurstRing.Visible = false;
						}
					}
				}
			}

			StepSprites(force: true);
			if (tree != null)
			{
				laserUpdate = () => StepSprites(force: false);
				tree.ProcessFrame += laserUpdate;
			}

			try { NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal); } catch { }
			foreach (Creature enemy in aliveEnemies)
			{
				try { room.PlaySplashVfx(enemy, BloodRed); } catch { }
			}

			await ExecuteDamageAsync(choiceContext, cardPlay);

			// Stage 3: Synchronized beam taper & fade-out
			foreach (BeamVisualState state in beamStates)
			{
				state.Spray.Emitting = false;
			}

			for (int step = 0; step < 7; step++)
			{
				thicknessMultiplier = Math.Max(0.04f, 1.0f - (step + 1) / 7f);
				StepSprites(force: true);
				if (laserGroupRoot != null && GodotObject.IsInstanceValid(laserGroupRoot))
				{
					laserGroupRoot.Modulate = new Color(1f, 1f, 1f, Math.Max(0.05f, thicknessMultiplier * 1.15f));
				}
				await Task.Delay(26);
			}
		}
		finally
		{
			if (tree != null && laserUpdate != null)
			{
				try { tree.ProcessFrame -= laserUpdate; } catch { }
			}
			if (laserGroupRoot != null && GodotObject.IsInstanceValid(laserGroupRoot))
			{
				laserGroupRoot.QueueFree();
			}
		}
	}

	private async Task PlayChargePhaseAsync(
		Creature ownerCreature,
		Control container,
		SceneTree? tree,
		Vector2 start,
		Texture2D? swirlTexture,
		Texture2D? ballTexture)
	{
		Node2D? chargeRoot = null;
		Action? chargeUpdate = null;
		try
		{
			chargeRoot = new Node2D
			{
				Name = "IsaacRepentanceBrimstoneCharge",
				Position = start,
				ZIndex = 130
			};

			Sprite2D? vortex = null;
			Sprite2D? ball = null;
			if (swirlTexture != null)
			{
				vortex = CreatePixelSprite(swirlTexture, SwirlVortexRect, Vector2.Zero, 0f, Vector2.One * 1.45f);
				vortex.Modulate = new Color(1f, 1f, 1f, 0.78f);
				chargeRoot.AddChild(vortex);
			}
			if (ballTexture != null)
			{
				ball = CreatePixelSprite(ballTexture, BallIdleFrames[0], Vector2.Zero, 0f, Vector2.One * 1.9f);
				chargeRoot.AddChild(ball);
			}
			container.AddChild(chargeRoot);

			int chargeFrame = 0;
			float chargeAccum = 0f;
			if (tree != null)
			{
				chargeUpdate = () =>
				{
					if (chargeRoot == null || !GodotObject.IsInstanceValid(chargeRoot))
					{
						return;
					}
					chargeAccum += 0.016f;
					if (vortex != null)
					{
						vortex.Rotation -= 0.14f;
					}
					if (chargeAccum >= 0.045f)
					{
						chargeAccum = 0f;
						chargeFrame = (chargeFrame + 1) % 4;
						if (ball != null)
						{
							ball.RegionRect = BallIdleFrames[chargeFrame];
						}
					}
				};
				tree.ProcessFrame += chargeUpdate;
			}

			await CreatureCmd.TriggerAnim(ownerCreature, "Cast", Math.Min(Owner.Character.CastAnimDelay, 0.22f));
		}
		finally
		{
			if (tree != null && chargeUpdate != null)
			{
				try { tree.ProcessFrame -= chargeUpdate; } catch { }
			}
			if (chargeRoot != null && GodotObject.IsInstanceValid(chargeRoot))
			{
				chargeRoot.QueueFree();
			}
		}
	}

	private static List<BeamVisualState> BuildBeamStates(
		Node2D laserGroupRoot,
		Vector2 beamStart,
		float baseAngle,
		float[] spreadDegrees,
		int shotCount,
		float pixelScale,
		float segmentStep,
		float effectiveBeamLength,
		List<Vector2> enemyPositions,
		Texture2D? laserTexture,
		Texture2D? impactTexture,
		Texture2D? ballTexture)
	{
		List<BeamVisualState> beamStates = new(spreadDegrees.Length);

		for (int beamIndex = 0; beamIndex < spreadDegrees.Length; beamIndex++)
		{
			float beamRotation = baseAngle + Mathf.DegToRad(spreadDegrees[beamIndex]);
			Vector2 beamDirection = Vector2.Right.Rotated(beamRotation);

			Node2D beamRoot = new()
			{
				Name = $"IsaacRepentanceBrimstoneLaser_{beamIndex}",
				Position = Vector2.Zero,
				Rotation = beamRotation
			};
			laserGroupRoot.AddChild(beamRoot);

			Sprite2D? burstRing = null;
			if (ballTexture != null && beamIndex == 0)
			{
				burstRing = CreatePixelSprite(ballTexture, BallDisappearFrames[0], Vector2.Zero, 0f, Vector2.One * 2.4f);
				beamRoot.AddChild(burstRing);
			}

			List<Sprite2D> bodySegments = [];
			if (laserTexture != null)
			{
				int segmentCount = Math.Max(1, (int)Math.Ceiling(effectiveBeamLength / segmentStep));
				for (int segIndex = 0; segIndex < segmentCount; segIndex++)
				{
					float segmentCenterX = (segIndex + 0.5f) * segmentStep;
					float remainingLength = effectiveBeamLength - segIndex * segmentStep;
					float scaleY = pixelScale;
					if (remainingLength < segmentStep)
					{
						scaleY = Math.Max(0.2f, remainingLength / 64f);
						segmentCenterX = segIndex * segmentStep + remainingLength * 0.5f;
					}

					Sprite2D segment = CreatePixelSprite(
						laserTexture,
						LaserBodyFrames[(segIndex + beamIndex) % 4],
						new Vector2(segmentCenterX, 0f),
						-Mathf.Pi * 0.5f,
						new Vector2(pixelScale, scaleY));
					beamRoot.AddChild(segment);
					bodySegments.Add(segment);
				}
			}

			Sprite2D? capSprite = null;
			if (laserTexture != null)
			{
				capSprite = CreatePixelSprite(
					laserTexture,
					LaserCapFrames[0],
					new Vector2(-(16f * pixelScale) + 2f, 0f),
					-Mathf.Pi * 0.5f,
					Vector2.One * pixelScale);
				beamRoot.AddChild(capSprite);
			}

			Sprite2D? endImpact = null;
			if (impactTexture != null)
			{
				endImpact = CreatePixelSprite(
					impactTexture,
					ImpactFrames[0],
					new Vector2(effectiveBeamLength + 14f, 0f),
					-Mathf.Pi * 0.5f,
					Vector2.One * (pixelScale * 1.18f));
				beamRoot.AddChild(endImpact);
			}

			List<Sprite2D> enemyImpacts = [];
			if (impactTexture != null)
			{
				foreach (Vector2 enemyPos in enemyPositions)
				{
					Vector2 relativePos = enemyPos - beamStart;
					float distanceAlong = relativePos.Dot(beamDirection);
					float perpendicularDistance = (relativePos - beamDirection * distanceAlong).Length();
					if (distanceAlong >= 40f && distanceAlong <= effectiveBeamLength && (shotCount == 1 || perpendicularDistance <= 145f))
					{
						Sprite2D hitSplash = CreatePixelSprite(
							impactTexture,
							ImpactFrames[EmbeddedAssetHelper.NextVisualInt(4)],
							new Vector2(Mathf.Clamp(distanceAlong, 60f, effectiveBeamLength - 30f), 0f),
							-Mathf.Pi * 0.5f,
							Vector2.One * (pixelScale * 0.85f));
						beamRoot.AddChild(hitSplash);
						enemyImpacts.Add(hitSplash);
					}
				}
			}

			CpuParticles2D spray = new()
			{
				Position = new Vector2(effectiveBeamLength, 0f),
				Amount = shotCount > 1 ? 22 : 42,
				Lifetime = 0.36,
				Direction = new Vector2(-0.4f, 0f),
				Spread = 155f,
				Gravity = new Vector2(0f, 380f),
				InitialVelocityMin = 220f,
				InitialVelocityMax = 620f,
				ScaleAmountMin = 5f,
				ScaleAmountMax = 11f,
				Color = BloodRed,
				Emitting = true
			};
			beamRoot.AddChild(spray);

			beamStates.Add(new BeamVisualState(beamRoot, burstRing, bodySegments, capSprite, endImpact, enemyImpacts, spray));
		}

		return beamStates;
	}

	private async Task ExecuteDamageAsync(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await DamageCmd.Attack(DynamicVars.Damage.BaseValue + bonusBaseDamage)
			.WithHitCount(DynamicVars.Repeat.IntValue)
			.WithNoAttackerAnim()
			.FromCard(this, cardPlay)
			.TargetingAllOpponents(Owner.Creature.CombatState)
			.Execute(choiceContext);
	}

	private static Vector2 GetEmitterPosition(NCombatRoom room, Creature ownerCreature)
	{
		NCreature? creatureNode = room.GetCreatureNode(ownerCreature);
		return creatureNode != null && GodotObject.IsInstanceValid(creatureNode)
			? creatureNode.VfxSpawnPosition + new Vector2(145f, -32f)
			: new Vector2(560f, 510f);
	}

	private static Sprite2D CreatePixelSprite(Texture2D texture, Rect2 region, Vector2 position, float rotation, Vector2 scale)
	{
		return new Sprite2D
		{
			Texture = texture,
			RegionEnabled = true,
			RegionRect = region,
			Centered = true,
			Position = position,
			Rotation = rotation,
			Scale = scale,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Repeat.UpgradeValueBy(4m);
	}
}
