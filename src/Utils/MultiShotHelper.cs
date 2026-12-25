using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Relics;

namespace BindingOfTheSpire.Utils;

/// <summary>
/// Central coordinator for Three-Eye (The Inner Eye) and Four-Eye (Mutant Spider) multi-shot mechanics.
/// Keeps each card play as ONE attack event while multiplying independent projectile/hit units (3, 4, or 5 when stacked).
/// Mutant Spider contributes its 4-shot burst only while its volley is primed/ready.
/// </summary>
internal static class MultiShotHelper
{
	private static readonly ConditionalWeakTable<AttackCommand, object> ScaledCommands = new ConditionalWeakTable<AttackCommand, object>();
	private static readonly object ScaledMarker = new object();

	// 002.000_tear.anm2 RegularTear5 (medium-large blue Isaac tear in BulletAtlas.png)
	private static readonly Rect2 RegularTearRect = new Rect2(128, 0, 32, 32);

	public static bool HasInnerEye(Player? player)
	{
		return player?.Relics != null && player.Relics.Any((RelicModel r) => r is TheInnerEye);
	}

	public static bool HasMutantSpider(Player? player)
	{
		return player?.Relics != null && player.Relics.Any((RelicModel r) => r is MutantSpider);
	}

	public static bool HasActiveMutantSpider(Player? player)
	{
		return player?.Relics != null && player.Relics.OfType<MutantSpider>().Any((MutantSpider s) => s.IsVolleyReady);
	}

	public static bool HasTwentyTwenty(Player? player)
	{
		return player?.Relics != null && player.Relics.Any((RelicModel r) => r is TwentyTwenty);
	}

	/// <summary>
	/// Returns authentic Repentance shot count taking Mutant Spider's reload cadence into account:
	/// Neither = 1, 20/20 only = 2 (no penalty), Inner Eye only = 3,
	/// Ready Mutant Spider only = 4, Inner Eye + Ready Mutant Spider = 5 (+1 with 20/20).
	/// </summary>
	public static int GetShotCount(Player? player)
	{
		bool inner = HasInnerEye(player);
		bool spider = HasActiveMutantSpider(player);
		bool twenty = HasTwentyTwenty(player);
		int baseShots;
		if (inner && spider)
		{
			baseShots = 5;
		}
		else if (spider)
		{
			baseShots = 4;
		}
		else if (inner)
		{
			baseShots = 3;
		}
		else
		{
			return twenty ? 2 : 1;
		}
		return twenty ? baseShots + 1 : baseShots;
	}

	public static bool IsEligibleAttack(AttackCommand? attack)
	{
		return attack != null
			&& attack.Attacker is { IsPlayer: true }
			&& attack.ModelSource is CardModel card
			&& card.Type == CardType.Attack
			&& card.Owner == attack.Attacker.Player;
	}

	/// <summary>
	/// Applies the combined multi-shot damage multiplier at most once across active MutantSpider and TheInnerEye
	/// (preventing multiplicative stacking that floors attacks to 0),
	/// and guarantees at least 1 damage per hit whenever the incoming damage is positive.
	/// </summary>
	public static decimal GetMultiShotDamageMultiplier(
		RelicModel caller,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (caller?.Owner == null
			|| dealer != caller.Owner.Creature
			|| props.HasFlag(ValueProp.Unpowered)
			|| cardSource == null
			|| cardSource.Type != CardType.Attack)
		{
			return 1m;
		}

		// Elect a single canonical active multi-shot relic on the player to apply the multiplier once.
		// Prefer the first ready MutantSpider (covers 4-shot and 5-shot stacked volleys);
		// otherwise fall back to the first TheInnerEye.
		Player owner = caller.Owner;
		RelicModel? primary = owner.Relics.OfType<MutantSpider>().FirstOrDefault((MutantSpider s) => s.IsVolleyReady)
			?? (RelicModel?)owner.Relics.FirstOrDefault((RelicModel r) => r is TheInnerEye);
		if (primary != caller)
		{
			return 1m;
		}

		int shots = GetShotCount(owner);
		decimal mult = shots switch
		{
			>= 4 => 0.45m, // 4-shot (Mutant Spider ready: 4 * 45% = 180%) or 5-shot stacked
			3 => 0.50m,    // 3-shot (The Inner Eye)
			_ => 1m
		};

		if (amount > 0m && amount * mult < 1m)
		{
			return 1m / amount;
		}
		return mult;
	}

	/// <summary>
	/// Applies the combined multi-shot multiplier to an AttackCommand at most once,
	/// even when both TheInnerEye and MutantSpider listen to ModifyAttackHitCount.
	/// </summary>
	public static int ApplyMultiShotHitCount(RelicModel caller, AttackCommand? attack, int hitCount)
	{
		if (attack == null || caller?.Owner == null || hitCount <= 0)
		{
			return hitCount;
		}
		if (!IsEligibleAttack(attack) || attack.Attacker != caller.Owner.Creature)
		{
			return hitCount;
		}
		int shots = GetShotCount(caller.Owner);
		if (shots <= 1)
		{
			return hitCount;
		}
		if (ScaledCommands.TryGetValue(attack, out _))
		{
			return hitCount;
		}
		ScaledCommands.AddOrUpdate(attack, ScaledMarker);
		return checked(hitCount * shots);
	}

	public static float[] GetSpreadAnglesDegrees(int shotCount, float maxSpreadDeg = 18f)
	{
		return shotCount switch
		{
			<= 1 => new float[] { 0f },
			2 => new float[] { -maxSpreadDeg * 0.45f, maxSpreadDeg * 0.45f },
			3 => new float[] { -maxSpreadDeg * 0.67f, 0f, maxSpreadDeg * 0.67f },
			4 => new float[] { -maxSpreadDeg * 0.85f, -maxSpreadDeg * 0.28f, maxSpreadDeg * 0.28f, maxSpreadDeg * 0.85f },
			5 => new float[] { -maxSpreadDeg, -maxSpreadDeg * 0.5f, 0f, maxSpreadDeg * 0.5f, maxSpreadDeg },
			_ => Enumerable.Range(0, shotCount)
				.Select((int i) => ((i / (float)(shotCount - 1)) * 2f - 1f) * maxSpreadDeg)
				.ToArray()
		};
	}

	/// <summary>
	/// Non-blocking simultaneous multi-tear volley visual for standard Attack cards
	/// when Three-Eye / Four-Eye is active (Brimstone &amp; Mom's Knife use their own bespoke visuals).
	/// </summary>
	public static void PlaySimultaneousTearVolley(AttackCommand command, int shotCount)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || shotCount <= 1 || command.Attacker == null)
		{
			return;
		}
		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			Control? container = room?.CombatVfxContainer;
			Texture2D? atlasTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BULLET_ATLAS);
			NCreature? attackerNode = room?.GetCreatureNode(command.Attacker);
			if (room == null || container == null || !GodotObject.IsInstanceValid(container)
				|| attackerNode == null || !GodotObject.IsInstanceValid(attackerNode) || atlasTex == null)
			{
				return;
			}

			Vector2 origin = attackerNode.VfxSpawnPosition + new Vector2(68f, -14f);
			Vector2 aimPos = ResolveAimPosition(room, command, origin);
			Vector2 baseDelta = aimPos - origin;
			if (baseDelta.LengthSquared() < 4f)
			{
				baseDelta = new Vector2(640f, 0f);
			}
			float dist = Mathf.Clamp(baseDelta.Length(), 320f, 960f);
			Vector2 baseDir = baseDelta.Normalized();

			Node2D volleyRoot = new Node2D
			{
				Name = "IsaacMultiShotTearVolley",
				ZIndex = 131
			};
			container.AddChild(volleyRoot);

			float[] angles = GetSpreadAnglesDegrees(shotCount, 15f);
			Tween tween = volleyRoot.CreateTween();
			tween.SetParallel(true);

			for (int i = 0; i < angles.Length; i++)
			{
				Vector2 dir = baseDir.Rotated(Mathf.DegToRad(angles[i]));
				Vector2 dest = origin + dir * dist;
				Sprite2D tear = new Sprite2D
				{
					Texture = atlasTex,
					RegionEnabled = true,
					RegionRect = RegularTearRect,
					Centered = true,
					Position = origin,
					Scale = Vector2.One * 1.9f,
					Modulate = new Color(1f, 1f, 1f, 0.95f),
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest
				};
				volleyRoot.AddChild(tear);

				tween.TweenProperty(tear, "position", dest, 0.24)
					.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
				tween.TweenProperty(tear, "scale", Vector2.One * 2.5f, 0.08).SetDelay(0.18);
				tween.TweenProperty(tear, "modulate:a", 0f, 0.09).SetDelay(0.18);
			}

			tween.Finished += () =>
			{
				if (GodotObject.IsInstanceValid(volleyRoot))
				{
					volleyRoot.QueueFree();
				}
			};
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlaySimultaneousTearVolley failed: {ex.Message}");
		}
	}

	private static Vector2 ResolveAimPosition(NCombatRoom room, AttackCommand command, Vector2 origin)
	{
		Creature? single = command.SingleTarget;
		if (single != null && single.IsAlive)
		{
			NCreature? sn = room.GetCreatureNode(single);
			if (sn != null && GodotObject.IsInstanceValid(sn))
			{
				return sn.VfxSpawnPosition;
			}
		}
		ICombatState? cs = command.Attacker?.CombatState;
		if (cs != null)
		{
			List<Vector2> pts = new List<Vector2>();
			foreach (Creature e in cs.HittableEnemies)
			{
				if (!e.IsAlive)
				{
					continue;
				}
				NCreature? en = room.GetCreatureNode(e);
				if (en != null && GodotObject.IsInstanceValid(en))
				{
					pts.Add(en.VfxSpawnPosition);
				}
			}
			if (pts.Count > 0)
			{
				Vector2 sum = Vector2.Zero;
				foreach (Vector2 p in pts)
				{
					sum += p;
				}
				return sum / pts.Count;
			}
		}
		return origin + new Vector2(640f, 0f);
	}
}
