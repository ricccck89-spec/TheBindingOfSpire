using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Authentic Binding of Isaac Mom's Knife projectile animation helper.
/// Supports 1 blade (Mom's Knife base) and N simultaneous fanned blades (Three-Eye / Four-Eye / 5-shot),
/// with line-piercing VFX synced to resolved front-to-target enemies.
/// Damage execution is decoupled and guaranteed to run exactly once at the outbound impact window.
/// </summary>
internal static class MomsKnifeVfxHelper
{
	// 008.000_moms knife.anm2 Idle: XCrop=0, YCrop=0, Width=32, Height=32 (blade tip points +Y down)
	private static readonly Rect2 KnifeRect = new Rect2(0, 0, 32, 32);
	private static readonly Color BloodRed = new Color(0.92f, 0.10f, 0.12f, 1.0f);

	private sealed class KnifeFlight
	{
		public Sprite2D Sprite = null!;
		public Vector2 Direction;
		public Vector2 Apex;
		public float FlightDistance;
	}

	public static float[] GetSpreadAnglesDegrees(int knifeCount)
	{
		return knifeCount switch
		{
			<= 1 => new float[] { 0f },
			2 => new float[] { -8f, 8f },
			3 => new float[] { -14f, 0f, 14f },
			4 => new float[] { -18f, -6f, 6f, 18f },
			5 => new float[] { -20f, -10f, 0f, 10f, 20f },
			_ => BuildSymmetricSpread(knifeCount, 22f)
		};
	}

	private static float[] BuildSymmetricSpread(int count, float maxHalfDeg)
	{
		float[] result = new float[count];
		for (int i = 0; i < count; i++)
		{
			float t = (count == 1) ? 0f : (i / (float)(count - 1)) * 2f - 1f;
			result[i] = t * maxHalfDeg;
		}
		return result;
	}

	/// <summary>
	/// Resolves all alive enemies pierced by Mom's Knife when aimed at <paramref name="primaryTarget"/>:
	/// any alive hittable enemy positioned in front of the target along the throw axis (sorted front-to-back),
	/// followed by <paramref name="primaryTarget"/> itself.
	/// </summary>
	public static List<Creature> ResolvePiercedTargets(Creature? attacker, Creature? primaryTarget)
	{
		if (primaryTarget == null)
		{
			return new List<Creature>();
		}

		ICombatState? combatState = attacker?.CombatState ?? primaryTarget.CombatState;
		List<Creature> aliveEnemies = combatState?.HittableEnemies.Where((Creature e) => e.IsAlive).ToList()
			?? new List<Creature>();

		if (aliveEnemies.Count == 0 || attacker == null)
		{
			return primaryTarget.IsAlive ? new List<Creature> { primaryTarget } : new List<Creature>();
		}

		if (!TestMode.IsOn && NCombatRoom.Instance is { } room)
		{
			NCreature? attackerNode = room.GetCreatureNode(attacker);
			NCreature? targetNode = room.GetCreatureNode(primaryTarget);
			if (attackerNode != null
				&& GodotObject.IsInstanceValid(attackerNode)
				&& targetNode != null
				&& GodotObject.IsInstanceValid(targetNode))
			{
				Vector2 attackerPos = attackerNode.VfxSpawnPosition;
				Vector2 targetPos = targetNode.VfxSpawnPosition;
				float dx = targetPos.X - attackerPos.X;
				float dirSign = MathF.Abs(dx) >= 1f ? MathF.Sign(dx) : 1f;
				float targetForward = (targetPos.X - attackerPos.X) * dirSign;

				List<(Creature Enemy, float Forward)> frontEnemies = new List<(Creature, float)>();
				foreach (Creature enemy in aliveEnemies)
				{
					if (enemy == primaryTarget)
					{
						continue;
					}
					NCreature? enemyNode = room.GetCreatureNode(enemy);
					if (enemyNode == null || !GodotObject.IsInstanceValid(enemyNode))
					{
						continue;
					}
					float enemyForward = (enemyNode.VfxSpawnPosition.X - attackerPos.X) * dirSign;
					if (enemyForward > 0f && enemyForward < targetForward - 8f)
					{
						frontEnemies.Add((enemy, enemyForward));
					}
				}

				frontEnemies.Sort(((Creature Enemy, float Forward) a, (Creature Enemy, float Forward) b) =>
					a.Forward.CompareTo(b.Forward));

				List<Creature> resolved = frontEnemies.Select(((Creature Enemy, float Forward) pair) => pair.Enemy).ToList();
				if (primaryTarget.IsAlive)
				{
					resolved.Add(primaryTarget);
				}
				return resolved;
			}
		}

		int idx = aliveEnemies.IndexOf(primaryTarget);
		if (idx >= 0)
		{
			return aliveEnemies.Take(idx + 1).ToList();
		}

		return primaryTarget.IsAlive ? new List<Creature> { primaryTarget } : new List<Creature>();
	}

	public static async Task PlayKnifeVolleyAsync(
		Creature? attacker,
		Creature? primaryTarget,
		IReadOnlyList<Creature> piercedTargets,
		int knifeCount,
		Func<Task> onHitWindowAsync)
	{
		if (onHitWindowAsync == null)
		{
			return;
		}
		bool damageExecuted = false;
		Node2D? volleyRoot = null;

		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			Control? container = room?.CombatVfxContainer;
			Texture2D? knifeTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_MOMS_KNIFE);

			if (TestMode.IsOn
				|| MegaCrit.Sts2.Core.Helpers.NonInteractiveMode.IsActive
				|| room == null
				|| container == null
				|| !GodotObject.IsInstanceValid(container)
				|| attacker == null
				|| knifeTex == null)
			{
				damageExecuted = true;
				await onHitWindowAsync();
				return;
			}

			NCreature? attackerNode = room.GetCreatureNode(attacker);
			NCreature? targetNode = primaryTarget != null ? room.GetCreatureNode(primaryTarget) : null;
			if (attackerNode == null || !GodotObject.IsInstanceValid(attackerNode))
			{
				damageExecuted = true;
				await onHitWindowAsync();
				return;
			}

			Vector2 attackerPos = attackerNode.VfxSpawnPosition;
			Vector2 origin = attackerPos + new Vector2(72f, -12f);
			Vector2 aimPos = (targetNode != null && GodotObject.IsInstanceValid(targetNode))
				? targetNode.VfxSpawnPosition
				: origin + new Vector2(680f, 0f);

			Vector2 baseDelta = aimPos - origin;
			if (baseDelta.LengthSquared() < 4f)
			{
				baseDelta = new Vector2(600f, 0f);
			}
			Vector2 baseDir = baseDelta.Normalized();

			List<Creature> aliveEnemies = attacker.CombatState?.HittableEnemies.Where((Creature e) => e.IsAlive).ToList()
				?? new List<Creature>();

			float overshoot = 95f;
			if (targetNode != null && GodotObject.IsInstanceValid(targetNode))
			{
				float dx = targetNode.VfxSpawnPosition.X - attackerPos.X;
				float dirSign = MathF.Abs(dx) >= 1f ? MathF.Sign(dx) : 1f;
				float targetForward = (targetNode.VfxSpawnPosition.X - attackerPos.X) * dirSign;
				float? nearestBehindForward = null;

				foreach (Creature enemy in aliveEnemies)
				{
					if (enemy == primaryTarget)
					{
						continue;
					}
					NCreature? enemyNode = room.GetCreatureNode(enemy);
					if (enemyNode == null || !GodotObject.IsInstanceValid(enemyNode))
					{
						continue;
					}
					float enemyForward = (enemyNode.VfxSpawnPosition.X - attackerPos.X) * dirSign;
					if (enemyForward > targetForward + 8f
						&& (!nearestBehindForward.HasValue || enemyForward < nearestBehindForward.Value))
					{
						nearestBehindForward = enemyForward;
					}
				}

				if (nearestBehindForward.HasValue)
				{
					overshoot = Mathf.Clamp((nearestBehindForward.Value - targetForward) * 0.35f, 20f, 70f);
				}
			}

			float baseDist = Mathf.Clamp(baseDelta.Length() + overshoot, 220f, 1450f);

			List<(Creature Enemy, float AlongDist)> splashTargets = new List<(Creature, float)>(piercedTargets.Count);
			foreach (Creature enemy in piercedTargets)
			{
				NCreature? node = room.GetCreatureNode(enemy);
				if (node != null && GodotObject.IsInstanceValid(node))
				{
					float alongDist = MathF.Max(0f, (node.VfxSpawnPosition - origin).Dot(baseDir));
					splashTargets.Add((enemy, alongDist));
				}
			}

			volleyRoot = new Node2D
			{
				Name = "IsaacMomsKnifeVolley",
				ZIndex = 132
			};
			container.AddChild(volleyRoot);

			float[] anglesDeg = GetSpreadAnglesDegrees(Math.Max(1, knifeCount));
			List<KnifeFlight> knives = new List<KnifeFlight>(anglesDeg.Length);
			const float baseScale = 2.85f;

			foreach (float deg in anglesDeg)
			{
				Vector2 dir = baseDir.Rotated(Mathf.DegToRad(deg));
				// Blade tip points +Y down in texture space; subtract Pi/2 so +Y aligns with flight direction.
				float rot = dir.Angle() - Mathf.Pi * 0.5f;
				Sprite2D sprite = new Sprite2D
				{
					Texture = knifeTex,
					RegionEnabled = true,
					RegionRect = KnifeRect,
					Centered = true,
					Position = origin,
					Rotation = rot,
					Scale = Vector2.One * (baseScale * 0.45f),
					Modulate = new Color(1f, 1f, 1f, 0.95f),
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest
				};
				volleyRoot.AddChild(sprite);
				knives.Add(new KnifeFlight
				{
					Sprite = sprite,
					Direction = dir,
					Apex = origin + dir * baseDist,
					FlightDistance = baseDist
				});
			}

			// Stage 1: Outbound thrust (ease-out deceleration, Isaac Mom's Knife curve)
			const int outSteps = 10;
			bool impactTriggered = false;
			HashSet<Creature> splashed = new HashSet<Creature>();
			for (int step = 1; step <= outSteps; step++)
			{
				float t = step / (float)outSteps;
				float easeOut = 1f - (1f - t) * (1f - t) * (1f - t);
				float sScale = Mathf.Lerp(baseScale * 0.55f, baseScale, Math.Min(1f, t * 2.5f));

				foreach (KnifeFlight k in knives)
				{
					if (GodotObject.IsInstanceValid(k.Sprite))
					{
						k.Sprite.Position = origin.Lerp(k.Apex, easeOut);
						k.Sprite.Scale = Vector2.One * sScale;
					}
				}

				float reachedDist = baseDist * easeOut;
				foreach ((Creature enemy, float alongDist) in splashTargets)
				{
					if (reachedDist >= alongDist)
					{
						TrySplashEnemy(room, splashed, enemy);
					}
				}

				if (!impactTriggered && step == 6)
				{
					impactTriggered = true;
					TriggerRemainingImpacts(room, splashed, piercedTargets);
					damageExecuted = true;
					await onHitWindowAsync();
				}

				await Cmd.Wait(0.022f, ignoreCombatEnd: true);
			}

			if (!damageExecuted)
			{
				TriggerRemainingImpacts(room, splashed, piercedTargets);
				damageExecuted = true;
				await onHitWindowAsync();
			}

			// Stage 2: Brief apex hang
			await Cmd.Wait(0.045f, ignoreCombatEnd: true);

			// Stage 3: Return to Isaac (ease-in acceleration, zero damage)
			const int backSteps = 9;
			for (int step = 1; step <= backSteps; step++)
			{
				float t = step / (float)backSteps;
				float easeIn = t * t;
				float sScale = Mathf.Lerp(baseScale, baseScale * 0.45f, Math.Max(0f, (t - 0.6f) / 0.4f));
				float alpha = t > 0.72f ? Mathf.Lerp(1f, 0f, (t - 0.72f) / 0.28f) : 1f;

				foreach (KnifeFlight k in knives)
				{
					if (GodotObject.IsInstanceValid(k.Sprite))
					{
						k.Sprite.Position = k.Apex.Lerp(origin, easeIn);
						k.Sprite.Scale = Vector2.One * sScale;
						k.Sprite.Modulate = new Color(1f, 1f, 1f, alpha);
					}
				}

				await Cmd.Wait(0.022f, ignoreCombatEnd: true);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayKnifeVolleyAsync failed: {ex.Message}");
		}
		finally
		{
			if (!damageExecuted)
			{
				try
				{
					await onHitWindowAsync();
				}
				catch (Exception innerEx)
				{
					Log.Error($"[IsaacPlugin] PlayKnifeVolleyAsync fallback damage failed: {innerEx}");
				}
			}
			if (volleyRoot != null && GodotObject.IsInstanceValid(volleyRoot))
			{
				volleyRoot.QueueFree();
			}
		}
	}

	private static void TrySplashEnemy(NCombatRoom room, HashSet<Creature> splashed, Creature enemy)
	{
		try
		{
			if (enemy.IsAlive && splashed.Add(enemy))
			{
				room.PlaySplashVfx(enemy, BloodRed);
			}
		}
		catch
		{
		}
	}

	private static void TriggerRemainingImpacts(
		NCombatRoom room,
		HashSet<Creature> splashed,
		IReadOnlyList<Creature> piercedTargets)
	{
		try
		{
			NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);
			foreach (Creature enemy in piercedTargets)
			{
				TrySplashEnemy(room, splashed, enemy);
			}
		}
		catch
		{
		}
	}
}
