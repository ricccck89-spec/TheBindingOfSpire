using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.Utils;

/// <summary>
/// Shared Repentance Brimstone blood-laser renderer matching BrimstoneCard's exact visual language:
/// 4-frame tiled boiling laser body segments (vfx_brimstone_laser.png, rotated -Pi/2),
/// 4-frame origin cap / central blood orb burst (vfx_brimstone_ball.png),
/// 4-frame impact splashes at enemies and beam ends (vfx_brimstone_impact.png),
/// blood droplet spray (CpuParticles2D), official brimstone_fire1..3.wav SFX,
/// and 7-step taper &amp; fade-out.
/// </summary>
public static class BrimstoneLaserVfx
{
	public static readonly Color BloodRed = new(0.96f, 0.06f, 0.06f, 1.0f);

	private static readonly string[] FireWavs =
	[
		"brimstone_fire1.wav",
		"brimstone_fire2.wav",
		"brimstone_fire3.wav"
	];

	public static readonly Rect2[] LaserBodyFrames =
	[
		new(0, 0, 32, 64),
		new(32, 0, 32, 64),
		new(64, 0, 32, 64),
		new(96, 0, 32, 64)
	];

	public static readonly Rect2[] LaserCapFrames =
	[
		new(128, 0, 32, 32),
		new(160, 0, 32, 32),
		new(128, 32, 32, 32),
		new(160, 32, 32, 32)
	];

	public static readonly Rect2[] ImpactFrames =
	[
		new(0, 16, 64, 48),
		new(64, 16, 64, 48),
		new(0, 80, 64, 48),
		new(64, 80, 64, 48)
	];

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

	public readonly record struct BeamRaySpec(
		Vector2 Origin,
		float Angle,
		float Length,
		bool ShowCap,
		bool ShowEndImpact,
		bool ShowSpray);

	private readonly record struct BeamVisualState(
		Node2D BeamRoot,
		List<Sprite2D> BodySegments,
		Sprite2D? CapSprite,
		Sprite2D? EndImpact,
		List<Sprite2D> EnemyImpacts,
		CpuParticles2D? Spray);

	private static bool CanPlay()
	{
		return !TestMode.IsOn && !NonInteractiveMode.IsActive && NCombatRoom.Instance != null;
	}

	/// <summary>
	/// Fires 4-way cardinal cross Brimstone laser beams from the bomb blast center, matching BrimstoneCard's laser style.
	/// Awaits through the peak impact window (~180ms) while letting the beam hold and 7-step taper finish cleanly.
	/// </summary>
	public static async Task PlayCrossBombLasersAsync(
		Creature? centerEnemy,
		IReadOnlyList<Creature> enemies,
		bool isMega = false)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0)
		{
			return;
		}
		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			Control? container = room?.CombatVfxContainer;
			if (room == null || container == null || !GodotObject.IsInstanceValid(container))
			{
				return;
			}

			List<Vector2> enemyPositions = [];
			Vector2 sumPos = Vector2.Zero;
			foreach (Creature e in enemies)
			{
				if (!e.IsAlive) continue;
				NCreature? node = room.GetCreatureNode(e);
				if (node != null && GodotObject.IsInstanceValid(node))
				{
					Vector2 pos = node.VfxSpawnPosition;
					enemyPositions.Add(pos);
					sumPos += pos;
				}
			}

			Vector2 center;
			if (centerEnemy != null)
			{
				NCreature? anchorNode = room.GetCreatureNode(centerEnemy);
				center = (anchorNode != null && GodotObject.IsInstanceValid(anchorNode))
					? anchorNode.VfxSpawnPosition
					: (enemyPositions.Count > 0 ? sumPos / enemyPositions.Count : new Vector2(1280f, 520f));
			}
			else
			{
				center = enemyPositions.Count > 0 ? sumPos / enemyPositions.Count : new Vector2(1280f, 520f);
			}

			Vector2 vp = container.GetViewportRect().Size;
			float margin = 45f;
			float rightLen = Math.Max(280f, vp.X - margin - center.X);
			float leftLen = Math.Max(280f, center.X - margin);
			float downLen = Math.Max(220f, vp.Y - margin - center.Y);
			float upLen = Math.Max(220f, center.Y - margin);

			BeamRaySpec[] rays =
			[
				new(center, 0f, rightLen, ShowCap: false, ShowEndImpact: true, ShowSpray: true),
				new(center, Mathf.Pi, leftLen, ShowCap: false, ShowEndImpact: true, ShowSpray: true),
				new(center, Mathf.Pi * 0.5f, downLen, ShowCap: false, ShowEndImpact: true, ShowSpray: true),
				new(center, -Mathf.Pi * 0.5f, upLen, ShowCap: false, ShowEndImpact: true, ShowSpray: true)
			];

			float pixelScale = isMega ? 3.45f : 2.85f;
			Task fullAnim = PlayMultiRayBrimstoneAsync(
				room,
				container,
				rays,
				enemyPositions,
				enemies,
				pixelScale: pixelScale,
				holdMs: 280,
				tint: Colors.White,
				particleColor: BloodRed,
				showCenterOrb: true,
				centerOrbPos: center,
				playSfx: true,
				sfxVolume: 0.74f,
				shake: true);

			// Wait for the beam to peak before applying damage, while the taper finishes smoothly in the background
			await Task.Delay(175);
			_ = fullAnim;
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] BrimstoneLaserVfx.PlayCrossBombLasersAsync failed: {ex.Message}");
		}
	}

	/// <summary>
	/// Fires a single horizontal/aimed Repentance Brimstone laser from an origin (e.g. Lil Brimstone / Lil Abaddon familiar)
	/// piercing through one or all enemies, matching BrimstoneCard's laser beam style.
	/// </summary>
	public static void FireBeamFromOrigin(
		Vector2 origin,
		IReadOnlyList<Creature> enemies,
		float pixelScale = 2.35f,
		int holdMs = 240,
		Color? tint = null,
		bool playSfx = true,
		float sfxVolume = 0.62f,
		bool extendToViewport = true,
		bool shake = false)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0)
		{
			return;
		}
		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			Control? container = room?.CombatVfxContainer;
			if (room == null || container == null || !GodotObject.IsInstanceValid(container))
			{
				return;
			}

			List<Vector2> enemyPositions = [];
			float totalY = 0f;
			float farthestX = origin.X + 420f;
			Vector2 fallbackTarget = origin + new Vector2(680f, 0f);
			foreach (Creature e in enemies)
			{
				if (!e.IsAlive) continue;
				NCreature? node = room.GetCreatureNode(e);
				if (node != null && GodotObject.IsInstanceValid(node))
				{
					Vector2 pos = node.VfxSpawnPosition;
					enemyPositions.Add(pos);
					totalY += pos.Y;
					if (pos.X > farthestX) farthestX = pos.X;
					fallbackTarget = pos;
				}
			}

			Vector2 vp = container.GetViewportRect().Size;
			Vector2 targetPoint;
			if (extendToViewport && enemyPositions.Count > 0)
			{
				float avgY = totalY / enemyPositions.Count;
				float endX = Math.Min(Math.Max(farthestX + 120f, origin.X + 760f), vp.X - 50f);
				targetPoint = new Vector2(endX, avgY);
			}
			else
			{
				targetPoint = fallbackTarget;
			}

			Vector2 delta = targetPoint - origin;
			float length = Math.Max(180f, delta.Length());
			float angle = delta.Angle();

			Color beamTint = tint ?? Colors.White;
			Color sprayColor = tint.HasValue
				? new Color(Mathf.Clamp(tint.Value.R, 0.1f, 1f), Mathf.Clamp(tint.Value.G, 0.05f, 1f), Mathf.Clamp(tint.Value.B, 0.05f, 1f), 1f)
				: BloodRed;

			BeamRaySpec[] rays =
			[
				new(origin, angle, length, ShowCap: true, ShowEndImpact: true, ShowSpray: true)
			];

			_ = PlayMultiRayBrimstoneAsync(
				room,
				container,
				rays,
				enemyPositions,
				enemies,
				pixelScale: pixelScale,
				holdMs: holdMs,
				tint: beamTint,
				particleColor: sprayColor,
				showCenterOrb: false,
				centerOrbPos: origin,
				playSfx: playSfx,
				sfxVolume: sfxVolume,
				shake: shake);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] BrimstoneLaserVfx.FireBeamFromOrigin failed: {ex.Message}");
		}
	}

	private static async Task PlayMultiRayBrimstoneAsync(
		NCombatRoom room,
		Control container,
		BeamRaySpec[] rays,
		List<Vector2> enemyPositions,
		IReadOnlyList<Creature> enemies,
		float pixelScale,
		int holdMs,
		Color tint,
		Color particleColor,
		bool showCenterOrb,
		Vector2 centerOrbPos,
		bool playSfx,
		float sfxVolume,
		bool shake)
	{
		Texture2D? laserTexture = EmbeddedAssetHelper.LoadTexture("vfx_brimstone_laser.png");
		Texture2D? impactTexture = EmbeddedAssetHelper.LoadTexture("vfx_brimstone_impact.png");
		Texture2D? ballTexture = EmbeddedAssetHelper.LoadTexture("vfx_brimstone_ball.png");
		if (laserTexture == null)
		{
			return;
		}

		if (playSfx)
		{
			RelicPresentationHelper.PlayEmbeddedSfxVariant(FireWavs, sfxVolume, 1.0f, 55);
		}

		SceneTree? tree = container.GetTree();
		Node2D? groupRoot = null;
		Action? updateAction = null;

		try
		{
			groupRoot = new Node2D
			{
				Name = "IsaacRepentanceBrimstoneBeamGroup",
				ZIndex = 136,
				Modulate = tint
			};
			container.AddChild(groupRoot);

			float segmentStep = 64f * pixelScale - 2f;
			List<BeamVisualState> beamStates = new(rays.Length);

			for (int rayIndex = 0; rayIndex < rays.Length; rayIndex++)
			{
				BeamRaySpec ray = rays[rayIndex];
				Vector2 dir = Vector2.Right.Rotated(ray.Angle);

				Node2D beamRoot = new()
				{
					Name = $"BrimstoneRay_{rayIndex}",
					Position = ray.Origin,
					Rotation = ray.Angle
				};
				groupRoot.AddChild(beamRoot);

				// Tiled 4-frame boiling beam body segments (exact BrimstoneCard geometry)
				List<Sprite2D> bodySegments = [];
				int segCount = Math.Max(1, (int)Math.Ceiling(ray.Length / segmentStep));
				for (int segIdx = 0; segIdx < segCount; segIdx++)
				{
					float segCenterX = (segIdx + 0.5f) * segmentStep;
					float remaining = ray.Length - segIdx * segmentStep;
					float scaleY = pixelScale;
					if (remaining < segmentStep)
					{
						scaleY = Math.Max(0.2f, remaining / 64f);
						segCenterX = segIdx * segmentStep + remaining * 0.5f;
					}

					Sprite2D seg = CreatePixelSprite(
						laserTexture,
						LaserBodyFrames[(segIdx + rayIndex) % 4],
						new Vector2(segCenterX, 0f),
						-Mathf.Pi * 0.5f,
						new Vector2(pixelScale, scaleY));
					beamRoot.AddChild(seg);
					bodySegments.Add(seg);
				}

				Sprite2D? capSprite = null;
				if (ray.ShowCap)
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
				if (ray.ShowEndImpact && impactTexture != null)
				{
					endImpact = CreatePixelSprite(
						impactTexture,
						ImpactFrames[0],
						new Vector2(ray.Length + 10f, 0f),
						-Mathf.Pi * 0.5f,
						Vector2.One * (pixelScale * 1.12f));
					beamRoot.AddChild(endImpact);
				}

				List<Sprite2D> enemyImpacts = [];
				if (impactTexture != null)
				{
					foreach (Vector2 enemyPos in enemyPositions)
					{
						Vector2 rel = enemyPos - ray.Origin;
						float along = rel.Dot(dir);
						float perp = (rel - dir * along).Length();
						if (along >= 28f && along <= ray.Length && perp <= 135f)
						{
							Sprite2D hit = CreatePixelSprite(
								impactTexture,
								ImpactFrames[EmbeddedAssetHelper.NextVisualInt(4)],
								new Vector2(Mathf.Clamp(along, 44f, Math.Max(44f, ray.Length - 24f)), 0f),
								-Mathf.Pi * 0.5f,
								Vector2.One * (pixelScale * 0.85f));
							beamRoot.AddChild(hit);
							enemyImpacts.Add(hit);
						}
					}
				}

				CpuParticles2D? spray = null;
				if (ray.ShowSpray)
				{
					spray = new CpuParticles2D
					{
						Position = new Vector2(ray.Length, 0f),
						Amount = rays.Length > 1 ? 16 : 30,
						Lifetime = 0.30,
						Direction = new Vector2(-0.4f, 0f),
						Spread = 155f,
						Gravity = new Vector2(0f, 360f),
						InitialVelocityMin = 180f,
						InitialVelocityMax = 520f,
						ScaleAmountMin = 4f,
						ScaleAmountMax = 9f,
						Color = particleColor,
						Emitting = true
					};
					beamRoot.AddChild(spray);
				}

				beamStates.Add(new BeamVisualState(beamRoot, bodySegments, capSprite, endImpact, enemyImpacts, spray));
			}

			// Optional central boiling blood orb & burst ring for 4-way cross junction
			Sprite2D? centerOrb = null;
			Sprite2D? centerBurst = null;
			if (showCenterOrb && ballTexture != null)
			{
				centerOrb = CreatePixelSprite(
					ballTexture,
					BallIdleFrames[0],
					centerOrbPos,
					0f,
					Vector2.One * (pixelScale * 0.62f));
				centerOrb.ZIndex = 2;
				groupRoot.AddChild(centerOrb);

				centerBurst = CreatePixelSprite(
					ballTexture,
					BallDisappearFrames[0],
					centerOrbPos,
					0f,
					Vector2.One * (pixelScale * 0.78f));
				centerBurst.ZIndex = 3;
				groupRoot.AddChild(centerBurst);
			}

			int animFrame = 0;
			int burstStep = 0;
			float animAccum = 0f;
			float thicknessMultiplier = 1.15f;

			void StepSprites(bool force)
			{
				if (groupRoot == null || !GodotObject.IsInstanceValid(groupRoot))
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

				for (int i = 0; i < beamStates.Count; i++)
				{
					BeamVisualState state = beamStates[i];
					for (int s = 0; s < state.BodySegments.Count; s++)
					{
						Sprite2D seg = state.BodySegments[s];
						seg.RegionRect = LaserBodyFrames[(animFrame + s + i) % 4];
						seg.Scale = new Vector2(currentThickness, seg.Scale.Y);
					}

					if (state.CapSprite != null)
					{
						state.CapSprite.RegionRect = LaserCapFrames[(animFrame + i) % 4];
						state.CapSprite.Scale = new Vector2(currentThickness, pixelScale);
					}

					if (state.EndImpact != null)
					{
						state.EndImpact.RegionRect = ImpactFrames[(animFrame + i) % 4];
						state.EndImpact.Scale = Vector2.One * (currentThickness * 1.12f);
					}

					for (int h = 0; h < state.EnemyImpacts.Count; h++)
					{
						Sprite2D hit = state.EnemyImpacts[h];
						hit.RegionRect = ImpactFrames[(animFrame + h + i + 1) % 4];
						hit.Scale = Vector2.One * (currentThickness * 0.85f);
					}
				}

				if (centerOrb != null && GodotObject.IsInstanceValid(centerOrb))
				{
					centerOrb.RegionRect = BallIdleFrames[animFrame % 4];
					centerOrb.Scale = Vector2.One * (currentThickness * 0.62f);
				}

				if (centerBurst != null && GodotObject.IsInstanceValid(centerBurst))
				{
					if (burstStep < BallDisappearFrames.Length)
					{
						centerBurst.RegionRect = BallDisappearFrames[burstStep];
						centerBurst.Scale = Vector2.One * (pixelScale * 0.72f + burstStep * 0.30f);
						burstStep++;
					}
					else
					{
						centerBurst.Visible = false;
					}
				}
			}

			StepSprites(force: true);
			if (tree != null)
			{
				updateAction = () => StepSprites(force: false);
				tree.ProcessFrame += updateAction;
			}

			if (shake)
			{
				try { NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short); } catch { }
			}
			foreach (Creature e in enemies)
			{
				if (e.IsAlive)
				{
					try { room.PlaySplashVfx(e, particleColor); } catch { }
				}
			}

			await Task.Delay(holdMs);

			foreach (BeamVisualState state in beamStates)
			{
				if (state.Spray != null && GodotObject.IsInstanceValid(state.Spray))
				{
					state.Spray.Emitting = false;
				}
			}

			// 7-step taper & fade-out matching BrimstoneCard
			for (int step = 0; step < 7; step++)
			{
				thicknessMultiplier = Math.Max(0.04f, 1.0f - (step + 1) / 7f);
				StepSprites(force: true);
				if (groupRoot != null && GodotObject.IsInstanceValid(groupRoot))
				{
					groupRoot.Modulate = new Color(tint.R, tint.G, tint.B, tint.A * Math.Max(0.05f, thicknessMultiplier * 1.15f));
				}
				await Task.Delay(24);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] BrimstoneLaserVfx.PlayMultiRayBrimstoneAsync failed: {ex.Message}");
		}
		finally
		{
			if (tree != null && updateAction != null)
			{
				try { tree.ProcessFrame -= updateAction; } catch { }
			}
			if (groupRoot != null && GodotObject.IsInstanceValid(groupRoot))
			{
				groupRoot.QueueFree();
			}
		}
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
}
