using System;
using System.Collections.Generic;
using Godot;
using BindingOfTheSpire.Relics;

namespace BindingOfTheSpire.Utils;

public enum FamiliarVfxStyle
{
	Tear,
	MultiTearVolley,
	TechLaser,
	BrimstoneBeam,
	DarkBrimstoneRing,
	IceTear,
	PoisonSpit,
	FartCloud,
	BombBlast,
	MeleeLunge,
	HolySmite,
	VoidRift,
	CoinBurst,
	AuraPulse
}

public sealed class FamiliarSpriteSpec
{
	public Rect2[] IdleFrames { get; init; } = Array.Empty<Rect2>();
	public Rect2? AttackFrame { get; init; }
	public double FramePeriod { get; init; } = 0.16;
	public float TargetSizePx { get; init; } = 78f;
	public bool UseFullTexture { get; init; }
	public Rect2? BodyRect { get; init; }
	public Vector2 BodyOffset { get; init; } = new Vector2(0f, 8f);
}

/// <summary>
/// Central sprite-sheet geometry, animation, and attack-VFX catalog for all Isaac familiars.
/// Prevents whole-sheet rendering of 64x64/96x96 grids, fixes clipped non-32x32 sheets (Shade, WormFriend),
/// faces classic Isaac shooter babies rightward toward STS2 enemies, and drives idle + attack frames.
/// </summary>
internal static class FamiliarSpriteCatalog
{
	private static Rect2 Cell(int col, int row, int w = 32, int h = 32) => new(col * w, row * h, w, h);

	private static readonly Dictionary<string, FamiliarSpriteSpec> ExplicitSpecs = new(StringComparer.OrdinalIgnoreCase)
	{
		// Non-32x32 frame sheets
		["vfx_familiar_shade.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { new Rect2(0, 0, 64, 48), new Rect2(64, 0, 64, 48), new Rect2(128, 0, 64, 48), new Rect2(192, 0, 64, 48), new Rect2(256, 0, 64, 48) },
			AttackFrame = new Rect2(192, 0, 64, 48),
			FramePeriod = 0.09,
			TargetSizePx = 86f
		},
		["vfx_familiar_worm_friend.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { new Rect2(0, 0, 32, 64), new Rect2(32, 0, 32, 64), new Rect2(64, 0, 32, 64), new Rect2(96, 0, 32, 64), new Rect2(128, 0, 32, 64), new Rect2(160, 0, 32, 64) },
			AttackFrame = new Rect2(0, 64, 32, 64),
			FramePeriod = 0.10,
			TargetSizePx = 88f
		},

		// Standalone 96x96 single-fly textures (NOT 32x32 grids!)
		["vfx_familiar_halo_of_flies.png"] = new FamiliarSpriteSpec { UseFullTexture = true, TargetSizePx = 70f },
		["vfx_familiar_forever_alone.png"] = new FamiliarSpriteSpec { UseFullTexture = true, TargetSizePx = 72f },
		["vfx_familiar_blue_babys_only_friend.png"] = new FamiliarSpriteSpec { UseFullTexture = true, TargetSizePx = 76f },

		// Layered / special multi-row sheets
		["vfx_familiar_bumbo.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(2, 0) },
			AttackFrame = Cell(5, 0),
			BodyRect = Cell(0, 2),
			BodyOffset = new Vector2(0f, 9f),
			FramePeriod = 0.35,
			TargetSizePx = 80f
		},
		["vfx_familiar_lost_soul.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(4, 0), Cell(5, 0), Cell(6, 0), Cell(5, 0) },
			AttackFrame = Cell(4, 0),
			FramePeriod = 0.18,
			TargetSizePx = 78f
		},
		["vfx_familiar_lil_brimstone.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 1), Cell(1, 1) },
			AttackFrame = Cell(6, 1),
			FramePeriod = 0.28,
			TargetSizePx = 84f
		},
		["vfx_familiar_lil_abaddon.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 1), Cell(1, 1) },
			AttackFrame = Cell(6, 1),
			FramePeriod = 0.28,
			TargetSizePx = 84f
		},
		["vfx_familiar_lil_monstro.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 1), Cell(1, 1) },
			AttackFrame = Cell(6, 1),
			FramePeriod = 0.28,
			TargetSizePx = 84f
		},
		["vfx_familiar_lil_spewer.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 1), Cell(1, 1) },
			AttackFrame = Cell(6, 1),
			FramePeriod = 0.26,
			TargetSizePx = 80f
		},
		["vfx_familiar_lil_portal.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(2, 0), Cell(3, 0) },
			AttackFrame = Cell(3, 0),
			FramePeriod = 0.25,
			TargetSizePx = 80f
		},
		["vfx_familiar_incubus.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(2, 0) },
			AttackFrame = Cell(3, 0),
			TargetSizePx = 84f
		},
		["vfx_familiar_seraphim.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(2, 0), Cell(2, 1) },
			AttackFrame = Cell(3, 0),
			FramePeriod = 0.14,
			TargetSizePx = 84f
		},
		["vfx_familiar_king_baby.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(2, 0), Cell(3, 1) },
			AttackFrame = Cell(3, 0),
			FramePeriod = 0.30,
			TargetSizePx = 82f
		},

		// 64x64 2x2 sheets (previously broken by isStandaloneSquare!)
		["vfx_familiar_acid_baby.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(0, 1), Cell(1, 1) },
			AttackFrame = Cell(1, 0),
			FramePeriod = 0.16,
			TargetSizePx = 80f
		},
		["vfx_familiar_charged_baby.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0) },
			AttackFrame = Cell(1, 0),
			FramePeriod = 0.20,
			TargetSizePx = 80f
		},
		["vfx_familiar_dry_baby.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0) },
			AttackFrame = Cell(0, 1),
			FramePeriod = 0.24,
			TargetSizePx = 82f
		},
		["vfx_familiar_gb_bug.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(0, 1), Cell(1, 1) },
			AttackFrame = Cell(1, 1),
			FramePeriod = 0.14,
			TargetSizePx = 78f
		},
		["vfx_familiar_lil_dumpy.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(0, 1), Cell(1, 1) },
			AttackFrame = Cell(1, 1),
			FramePeriod = 0.18,
			TargetSizePx = 82f
		},
		["vfx_familiar_lil_gurdy.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0) },
			AttackFrame = Cell(0, 1),
			TargetSizePx = 82f
		},
		["vfx_familiar_lil_haunt.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(0, 1) },
			AttackFrame = Cell(0, 1),
			FramePeriod = 0.16,
			TargetSizePx = 80f
		},
		["vfx_familiar_spider_mod.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(0, 1), Cell(1, 1) },
			AttackFrame = Cell(1, 1),
			FramePeriod = 0.12,
			TargetSizePx = 78f
		},
		["vfx_familiar_succubus.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(0, 1), Cell(1, 0) },
			AttackFrame = Cell(1, 0),
			FramePeriod = 0.11,
			TargetSizePx = 84f
		},

		// 64x128 & 128x64 & 128x128 animated sheets
		["vfx_familiar_psy_fly.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0) },
			AttackFrame = Cell(1, 0),
			FramePeriod = 0.08,
			TargetSizePx = 76f
		},
		["vfx_familiar_lost_fly.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0) },
			AttackFrame = Cell(1, 0),
			FramePeriod = 0.08,
			TargetSizePx = 76f
		},
		["vfx_familiar_tinytoma.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0) },
			AttackFrame = Cell(1, 0),
			FramePeriod = 0.22,
			TargetSizePx = 80f
		},
		["vfx_familiar_sissy_longlegs.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(3, 0) },
			AttackFrame = Cell(3, 1),
			FramePeriod = 0.12,
			TargetSizePx = 80f
		},
		["vfx_familiar_leech.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(3, 0) },
			AttackFrame = Cell(1, 3),
			FramePeriod = 0.12,
			TargetSizePx = 80f
		},
		["vfx_familiar_fruity_plum.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(3, 0) },
			AttackFrame = Cell(0, 1),
			FramePeriod = 0.10,
			TargetSizePx = 82f
		},
		["vfx_familiar_bot_fly.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0) },
			AttackFrame = Cell(0, 1),
			FramePeriod = 0.10,
			TargetSizePx = 78f
		},
		["vfx_familiar_bloodshot_eye.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(3, 0) },
			AttackFrame = Cell(2, 0),
			FramePeriod = 0.18,
			TargetSizePx = 78f
		},
		["vfx_familiar_holy_water.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0) },
			AttackFrame = Cell(2, 0),
			FramePeriod = 0.28,
			TargetSizePx = 76f
		},
		["vfx_familiar_milk.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0) },
			AttackFrame = Cell(0, 1),
			TargetSizePx = 76f
		},
		["vfx_familiar_mystery_egg.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(1, 0) },
			AttackFrame = Cell(2, 0),
			FramePeriod = 0.22,
			TargetSizePx = 76f
		},
		["vfx_familiar_papa_fly.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(3, 0) },
			AttackFrame = Cell(2, 0),
			FramePeriod = 0.10,
			TargetSizePx = 82f
		},
		["vfx_familiar_yo_listen.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(3, 0) },
			AttackFrame = Cell(0, 1),
			FramePeriod = 0.10,
			TargetSizePx = 76f
		},

		// Spinning / looping strips
		["vfx_familiar_angelic_prism.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(3, 0), Cell(4, 0), Cell(5, 0), Cell(6, 0), Cell(7, 0) },
			AttackFrame = Cell(4, 0),
			FramePeriod = 0.10,
			TargetSizePx = 80f
		},
		["vfx_familiar_sacrificial_dagger.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(3, 0), Cell(4, 0), Cell(5, 0), Cell(6, 0), Cell(7, 0) },
			AttackFrame = Cell(2, 0),
			FramePeriod = 0.08,
			TargetSizePx = 80f
		},
		["vfx_familiar_juicy_sack.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(1, 0), Cell(4, 0) },
			AttackFrame = Cell(3, 0),
			FramePeriod = 0.16,
			TargetSizePx = 78f
		},
		["vfx_familiar_leprosy.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(3, 0) },
			FramePeriod = 0.20,
			TargetSizePx = 76f
		},
		["vfx_familiar_vanishing_twin.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(3, 0) },
			AttackFrame = Cell(3, 0),
			FramePeriod = 0.18,
			TargetSizePx = 80f
		},
		["vfx_familiar_finger.png"] = new FamiliarSpriteSpec
		{
			IdleFrames = new[] { Cell(2, 0) },
			AttackFrame = Cell(2, 0),
			TargetSizePx = 76f
		},
		["vfx_familiar_bum_friend.png"] = new FamiliarSpriteSpec { IdleFrames = new[] { Cell(0, 0), Cell(1, 0) }, AttackFrame = Cell(2, 0), FramePeriod = 0.24, TargetSizePx = 80f },
		["vfx_familiar_dark_bum.png"] = new FamiliarSpriteSpec { IdleFrames = new[] { Cell(0, 0), Cell(1, 0) }, AttackFrame = Cell(2, 0), FramePeriod = 0.24, TargetSizePx = 80f },
		["vfx_familiar_key_bum.png"] = new FamiliarSpriteSpec { IdleFrames = new[] { Cell(0, 0), Cell(1, 0) }, AttackFrame = Cell(2, 0), FramePeriod = 0.24, TargetSizePx = 80f },
		["vfx_familiar_big_chubby.png"] = new FamiliarSpriteSpec { IdleFrames = new[] { Cell(2, 0), Cell(3, 0) }, AttackFrame = Cell(3, 0), FramePeriod = 0.16, TargetSizePx = 84f },
		["vfx_familiar_little_chubby.png"] = new FamiliarSpriteSpec { IdleFrames = new[] { Cell(2, 0), Cell(3, 0) }, AttackFrame = Cell(3, 0), FramePeriod = 0.16, TargetSizePx = 78f },
		["vfx_familiar_bird_cage.png"] = new FamiliarSpriteSpec { IdleFrames = new[] { Cell(0, 0), Cell(1, 0) }, AttackFrame = Cell(2, 0), FramePeriod = 0.22, TargetSizePx = 80f },
		["vfx_familiar_cube_baby.png"] = new FamiliarSpriteSpec { IdleFrames = new[] { Cell(0, 0), Cell(1, 0) }, AttackFrame = Cell(2, 0), FramePeriod = 0.28, TargetSizePx = 78f },
		["vfx_familiar_little_chad.png"] = new FamiliarSpriteSpec { IdleFrames = new[] { Cell(0, 0), Cell(1, 0) }, AttackFrame = Cell(2, 0), FramePeriod = 0.24, TargetSizePx = 78f },
		["vfx_familiar_rune_bag.png"] = new FamiliarSpriteSpec { IdleFrames = new[] { Cell(0, 0), Cell(1, 0) }, AttackFrame = Cell(2, 0), FramePeriod = 0.26, TargetSizePx = 76f },
		["vfx_familiar_sack_of_pennies.png"] = new FamiliarSpriteSpec { IdleFrames = new[] { Cell(0, 0), Cell(1, 0) }, AttackFrame = Cell(2, 0), FramePeriod = 0.26, TargetSizePx = 76f },
	};

	public static FamiliarSpriteSpec Resolve(string texFile, Texture2D tex, Rect2? preferredRegion = null)
	{
		if (ExplicitSpecs.TryGetValue(texFile, out FamiliarSpriteSpec? spec))
		{
			return spec;
		}

		int w = tex.GetWidth();
		int h = tex.GetHeight();

		// Explicit TwistedPair / non-(0,0) caller region
		if (preferredRegion.HasValue && (preferredRegion.Value.Position.X > 0f || preferredRegion.Value.Position.Y > 0f))
		{
			Rect2 r = preferredRegion.Value;
			Rect2? atk = (r.Position.X + r.Size.X * 2 <= w)
				? new Rect2(r.Position.X + r.Size.X, r.Position.Y, r.Size.X, r.Size.Y)
				: null;
			return new FamiliarSpriteSpec
			{
				IdleFrames = new[] { r },
				AttackFrame = atk,
				TargetSizePx = 78f
			};
		}

		// Single 32x32 (or small standalone square) sprite
		if (w <= 48 && h <= 48)
		{
			return new FamiliarSpriteSpec
			{
				UseFullTexture = true,
				TargetSizePx = 76f
			};
		}

		// Standard 64x32 2-frame orbital / fly strip (wings flapping!)
		if (w == 64 && h == 32)
		{
			return new FamiliarSpriteSpec
			{
				IdleFrames = new[] { Cell(0, 0), Cell(1, 0) },
				AttackFrame = Cell(1, 0),
				FramePeriod = 0.09,
				TargetSizePx = 76f
			};
		}

		// Standard 256x32 classic Isaac baby strip:
		// Frame 0=front idle, 1=front shoot, 2=RIGHT idle (faces enemies!), 3=RIGHT shoot!
		if (w == 256 && h == 32)
		{
			return new FamiliarSpriteSpec
			{
				IdleFrames = new[] { Cell(2, 0) },
				AttackFrame = Cell(3, 0),
				TargetSizePx = 82f
			};
		}

		// Fallback for any other multi-frame grid: clean 32x32 frame 0
		if (w >= 64 && h >= 32)
		{
			List<Rect2> frames = new() { Cell(0, 0) };
			if (w >= 64) frames.Add(Cell(1, 0));
			return new FamiliarSpriteSpec
			{
				IdleFrames = frames.ToArray(),
				AttackFrame = frames.Count > 1 ? frames[1] : null,
				FramePeriod = 0.16,
				TargetSizePx = 78f
			};
		}

		return new FamiliarSpriteSpec { UseFullTexture = true, TargetSizePx = 78f };
	}

	/// <summary>
	/// Configures a Sprite2D with exact RegionRect, normalized crisp pixel scale, optional layered body,
	/// and looping idle frame animation. Also attaches metadata so TriggerAttackFrame can swap to the shoot frame.
	/// </summary>
	public static void ApplyToSprite(Sprite2D sprite, Texture2D tex, string texFile, float sizeMultiplier = 1.0f, Rect2? preferredRegion = null)
	{
		FamiliarSpriteSpec spec = Resolve(texFile, tex, preferredRegion);
		sprite.Texture = tex;
		sprite.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
		sprite.Centered = true;

		float frameW;
		float frameH;
		if (spec.UseFullTexture || spec.IdleFrames.Length == 0)
		{
			sprite.RegionEnabled = false;
			frameW = Math.Max(1, tex.GetWidth());
			frameH = Math.Max(1, tex.GetHeight());
		}
		else
		{
			Rect2 first = spec.IdleFrames[0];
			sprite.RegionEnabled = true;
			sprite.RegionRect = first;
			frameW = Math.Max(1f, first.Size.X);
			frameH = Math.Max(1f, first.Size.Y);
		}

		float maxDim = Math.Max(frameW, frameH);
		float scale = (spec.TargetSizePx * sizeMultiplier) / maxDim;
		sprite.Scale = Vector2.One * scale;
		sprite.SetMeta("isaac_base_scale", sprite.Scale);
		sprite.SetMeta("isaac_base_modulate", sprite.Modulate);

		if (spec.IdleFrames.Length > 0)
		{
			sprite.SetMeta("isaac_idle_rect", spec.IdleFrames[0]);
		}
		if (spec.AttackFrame.HasValue)
		{
			sprite.SetMeta("isaac_attack_rect", spec.AttackFrame.Value);
		}

		// Optional layered body (e.g. Bumbo head + body)
		if (spec.BodyRect.HasValue)
		{
			Node? existingBody = sprite.GetNodeOrNull("FamiliarBodyLayer");
			if (existingBody != null && GodotObject.IsInstanceValid(existingBody))
			{
				existingBody.QueueFree();
			}
			Sprite2D body = new Sprite2D
			{
				Name = "FamiliarBodyLayer",
				Texture = tex,
				RegionEnabled = true,
				RegionRect = spec.BodyRect.Value,
				Centered = true,
				Position = spec.BodyOffset,
				ZIndex = -1,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			sprite.AddChild(body);
		}

		// Idle frame animation (wing flaps, wiggles, crawls, spins)
		if (!spec.UseFullTexture && spec.IdleFrames.Length > 1)
		{
			StartIdleFrameLoop(sprite, spec.IdleFrames, spec.FramePeriod);
		}
	}

	private static void StartIdleFrameLoop(Sprite2D sprite, Rect2[] frames, double period)
	{
		if (!GodotObject.IsInstanceValid(sprite) || frames.Length <= 1)
		{
			return;
		}
		Tween loop = sprite.CreateTween();
		loop.SetLoops();
		for (int i = 0; i < frames.Length; i++)
		{
			Rect2 rect = frames[i];
			loop.TweenCallback(Callable.From(() =>
			{
				if (!GodotObject.IsInstanceValid(sprite))
				{
					return;
				}
				if (sprite.HasMeta("isaac_attack_until_ms"))
				{
					ulong until = sprite.GetMeta("isaac_attack_until_ms").AsUInt64();
					if (Time.GetTicksMsec() < until)
					{
						return;
					}
				}
				sprite.RegionRect = rect;
			}));
			loop.TweenInterval(Math.Max(0.05, period));
		}
	}

	public static void TriggerAttackFrame(Sprite2D sprite, float durationSec = 0.28f)
	{
		if (!GodotObject.IsInstanceValid(sprite) || !sprite.RegionEnabled || !sprite.HasMeta("isaac_attack_rect"))
		{
			return;
		}
		Rect2 atkRect = sprite.GetMeta("isaac_attack_rect").AsRect2();
		ulong untilMs = Time.GetTicksMsec() + (ulong)Math.Max(120, (int)(durationSec * 1000f));
		sprite.SetMeta("isaac_attack_until_ms", untilMs);
		sprite.RegionRect = atkRect;

		if (sprite.HasMeta("isaac_idle_rect"))
		{
			Rect2 idleRect = sprite.GetMeta("isaac_idle_rect").AsRect2();
			Tween restore = sprite.CreateTween();
			restore.TweenInterval(durationSec);
			restore.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(sprite) && Time.GetTicksMsec() >= sprite.GetMeta("isaac_attack_until_ms").AsUInt64())
				{
					sprite.RegionRect = idleRect;
				}
			}));
		}
	}

	public static FamiliarVfxStyle ResolveVfxStyle(FamiliarShooterRelic relic)
	{
		string name = relic.GetType().Name;
		return name switch
		{
			"RoboBaby20" or "Finger" => FamiliarVfxStyle.TechLaser,
			"LilAbaddon" => FamiliarVfxStyle.DarkBrimstoneRing,
			"Shade" or "MyShadow" or "VanishingTwin" => FamiliarVfxStyle.BrimstoneBeam,
			"BBF" => FamiliarVfxStyle.BombBlast,
			"FartingBaby" or "LilDumpy" or "LilGurdy" => FamiliarVfxStyle.FartCloud,
			"FreezerBaby" or "CubeBaby" or "HolyWater" or "Depression" => FamiliarVfxStyle.IceTear,
			"LilSpewer" or "AcidBaby" or "BoiledBaby" or "HeadlessBaby" or "JuicySack" or "SpiderMod" => FamiliarVfxStyle.PoisonSpit,
			"AngryFly" or "BlueBabysOnlyFriend" or "DaddyLonglegs" or "Leech" or "BigChubby" or "LittleChubby"
				or "SamsonsChains" or "JawBone" or "WormFriend" or "BirdCage" or "LostFly" or "ObsessedFan"
				or "PapaFly" or "SmartFly" or "SissyLonglegs" or "TheIntruder" or "ThePeeper" or "Bumbo" => FamiliarVfxStyle.MeleeLunge,
			"HallowedGround" or "LostSoul" or "FatesReward" or "SevenSeals" => FamiliarVfxStyle.HolySmite,
			"LilPortal" or "GBBug" or "LilDelirium" => FamiliarVfxStyle.VoidRift,
			"BumFriend" or "KeyBum" or "SackOfPennies" => FamiliarVfxStyle.CoinBurst,
			"LilMonstro" or "HarlequinBaby" or "FruityPlum" or "LilLoki" or "MultidimensionalBaby" => FamiliarVfxStyle.MultiTearVolley,
			_ when relic.AoeAll => FamiliarVfxStyle.AuraPulse,
			_ when relic.Shots > 1 => FamiliarVfxStyle.MultiTearVolley,
			_ => FamiliarVfxStyle.Tear
		};
	}
}
