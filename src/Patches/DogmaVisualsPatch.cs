using System;
using System.Linq;
using BindingOfTheSpire.Utils;
using BindingOfTheSpire.Encounters;
using BindingOfTheSpire.Monsters;
using BindingOfTheSpire.UI;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Builds Dogma's NCreatureVisuals procedurally in C# with DogmaVisualController (TV-static shader,
/// dynamic TV tether/chain, orbiting Phase 1 fetus, Phase 2 levitation, and hit reactions)
/// and installs Isaac's Home living room background after NCombatRoom.SetUpBackground.
/// </summary>
internal static class DogmaVisualsPatch
{
	private const string TvXmlPath = "res://BindingOfTheSpire/monsters/950.001_dogma_tv.xml";
	private const string FetusXmlPath = "res://BindingOfTheSpire/monsters/950.000_dogma.xml";
	private const string AngelXmlPath = "res://BindingOfTheSpire/monsters/950.002_dogma_angel.xml";

	[HarmonyPatch(typeof(MonsterModel), nameof(MonsterModel.CreateVisuals))]
	private static class CreateVisualsPrefix
	{
		private static bool Prefix(MonsterModel __instance, ref NCreatureVisuals __result)
		{
			if (__instance is not Dogma)
			{
				return true;
			}
			__result = BuildDogmaVisuals();
			return false;
		}
	}

	[HarmonyPatch(typeof(NCombatRoom), "SetUpBackground", new[] { typeof(IRunState) })]
	private static class SetUpBackgroundPostfix
	{
		private static void Postfix()
		{
			CombatState? combat = CombatManager.Instance?.DebugOnlyGetState();
			if (combat == null)
			{
				return;
			}
			bool isDogmaFight = combat.Encounter is DogmaBoss
				|| combat.Enemies.Any((c) => c?.Monster is Dogma);
			if (isDogmaFight)
			{
				DogmaVfxHelper.AttachHomeBackground();
			}
		}
	}

	internal static NCreatureVisuals BuildDogmaVisuals()
	{
		NCreatureVisuals root = new NCreatureVisuals
		{
			Name = "DogmaVisuals"
		};

		DogmaVisualController visuals = new DogmaVisualController
		{
			Name = "Visuals",
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			Scale = new Vector2(2.6f, 2.6f),
			Position = new Vector2(0f, -155f)
		};
		root.AddChild(visuals);
		visuals.Owner = root;
		visuals.UniqueNameInOwner = true;

		Node2D tvPivot = CreatePivot(root, visuals, "TvPivot", new Vector2(18f, 38f), visible: true);
		Node2D fetusPivot = CreatePivot(root, visuals, "FetusPivot", new Vector2(-36f, -18f), visible: true);
		Node2D angelPivot = CreatePivot(root, visuals, "AngelPivot", new Vector2(0f, 4f), visible: false);

		DogmaAnm2Actor tvActor = CreateAnm2Actor(root, tvPivot, "TvActor", "TvAnimationPlayer", Vector2.Zero, visible: true);
		DogmaAnm2Actor fetusActor = CreateAnm2Actor(root, fetusPivot, "FetusActor", "FetusAnimationPlayer", Vector2.Zero, visible: true);
		DogmaAnm2Actor angelActor = CreateAnm2Actor(root, angelPivot, "AngelActor", "AngelAnimationPlayer", Vector2.Zero, visible: true);

		LoadActorSafe(TvXmlPath, tvActor, "TvAnimationPlayer", playIdle: true);
		LoadActorSafe(FetusXmlPath, fetusActor, "FetusAnimationPlayer", playIdle: true);
		LoadActorSafe(AngelXmlPath, angelActor, "AngelAnimationPlayer", playIdle: false);

		// Apply authentic Repentance TV-static shader, hide tv_light haze, face player, and attach dynamic TV chain
		visuals.AttachActors(tvPivot, fetusPivot, angelPivot, tvActor, fetusActor, angelActor);

		Control bounds = new Control
		{
			Name = "Bounds",
			Position = new Vector2(-170f, -380f),
			Size = new Vector2(340f, 395f),
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		root.AddChild(bounds);
		bounds.Owner = root;
		bounds.UniqueNameInOwner = true;

		Marker2D intentPos = new Marker2D
		{
			Name = "IntentPos",
			Position = new Vector2(0f, -435f)
		};
		root.AddChild(intentPos);
		intentPos.Owner = root;
		intentPos.UniqueNameInOwner = true;

		Marker2D centerPos = new Marker2D
		{
			Name = "CenterPos",
			Position = new Vector2(0f, -185f)
		};
		root.AddChild(centerPos);
		centerPos.Owner = root;
		centerPos.UniqueNameInOwner = true;

		Marker2D talkPos = new Marker2D
		{
			Name = "TalkPos",
			Position = new Vector2(-160f, -320f)
		};
		root.AddChild(talkPos);
		talkPos.Owner = root;
		talkPos.UniqueNameInOwner = true;

		Marker2D orbPos = new Marker2D
		{
			Name = "OrbPos",
			Position = new Vector2(0f, -225f)
		};
		root.AddChild(orbPos);
		orbPos.Owner = root;
		orbPos.UniqueNameInOwner = true;

		return root;
	}

	private static Node2D CreatePivot(Node sceneRoot, Node parent, string name, Vector2 position, bool visible)
	{
		Node2D pivot = new Node2D
		{
			Name = name,
			Position = position,
			Visible = visible
		};
		parent.AddChild(pivot);
		pivot.Owner = sceneRoot;
		return pivot;
	}

	private static DogmaAnm2Actor CreateAnm2Actor(
		Node sceneRoot,
		Node parent,
		string actorName,
		string animPlayerName,
		Vector2 position,
		bool visible)
	{
		DogmaAnm2Actor actor = new DogmaAnm2Actor
		{
			Name = actorName,
			Position = position,
			Visible = visible,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		parent.AddChild(actor);
		actor.Owner = sceneRoot;

		AnimationPlayer animPlayer = new AnimationPlayer
		{
			Name = animPlayerName
		};
		actor.AddChild(animPlayer);
		animPlayer.Owner = sceneRoot;
		animPlayer.UniqueNameInOwner = true;
		actor.AnimationPlayer = animPlayer;
		return actor;
	}

	private static void LoadActorSafe(string xmlPath, DogmaAnm2Actor actor, string animPlayerName, bool playIdle)
	{
		try
		{
			IsaacAnm2Loader.LoadAnimatedActor(xmlPath, actor, animPlayerName);
			if (playIdle)
			{
				actor.PlayAnim("Idle");
			}
			else if (actor.AnimationPlayer != null && GodotObject.IsInstanceValid(actor.AnimationPlayer))
			{
				actor.AnimationPlayer.Stop();
			}
		}
		catch (Exception ex)
		{
			Log.Error($"[IsaacPlugin][Dogma] Failed to load Anm2 actor '{xmlPath}': {ex}");
		}
	}
}
