using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Manages Dogma's Isaac Home living-room / Phase 2 void combat backgrounds
/// and all Phase 1, Phase Transition, and Phase 2 attack VFX presentations.
/// </summary>
internal static class DogmaVfxHelper
{
	private const string HomeBgPath = "res://BindingOfTheSpire/backgrounds/dogma_home_bg.png";
	private const string Phase2BgPath = "res://BindingOfTheSpire/backgrounds/dogma_phase2_bg.png";
	private const string BgHostName = "DogmaCustomBackgroundHost";

	private static readonly Random Rng = new Random();

	private static bool CanRender =>
		!TestMode.IsOn && NCombatRoom.Instance != null && GodotObject.IsInstanceValid(NCombatRoom.Instance);

	// =========================================================================
	// Custom Combat Backgrounds (Phase 1: Isaac's Home -> Phase 2: Void Planks)
	// =========================================================================

	private static Control? GetBgContainer()
	{
		NCombatRoom? room = NCombatRoom.Instance;
		if (room == null || !GodotObject.IsInstanceValid(room))
		{
			return null;
		}
		Control? bgContainer = AccessTools.Property(typeof(NCombatRoom), "BgContainer")?.GetValue(room) as Control;
		if (bgContainer != null && GodotObject.IsInstanceValid(bgContainer))
		{
			return bgContainer;
		}
		if (room.Background != null && GodotObject.IsInstanceValid(room.Background))
		{
			return room.Background;
		}
		return null;
	}

	public static void AttachHomeBackground()
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			Control? bgContainer = GetBgContainer();
			if (room == null || bgContainer == null || !GodotObject.IsInstanceValid(bgContainer))
			{
				return;
			}

			// Hide vanilla background so Isaac's Home living room cleanly replaces it
			if (room.Background != null && GodotObject.IsInstanceValid(room.Background) && room.Background != bgContainer)
			{
				room.Background.Visible = false;
			}
			else
			{
				foreach (Node child in bgContainer.GetChildren())
				{
					if (child.Name == BgHostName)
					{
						continue;
					}
					if (child is CanvasItem ci)
					{
						ci.Visible = false;
					}
				}
			}

			Vector2 viewportSize = room.GetViewportRect().Size;
			if (viewportSize.X < 320f || viewportSize.Y < 200f)
			{
				viewportSize = new Vector2(1920f, 1080f);
			}

			Control? existing = bgContainer.GetNodeOrNull<Control>(BgHostName);
			if (existing != null && GodotObject.IsInstanceValid(existing))
			{
				bgContainer.MoveChild(existing, bgContainer.GetChildCount() - 1);
				existing.GlobalPosition = Vector2.Zero;
				existing.Size = viewportSize;
				return;
			}

			Control host = new Control
			{
				Name = BgHostName,
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			bgContainer.AddChild(host);
			host.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			// Force exact full-viewport coverage regardless of BgContainer's pivot/size (which can be 0x0 or centered!)
			host.GlobalPosition = Vector2.Zero;
			host.Size = viewportSize;

			Texture2D? homeTex = LoadTextureSafe(HomeBgPath);
			Texture2D? phase2Tex = LoadTextureSafe(Phase2BgPath);
			Log.Info($"[IsaacPlugin][Dogma] AttachHomeBackground on '{bgContainer.Name}' vp={viewportSize} bgSize={bgContainer.Size} bgPos={bgContainer.GlobalPosition} (homeTex={homeTex != null}, phase2Tex={phase2Tex != null})");

			if (homeTex != null)
			{
				TextureRect homeRect = new TextureRect
				{
					Name = "HomeBg",
					Texture = homeTex,
					ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
					StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
					MouseFilter = Control.MouseFilterEnum.Ignore,
					Position = Vector2.Zero,
					Size = viewportSize
				};
				homeRect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
				homeRect.Size = viewportSize;
				host.AddChild(homeRect);
			}

			if (phase2Tex != null)
			{
				TextureRect p2Rect = new TextureRect
				{
					Name = "Phase2Bg",
					Texture = phase2Tex,
					ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
					StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
					Modulate = new Color(1f, 1f, 1f, 0f),
					MouseFilter = Control.MouseFilterEnum.Ignore,
					Position = Vector2.Zero,
					Size = viewportSize
				};
				p2Rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
				p2Rect.Size = viewportSize;
				host.AddChild(p2Rect);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin][Dogma] AttachHomeBackground failed: {ex.Message}");
		}
	}

	public static void SwitchToPhase2Background()
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			Control? bgContainer = GetBgContainer();
			Control? host = bgContainer?.GetNodeOrNull<Control>(BgHostName);
			if (host == null || !GodotObject.IsInstanceValid(host))
			{
				return;
			}
			TextureRect? p2Rect = host.GetNodeOrNull<TextureRect>("Phase2Bg");
			if (p2Rect != null && GodotObject.IsInstanceValid(p2Rect))
			{
				Tween tw = host.CreateTween();
				tw.TweenProperty(p2Rect, "modulate:a", 1f, 0.55f).SetEase(Tween.EaseType.Out);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin][Dogma] SwitchToPhase2Background failed: {ex.Message}");
		}
	}

	// =========================================================================
	// Phase 1 VFX: Broadcast Wave, Godhead Tears, Static Beam
	// =========================================================================

	public static void PlayBroadcastWaveVfx(Vector2 origin, IReadOnlyList<Vector2> targetPositions)
	{
		Control? vfxRoot = GetVfxContainer();
		if (vfxRoot == null)
		{
			return;
		}

		Node2D layer = CreateLayer(vfxRoot);
		ShaderMaterial staticMat = DogmaVisualController.CreatePureStaticMaterial(3.0f, 1.25f);

		// 3 expanding concentric static shockwaves from Dogma
		for (int ring = 0; ring < 3; ring++)
		{
			Line2D circle = BuildCircleLine(24f, 40, width: 7f, Colors.White);
			circle.Position = origin;
			circle.Material = staticMat;
			circle.Modulate = new Color(1f, 1f, 1f, 0.9f);
			layer.AddChild(circle);

			float delay = ring * 0.11f;
			Tween tw = layer.CreateTween().SetParallel();
			tw.TweenProperty(circle, "scale", new Vector2(18f, 18f), 0.55f).SetDelay(delay).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
			tw.TweenProperty(circle, "modulate:a", 0f, 0.55f).SetDelay(delay);
		}

		// Flying static interference blocks toward each target
		foreach (Vector2 target in targetPositions)
		{
			for (int i = 0; i < 6; i++)
			{
				float size = 14f + (float)Rng.NextDouble() * 14f;
				Polygon2D block = BuildRectPolygon(size, size * 0.7f, Colors.White);
				block.Material = staticMat;
				block.Position = origin + new Vector2((float)(Rng.NextDouble() * 60 - 30), (float)(Rng.NextDouble() * 60 - 30));
				layer.AddChild(block);

				Vector2 dest = target + new Vector2((float)(Rng.NextDouble() * 80 - 40), (float)(Rng.NextDouble() * 80 - 40));
				float delay = i * 0.045f;
				Tween tw = layer.CreateTween().SetParallel();
				tw.TweenProperty(block, "position", dest, 0.36f).SetDelay(delay).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
				tw.TweenProperty(block, "rotation_degrees", (float)(Rng.NextDouble() * 180 - 90), 0.36f).SetDelay(delay);
				tw.TweenProperty(block, "modulate:a", 0f, 0.15f).SetDelay(delay + 0.32f);
			}
		}

		AutoFree(layer, 0.95f);
	}

	public static void PlayGodheadTearsVfx(Vector2 origin, IReadOnlyList<Vector2> targetPositions)
	{
		Control? vfxRoot = GetVfxContainer();
		if (vfxRoot == null)
		{
			return;
		}

		Node2D layer = CreateLayer(vfxRoot);

		foreach (Vector2 target in targetPositions)
		{
			for (int volley = 0; volley < 3; volley++)
			{
				for (int k = 0; k < 4; k++)
				{
					Node2D orb = new Node2D
					{
						Position = origin + new Vector2(-20f, (float)(Rng.NextDouble() * 50 - 25))
					};
					layer.AddChild(orb);

					// Soft golden Godhead aura
					Polygon2D aura = BuildCirclePolygon(26f, 20, new Color(1.0f, 0.94f, 0.62f, 0.38f));
					aura.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
					orb.AddChild(aura);

					// Bright white core tear
					Polygon2D core = BuildCirclePolygon(11f, 16, new Color(1f, 1f, 1f, 0.98f));
					orb.AddChild(core);

					Vector2 dest = target + new Vector2((float)(Rng.NextDouble() * 50 - 25), (float)(Rng.NextDouble() * 70 - 35));
					float delay = volley * 0.14f + k * 0.03f;
					float dur = 0.30f;

					Tween tw = layer.CreateTween().SetParallel();
					tw.TweenProperty(orb, "position", dest, dur).SetDelay(delay).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
					tw.TweenProperty(aura, "scale", new Vector2(1.9f, 1.9f), 0.16f).SetDelay(delay + dur);
					tw.TweenProperty(orb, "modulate:a", 0f, 0.16f).SetDelay(delay + dur);
				}
			}
		}

		AutoFree(layer, 1.05f);
	}

	public static void PlayStaticBeamVfx(Vector2 origin, IReadOnlyList<Vector2> targetPositions)
	{
		Control? vfxRoot = GetVfxContainer();
		if (vfxRoot == null || targetPositions.Count == 0)
		{
			return;
		}

		Node2D layer = CreateLayer(vfxRoot);
		ShaderMaterial staticMat = DogmaVisualController.CreatePureStaticMaterial(3.5f, 1.35f);

		foreach (Vector2 target in targetPositions)
		{
			Vector2 dir = target - origin;
			if (dir.LengthSquared() < 1f)
			{
				dir = new Vector2(-800f, 0f);
			}
			// Extend beam past target across screen
			Vector2 farEnd = origin + dir.Normalized() * (dir.Length() + 360f);

			// Charge crosshair at origin
			Polygon2D charge = BuildCirclePolygon(34f, 24, new Color(1f, 1f, 1f, 0.85f));
			charge.Position = origin;
			charge.Material = staticMat;
			layer.AddChild(charge);

			// Outer glow beam
			Line2D outerGlow = new Line2D
			{
				Points = new Vector2[] { origin, farEnd },
				Width = 0f,
				DefaultColor = new Color(0.92f, 0.96f, 1.0f, 0.65f),
				Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
				BeginCapMode = Line2D.LineCapMode.Round,
				EndCapMode = Line2D.LineCapMode.Round
			};
			layer.AddChild(outerGlow);

			// Core CRT static beam
			Line2D coreBeam = new Line2D
			{
				Points = new Vector2[] { origin, farEnd },
				Width = 0f,
				DefaultColor = Colors.White,
				Material = staticMat,
				BeginCapMode = Line2D.LineCapMode.Round,
				EndCapMode = Line2D.LineCapMode.Round
			};
			layer.AddChild(coreBeam);

			// Impact flare on target
			Polygon2D impact = BuildCirclePolygon(48f, 24, new Color(1f, 1f, 1f, 0f));
			impact.Position = target;
			impact.Material = staticMat;
			layer.AddChild(impact);

			Tween tw = layer.CreateTween();
			tw.TweenProperty(charge, "scale", new Vector2(1.6f, 1.6f), 0.14f);
			tw.Parallel().TweenProperty(outerGlow, "width", 88f, 0.10f).SetEase(Tween.EaseType.Out);
			tw.Parallel().TweenProperty(coreBeam, "width", 52f, 0.10f).SetEase(Tween.EaseType.Out);
			tw.Parallel().TweenProperty(impact, "color:a", 0.95f, 0.08f);
			tw.TweenInterval(0.32f);
			tw.TweenProperty(outerGlow, "width", 0f, 0.18f);
			tw.Parallel().TweenProperty(coreBeam, "width", 0f, 0.18f);
			tw.Parallel().TweenProperty(charge, "modulate:a", 0f, 0.18f);
			tw.Parallel().TweenProperty(impact, "modulate:a", 0f, 0.18f);
		}

		ShakeScreen(10f, 0.35f);
		AutoFree(layer, 0.95f);
	}

	// =========================================================================
	// Transition VFX: TV Shatter + Living in the Light Golden Pillars
	// =========================================================================

	public static void PlayPhaseTransitionVfx(Vector2 tvOrigin, IReadOnlyList<Vector2> playerPositions)
	{
		Control? vfxRoot = GetVfxContainer();
		if (vfxRoot == null)
		{
			return;
		}

		Node2D layer = CreateLayer(vfxRoot);
		ShaderMaterial staticMat = DogmaVisualController.CreatePureStaticMaterial(3.0f, 1.3f);

		// 24 TV debris / static shards exploding outward
		for (int i = 0; i < 24; i++)
		{
			float size = 8f + (float)Rng.NextDouble() * 14f;
			bool isStaticShard = (i % 2) == 0;
			Polygon2D shard = BuildRectPolygon(size, size * 0.75f, isStaticShard ? Colors.White : new Color(0.18f, 0.18f, 0.20f, 1f));
			if (isStaticShard)
			{
				shard.Material = staticMat;
			}
			shard.Position = tvOrigin + new Vector2((float)(Rng.NextDouble() * 40 - 20), (float)(Rng.NextDouble() * 40 - 20));
			layer.AddChild(shard);

			float angle = (float)(Rng.NextDouble() * Math.PI * 2.0);
			float dist = 120f + (float)Rng.NextDouble() * 260f;
			Vector2 dest = tvOrigin + new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist + 60f);

			Tween tw = layer.CreateTween().SetParallel();
			tw.TweenProperty(shard, "position", dest, 0.72f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
			tw.TweenProperty(shard, "rotation_degrees", (float)(Rng.NextDouble() * 540 - 270), 0.72f);
			tw.TweenProperty(shard, "modulate:a", 0f, 0.28f).SetDelay(0.45f);
		}

		// Brief full-screen white flash
		ColorRect flash = new ColorRect
		{
			Color = new Color(1f, 1f, 1f, 0f),
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		flash.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		vfxRoot.AddChild(flash);
		Tween flashTw = flash.CreateTween();
		flashTw.TweenProperty(flash, "color:a", 0.88f, 0.14f).SetDelay(0.18f);
		flashTw.TweenProperty(flash, "color:a", 0f, 0.55f);
		flashTw.TweenCallback(Callable.From(() =>
		{
			if (GodotObject.IsInstanceValid(flash))
			{
				flash.QueueFree();
			}
		}));

		// Golden "Living in the Light" blessing pillars on every living player
		foreach (Vector2 pos in playerPositions)
		{
			Polygon2D pillar = BuildRectPolygon(130f, 1200f, new Color(1.0f, 0.94f, 0.68f, 0f));
			pillar.Position = new Vector2(pos.X, pos.Y - 380f);
			pillar.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
			layer.AddChild(pillar);

			Tween pTw = layer.CreateTween();
			pTw.TweenProperty(pillar, "color:a", 0.55f, 0.25f).SetDelay(0.28f);
			pTw.TweenProperty(pillar, "scale:x", 1.35f, 0.45f);
			pTw.Parallel().TweenProperty(pillar, "color:a", 0f, 0.55f);
		}

		ShakeScreen(16f, 0.55f);
		AutoFree(layer, 1.45f);
	}

	// =========================================================================
	// Phase 2 VFX: Spin Dash, Feather Barrage, Holy Light Charge/Fire/Interrupt
	// =========================================================================

	public static async Task PlaySpinDashVfxAsync(
		DogmaVisualController? controller,
		Vector2 origin,
		IReadOnlyList<Vector2> targetPositions)
	{
		Control? vfxRoot = GetVfxContainer();
		if (vfxRoot == null || targetPositions.Count == 0)
		{
			return;
		}

		Vector2 target = targetPositions[0];
		Vector2 deltaToTarget = target - origin;
		float invScale = 1f / 2.6f; // Visuals node scale is 2.6

		Node2D layer = CreateLayer(vfxRoot);
		ShaderMaterial staticMat = DogmaVisualController.CreatePureStaticMaterial(3.0f, 1.35f);

		for (int pass = 0; pass < 4; pass++)
		{
			float yJitter = (pass - 1.5f) * 34f;
			Vector2 startPt = origin + new Vector2(0f, yJitter);
			Vector2 endPt = target + new Vector2(-120f, yJitter);

			// High-speed slash streak line across the arena
			Line2D streak = new Line2D
			{
				Points = new Vector2[] { startPt, endPt },
				Width = 28f,
				DefaultColor = new Color(1f, 1f, 1f, 0.85f),
				Material = staticMat,
				BeginCapMode = Line2D.LineCapMode.Round,
				EndCapMode = Line2D.LineCapMode.Round
			};
			layer.AddChild(streak);

			// Spawn 4 circular static afterimage rings along the dash path
			for (int g = 0; g < 4; g++)
			{
				float u = (g + 1) / 5f;
				Polygon2D ghost = BuildCirclePolygon(34f, 20, new Color(1f, 1f, 1f, 0.72f));
				ghost.Position = startPt.Lerp(endPt, u);
				ghost.Material = staticMat;
				layer.AddChild(ghost);

				Tween gTw = layer.CreateTween().SetParallel();
				gTw.TweenProperty(ghost, "scale", new Vector2(1.45f, 0.75f), 0.24f);
				gTw.TweenProperty(ghost, "modulate:a", 0f, 0.24f);
			}

			Tween sTw = layer.CreateTween().SetParallel();
			sTw.TweenProperty(streak, "width", 2f, 0.22f);
			sTw.TweenProperty(streak, "modulate:a", 0f, 0.22f);

			// Actually lunge Dogma visually toward the player and snap back!
			if (controller != null && GodotObject.IsInstanceValid(controller))
			{
				Vector2 lunge = new Vector2(deltaToTarget.X * invScale * 0.72f, yJitter * invScale);
				controller.SetDashOffset(lunge);
				await Task.Delay(70);
				controller.SetDashOffset(Vector2.Zero);
				await Task.Delay(55);
			}
			else
			{
				await Task.Delay(90);
			}
		}

		ShakeScreen(9f, 0.25f);
		AutoFree(layer, 0.65f);
	}

	public static void PlayFeatherBarrageVfx(Vector2 origin, IReadOnlyList<Vector2> targetPositions)
	{
		Control? vfxRoot = GetVfxContainer();
		if (vfxRoot == null)
		{
			return;
		}

		Node2D layer = CreateLayer(vfxRoot);
		Vector2[] featherShape = new Vector2[]
		{
			new Vector2(22f, 0f),
			new Vector2(4f, -6f),
			new Vector2(-20f, -2f),
			new Vector2(-14f, 0f),
			new Vector2(-20f, 2f),
			new Vector2(4f, 6f)
		};

		foreach (Vector2 target in targetPositions)
		{
			for (int i = 0; i < 14; i++)
			{
				Polygon2D feather = new Polygon2D
				{
					Polygon = featherShape,
					Color = new Color(0.98f, 0.99f, 1.0f, 0.96f),
					Position = origin + new Vector2((float)(Rng.NextDouble() * 50 - 25), (float)(Rng.NextDouble() * 140 - 70))
				};
				layer.AddChild(feather);

				Vector2 dest = target + new Vector2((float)(Rng.NextDouble() * 70 - 35), (float)(Rng.NextDouble() * 110 - 55));
				feather.Rotation = (dest - feather.Position).Angle();

				float delay = i * 0.025f;
				float dur = 0.28f;
				Tween tw = layer.CreateTween().SetParallel();
				tw.TweenProperty(feather, "position", dest, dur).SetDelay(delay).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
				tw.TweenProperty(feather, "modulate:a", 0f, 0.14f).SetDelay(delay + dur - 0.05f);
			}
		}

		AutoFree(layer, 0.85f);
	}

	public static void PlayHolyChargeVfx(Vector2 origin)
	{
		Control? vfxRoot = GetVfxContainer();
		if (vfxRoot == null)
		{
			return;
		}

		Node2D layer = CreateLayer(vfxRoot);
		CanvasItemMaterial addMat = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

		// Contracting golden/white halo rings around Dogma
		for (int i = 0; i < 3; i++)
		{
			Line2D halo = BuildCircleLine(180f, 44, width: 6f, new Color(1.0f, 0.95f, 0.72f, 0.85f));
			halo.Position = origin;
			halo.Material = addMat;
			layer.AddChild(halo);

			float delay = i * 0.12f;
			Tween tw = layer.CreateTween().SetParallel();
			tw.TweenProperty(halo, "scale", new Vector2(0.28f, 0.28f), 0.48f).SetDelay(delay).SetEase(Tween.EaseType.In);
			tw.TweenProperty(halo, "modulate:a", 0f, 0.16f).SetDelay(delay + 0.36f);
		}

		AutoFree(layer, 0.9f);
	}

	public static void PlayHolyLightBeamVfx(IReadOnlyList<Vector2> targetPositions)
	{
		Control? vfxRoot = GetVfxContainer();
		if (vfxRoot == null)
		{
			return;
		}

		Node2D layer = CreateLayer(vfxRoot);
		CanvasItemMaterial addMat = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

		foreach (Vector2 target in targetPositions)
		{
			// Outer golden column
			Polygon2D outer = BuildRectPolygon(190f, 1500f, new Color(1.0f, 0.94f, 0.65f, 0.72f));
			outer.Position = new Vector2(target.X, target.Y - 350f);
			outer.Scale = new Vector2(0.15f, 1f);
			outer.Material = addMat;
			layer.AddChild(outer);

			// Pure blazing white core column
			Polygon2D core = BuildRectPolygon(92f, 1500f, new Color(1f, 1f, 1f, 0.98f));
			core.Position = new Vector2(target.X, target.Y - 350f);
			core.Scale = new Vector2(0.1f, 1f);
			core.Material = addMat;
			layer.AddChild(core);

			// Ground shockwave ring
			Line2D groundRing = BuildCircleLine(24f, 36, width: 10f, new Color(1f, 0.98f, 0.85f, 0.95f));
			groundRing.Position = target + new Vector2(0f, 40f);
			groundRing.Material = addMat;
			layer.AddChild(groundRing);

			Tween tw = layer.CreateTween();
			tw.TweenProperty(outer, "scale:x", 1.25f, 0.10f).SetEase(Tween.EaseType.Out);
			tw.Parallel().TweenProperty(core, "scale:x", 1.15f, 0.10f).SetEase(Tween.EaseType.Out);
			tw.Parallel().TweenProperty(groundRing, "scale", new Vector2(9f, 3.2f), 0.38f).SetEase(Tween.EaseType.Out);
			tw.Parallel().TweenProperty(groundRing, "modulate:a", 0f, 0.38f);
			tw.TweenInterval(0.28f);
			tw.TweenProperty(outer, "scale:x", 0f, 0.24f);
			tw.Parallel().TweenProperty(core, "scale:x", 0f, 0.24f);
		}

		ShakeScreen(18f, 0.45f);
		AutoFree(layer, 1.0f);
	}

	public static void PlayHolyInterruptVfx(Vector2 origin)
	{
		Control? vfxRoot = GetVfxContainer();
		if (vfxRoot == null)
		{
			return;
		}

		Node2D layer = CreateLayer(vfxRoot);
		CanvasItemMaterial addMat = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

		for (int i = 0; i < 16; i++)
		{
			float angle = (float)(i * (Math.PI * 2.0 / 16.0));
			Polygon2D shard = BuildRectPolygon(16f, 6f, new Color(0.75f, 0.95f, 1.0f, 0.95f));
			shard.Position = origin;
			shard.Rotation = angle;
			shard.Material = addMat;
			layer.AddChild(shard);

			Vector2 dest = origin + new Vector2(Mathf.Cos(angle) * 210f, Mathf.Sin(angle) * 210f);
			Tween tw = layer.CreateTween().SetParallel();
			tw.TweenProperty(shard, "position", dest, 0.38f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
			tw.TweenProperty(shard, "modulate:a", 0f, 0.38f);
		}

		ShakeScreen(12f, 0.25f);
		AutoFree(layer, 0.6f);
	}

	// =========================================================================
	// Helpers
	// =========================================================================

	public static List<Vector2> GetCreaturePositions(IEnumerable<Creature> creatures)
	{
		List<Vector2> result = new List<Vector2>();
		if (!CanRender)
		{
			return result;
		}
		foreach (Creature c in creatures)
		{
			if (c == null || !c.IsAlive)
			{
				continue;
			}
			NCreature? node = NCombatRoom.Instance?.GetCreatureNode(c);
			if (node != null && GodotObject.IsInstanceValid(node))
			{
				Marker2D? center = node.Visuals?.GetNodeOrNull<Marker2D>("%CenterPos");
				result.Add(center != null ? center.GlobalPosition : node.GlobalPosition + new Vector2(0f, -120f));
			}
		}
		return result;
	}

	private static Control? GetVfxContainer()
	{
		if (!CanRender)
		{
			return null;
		}
		Control? container = NCombatRoom.Instance?.CombatVfxContainer;
		return container != null && GodotObject.IsInstanceValid(container) ? container : null;
	}

	private static Node2D CreateLayer(Control parent)
	{
		Node2D layer = new Node2D { ZIndex = 40 };
		parent.AddChild(layer);
		return layer;
	}

	private static void AutoFree(Node node, float delaySeconds)
	{
		Tween tw = node.CreateTween();
		tw.TweenInterval(delaySeconds);
		tw.TweenCallback(Callable.From(() =>
		{
			if (GodotObject.IsInstanceValid(node))
			{
				node.QueueFree();
			}
		}));
	}

	private static void ShakeScreen(float strength, float duration)
	{
		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			if (room == null || !GodotObject.IsInstanceValid(room))
			{
				return;
			}
			Vector2 original = room.Position;
			Tween tw = room.CreateTween();
			int steps = Math.Max(4, (int)(duration / 0.035f));
			for (int i = 0; i < steps; i++)
			{
				float decay = 1f - (float)i / steps;
				Vector2 jitter = new Vector2(
					((float)Rng.NextDouble() * 2f - 1f) * strength * decay,
					((float)Rng.NextDouble() * 2f - 1f) * strength * 0.7f * decay);
				tw.TweenProperty(room, "position", original + jitter, 0.035f);
			}
			tw.TweenProperty(room, "position", original, 0.04f);
		}
		catch
		{
			// Non-critical screen shake
		}
	}

	private static Texture2D? LoadTextureSafe(string resPath)
	{
		try
		{
			if (ResourceLoader.Exists(resPath))
			{
				return ResourceLoader.Load<Texture2D>(resPath, null, ResourceLoader.CacheMode.Reuse);
			}
		}
		catch
		{
		}
		return null;
	}

	private static Polygon2D BuildRectPolygon(float w, float h, Color color)
	{
		float hw = w * 0.5f;
		float hh = h * 0.5f;
		return new Polygon2D
		{
			Polygon = new Vector2[]
			{
				new Vector2(-hw, -hh), new Vector2(hw, -hh),
				new Vector2(hw, hh), new Vector2(-hw, hh)
			},
			Color = color
		};
	}

	private static Polygon2D BuildCirclePolygon(float radius, int segments, Color color)
	{
		Vector2[] pts = new Vector2[segments];
		for (int i = 0; i < segments; i++)
		{
			float a = (float)(i * Math.PI * 2.0 / segments);
			pts[i] = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
		}
		return new Polygon2D { Polygon = pts, Color = color };
	}

	private static Line2D BuildCircleLine(float radius, int segments, float width, Color color)
	{
		Vector2[] pts = new Vector2[segments + 1];
		for (int i = 0; i <= segments; i++)
		{
			float a = (float)(i * Math.PI * 2.0 / segments);
			pts[i] = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
		}
		return new Line2D
		{
			Points = pts,
			Width = width,
			DefaultColor = color,
			Closed = true
		};
	}
}
