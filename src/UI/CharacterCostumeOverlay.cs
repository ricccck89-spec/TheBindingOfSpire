using System;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Patches;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Suits;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Non-invasive character costume overlay layer anchored to NCreatureVisuals (using Bounds / VfxSpawnPosition)
/// without modifying Spine skeletons or materials. Pre-structured with independent slots (Head / Aura)
/// for future expansion into a full multi-costume appearance system.
/// </summary>
internal static class CharacterCostumeOverlay
{
	private const string OverlayRootName = "IsaacCostumeOverlayRoot";
	private const string DamoclesOverlayName = "DamoclesSwordOverlay";

	// n005_guppy.anm2 HeadDown: XCrop=0, YCrop=16, Width=32, Height=48
	private static readonly Rect2 GuppyHeadRect = new Rect2(0, 16, 32, 48);

	// n032_transformation_bookworm.anm2 HeadLeft (mirrored to face right): XCrop=192, YCrop=0, Width=32, Height=32
	private static readonly Rect2 BookWormHeadRect = new Rect2(192, 0, 32, 32);

	// 058_book of shadows.anm2 WalkDown: 6 frames 64x64 across 384x64
	private static readonly Rect2[] BookOfShadowsFrames = new Rect2[]
	{
		new Rect2(0, 0, 64, 64),
		new Rect2(64, 0, 64, 64),
		new Rect2(128, 0, 64, 64),
		new Rect2(192, 0, 64, 64),
		new Rect2(256, 0, 64, 64),
		new Rect2(320, 0, 64, 64)
	};

	// 003.202_damocles.anm2 (128x128 spritesheet)
	private static readonly Rect2 DamoclesIdleRect = new Rect2(0, 0, 32, 32);
	private static readonly Rect2 DamoclesThreadRect = new Rect2(0, 96, 31, 32);
	private static readonly Rect2 DamoclesFallHitRect = new Rect2(96, 64, 32, 32);

	private static readonly Rect2[] DamoclesSpinFrames = new Rect2[]
	{
		new Rect2(32, 0, 32, 32),
		new Rect2(64, 0, 32, 32),
		new Rect2(96, 0, 32, 32),
		new Rect2(0, 32, 32, 32),
		new Rect2(32, 32, 32, 32)
	};

	private static readonly Rect2[] DamoclesGlintFrames = new Rect2[]
	{
		new Rect2(64, 32, 32, 32),
		new Rect2(96, 32, 32, 32),
		new Rect2(0, 64, 32, 32),
		new Rect2(32, 64, 32, 32),
		new Rect2(64, 64, 32, 32)
	};

	public static void ScheduleApplyToVisuals(Player? player, NCreatureVisuals? visuals)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || player == null || visuals == null || !GodotObject.IsInstanceValid(visuals))
		{
			return;
		}
		Callable.From(() =>
		{
			if (GodotObject.IsInstanceValid(visuals))
			{
				ApplyToVisuals(player, visuals);
			}
		}).CallDeferred();
	}

	public static void RefreshPlayerVisuals(Player? player, bool immediateDamoclesSpin = false)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || player == null)
		{
			return;
		}
		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			NCreature? cNode = room?.GetCreatureNode(player.Creature);
			if (cNode != null && GodotObject.IsInstanceValid(cNode) && cNode.Visuals != null && GodotObject.IsInstanceValid(cNode.Visuals))
			{
				ApplyToVisuals(player, cNode.Visuals, immediateDamoclesSpin);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] RefreshPlayerVisuals failed: {ex.Message}");
		}
	}

	public static void ApplyToVisuals(Player? player, NCreatureVisuals? visuals, bool immediateDamoclesSpin = false)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || player == null || visuals == null || !GodotObject.IsInstanceValid(visuals))
		{
			return;
		}
		try
		{
			Node2D? root = visuals.GetNodeOrNull<Node2D>(OverlayRootName);
			if (root == null || !GodotObject.IsInstanceValid(root))
			{
				root = new Node2D
				{
					Name = OverlayRootName,
					ZIndex = 0
				};
				visuals.AddChild(root);
			}
			else
			{
				root.ZIndex = 0;
			}

			// Always hide familiar/costume overlays when map is open or combat has ended
			if (!root.HasMeta("isaac_vis_guard"))
			{
				root.SetMeta("isaac_vis_guard", true);
				SceneTree? guardTree = root.GetTree();
				if (guardTree != null)
				{
					Node2D capturedRoot = root;
					bool visSubscribed = true;
					Action? visTick = null;
					void UnsubscribeVis()
					{
						if (!visSubscribed || visTick == null)
						{
							return;
						}
						visSubscribed = false;
						try { guardTree.ProcessFrame -= visTick; } catch { }
					}
					visTick = () =>
					{
						if (!GodotObject.IsInstanceValid(capturedRoot) || !capturedRoot.IsInsideTree())
						{
							UnsubscribeVis();
							return;
						}
						bool inCombat = CombatManager.Instance?.IsInProgress == true;
						bool mapOpen = NMapScreen.Instance?.IsOpen == true;
						capturedRoot.Visible = inCombat && !mapOpen;
					};
					guardTree.ProcessFrame += visTick;
					capturedRoot.TreeExiting += UnsubscribeVis;
				}
			}

			foreach (Node child in root.GetChildren())
			{
				root.RemoveChild(child);
				child.QueueFree();
			}

			bool hasGuppy = TransformationTracker.IsActive(FelineTransformation.ID, player);
			bool hasBookWorm = TransformationTracker.IsActive(CodexTransformation.ID, player);
			bool hasSeraphimSuit = TransformationTracker.IsActive(SeraphimSuit.ID, player);
			bool hasLeviathanSuit = TransformationTracker.IsActive(LeviathanSuit.ID, player);
			bool hasShadowsShield = player.Relics != null
				&& player.Relics.Any((RelicModel r) => r is BookOfShadows bos && bos.Status == RelicStatus.Active);
			Damocles? damocles = player.Relics?.OfType<Damocles>().FirstOrDefault((Damocles d) => !d.IsUsedUp);
			bool hasHolyMantle = player.Relics != null
				&& player.Relics.Any((RelicModel r) => r is HolyMantle hm && hm.DisplayAmount > 0);
			bool hasWhoreRage = player.Relics != null
				&& player.Relics.Any((RelicModel r) => r is WhoreOfBabylon wob && wob.Status == RelicStatus.Active);
			bool hasAngelWings = hasSeraphimSuit || (player.Relics != null && player.Relics.Any((RelicModel r) => r is DeadDove || r is Revelation));
			bool hasDevilWings = hasLeviathanSuit || (player.Relics != null && player.Relics.Any((RelicModel r) => r is SpiritOfTheNight || r is LordOfThePit || r is Abaddon));
			bool hasCenser = player.Relics != null && player.Relics.Any((RelicModel r) => r is Censer);
			bool hasCircleProt = player.Relics != null && player.Relics.Any((RelicModel r) => r is CircleOfProtection);
			bool hasTrinityShield = player.Relics != null && player.Relics.Any((RelicModel r) => r is TrinityShield);
			bool hasSaturnus = player.Relics != null && player.Relics.Any((RelicModel r) => r is Saturnus);
			bool hasPluto = player.Relics != null && player.Relics.Any((RelicModel r) => r is Pluto);

			// Pluto shrink (saved once in metadata so repeated refreshes never compound)
			if (!visuals.HasMeta("isaac_orig_scale"))
			{
				visuals.SetMeta("isaac_orig_scale", visuals.Scale);
			}
			Vector2 origScale = visuals.GetMeta("isaac_orig_scale").AsVector2();
			visuals.Scale = hasPluto ? origScale * 0.72f : origScale;

			Vector2 headAnchor = ComputeHeadAnchor(visuals);
			Vector2 bodyAnchor = ComputeBodyAnchor(visuals);

			// Wings (behind character body)
			if (hasAngelWings)
			{
				AddWingSlot(root, bodyAnchor + new Vector2(0f, -14f), AudioClipIds.VFX_COSTUME_ANGEL_WINGS, new Rect2(0, 0, 64, 48), "AngelWingsOverlay", zIndex: -5, scale: 3.1f, tint: new Color(1f, 0.99f, 0.94f, 0.92f));
			}
			else if (hasDevilWings)
			{
				AddWingSlot(root, bodyAnchor + new Vector2(0f, -14f), AudioClipIds.VFX_COSTUME_DEVIL_WINGS, new Rect2(0, 0, 64, 48), "DevilWingsOverlay", zIndex: -5, scale: 3.1f, tint: new Color(0.95f, 0.85f, 0.92f, 0.92f));
			}

			// TransformationSet / costume head overlays
			if (hasGuppy && hasBookWorm)
			{
				AddGuppyHeadSlot(root, headAnchor + new Vector2(-52f, -18f), scale: 2.35f);
				AddBookWormHeadSlot(root, headAnchor + new Vector2(56f, -18f), scale: 2.9f);
			}
			else if (hasGuppy)
			{
				AddGuppyHeadSlot(root, headAnchor + new Vector2(0f, -16f), scale: 2.5f);
			}
			else if (hasBookWorm)
			{
				AddBookWormHeadSlot(root, headAnchor + new Vector2(4f, -12f), scale: 3.0f);
			}

			if (hasWhoreRage)
			{
				AddBobbingSpriteSlot(root, headAnchor + new Vector2(0f, -6f), AudioClipIds.VFX_COSTUME_WHORE_OF_BABYLON, new Rect2(0, 0, 32, 32), "WhoreRageOverlay", scale: 2.7f, zIndex: 19, tint: new Color(1f, 0.55f, 0.55f, 0.88f), bobAmp: 3f, period: 0.55);
			}

			// Defensive auras & shields
			if (hasShadowsShield)
			{
				AddBookOfShadowsAuraSlot(root, bodyAnchor);
			}
			if (hasHolyMantle)
			{
				AddHolyMantleAuraSlot(root, bodyAnchor);
			}
			if (hasCircleProt)
			{
				AddRotatingAuraSlot(root, bodyAnchor, AudioClipIds.VFX_ISAAC_CENSER_HALO, "CircleProtectionAura", scale: 1.45f, tint: new Color(1f, 0.92f, 0.60f, 0.24f), zIndex: -3, spinSec: 8.0);
			}
			if (hasSaturnus)
			{
				AddRotatingAuraSlot(root, bodyAnchor + new Vector2(0f, -10f), AudioClipIds.VFX_ISAAC_SATURNUS_HALO, "SaturnusHaloOverlay", scale: 2.15f, tint: new Color(0.86f, 0.94f, 1.0f, 0.72f), zIndex: 12, spinSec: 5.5);
			}
			if (hasTrinityShield)
			{
				AddBobbingSpriteSlot(root, bodyAnchor + new Vector2(88f, -6f), AudioClipIds.VFX_COSTUME_TRINITY_SHIELD, new Rect2(0, 0, 32, 32), "TrinityShieldOverlay", scale: 2.6f, zIndex: 23, tint: new Color(0.9f, 0.96f, 1f, 0.88f), bobAmp: 4f, period: 1.1);
			}

			// Ordered familiar positioning faithful to The Binding of Isaac:
			// 1. Twisted Pair: symmetric left & right beside the player
			// 2. Trailing followers: queued behind the player (left side, horizontal line)
			// 3. Orbitals: smoothly orbiting around the player's body center
			// 4. Succubus: roaming & bouncing across the combat arena with a damaging/buffing aura
			if (player.Relics != null)
			{
				if (player.Relics.Any((RelicModel r) => r is TwistedPair && !SirenCharmTracker.IsCharmed(r)))
				{
					AddBobbingSpriteSlot(root, bodyAnchor + new Vector2(-108f, -18f), AudioClipIds.VFX_FAMILIAR_TWISTED_1, new Rect2(64, 0, 32, 32), "TwistedPairL", scale: 2.35f, zIndex: 18, bobAmp: 4f, period: 0.72);
					AddBobbingSpriteSlot(root, bodyAnchor + new Vector2(108f, -18f), AudioClipIds.VFX_FAMILIAR_TWISTED_1, new Rect2(64, 32, 32, 32), "TwistedPairR", scale: 2.35f, zIndex: 18, bobAmp: 4f, period: 0.78);
				}

				// Compact arc trailing formation behind player (strictly inside viewport, never flying off-screen!)
				int trailIdx = 0;
				Vector2 NextTrailSlot()
				{
					int col = trailIdx % 3;
					int row = trailIdx / 3;
					// Keep nicely clustered behind & slightly above the player within [-125, -285] x [-12, -165]
					float x = -132f - col * 76f - (row % 2) * 28f;
					float y = -28f - row * 68f - (col % 2) * 14f;
					trailIdx++;
					return bodyAnchor + new Vector2(x, y);
				}

				var seenTrail = new System.Collections.Generic.HashSet<string>();
				foreach (RelicModel r in player.Relics)
				{
					if (SirenCharmTracker.IsCharmed(r))
					{
						continue;
					}
					switch (r)
					{
						case Incubus when seenTrail.Add("IncubusFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_FAMILIAR_INCUBUS, new Rect2(0, 0, 32, 32), "IncubusFamiliar", scale: 2.75f, zIndex: 18, bobAmp: 6f, period: 0.86);
							break;
						case Seraphim when seenTrail.Add("SeraphimFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_FAMILIAR_SERAPHIM, new Rect2(0, 0, 32, 32), "SeraphimFamiliar", scale: 2.75f, zIndex: 18, bobAmp: 7f, period: 0.84);
							break;
						case DarkBum when seenTrail.Add("DarkBumFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_FAMILIAR_DARK_BUM, new Rect2(0, 0, 32, 32), "DarkBumFamiliar", scale: 2.65f, zIndex: 18, bobAmp: 5f, period: 0.94);
							break;
						case UrnOfSouls when seenTrail.Add("UrnOfSoulsFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_ISAAC_URN_OF_SOULS, new Rect2(0, 0, 32, 32), "UrnOfSoulsFamiliar", scale: 2.60f, zIndex: 18, bobAmp: 5f, period: 0.90);
							break;
						case BrotherBobby when seenTrail.Add("BrotherBobbyFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_FAMILIAR_BROTHER_BOBBY, new Rect2(0, 0, 32, 32), "BrotherBobbyFamiliar", scale: 2.70f, zIndex: 18, bobAmp: 6f, period: 0.85);
							break;
						case SisterMaggy when seenTrail.Add("SisterMaggyFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_FAMILIAR_SISTER_MAGGY, new Rect2(0, 0, 32, 32), "SisterMaggyFamiliar", scale: 2.70f, zIndex: 18, bobAmp: 6f, period: 0.87);
							break;
						case RoboBaby when seenTrail.Add("RoboBabyFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_FAMILIAR_ROBO_BABY, new Rect2(0, 0, 32, 32), "RoboBabyFamiliar", scale: 2.70f, zIndex: 18, bobAmp: 6f, period: 0.82);
							break;
						case LittleGish when seenTrail.Add("LittleGishFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_FAMILIAR_LITTLE_GISH, new Rect2(0, 0, 32, 32), "LittleGishFamiliar", scale: 2.70f, zIndex: 18, bobAmp: 5f, period: 0.88);
							break;
						case LittleSteven when seenTrail.Add("LittleStevenFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_FAMILIAR_LITTLE_STEVEN, new Rect2(0, 0, 32, 32), "LittleStevenFamiliar", scale: 2.70f, zIndex: 18, bobAmp: 6f, period: 0.84);
							break;
						case DemonBaby when seenTrail.Add("DemonBabyFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_FAMILIAR_DEMON_BABY, new Rect2(0, 0, 32, 32), "DemonBabyFamiliar", scale: 2.70f, zIndex: 18, bobAmp: 6f, period: 0.80);
							break;
						case GhostBaby when seenTrail.Add("GhostBabyFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_FAMILIAR_GHOST_BABY, new Rect2(0, 0, 32, 32), "GhostBabyFamiliar", scale: 2.70f, zIndex: 18, tint: new Color(1f, 1f, 1f, 0.84f), bobAmp: 7f, period: 0.92);
							break;
						case RainbowBaby when seenTrail.Add("RainbowBabyFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_FAMILIAR_RAINBOW_BABY, new Rect2(0, 0, 32, 32), "RainbowBabyFamiliar", scale: 2.70f, zIndex: 18, bobAmp: 6f, period: 0.86);
							break;
						case LilBrimstone when seenTrail.Add("LilBrimstoneFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_FAMILIAR_LIL_BRIMSTONE, new Rect2(0, 0, 32, 32), "LilBrimstoneFamiliar", scale: 2.75f, zIndex: 18, bobAmp: 6f, period: 0.84);
							break;
						case DryBaby when seenTrail.Add("DryBabyFamiliar"):
							AddBobbingSpriteSlot(root, NextTrailSlot(), AudioClipIds.VFX_FAMILIAR_DRY_BABY, new Rect2(0, 0, 32, 32), "DryBabyFamiliar", scale: 2.75f, zIndex: 18, bobAmp: 6f, period: 0.94);
							break;
						case FamiliarShooterRelic fsr when !fsr.UsesOrbitalSlot && seenTrail.Add(fsr.FamiliarNodeName):
							AddBobbingSpriteSlot(root, NextTrailSlot(), fsr.EmbeddedTextureFile, new Rect2(0, 0, 32, 32), fsr.FamiliarNodeName, scale: 2.55f, zIndex: 18, bobAmp: 6f, period: 0.86);
							break;
					}
				}

				// Orbitals revolving around player body center (ALL defensive tanking familiars orbit cleanly with zero HP bar clutter!)
				var orbitals = new System.Collections.Generic.List<(string Name, string Tex, float Scale, bool WithHalo, Color? HaloTint)>();
				var seenOrb = new System.Collections.Generic.HashSet<string>();
				foreach (RelicModel r in player.Relics)
				{
					if (SirenCharmTracker.IsCharmed(r))
					{
						continue;
					}
					if (r is GuardianAngel && seenOrb.Add("GuardianAngelFamiliar"))
						orbitals.Add(("GuardianAngelFamiliar", AudioClipIds.VFX_FAMILIAR_GUARDIAN_ANGEL, 2.70f, false, null));
					else if (r is SwornProtector && seenOrb.Add("SwornProtectorFamiliar"))
						orbitals.Add(("SwornProtectorFamiliar", AudioClipIds.VFX_FAMILIAR_SWORN_PROTECTOR, 2.70f, false, null));
					else if (r is SacrificialDagger && seenOrb.Add("SacDaggerFamiliar"))
						orbitals.Add(("SacDaggerFamiliar", AudioClipIds.VFX_FAMILIAR_SACRIFICIAL_DAGGER, 2.70f, false, null));
					else if (r is Censer && seenOrb.Add("CenserFamiliar"))
						orbitals.Add(("CenserFamiliar", AudioClipIds.VFX_FAMILIAR_CENSER, 2.55f, true, new Color(1f, 0.92f, 0.55f, 0.22f)));
					else if (r is FamiliarTankRelic ftr && seenOrb.Add(ftr.GetType().Name + "Orb"))
						orbitals.Add((ftr.GetType().Name + "Orb", ftr.EmbeddedTextureFile, 2.55f, false, null));
					else if (r is FamiliarShooterRelic fsrOrb && fsrOrb.UsesOrbitalSlot && seenOrb.Add(fsrOrb.FamiliarNodeName))
						orbitals.Add((fsrOrb.FamiliarNodeName, fsrOrb.EmbeddedTextureFile, 2.55f, false, null));
				}
				for (int i = 0; i < orbitals.Count; i++)
				{
					var o = orbitals[i];
					float startAngle = Mathf.Tau * i / Math.Max(1, orbitals.Count);
					AddOrbitingFamiliarSlot(root, bodyAnchor, o.Tex, new Rect2(0, 0, 32, 32), o.Name, o.Scale, startAngle, rx: 128f, ry: 52f, speed: 1.35f, withHalo: o.WithHalo, haloTint: o.HaloTint);
				}

				// Succubus: independent arena-roaming familiar that bounces off screen edges
				if (player.Relics.Any((RelicModel r) => r is Succubus && !SirenCharmTracker.IsCharmed(r)))
				{
					EnsureSuccubusRoamer(player);
				}
				else
				{
					RemoveSuccubusRoamer();
				}
			}

			if (damocles != null)
			{
				AddDamoclesSwordSlot(
					root,
					headAnchor + new Vector2(0f, -132f),
					damocles.IsTriggered,
					damocles.DieNextTime,
					immediateDamoclesSpin);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] ApplyToVisuals failed: {ex.Message}");
		}
	}

	private static Vector2 ComputeHeadAnchor(NCreatureVisuals visuals)
	{
		if (visuals.Bounds != null && GodotObject.IsInstanceValid(visuals.Bounds) && visuals.Bounds.Size.Y > 10f)
		{
			return visuals.Bounds.Position + new Vector2(visuals.Bounds.Size.X * 0.5f, visuals.Bounds.Size.Y * 0.08f);
		}
		if (visuals.VfxSpawnPosition != null && GodotObject.IsInstanceValid(visuals.VfxSpawnPosition))
		{
			return visuals.VfxSpawnPosition.Position + new Vector2(0f, -125f);
		}
		return new Vector2(0f, -180f);
	}

	private static Vector2 ComputeBodyAnchor(NCreatureVisuals visuals)
	{
		if (visuals.VfxSpawnPosition != null && GodotObject.IsInstanceValid(visuals.VfxSpawnPosition))
		{
			return visuals.VfxSpawnPosition.Position;
		}
		if (visuals.Bounds != null && GodotObject.IsInstanceValid(visuals.Bounds) && visuals.Bounds.Size.Y > 10f)
		{
			return visuals.Bounds.Position + visuals.Bounds.Size * 0.5f;
		}
		return new Vector2(0f, -90f);
	}

	private static void AddGuppyHeadSlot(Node2D root, Vector2 pos, float scale = 2.5f)
	{
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_COSTUME_GUPPY_HEAD);
		if (tex == null)
		{
			return;
		}
		Sprite2D sprite = new Sprite2D
		{
			Name = "GuppyHeadOverlay",
			Texture = tex,
			RegionEnabled = true,
			RegionRect = GuppyHeadRect,
			Centered = true,
			Position = pos,
			Scale = Vector2.One * scale,
			ZIndex = 20,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		root.AddChild(sprite);

		Tween bob = sprite.CreateTween();
		bob.SetLoops();
		bob.TweenProperty(sprite, "position:y", pos.Y - 4f, 0.75).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		bob.TweenProperty(sprite, "position:y", pos.Y + 4f, 0.75).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
	}

	private static void AddBookWormHeadSlot(Node2D root, Vector2 pos, float scale = 3.0f)
	{
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_COSTUME_BOOKWORM);
		if (tex == null)
		{
			return;
		}
		Sprite2D sprite = new Sprite2D
		{
			Name = "BookWormHeadOverlay",
			Texture = tex,
			RegionEnabled = true,
			RegionRect = BookWormHeadRect,
			Centered = true,
			FlipH = true,
			Position = pos,
			Scale = Vector2.One * scale,
			ZIndex = 21,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		root.AddChild(sprite);

		Tween bob = sprite.CreateTween();
		bob.SetLoops();
		bob.TweenProperty(sprite, "position:y", pos.Y - 3f, 0.85).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		bob.TweenProperty(sprite, "position:y", pos.Y + 3f, 0.85).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
	}

	private static void AddWingSlot(Node2D root, Vector2 pos, string texFile, Rect2 region, string name, int zIndex, float scale, Color tint)
	{
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(texFile);
		if (tex == null)
		{
			return;
		}
		Sprite2D wing = new Sprite2D
		{
			Name = name,
			Texture = tex,
			RegionEnabled = true,
			RegionRect = region,
			Centered = true,
			Position = pos,
			Scale = Vector2.One * scale,
			Modulate = tint,
			ZIndex = zIndex,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		root.AddChild(wing);

		Tween flap = wing.CreateTween();
		flap.SetLoops();
		flap.TweenProperty(wing, "scale", new Vector2(scale * 1.05f, scale * 0.94f), 0.42).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		flap.TweenProperty(wing, "scale", new Vector2(scale * 0.97f, scale * 1.04f), 0.42).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
	}

	private static void AddHolyMantleAuraSlot(Node2D root, Vector2 pos)
	{
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_COSTUME_HOLY_MANTLE_GLOW)
			?? EmbeddedAssetHelper.LoadTexture("vfx_holy_mantle_shield.png");
		if (tex == null)
		{
			return;
		}
		Sprite2D mantle = new Sprite2D
		{
			Name = "HolyMantleAuraOverlay",
			Texture = tex,
			Centered = true,
			Position = pos,
			Scale = Vector2.One * 3.8f,
			Modulate = new Color(0.76f, 0.94f, 1.0f, 0.42f),
			ZIndex = 21,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		root.AddChild(mantle);

		Tween pulse = mantle.CreateTween();
		pulse.SetLoops();
		pulse.TweenProperty(mantle, "modulate:a", 0.56f, 0.90).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		pulse.TweenProperty(mantle, "modulate:a", 0.28f, 0.90).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
	}

	private static void AddRotatingAuraSlot(Node2D root, Vector2 pos, string texFile, string name, float scale, Color tint, int zIndex, double spinSec)
	{
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(texFile);
		if (tex == null)
		{
			return;
		}
		Sprite2D aura = new Sprite2D
		{
			Name = name,
			Texture = tex,
			Centered = true,
			Position = pos,
			Scale = Vector2.One * scale,
			Modulate = tint,
			ZIndex = zIndex,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		root.AddChild(aura);

		Tween spin = aura.CreateTween();
		spin.SetLoops();
		spin.TweenProperty(aura, "rotation", Mathf.Tau, spinSec).From(0f);
	}

	private static void AddBobbingSpriteSlot(Node2D root, Vector2 pos, string texFile, Rect2 region, string name, float scale = 2.2f, int zIndex = 18, Color? tint = null, float bobAmp = 5f, double period = 0.85)
	{
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(texFile);
		if (tex == null)
		{
			return;
		}

		Sprite2D sprite = new Sprite2D
		{
			Name = name,
			Centered = true,
			Position = pos,
			Modulate = tint ?? Colors.White,
			ZIndex = zIndex,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};

		if (texFile.StartsWith("vfx_familiar_", StringComparison.OrdinalIgnoreCase)
			|| texFile.Equals(AudioClipIds.VFX_ISAAC_URN_OF_SOULS, StringComparison.OrdinalIgnoreCase))
		{
			root.AddChild(sprite);
			float sizeMult = Math.Clamp(scale / 2.55f, 0.82f, 1.15f);
			FamiliarSpriteCatalog.ApplyToSprite(sprite, tex, texFile, sizeMult, region);
		}
		else
		{
			bool useRegion = tex.GetWidth() >= region.End.X && tex.GetHeight() >= region.End.Y;
			sprite.Texture = tex;
			sprite.RegionEnabled = useRegion;
			sprite.RegionRect = useRegion ? region : new Rect2(0, 0, tex.GetWidth(), tex.GetHeight());
			sprite.Scale = Vector2.One * scale;
			root.AddChild(sprite);
		}

		Tween bob = sprite.CreateTween();
		bob.SetLoops();
		bob.TweenProperty(sprite, "position:y", pos.Y - bobAmp, period).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		bob.TweenProperty(sprite, "position:y", pos.Y + bobAmp, period).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
	}

	private static void AddBookOfShadowsAuraSlot(Node2D root, Vector2 pos)
	{
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_COSTUME_BOOK_OF_SHADOWS);
		if (tex == null)
		{
			return;
		}
		Sprite2D shield = new Sprite2D
		{
			Name = "BookOfShadowsShieldOverlay",
			Texture = tex,
			RegionEnabled = true,
			RegionRect = BookOfShadowsFrames[0],
			Centered = true,
			Position = pos,
			Scale = Vector2.One * 4.3f,
			Modulate = new Color(0.92f, 0.97f, 1.0f, 0.78f),
			ZIndex = 22,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		root.AddChild(shield);

		Tween anim = shield.CreateTween();
		anim.SetLoops();
		for (int i = 0; i < BookOfShadowsFrames.Length; i++)
		{
			Rect2 rect = BookOfShadowsFrames[i];
			anim.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(shield))
				{
					shield.RegionRect = rect;
				}
			}));
			anim.TweenInterval(0.065);
		}
		anim.TweenCallback(Callable.From(() =>
		{
			if (GodotObject.IsInstanceValid(shield))
			{
				shield.RegionRect = BookOfShadowsFrames[0];
			}
		}));
		anim.TweenInterval(0.45);
	}

	private static void AddDamoclesSwordSlot(
		Node2D root,
		Vector2 anchorPos,
		bool isTriggered,
		bool isDieNextTime,
		bool immediateSpinFirst)
	{
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_COSTUME_DAMOCLES);
		if (tex == null)
		{
			return;
		}

		Node2D damoclesRoot = new Node2D
		{
			Name = DamoclesOverlayName,
			Position = anchorPos,
			Scale = Vector2.One * 3.0f,
			ZIndex = 24
		};
		root.AddChild(damoclesRoot);

		Sprite2D thread = new Sprite2D
		{
			Name = "DamoclesThread",
			Texture = tex,
			RegionEnabled = true,
			RegionRect = DamoclesThreadRect,
			Centered = false,
			Offset = new Vector2(-15f, 0f),
			Position = new Vector2(0f, -128f),
			Scale = new Vector2(1f, 4f),
			ZIndex = 0,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		damoclesRoot.AddChild(thread);

		Sprite2D sword = new Sprite2D
		{
			Name = "DamoclesBlade",
			Texture = tex,
			RegionEnabled = true,
			RegionRect = DamoclesIdleRect,
			Centered = true,
			Position = new Vector2(0f, 16f),
			ZIndex = 1,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		damoclesRoot.AddChild(sword);

		if (isDieNextTime)
		{
			Tween dangerPulse = sword.CreateTween();
			dangerPulse.SetLoops();
			dangerPulse.TweenProperty(sword, "modulate", new Color(1.0f, 0.72f, 0.72f, 1.0f), 0.24);
			dangerPulse.TweenProperty(sword, "modulate", Colors.White, 0.24);
		}

		ScheduleDamoclesCycle(damoclesRoot, sword, thread, isTriggered, isDieNextTime, immediateSpinFirst);
	}

	private static void ScheduleDamoclesCycle(
		Node2D damoclesRoot,
		Sprite2D sword,
		Sprite2D thread,
		bool isTriggered,
		bool isDieNextTime,
		bool immediateSpinFirst)
	{
		if (!GodotObject.IsInstanceValid(damoclesRoot)
			|| !GodotObject.IsInstanceValid(sword)
			|| !GodotObject.IsInstanceValid(thread)
			|| !damoclesRoot.IsInsideTree())
		{
			return;
		}

		Tween sway = damoclesRoot.CreateTween();

		if (!isTriggered)
		{
			// Calm Idle from 003.202_damocles.anm2 (~3.3s gentle pendulum sway)
			sway.TweenProperty(sword, "position:x", -2.0f, 0.85).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
			sway.Parallel().TweenProperty(thread, "rotation_degrees", 1.0f, 0.85).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);

			sway.TweenProperty(sword, "position:x", 2.0f, 1.65).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
			sway.Parallel().TweenProperty(thread, "rotation_degrees", -1.0f, 1.65).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);

			sway.TweenProperty(sword, "position:x", 0.0f, 0.85).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
			sway.Parallel().TweenProperty(thread, "rotation_degrees", 0.0f, 0.85).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);

			sway.Finished += () => ScheduleDamoclesCycle(damoclesRoot, sword, thread, isTriggered: false, isDieNextTime: false, immediateSpinFirst: false);
			return;
		}

		// Triggered mode: random pendulum sway + random 3D axial spin (Idle3) / blade glint (Idle2)
		int dir = EmbeddedAssetHelper.NextVisualInt(2) == 0 ? 1 : -1;
		int roll = immediateSpinFirst ? 0 : EmbeddedAssetHelper.NextVisualInt(10);
		float cycleScale = isDieNextTime ? 0.68f : (0.85f + EmbeddedAssetHelper.NextVisualInt(4) * 0.12f);

		float ampX = ((roll == 2) ? 5.5f : 4.5f) * dir;
		float threadDeg = ((roll == 2) ? 2.6f : 2.2f) * dir;
		float bladeDeg = ((roll == 2) ? 7.0f : 5.0f) * dir;

		if (immediateSpinFirst || roll <= 6 || isDieNextTime)
		{
			Rect2[] frames = (roll == 2 || roll == 3)
				? DamoclesGlintFrames
				: (roll == 4 || roll == 5)
					? DamoclesSpinFrames.Reverse().ToArray()
					: DamoclesSpinFrames;
			bool doubleSpin = !immediateSpinFirst && (roll == 1 || isDieNextTime);
			double fxDelay = immediateSpinFirst ? 0.05 : 0.25 * cycleScale;

			sway.TweenCallback(Callable.From(() =>
			{
				PlayDamoclesFrameSequence(sword, frames, doubleSpin ? 2 : 1, fxDelay);
			}));
		}

		sway.TweenProperty(sword, "position:x", ampX, 0.48 * cycleScale).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		sway.Parallel().TweenProperty(sword, "rotation_degrees", -bladeDeg, 0.48 * cycleScale).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		sway.Parallel().TweenProperty(thread, "rotation_degrees", -threadDeg, 0.48 * cycleScale).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);

		sway.TweenProperty(sword, "position:x", -ampX * 0.9f, 0.92 * cycleScale).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		sway.Parallel().TweenProperty(sword, "rotation_degrees", bladeDeg * 0.9f, 0.92 * cycleScale).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		sway.Parallel().TweenProperty(thread, "rotation_degrees", threadDeg * 0.9f, 0.92 * cycleScale).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);

		sway.TweenProperty(sword, "position:x", 0.0f, 0.48 * cycleScale).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		sway.Parallel().TweenProperty(sword, "rotation_degrees", 0.0f, 0.48 * cycleScale).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		sway.Parallel().TweenProperty(thread, "rotation_degrees", 0.0f, 0.48 * cycleScale).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);

		sway.Finished += () => ScheduleDamoclesCycle(damoclesRoot, sword, thread, isTriggered: true, isDieNextTime, immediateSpinFirst: false);
	}

	private static void PlayDamoclesFrameSequence(Sprite2D sword, Rect2[] frames, int repeatCount, double initialDelaySec)
	{
		if (!GodotObject.IsInstanceValid(sword) || !sword.IsInsideTree() || frames.Length == 0)
		{
			return;
		}
		Tween fx = sword.CreateTween();
		if (initialDelaySec > 0.01)
		{
			fx.TweenInterval(initialDelaySec);
		}
		for (int rep = 0; rep < Math.Max(1, repeatCount); rep++)
		{
			for (int i = 0; i < frames.Length; i++)
			{
				Rect2 rect = frames[i];
				fx.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(sword))
					{
						sword.RegionRect = rect;
					}
				}));
				fx.TweenInterval(0.068);
			}
		}
		fx.TweenCallback(Callable.From(() =>
		{
			if (GodotObject.IsInstanceValid(sword))
			{
				sword.RegionRect = DamoclesIdleRect;
			}
		}));
	}

	/// <summary>
	/// Reproduces 003.202_damocles.anm2 Fall animation when Damocles kills the player:
	/// thread snaps, anticipation lift, rapid vertical plummet onto head, screen shake &amp; blood splash, then horizontal impact shake.
	/// </summary>
	private const string SuccubusRoamerName = "IsaacSuccubusRoamer";
	public const float SuccubusAuraRadius = 215f;

	private static void AddOrbitingFamiliarSlot(
		Node2D root,
		Vector2 center,
		string texFile,
		Rect2 region,
		string name,
		float scale,
		float startAngle,
		float rx,
		float ry,
		float speed,
		bool withHalo,
		Color? haloTint)
	{
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(texFile);
		if (tex == null)
		{
			return;
		}

		Node2D pivot = new Node2D
		{
			Name = name + "Pivot",
			Position = center + new Vector2(Mathf.Cos(startAngle) * rx, Mathf.Sin(startAngle) * ry),
			ZIndex = 18
		};
		root.AddChild(pivot);

		if (withHalo)
		{
			Texture2D? haloTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_CENSER_HALO);
			if (haloTex != null)
			{
				float haloNorm = 132f / Math.Max(1, haloTex.GetWidth());
				Sprite2D halo = new Sprite2D
				{
					Name = name + "Aura",
					Texture = haloTex,
					Centered = true,
					Scale = Vector2.One * haloNorm,
					Modulate = haloTint ?? new Color(1f, 0.92f, 0.55f, 0.22f),
					ZIndex = -1,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest
				};
				pivot.AddChild(halo);
				Tween spin = halo.CreateTween();
				spin.SetLoops();
				spin.TweenProperty(halo, "rotation", Mathf.Tau, 7.5).From(0f);
			}
		}

		Sprite2D sprite = new Sprite2D
		{
			Name = name,
			Centered = true,
			ZIndex = 1,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		pivot.AddChild(sprite);
		float sizeMult = Math.Clamp(scale / 2.55f, 0.85f, 1.12f);
		FamiliarSpriteCatalog.ApplyToSprite(sprite, tex, texFile, sizeMult, region);

		SceneTree? tree = root.GetTree();
		if (tree == null)
		{
			return;
		}

		float angle = startAngle;
		bool orbitSubscribed = true;
		Action? tick = null;
		void UnsubscribeOrbit()
		{
			if (!orbitSubscribed || tick == null)
			{
				return;
			}
			orbitSubscribed = false;
			try { tree.ProcessFrame -= tick; } catch { }
		}
		tick = () =>
		{
			if (!GodotObject.IsInstanceValid(pivot) || !pivot.IsInsideTree())
			{
				UnsubscribeOrbit();
				return;
			}
			float dt = (float)pivot.GetProcessDeltaTime();
			if (dt <= 0f || dt > 0.2f) dt = 1f / 60f;
			angle += speed * dt;
			float x = Mathf.Cos(angle) * rx;
			float y = Mathf.Sin(angle) * ry;
			pivot.Position = center + new Vector2(x, y);
			// Behind player on upper arc, in front on lower arc
			pivot.ZIndex = y < 0f ? -2 : 19;
		};
		tree.ProcessFrame += tick;
		pivot.TreeExiting += UnsubscribeOrbit;
	}

	public static void EnsureSuccubusRoamer(Player? player)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || player == null)
		{
			return;
		}
		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			if (room == null || !GodotObject.IsInstanceValid(room))
			{
				return;
			}
			if (room.GetNodeOrNull<Node2D>(SuccubusRoamerName) is Node2D existing && GodotObject.IsInstanceValid(existing))
			{
				return;
			}

			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_FAMILIAR_SUCCUBUS);
			if (tex == null)
			{
				return;
			}

			Vector2 viewSize = room.GetViewport().GetVisibleRect().Size;
			if (viewSize.X < 200f || viewSize.Y < 200f)
			{
				viewSize = new Vector2(1920f, 1080f);
			}

			Node2D roamer = new Node2D
			{
				Name = SuccubusRoamerName,
				Position = new Vector2(viewSize.X * 0.45f, viewSize.Y * 0.42f),
				ZIndex = 24
			};
			room.AddChild(roamer);

			Texture2D? haloTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_CENSER_HALO);
			if (haloTex != null)
			{
				float auraNorm = 290f / Math.Max(1, haloTex.GetWidth());
				Sprite2D aura = new Sprite2D
				{
					Name = "SuccubusAura",
					Texture = haloTex,
					Centered = true,
					Scale = Vector2.One * auraNorm,
					Modulate = new Color(1.0f, 0.22f, 0.30f, 0.24f),
					ZIndex = 0,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest
				};
				roamer.AddChild(aura);
				Tween spin = aura.CreateTween();
				spin.SetLoops();
				spin.TweenProperty(aura, "rotation", Mathf.Tau, 6.0).From(0f);
			}

			Sprite2D sprite = new Sprite2D
			{
				Name = "SuccubusFamiliar",
				Centered = true,
				ZIndex = 1,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			roamer.AddChild(sprite);
			FamiliarSpriteCatalog.ApplyToSprite(sprite, tex, AudioClipIds.VFX_FAMILIAR_SUCCUBUS, 1.0f);

			SceneTree? tree = room.GetTree();
			if (tree == null)
			{
				return;
			}

			Vector2 velocity = new Vector2(185f, 128f);
			bool roamerSubscribed = true;
			Action? tick = null;
			void UnsubscribeRoamer()
			{
				if (!roamerSubscribed || tick == null)
				{
					return;
				}
				roamerSubscribed = false;
				try { tree.ProcessFrame -= tick; } catch { }
			}
			tick = () =>
			{
				if (!GodotObject.IsInstanceValid(roamer) || !roamer.IsInsideTree() || CombatManager.Instance?.IsInProgress != true)
				{
					UnsubscribeRoamer();
					if (GodotObject.IsInstanceValid(roamer))
					{
						roamer.QueueFree();
					}
					return;
				}
				roamer.Visible = NMapScreen.Instance?.IsOpen != true;
				float dt = (float)roamer.GetProcessDeltaTime();
				if (dt <= 0f || dt > 0.2f) dt = 1f / 60f;
				Vector2 rect = roamer.GetViewport().GetVisibleRect().Size;
				float minX = 120f;
				float maxX = Math.Max(minX + 100f, rect.X - 120f);
				float minY = 160f;
				float maxY = Math.Max(minY + 100f, rect.Y - 210f);

				Vector2 pos = roamer.Position + velocity * dt;
				if (pos.X <= minX)
				{
					pos.X = minX;
					velocity.X = Math.Abs(velocity.X);
					sprite.FlipH = false;
				}
				else if (pos.X >= maxX)
				{
					pos.X = maxX;
					velocity.X = -Math.Abs(velocity.X);
					sprite.FlipH = true;
				}
				if (pos.Y <= minY)
				{
					pos.Y = minY;
					velocity.Y = Math.Abs(velocity.Y);
				}
				else if (pos.Y >= maxY)
				{
					pos.Y = maxY;
					velocity.Y = -Math.Abs(velocity.Y);
				}
				roamer.Position = pos;
			};
			tree.ProcessFrame += tick;
			roamer.TreeExiting += UnsubscribeRoamer;
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] EnsureSuccubusRoamer failed: {ex.Message}");
		}
	}

	public static void RemoveSuccubusRoamer()
	{
		try
		{
			Node2D? existing = NCombatRoom.Instance?.GetNodeOrNull<Node2D>(SuccubusRoamerName);
			if (existing != null && GodotObject.IsInstanceValid(existing))
			{
				existing.GetParent()?.RemoveChild(existing);
				existing.QueueFree();
			}
		}
		catch
		{
		}
	}

	public static Vector2? GetSuccubusGlobalPosition()
	{
		try
		{
			Node2D? roamer = NCombatRoom.Instance?.GetNodeOrNull<Node2D>(SuccubusRoamerName);
			if (roamer != null && GodotObject.IsInstanceValid(roamer))
			{
				return roamer.GlobalPosition;
			}
		}
		catch
		{
		}
		return null;
	}

	public static bool IsCreatureInSuccubusAura(MegaCrit.Sts2.Core.Entities.Creatures.Creature? creature, float radius = SuccubusAuraRadius)
	{
		if (creature == null)
		{
			return false;
		}
		Vector2? succPos = GetSuccubusGlobalPosition();
		if (!succPos.HasValue)
		{
			return false;
		}
		try
		{
			NCreature? cNode = NCombatRoom.Instance?.GetCreatureNode(creature);
			if (cNode == null || !GodotObject.IsInstanceValid(cNode))
			{
				return false;
			}
			return cNode.VfxSpawnPosition.DistanceTo(succPos.Value) <= radius;
		}
		catch
		{
			return false;
		}
	}

	private static Sprite2D? FindFamiliarSprite(Player? player, string nodeName)
	{
		if (nodeName == "SuccubusFamiliar")
		{
			Node2D? roamer = NCombatRoom.Instance?.GetNodeOrNull<Node2D>(SuccubusRoamerName);
			if (roamer?.GetNodeOrNull<Sprite2D>("SuccubusFamiliar") is Sprite2D rs && GodotObject.IsInstanceValid(rs))
			{
				return rs;
			}
		}
		NCreature? cNode = NCombatRoom.Instance?.GetCreatureNode(player!.Creature);
		Node2D? root = cNode?.Visuals?.GetNodeOrNull<Node2D>(OverlayRootName);
		if (root == null || !GodotObject.IsInstanceValid(root))
		{
			return null;
		}
		if (root.GetNodeOrNull<Sprite2D>(nodeName) is Sprite2D direct && GodotObject.IsInstanceValid(direct))
		{
			return direct;
		}
		if (root.GetNodeOrNull<Node2D>(nodeName + "Pivot")?.GetNodeOrNull<Sprite2D>(nodeName) is Sprite2D orb && GodotObject.IsInstanceValid(orb))
		{
			return orb;
		}
		return null;
	}

	public static Vector2? GetFamiliarGlobalPosition(Player? player, string nodeName)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || player == null || string.IsNullOrEmpty(nodeName))
		{
			return null;
		}
		try
		{
			if (FindFamiliarSprite(player, nodeName) is Sprite2D sprite && GodotObject.IsInstanceValid(sprite))
			{
				return sprite.GlobalPosition;
			}
		}
		catch
		{
		}
		return null;
	}

	public static void PulseFamiliar(
		Player? player,
		string nodeName,
		float peakScale = 1.45f,
		Color? flashTint = null,
		float duration = 0.22f)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || player == null || string.IsNullOrEmpty(nodeName))
		{
			return;
		}
		try
		{
			if (FindFamiliarSprite(player, nodeName) is not Sprite2D sprite || !GodotObject.IsInstanceValid(sprite) || !sprite.IsInsideTree())
			{
				return;
			}

			if (!sprite.HasMeta("isaac_base_scale"))
			{
				sprite.SetMeta("isaac_base_scale", sprite.Scale);
			}
			if (!sprite.HasMeta("isaac_base_modulate"))
			{
				sprite.SetMeta("isaac_base_modulate", sprite.Modulate);
			}

			Vector2 baseScale = sprite.GetMeta("isaac_base_scale").AsVector2();
			Color baseTint = sprite.GetMeta("isaac_base_modulate").AsColor();
			float half = Math.Max(0.06f, duration * 0.45f);

			FamiliarSpriteCatalog.TriggerAttackFrame(sprite, Math.Max(0.26f, duration));

			Tween pulse = sprite.CreateTween();
			pulse.TweenProperty(sprite, "scale", baseScale * peakScale, half).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
			if (flashTint.HasValue)
			{
				pulse.Parallel().TweenProperty(sprite, "modulate", flashTint.Value, half);
			}
			pulse.TweenProperty(sprite, "scale", baseScale, Math.Max(0.08f, duration * 0.55f)).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
			if (flashTint.HasValue)
			{
				pulse.Parallel().TweenProperty(sprite, "modulate", baseTint, Math.Max(0.08f, duration * 0.55f));
			}
		}
		catch
		{
		}
	}

	public static void PlayFamiliarLunge(Player? player, string nodeName, Vector2 targetGlobalPos, float duration = 0.28f)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || player == null || string.IsNullOrEmpty(nodeName))
		{
			return;
		}
		try
		{
			if (FindFamiliarSprite(player, nodeName) is not Sprite2D sprite || !GodotObject.IsInstanceValid(sprite) || !sprite.IsInsideTree())
			{
				return;
			}
			if (sprite.GetParent() is not Node2D parentNode)
			{
				return;
			}

			FamiliarSpriteCatalog.TriggerAttackFrame(sprite, Math.Max(0.30f, duration));
			Vector2 startLocal = sprite.Position;
			Vector2 targetLocal = parentNode.ToLocal(targetGlobalPos);
			Vector2 lungeLocal = startLocal.Lerp(targetLocal, 0.72f);

			Tween lunge = sprite.CreateTween();
			lunge.TweenProperty(sprite, "position", lungeLocal, duration * 0.42f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
			lunge.TweenProperty(sprite, "position", startLocal, duration * 0.58f).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		}
		catch
		{
		}
	}

	public static async Task PlayDamoclesFallAsync(Player? player)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || player == null)
		{
			return;
		}
		Node2D? fallRoot = null;
		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			NCreature? cNode = room?.GetCreatureNode(player.Creature);
			NCreatureVisuals? visuals = cNode?.Visuals;
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_COSTUME_DAMOCLES);
			if (visuals == null || !GodotObject.IsInstanceValid(visuals) || tex == null)
			{
				return;
			}

			Node2D? root = visuals.GetNodeOrNull<Node2D>(OverlayRootName);
			Node? hostParent = (root != null && GodotObject.IsInstanceValid(root)) ? root : visuals;
			Node2D? existing = root?.GetNodeOrNull<Node2D>(DamoclesOverlayName);

			Vector2 fallAnchor = (existing != null && GodotObject.IsInstanceValid(existing))
				? existing.Position
				: ComputeHeadAnchor(visuals) + new Vector2(0f, -132f);
			Vector2 fallScale = (existing != null && GodotObject.IsInstanceValid(existing))
				? existing.Scale
				: Vector2.One * 3.0f;

			if (existing != null && GodotObject.IsInstanceValid(existing))
			{
				existing.GetParent()?.RemoveChild(existing);
				existing.QueueFree();
			}

			fallRoot = new Node2D
			{
				Name = "DamoclesFallOverlay",
				Position = fallAnchor,
				Scale = fallScale,
				ZIndex = 26
			};
			hostParent.AddChild(fallRoot);

			Sprite2D thread = new Sprite2D
			{
				Name = "DamoclesFallThread",
				Texture = tex,
				RegionEnabled = true,
				RegionRect = DamoclesThreadRect,
				Centered = false,
				Offset = new Vector2(-15f, 0f),
				Position = new Vector2(0f, -128f),
				Scale = new Vector2(1f, 4f),
				ZIndex = 0,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			fallRoot.AddChild(thread);

			Sprite2D sword = new Sprite2D
			{
				Name = "DamoclesFallBlade",
				Texture = tex,
				RegionEnabled = true,
				RegionRect = DamoclesIdleRect,
				Centered = true,
				Position = new Vector2(0f, 16f),
				ZIndex = 1,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			fallRoot.AddChild(sword);

			// Thread snaps + sword anticipation lift (003.202_damocles.anm2 Fall)
			Tween snapTw = fallRoot.CreateTween();
			snapTw.TweenProperty(thread, "scale:y", 0f, 0.10).SetEase(Tween.EaseType.In);
			snapTw.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(thread))
				{
					thread.Visible = false;
				}
			}));

			Tween liftTw = sword.CreateTween();
			liftTw.TweenProperty(sword, "position:y", 10f, 0.22).SetEase(Tween.EaseType.Out);
			liftTw.Parallel().TweenProperty(sword, "scale", new Vector2(1.10f, 0.90f), 0.22).SetEase(Tween.EaseType.Out);

			await Cmd.Wait(0.22f, ignoreCombatEnd: true);

			if (!GodotObject.IsInstanceValid(sword))
			{
				return;
			}

			// High-speed plummet onto player's head
			Tween dropTw = sword.CreateTween();
			dropTw.TweenProperty(sword, "position:y", 76f, 0.14).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic);
			dropTw.Parallel().TweenProperty(sword, "scale", new Vector2(0.75f, 1.25f), 0.14).SetEase(Tween.EaseType.In);

			await Cmd.Wait(0.14f, ignoreCombatEnd: true);

			if (GodotObject.IsInstanceValid(sword))
			{
				sword.Position = new Vector2(0f, 76f);
				sword.RegionRect = DamoclesFallHitRect;
				sword.Scale = new Vector2(1.18f, 0.82f);
			}

			try
			{
				NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short);
				room?.PlaySplashVfx(player.Creature, Colors.DarkRed);
			}
			catch
			{
			}

			// Horizontal impact vibration (003.202_damocles.anm2 Event="Hit" -> X: -2, +2, -1, +1, 0)
			float[] hitShakeX = new float[] { -2.0f, 2.0f, -1.0f, 1.0f, 0.0f };
			for (int i = 0; i < hitShakeX.Length; i++)
			{
				if (GodotObject.IsInstanceValid(sword))
				{
					float u = (i + 1) / (float)hitShakeX.Length;
					sword.Position = new Vector2(hitShakeX[i], 76f);
					sword.Scale = new Vector2(1.18f, 0.82f).Lerp(Vector2.One, u);
				}
				await Cmd.Wait(0.036f, ignoreCombatEnd: true);
			}

			await Cmd.Wait(0.12f, ignoreCombatEnd: true);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayDamoclesFallAsync failed: {ex.Message}");
		}
		finally
		{
			if (fallRoot != null && GodotObject.IsInstanceValid(fallRoot))
			{
				fallRoot.QueueFree();
			}
		}
	}
}
