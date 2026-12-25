using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using BindingOfTheSpire.Monsters;
using BindingOfTheSpire.Pets;
using BindingOfTheSpire.UI;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Procedurally constructs NCreatureVisuals in pure C# for all mod Monsters and Pets
/// (BabyPlum, Siren, SirenHelper, BloodPuppyPet, Fly, GuppysHairball, PunchingBag, RottenBaby),
/// eliminating all .tscn / .scn dependencies.
/// </summary>
internal static class IsaacCreatureVisualsPatch
{
	[HarmonyPatch(typeof(MonsterModel), nameof(MonsterModel.CreateVisuals))]
	private static class CreateVisualsPrefix
	{
		private static bool Prefix(MonsterModel __instance, ref NCreatureVisuals __result)
		{
			switch (__instance)
			{
				case BabyPlum:
					__result = BuildBabyPlumVisuals(isPet: false);
					return false;
				case BabyPlumPet:
					__result = BuildBabyPlumVisuals(isPet: true);
					return false;
				case Siren:
					__result = BuildSirenVisuals();
					return false;
				case SirenHelper:
					__result = BuildSirenHelperVisuals();
					return false;
				case Bumbino:
					__result = BuildBumbinoVisuals();
					return false;
				case Heretic:
					__result = BuildHereticVisuals();
					return false;
				case HereticCultist:
					__result = BuildHereticCultistVisuals();
					return false;
				case Monstro:
					__result = BuildMonstroVisuals();
					return false;
				case DukeOfFlies:
					__result = BuildDukeOfFliesVisuals();
					return false;
				case DukeAttackFly:
					__result = BuildDukeAttackFlyVisuals();
					return false;
				case GeminiContusion:
					__result = BuildGeminiContusionVisuals();
					return false;
				case GeminiSuture:
					__result = BuildGeminiSutureVisuals();
					return false;
				case BloodPuppyPet:
					__result = BuildBloodPuppyVisuals();
					return false;
				case Fly:
					__result = BuildSimpleSpriteVisuals("BlueFlyVisuals", "res://BindingOfTheSpire/pets/fly_01.png", 1.0f, new Vector2(0f, -75f), new Vector2(96f, 96f));
					return false;
				case GuppysHairball:
					__result = BuildSimpleSpriteVisuals("GuppysHairballVisuals", "res://BindingOfTheSpire/pets/guppys_hairball.png", 1.1f, new Vector2(0f, -75f), new Vector2(110f, 110f));
					return false;
				case PunchingBag:
					__result = BuildSimpleSpriteVisuals("PunchingBagVisuals", "res://BindingOfTheSpire/pets/punching_bag.png", 1.25f, new Vector2(0f, -85f), new Vector2(120f, 130f));
					return false;
				case TankFamiliarPet:
					__result = BuildSimpleSpriteVisuals("TankFamiliarVisuals", "res://BindingOfTheSpire/pets/punching_bag.png", 1.25f, new Vector2(0f, -85f), new Vector2(120f, 130f));
					return false;
				case RottenBaby:
					__result = BuildSimpleSpriteVisuals("RottenBabyVisuals", "res://BindingOfTheSpire/pets/rotten_baby.png", 1.2f, new Vector2(0f, -85f), new Vector2(110f, 120f));
					return false;
				default:
					return true;
			}
		}
	}

	private static void AttachStandardAnchors(NCreatureVisuals root, Vector2 boundsSize, float centerY, float intentY)
	{
		Control bounds = new Control
		{
			Name = "Bounds",
			Position = new Vector2(-boundsSize.X * 0.5f, -boundsSize.Y),
			Size = boundsSize,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		root.AddChild(bounds);
		bounds.Owner = root;
		bounds.UniqueNameInOwner = true;

		Marker2D intentPos = new Marker2D { Name = "IntentPos", Position = new Vector2(0f, intentY) };
		root.AddChild(intentPos);
		intentPos.Owner = root;
		intentPos.UniqueNameInOwner = true;

		Marker2D centerPos = new Marker2D { Name = "CenterPos", Position = new Vector2(0f, centerY) };
		root.AddChild(centerPos);
		centerPos.Owner = root;
		centerPos.UniqueNameInOwner = true;
	}

	private static NCreatureVisuals BuildBabyPlumVisuals(bool isPet)
	{
		NCreatureVisuals root = new NCreatureVisuals { Name = "BabyPlumCreatureVisuals" };
		PlumVisualNode visuals = isPet
			? new PlumVisualNode(2.6f, -140f)
			: new PlumVisualNode(3.6f, -190f);
		root.AddChild(visuals);
		visuals.Owner = root;
		visuals.UniqueNameInOwner = true;
		if (isPet)
		{
			AttachStandardAnchors(root, new Vector2(280f, 300f), -140f, -340f);
		}
		else
		{
			AttachStandardAnchors(root, new Vector2(380f, 400f), -190f, -445f);
		}
		return root;
	}

	private static NCreatureVisuals BuildSirenVisuals()
	{
		NCreatureVisuals root = new NCreatureVisuals { Name = "SirenCreatureVisuals" };
		SongstressVisualNode visuals = new SongstressVisualNode();
		root.AddChild(visuals);
		visuals.Owner = root;
		visuals.UniqueNameInOwner = true;
		AttachStandardAnchors(root, new Vector2(300f, 340f), -160f, -380f);
		return root;
	}

	private static NCreatureVisuals BuildSirenHelperVisuals()
	{
		CompanionVisualNode root = new CompanionVisualNode { Name = "SirenHelperVisuals" };
		Sprite2D sprite = new Sprite2D
		{
			Name = "Visuals",
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			Scale = new Vector2(3.0f, 3.0f),
			Position = new Vector2(0f, -64f),
			RegionEnabled = true,
			RegionRect = new Rect2(64f, 0f, 32f, 32f),
			FlipH = true
		};
		if (ResourceLoader.Exists("res://BindingOfTheSpire/monsters/sirenHelper.png"))
		{
			sprite.Texture = ResourceLoader.Load<Texture2D>("res://BindingOfTheSpire/monsters/sirenHelper.png");
		}
		root.AddChild(sprite);
		sprite.Owner = root;
		sprite.UniqueNameInOwner = true;
		AttachStandardAnchors(root, new Vector2(110f, 120f), -64f, -145f);
		return root;
	}

	private static NCreatureVisuals BuildBumbinoVisuals()
	{
		NCreatureVisuals root = new NCreatureVisuals { Name = "BumbinoCreatureVisuals" };
		BumbinoVisualNode visuals = new BumbinoVisualNode();
		root.AddChild(visuals);
		visuals.Owner = root;
		visuals.UniqueNameInOwner = true;
		AttachStandardAnchors(root, new Vector2(320f, 340f), -150f, -360f);
		return root;
	}

	private static NCreatureVisuals BuildHereticVisuals()
	{
		NCreatureVisuals root = new NCreatureVisuals { Name = "HereticCreatureVisuals" };
		HereticVisualNode visuals = new HereticVisualNode();
		root.AddChild(visuals);
		visuals.Owner = root;
		visuals.UniqueNameInOwner = true;
		AttachStandardAnchors(root, new Vector2(340f, 380f), -180f, -410f);
		return root;
	}

	private static NCreatureVisuals BuildHereticCultistVisuals()
	{
		NCreatureVisuals root = new NCreatureVisuals { Name = "HereticCultistCreatureVisuals" };
		HereticCultistVisualNode visuals = new HereticCultistVisualNode();
		root.AddChild(visuals);
		visuals.Owner = root;
		visuals.UniqueNameInOwner = true;
		AttachStandardAnchors(root, new Vector2(160f, 190f), -110f, -215f);
		return root;
	}

	private static NCreatureVisuals BuildMonstroVisuals()
	{
		NCreatureVisuals root = new NCreatureVisuals { Name = "MonstroCreatureVisuals" };
		MonstroVisualNode visuals = new MonstroVisualNode();
		root.AddChild(visuals);
		visuals.Owner = root;
		visuals.UniqueNameInOwner = true;
		AttachStandardAnchors(root, new Vector2(380f, 390f), -180f, -420f);
		return root;
	}

	private static NCreatureVisuals BuildDukeOfFliesVisuals()
	{
		NCreatureVisuals root = new NCreatureVisuals { Name = "DukeOfFliesCreatureVisuals" };
		DukeOfFliesVisualNode visuals = new DukeOfFliesVisualNode();
		root.AddChild(visuals);
		visuals.Owner = root;
		visuals.UniqueNameInOwner = true;
		AttachStandardAnchors(root, new Vector2(360f, 380f), -185f, -410f);
		return root;
	}

	private static NCreatureVisuals BuildDukeAttackFlyVisuals()
	{
		NCreatureVisuals root = new NCreatureVisuals { Name = "DukeAttackFlyCreatureVisuals" };
		DukeAttackFlyVisualNode visuals = new DukeAttackFlyVisualNode();
		root.AddChild(visuals);
		visuals.Owner = root;
		visuals.UniqueNameInOwner = true;
		AttachStandardAnchors(root, new Vector2(150f, 150f), -75f, -175f);
		return root;
	}

	private static NCreatureVisuals BuildGeminiContusionVisuals()
	{
		NCreatureVisuals root = new NCreatureVisuals { Name = "GeminiContusionCreatureVisuals" };
		GeminiContusionVisualNode visuals = new GeminiContusionVisualNode();
		root.AddChild(visuals);
		visuals.Owner = root;
		visuals.UniqueNameInOwner = true;
		AttachStandardAnchors(root, new Vector2(300f, 340f), -165f, -370f);
		return root;
	}

	private static NCreatureVisuals BuildGeminiSutureVisuals()
	{
		NCreatureVisuals root = new NCreatureVisuals { Name = "GeminiSutureCreatureVisuals" };
		GeminiSutureVisualNode visuals = new GeminiSutureVisualNode();
		root.AddChild(visuals);
		visuals.Owner = root;
		visuals.UniqueNameInOwner = true;
		AttachStandardAnchors(root, new Vector2(200f, 220f), -105f, -245f);
		return root;
	}

	private static NCreatureVisuals BuildSimpleSpriteVisuals(string rootName, string texPath, float scale, Vector2 spritePos, Vector2 boundsSize)
	{
		CompanionVisualNode root = new CompanionVisualNode { Name = rootName };
		Sprite2D sprite = new Sprite2D
		{
			Name = "Visuals",
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			Scale = new Vector2(scale, scale),
			Position = spritePos
		};
		if (ResourceLoader.Exists(texPath))
		{
			sprite.Texture = ResourceLoader.Load<Texture2D>(texPath);
		}
		root.AddChild(sprite);
		sprite.Owner = root;
		sprite.UniqueNameInOwner = true;
		AttachStandardAnchors(root, boundsSize, spritePos.Y, -boundsSize.Y - 30f);
		return root;
	}

	private static NCreatureVisuals BuildBloodPuppyVisuals()
	{
		CompanionVisualNode root = new CompanionVisualNode { Name = "BloodPuppyVisuals" };
		Sprite2D sprite = new Sprite2D
		{
			Name = "Visuals",
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			Scale = new Vector2(1.25f, 1.25f),
			Position = new Vector2(0f, -85f)
		};
		Texture2D? lv1 = LoadTex("res://BindingOfTheSpire/pets/bloodPuppy1.png");
		Texture2D? lv2 = LoadTex("res://BindingOfTheSpire/pets/bloodPuppy2.png") ?? lv1;
		Texture2D? lv2Rush = LoadTex("res://BindingOfTheSpire/pets/bloodPuppy2Rush.png") ?? lv2;
		Texture2D? lv3 = LoadTex("res://BindingOfTheSpire/pets/bloodPuppy3.png") ?? lv2;
		Texture2D? lv3Rush = LoadTex("res://BindingOfTheSpire/pets/bloodPuppy3Rush.png") ?? lv3;
		sprite.Texture = lv1;
		root.AddChild(sprite);
		sprite.Owner = root;
		sprite.UniqueNameInOwner = true;

		AnimationPlayer animPlayer = new AnimationPlayer { Name = "AnimationPlayer" };
		root.AddChild(animPlayer);
		animPlayer.Owner = root;
		animPlayer.RootNode = new NodePath("..");

		AnimationLibrary lib = new AnimationLibrary();
		lib.AddAnimation("idle_1", MakePuppyAnim(lv1, bounceY: 6f, period: 0.7f));
		lib.AddAnimation("idle_2", MakePuppyAnim(lv2, bounceY: 8f, period: 0.55f));
		lib.AddAnimation("idle_3", MakePuppyAnim(lv3, bounceY: 10f, period: 0.45f));
		lib.AddAnimation("rush_2", MakePuppyAnim(lv2Rush, bounceY: 4f, period: 0.22f));
		lib.AddAnimation("rush_3", MakePuppyAnim(lv3Rush, bounceY: 5f, period: 0.18f));
		animPlayer.AddAnimationLibrary(new StringName(string.Empty), lib);
		animPlayer.Play("idle_1");

		AttachStandardAnchors(root, new Vector2(130f, 140f), -85f, -170f);
		return root;
	}

	private static Texture2D? LoadTex(string path)
	{
		return ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
	}

	private static Animation MakePuppyAnim(Texture2D? tex, float bounceY, float period)
	{
		Animation anim = new Animation
		{
			Length = period,
			LoopMode = Animation.LoopModeEnum.Linear
		};
		if (tex != null)
		{
			int texTrack = anim.AddTrack(Animation.TrackType.Value);
			anim.TrackSetPath(texTrack, new NodePath("Visuals:texture"));
			anim.ValueTrackSetUpdateMode(texTrack, Animation.UpdateMode.Discrete);
			anim.TrackInsertKey(texTrack, 0.0, tex);
		}
		int posTrack = anim.AddTrack(Animation.TrackType.Value);
		anim.TrackSetPath(posTrack, new NodePath("Visuals:position"));
		anim.TrackInsertKey(posTrack, 0.0, new Vector2(0f, -85f));
		anim.TrackInsertKey(posTrack, period * 0.5, new Vector2(0f, -85f - bounceY));
		anim.TrackInsertKey(posTrack, period, new Vector2(0f, -85f));
		return anim;
	}
}
