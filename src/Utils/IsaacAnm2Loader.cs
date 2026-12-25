using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;
using Godot;
using MegaCrit.Sts2.Core.Logging;

namespace BindingOfTheSpire.Utils;

/// <summary>
/// Built-in Godot 4 ANM2 XML loader and AnimationPlayer builder for IsaacPlugin.
/// Parses standard Binding of Isaac .anm2 XML files (Spritesheets, Layers, RootAnimation,
/// LayerAnimations, and Triggers) directly into Godot Sprite2D nodes and AnimationPlayer libraries.
/// </summary>
public interface IAnm2EventReceiver
{
	void OnAnm2Event(string eventName);
}

public static class IsaacAnm2Loader
{
	private sealed class LayerInfo
	{
		public int Id { get; init; }
		public string RawName { get; init; } = string.Empty;
		public string NodeName { get; init; } = string.Empty;
		public int SpritesheetId { get; init; }
		public Sprite2D Sprite { get; init; } = null!;
	}

	private sealed class FrameData
	{
		public float XPosition { get; init; }
		public float YPosition { get; init; }
		public float XPivot { get; init; }
		public float YPivot { get; init; }
		public float XCrop { get; init; }
		public float YCrop { get; init; }
		public float Width { get; init; }
		public float Height { get; init; }
		public float XScale { get; init; } = 100f;
		public float YScale { get; init; } = 100f;
		public float Rotation { get; init; }
		public int Delay { get; init; } = 1;
		public bool Visible { get; init; } = true;
		public bool Interpolated { get; init; }
		public Color Modulate { get; init; } = Colors.White;
	}

	/// <summary>
	/// Loads an ANM2 XML definition into the target actor node by creating/updating Sprite2D layer nodes
	/// and populating the specified Godot AnimationPlayer with an AnimationLibrary.
	/// </summary>
	public static void LoadAnimatedActor(string xmlPath, Node actor, string animPlayerName = "AnimationPlayer")
	{
		if (string.IsNullOrWhiteSpace(xmlPath))
		{
			throw new ArgumentException("ANM2 XML path cannot be null or empty.", nameof(xmlPath));
		}
		if (actor == null || !GodotObject.IsInstanceValid(actor))
		{
			throw new ArgumentNullException(nameof(actor));
		}

		string xmlText = ReadGodotTextFile(xmlPath);
		XDocument doc = XDocument.Parse(xmlText);
		XElement? rootElem = doc.Root;
		if (rootElem == null)
		{
			throw new InvalidOperationException($"ANM2 XML has no root element: {xmlPath}");
		}

		XElement? infoElem = rootElem.Element("Info");
		double fps = ParseDouble(infoElem?.Attribute("Fps"), 30.0);
		if (fps <= 0.0)
		{
			fps = 30.0;
		}
		double frameDuration = 1.0 / fps;

		string baseDir = GetGodotDirectory(xmlPath);
		XElement? contentElem = rootElem.Element("Content");

		Dictionary<int, Texture2D?> spritesheets = LoadSpritesheets(contentElem, baseDir, xmlPath);
		List<LayerInfo> layers = BuildLayerSprites(contentElem, spritesheets, actor);
		Dictionary<int, LayerInfo> layerById = new Dictionary<int, LayerInfo>(layers.Count);
		foreach (LayerInfo layer in layers)
		{
			layerById[layer.Id] = layer;
		}

		Dictionary<int, string> eventsById = ParseEvents(contentElem);

		AnimationPlayer animPlayer = ResolveOrCreateAnimationPlayer(actor, animPlayerName);
		animPlayer.RootNode = new NodePath("..");

		AnimationLibrary library = new AnimationLibrary();
		XElement? animationsElem = rootElem.Element("Animations");
		string defaultAnim = animationsElem?.Attribute("DefaultAnimation")?.Value ?? string.Empty;
		Dictionary<string, List<(double Time, string EventName)>> managedTriggers = new(StringComparer.Ordinal);

		if (animationsElem != null)
		{
			foreach (XElement animElem in animationsElem.Elements("Animation"))
			{
				string animName = animElem.Attribute("Name")?.Value ?? string.Empty;
				if (string.IsNullOrWhiteSpace(animName))
				{
					continue;
				}

				Animation anim = BuildAnimation(animElem, frameDuration, layers, layerById, eventsById, actor, managedTriggers, animName);
				library.AddAnimation(new StringName(animName), anim);
			}
		}

		StringName defaultLibKey = new StringName(string.Empty);
		if (animPlayer.HasAnimationLibrary(defaultLibKey))
		{
			animPlayer.RemoveAnimationLibrary(defaultLibKey);
		}
		animPlayer.AddAnimationLibrary(defaultLibKey, library);

		if (actor is IAnm2EventReceiver receiver && managedTriggers.Count > 0)
		{
			AttachManagedTriggerDispatcher(actor, animPlayer, receiver, managedTriggers);
		}

		if (!string.IsNullOrWhiteSpace(defaultAnim) && animPlayer.HasAnimation(defaultAnim))
		{
			animPlayer.Play(defaultAnim);
		}
	}

	private static string ReadGodotTextFile(string resPath)
	{
		using FileAccess? file = FileAccess.Open(resPath, FileAccess.ModeFlags.Read);
		if (file == null)
		{
			Error err = FileAccess.GetOpenError();
			throw new InvalidOperationException($"Failed to open ANM2 XML '{resPath}' (Godot error: {err}).");
		}
		return file.GetAsText();
	}

	private static string GetGodotDirectory(string resPath)
	{
		string normalized = resPath.Replace('\\', '/');
		int lastSlash = normalized.LastIndexOf('/');
		return lastSlash >= 0 ? normalized.Substring(0, lastSlash) : "res://";
	}

	private static string CombineGodotPath(string baseDir, string relativePath)
	{
		string cleanRel = relativePath.Replace('\\', '/').Trim();
		if (cleanRel.StartsWith("res://", StringComparison.OrdinalIgnoreCase)
			|| cleanRel.StartsWith("user://", StringComparison.OrdinalIgnoreCase))
		{
			return cleanRel;
		}

		while (cleanRel.StartsWith("./", StringComparison.Ordinal))
		{
			cleanRel = cleanRel.Substring(2);
		}
		cleanRel = cleanRel.TrimStart('/');
		string cleanBase = baseDir.TrimEnd('/');
		return $"{cleanBase}/{cleanRel}";
	}

	private static Dictionary<int, Texture2D?> LoadSpritesheets(XElement? contentElem, string baseDir, string xmlPath)
	{
		Dictionary<int, Texture2D?> result = new Dictionary<int, Texture2D?>();
		XElement? sheetsElem = contentElem?.Element("Spritesheets");
		if (sheetsElem == null)
		{
			return result;
		}

		foreach (XElement sheetElem in sheetsElem.Elements("Spritesheet"))
		{
			int id = ParseInt(sheetElem.Attribute("Id"), -1);
			string rawPath = sheetElem.Attribute("Path")?.Value ?? string.Empty;
			if (id < 0)
			{
				continue;
			}

			Texture2D? tex = null;
			if (!string.IsNullOrWhiteSpace(rawPath))
			{
				string fullPath = CombineGodotPath(baseDir, rawPath);
				if (ResourceLoader.Exists(fullPath))
				{
					tex = ResourceLoader.Load<Texture2D>(fullPath);
				}
				else
				{
					string fileName = System.IO.Path.GetFileName(rawPath.Replace('\\', '/'));
					if (!string.IsNullOrWhiteSpace(fileName))
					{
						string fallbackPath = CombineGodotPath(baseDir, fileName);
						if (!string.Equals(fallbackPath, fullPath, StringComparison.OrdinalIgnoreCase) && ResourceLoader.Exists(fallbackPath))
						{
							tex = ResourceLoader.Load<Texture2D>(fallbackPath);
						}
					}
				}
				if (tex == null)
				{
					Log.Warn($"[IsaacPlugin][Anm2] Failed to load spritesheet '{fullPath}' referenced by '{xmlPath}'.");
				}
			}
			result[id] = tex;
		}

		return result;
	}

	private static List<LayerInfo> BuildLayerSprites(
		XElement? contentElem,
		Dictionary<int, Texture2D?> spritesheets,
		Node actor)
	{
		List<LayerInfo> layers = new List<LayerInfo>();
		XElement? layersElem = contentElem?.Element("Layers");
		if (layersElem == null)
		{
			return layers;
		}

		HashSet<string> usedNames = new HashSet<string>(StringComparer.Ordinal);
		int index = 0;

		foreach (XElement layerElem in layersElem.Elements("Layer"))
		{
			int id = ParseInt(layerElem.Attribute("Id"), index);
			string rawName = layerElem.Attribute("Name")?.Value ?? $"layer_{id}";
			int sheetId = ParseInt(layerElem.Attribute("SpritesheetId"), 0);

			string sanitized = SanitizeNodeName(rawName, id);
			string nodeName = sanitized;
			int suffix = 1;
			while (!usedNames.Add(nodeName))
			{
				nodeName = $"{sanitized}_{id}_{suffix++}";
			}

			Sprite2D? sprite = actor.GetNodeOrNull<Sprite2D>(nodeName);
			if (sprite == null)
			{
				sprite = new Sprite2D
				{
					Name = nodeName
				};
				actor.AddChild(sprite);
				if (actor.Owner != null)
				{
					sprite.Owner = actor.Owner;
				}
			}

			sprite.Centered = false;
			sprite.RegionEnabled = true;
			sprite.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
			sprite.Visible = false;
			sprite.ZIndex = index;

			if (spritesheets.TryGetValue(sheetId, out Texture2D? tex) && tex != null)
			{
				sprite.Texture = tex;
			}

			layers.Add(new LayerInfo
			{
				Id = id,
				RawName = rawName,
				NodeName = nodeName,
				SpritesheetId = sheetId,
				Sprite = sprite
			});
			index++;
		}

		return layers;
	}

	private static string SanitizeNodeName(string rawName, int layerId)
	{
		if (string.IsNullOrWhiteSpace(rawName))
		{
			return $"layer_{layerId}";
		}

		char[] chars = rawName.Trim().ToCharArray();
		for (int i = 0; i < chars.Length; i++)
		{
			char c = chars[i];
			if (c == ':' || c == '@' || c == '/' || c == '"' || c == '%' || c == '*' || c == '.')
			{
				chars[i] = '_';
			}
		}

		string cleaned = new string(chars).Trim();
		return string.IsNullOrEmpty(cleaned) ? $"layer_{layerId}" : cleaned;
	}

	private static Dictionary<int, string> ParseEvents(XElement? contentElem)
	{
		Dictionary<int, string> result = new Dictionary<int, string>();
		XElement? eventsElem = contentElem?.Element("Events");
		if (eventsElem == null)
		{
			return result;
		}

		foreach (XElement evElem in eventsElem.Elements("Event"))
		{
			int id = ParseInt(evElem.Attribute("Id"), -1);
			string name = evElem.Attribute("Name")?.Value ?? string.Empty;
			if (id >= 0 && !string.IsNullOrWhiteSpace(name))
			{
				result[id] = name.Trim();
			}
		}

		return result;
	}

	private static AnimationPlayer ResolveOrCreateAnimationPlayer(Node actor, string animPlayerName)
	{
		string resolvedName = string.IsNullOrWhiteSpace(animPlayerName) ? "AnimationPlayer" : animPlayerName;

		AnimationPlayer? existing = actor.GetNodeOrNull<AnimationPlayer>(resolvedName)
			?? actor.GetNodeOrNull<AnimationPlayer>("%" + resolvedName);
		if (existing != null)
		{
			return existing;
		}

		AnimationPlayer created = new AnimationPlayer
		{
			Name = resolvedName
		};
		actor.AddChild(created);
		if (actor.Owner != null)
		{
			created.Owner = actor.Owner;
		}
		return created;
	}

	private static Animation BuildAnimation(
		XElement animElem,
		double frameDuration,
		List<LayerInfo> allLayers,
		Dictionary<int, LayerInfo> layerById,
		Dictionary<int, string> eventsById,
		Node actor,
		Dictionary<string, List<(double Time, string EventName)>> managedTriggers,
		string animName)
	{
		int frameNum = Math.Max(1, ParseInt(animElem.Attribute("FrameNum"), 1));
		bool loop = ParseBool(animElem.Attribute("Loop"), false);
		double totalLength = frameNum * frameDuration;

		Animation anim = new Animation
		{
			Length = (float)totalLength,
			LoopMode = loop ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None,
			Step = (float)frameDuration
		};

		// RootAnimation: only author tracks when frames deviate from identity so external actor positioning isn't overwritten.
		XElement? rootAnimElem = animElem.Element("RootAnimation");
		if (rootAnimElem != null)
		{
			List<FrameData> rootFrames = ParseFrames(rootAnimElem, isLayerFrame: false);
			if (HasNonIdentityRootFrames(rootFrames))
			{
				AddRootAnimationTracks(anim, rootFrames, frameDuration, totalLength, loop);
			}
		}

		// LayerAnimations: author per-layer sprite region, pivot offset, transform, color, visibility, and draw order.
		HashSet<int> animatedLayerIds = new HashSet<int>();
		XElement? layerAnimsElem = animElem.Element("LayerAnimations");
		int zOrder = 0;

		if (layerAnimsElem != null)
		{
			foreach (XElement layerAnimElem in layerAnimsElem.Elements("LayerAnimation"))
			{
				int layerId = ParseInt(layerAnimElem.Attribute("LayerId"), -1);
				if (!layerById.TryGetValue(layerId, out LayerInfo? layer))
				{
					continue;
				}

				animatedLayerIds.Add(layerId);
				bool layerVisible = ParseBool(layerAnimElem.Attribute("Visible"), true);
				List<FrameData> frames = ParseFrames(layerAnimElem, isLayerFrame: true);

				if (!layerVisible || frames.Count == 0)
				{
					int visTrack = CreateDiscreteTrack(anim, $"{layer.NodeName}:visible");
					anim.TrackInsertKey(visTrack, 0.0, false);
				}
				else
				{
					AddLayerAnimationTracks(anim, layer.NodeName, frames, zOrder, frameDuration, totalLength, loop);
				}

				zOrder++;
			}
		}

		// Hide any declared layer omitted from this animation's LayerAnimations block.
		foreach (LayerInfo layer in allLayers)
		{
			if (!animatedLayerIds.Contains(layer.Id))
			{
				int visTrack = CreateDiscreteTrack(anim, $"{layer.NodeName}:visible");
				anim.TrackInsertKey(visTrack, 0.0, false);
			}
		}

		// Triggers: dispatch via IAnm2EventReceiver if implemented, otherwise fallback to Godot Method tracks.
		AddTriggerTrack(anim, animElem.Element("Triggers"), eventsById, actor, frameDuration, totalLength, loop, managedTriggers, animName);

		return anim;
	}

	private static List<FrameData> ParseFrames(XElement containerElem, bool isLayerFrame)
	{
		List<FrameData> list = new List<FrameData>();
		foreach (XElement f in containerElem.Elements("Frame"))
		{
			float rTint = ParseFloat(f.Attribute("RedTint"), 255f);
			float gTint = ParseFloat(f.Attribute("GreenTint"), 255f);
			float bTint = ParseFloat(f.Attribute("BlueTint"), 255f);
			float aTint = ParseFloat(f.Attribute("AlphaTint"), 255f);
			float rOff = ParseFloat(f.Attribute("RedOffset"), 0f);
			float gOff = ParseFloat(f.Attribute("GreenOffset"), 0f);
			float bOff = ParseFloat(f.Attribute("BlueOffset"), 0f);

			list.Add(new FrameData
			{
				XPosition = ParseFloat(f.Attribute("XPosition"), 0f),
				YPosition = ParseFloat(f.Attribute("YPosition"), 0f),
				XPivot = isLayerFrame ? ParseFloat(f.Attribute("XPivot"), 0f) : 0f,
				YPivot = isLayerFrame ? ParseFloat(f.Attribute("YPivot"), 0f) : 0f,
				XCrop = isLayerFrame ? ParseFloat(f.Attribute("XCrop"), 0f) : 0f,
				YCrop = isLayerFrame ? ParseFloat(f.Attribute("YCrop"), 0f) : 0f,
				Width = isLayerFrame ? ParseFloat(f.Attribute("Width"), 0f) : 0f,
				Height = isLayerFrame ? ParseFloat(f.Attribute("Height"), 0f) : 0f,
				XScale = ParseFloat(f.Attribute("XScale"), 100f),
				YScale = ParseFloat(f.Attribute("YScale"), 100f),
				Rotation = ParseFloat(f.Attribute("Rotation"), 0f),
				Delay = Math.Max(1, ParseInt(f.Attribute("Delay"), 1)),
				Visible = ParseBool(f.Attribute("Visible"), true),
				Interpolated = ParseBool(f.Attribute("Interpolated"), false),
				Modulate = ComputeFrameColor(rTint, gTint, bTint, aTint, rOff, gOff, bOff)
			});
		}
		return list;
	}

	private static bool HasNonIdentityRootFrames(List<FrameData> frames)
	{
		foreach (FrameData f in frames)
		{
			if (Math.Abs(f.XPosition) > 0.001f
				|| Math.Abs(f.YPosition) > 0.001f
				|| Math.Abs(f.XScale - 100f) > 0.001f
				|| Math.Abs(f.YScale - 100f) > 0.001f
				|| Math.Abs(f.Rotation) > 0.001f
				|| !f.Visible
				|| !ColorsClose(f.Modulate, Colors.White))
			{
				return true;
			}
		}
		return false;
	}

	private static void AddRootAnimationTracks(
		Animation anim,
		List<FrameData> frames,
		double frameDuration,
		double totalLength,
		bool loop)
	{
		int posTrack = CreateContinuousTrack(anim, ".:position");
		int scaleTrack = CreateContinuousTrack(anim, ".:scale");
		int rotTrack = CreateContinuousTrack(anim, ".:rotation");
		int modTrack = CreateContinuousTrack(anim, ".:modulate");
		int visTrack = CreateDiscreteTrack(anim, ".:visible");

		double holdEps = Math.Min(frameDuration * 0.01, 0.0002);
		int curFrame = 0;

		for (int i = 0; i < frames.Count; i++)
		{
			FrameData f = frames[i];
			double t = curFrame * frameDuration;
			double tEnd = (curFrame + f.Delay) * frameDuration;

			Vector2 pos = new Vector2(f.XPosition, f.YPosition);
			Vector2 scale = new Vector2(f.XScale / 100f, f.YScale / 100f);
			float rot = Mathf.DegToRad(f.Rotation);

			anim.TrackInsertKey(posTrack, t, pos);
			anim.TrackInsertKey(scaleTrack, t, scale);
			anim.TrackInsertKey(rotTrack, t, rot);
			anim.TrackInsertKey(modTrack, t, f.Modulate);
			anim.TrackInsertKey(visTrack, t, f.Visible);

			if (!f.Interpolated && i + 1 < frames.Count)
			{
				double tHold = tEnd - holdEps;
				if (tHold > t)
				{
					anim.TrackInsertKey(posTrack, tHold, pos);
					anim.TrackInsertKey(scaleTrack, tHold, scale);
					anim.TrackInsertKey(rotTrack, tHold, rot);
					anim.TrackInsertKey(modTrack, tHold, f.Modulate);
				}
			}

			curFrame += f.Delay;
		}

		if (loop && frames.Count > 1 && frames[^1].Interpolated)
		{
			FrameData first = frames[0];
			double tLoopEnd = Math.Min(curFrame * frameDuration, totalLength);
			anim.TrackInsertKey(posTrack, tLoopEnd, new Vector2(first.XPosition, first.YPosition));
			anim.TrackInsertKey(scaleTrack, tLoopEnd, new Vector2(first.XScale / 100f, first.YScale / 100f));
			anim.TrackInsertKey(rotTrack, tLoopEnd, Mathf.DegToRad(first.Rotation));
			anim.TrackInsertKey(modTrack, tLoopEnd, first.Modulate);
		}
	}

	private static void AddLayerAnimationTracks(
		Animation anim,
		string nodeName,
		List<FrameData> frames,
		int zOrder,
		double frameDuration,
		double totalLength,
		bool loop)
	{
		int zTrack = CreateDiscreteTrack(anim, $"{nodeName}:z_index");
		anim.TrackInsertKey(zTrack, 0.0, zOrder);

		int regionTrack = CreateDiscreteTrack(anim, $"{nodeName}:region_rect");
		int offsetTrack = CreateDiscreteTrack(anim, $"{nodeName}:offset");
		int visTrack = CreateDiscreteTrack(anim, $"{nodeName}:visible");

		int posTrack = CreateContinuousTrack(anim, $"{nodeName}:position");
		int scaleTrack = CreateContinuousTrack(anim, $"{nodeName}:scale");
		int rotTrack = CreateContinuousTrack(anim, $"{nodeName}:rotation");
		int modTrack = CreateContinuousTrack(anim, $"{nodeName}:modulate");

		double holdEps = Math.Min(frameDuration * 0.01, 0.0002);
		int curFrame = 0;

		for (int i = 0; i < frames.Count; i++)
		{
			FrameData f = frames[i];
			double t = curFrame * frameDuration;
			double tEnd = (curFrame + f.Delay) * frameDuration;

			Rect2 region = new Rect2(f.XCrop, f.YCrop, f.Width, f.Height);
			Vector2 offset = new Vector2(-f.XPivot, -f.YPivot);
			Vector2 pos = new Vector2(f.XPosition, f.YPosition);
			Vector2 scale = new Vector2(f.XScale / 100f, f.YScale / 100f);
			float rot = Mathf.DegToRad(f.Rotation);

			anim.TrackInsertKey(regionTrack, t, region);
			anim.TrackInsertKey(offsetTrack, t, offset);
			anim.TrackInsertKey(visTrack, t, f.Visible);
			anim.TrackInsertKey(posTrack, t, pos);
			anim.TrackInsertKey(scaleTrack, t, scale);
			anim.TrackInsertKey(rotTrack, t, rot);
			anim.TrackInsertKey(modTrack, t, f.Modulate);

			if (!f.Interpolated && i + 1 < frames.Count)
			{
				double tHold = tEnd - holdEps;
				if (tHold > t)
				{
					anim.TrackInsertKey(posTrack, tHold, pos);
					anim.TrackInsertKey(scaleTrack, tHold, scale);
					anim.TrackInsertKey(rotTrack, tHold, rot);
					anim.TrackInsertKey(modTrack, tHold, f.Modulate);
				}
			}

			curFrame += f.Delay;
		}

		if (loop && frames.Count > 1 && frames[^1].Interpolated)
		{
			FrameData first = frames[0];
			double tLoopEnd = Math.Min(curFrame * frameDuration, totalLength);
			anim.TrackInsertKey(posTrack, tLoopEnd, new Vector2(first.XPosition, first.YPosition));
			anim.TrackInsertKey(scaleTrack, tLoopEnd, new Vector2(first.XScale / 100f, first.YScale / 100f));
			anim.TrackInsertKey(rotTrack, tLoopEnd, Mathf.DegToRad(first.Rotation));
			anim.TrackInsertKey(modTrack, tLoopEnd, first.Modulate);
		}
	}

	private static void AddTriggerTrack(
		Animation anim,
		XElement? triggersElem,
		Dictionary<int, string> eventsById,
		Node actor,
		double frameDuration,
		double totalLength,
		bool loop,
		Dictionary<string, List<(double Time, string EventName)>> managedTriggers,
		string animName)
	{
		bool useManagedReceiver = actor is IAnm2EventReceiver;
		List<(double Time, string Method)> calls = new List<(double, string)>();
		bool hasExplicitEnd = false;
		double maxTriggerTime = Math.Max(0.0, totalLength - 0.0005);

		if (triggersElem != null)
		{
			foreach (XElement trigElem in triggersElem.Elements("Trigger"))
			{
				int eventId = ParseInt(trigElem.Attribute("EventId"), -1);
				int atFrame = ParseInt(trigElem.Attribute("AtFrame"), 0);
				if (!eventsById.TryGetValue(eventId, out string? eventName) || string.IsNullOrWhiteSpace(eventName))
				{
					continue;
				}
				if (!useManagedReceiver && !actor.HasMethod(eventName))
				{
					continue;
				}

				double t = Math.Clamp(atFrame * frameDuration, 0.0, maxTriggerTime);
				calls.Add((t, eventName));
				if (string.Equals(eventName, "End", StringComparison.Ordinal))
				{
					hasExplicitEnd = true;
				}
			}
		}

		// Non-looping animations without an explicit End trigger (e.g. Siren's Death) still signal End upon completion.
		if (!loop && !hasExplicitEnd && (useManagedReceiver || actor.HasMethod("End")))
		{
			calls.Add((maxTriggerTime, "End"));
		}

		if (calls.Count == 0)
		{
			return;
		}

		if (useManagedReceiver)
		{
			calls.Sort((a, b) => a.Time.CompareTo(b.Time));
			managedTriggers[animName] = calls;
			return;
		}

		// Allocate separate Method tracks when multiple events share the same timestamp (e.g., BabyPlum Descend Shoot+Reset@36 or Siren Death Explosion+End@36).
		List<int> tracks = new List<int>();
		List<HashSet<long>> trackBuckets = new List<HashSet<long>>();

		foreach ((double time, string method) in calls)
		{
			long bucket = (long)Math.Round(time * 10000.0);
			int targetIdx = -1;
			for (int i = 0; i < trackBuckets.Count; i++)
			{
				if (!trackBuckets[i].Contains(bucket))
				{
					targetIdx = i;
					break;
				}
			}

			if (targetIdx < 0)
			{
				int newTrack = anim.AddTrack(Animation.TrackType.Method);
				anim.TrackSetPath(newTrack, new NodePath("."));
				tracks.Add(newTrack);
				trackBuckets.Add(new HashSet<long>());
				targetIdx = tracks.Count - 1;
			}

			trackBuckets[targetIdx].Add(bucket);
			Godot.Collections.Dictionary callDef = new Godot.Collections.Dictionary
			{
				{ "method", new StringName(method) },
				{ "args", new Godot.Collections.Array() }
			};
			anim.TrackInsertKey(tracks[targetIdx], time, callDef);
		}
	}

	private static void AttachManagedTriggerDispatcher(
		Node actor,
		AnimationPlayer animPlayer,
		IAnm2EventReceiver receiver,
		Dictionary<string, List<(double Time, string EventName)>> triggersByAnim)
	{
		string lastAnim = string.Empty;
		double lastPos = -1.0;
		SceneTree? boundTree = null;

		void OnProcessFrame()
		{
			if (!GodotObject.IsInstanceValid(actor) || !GodotObject.IsInstanceValid(animPlayer))
			{
				if (boundTree != null)
				{
					boundTree.ProcessFrame -= OnProcessFrame;
					boundTree = null;
				}
				return;
			}
			if (!animPlayer.IsPlaying())
			{
				return;
			}
			string curAnim = animPlayer.CurrentAnimation;
			if (string.IsNullOrEmpty(curAnim) || !triggersByAnim.TryGetValue(curAnim, out var list))
			{
				lastAnim = curAnim;
				lastPos = -1.0;
				return;
			}
			double curPos = animPlayer.CurrentAnimationPosition;
			if (!string.Equals(curAnim, lastAnim, StringComparison.Ordinal) || curPos < lastPos - 0.001)
			{
				lastAnim = curAnim;
				lastPos = -0.0001;
			}
			foreach (var (t, evName) in list)
			{
				if (t > lastPos && t <= curPos + 0.0005)
				{
					receiver.OnAnm2Event(evName);
				}
			}
			lastPos = curPos;
		}

		void OnFinished(StringName finishedName)
		{
			string name = finishedName.ToString();
			if (!triggersByAnim.TryGetValue(name, out var list))
			{
				return;
			}
			foreach (var (t, evName) in list)
			{
				if (t > lastPos)
				{
					receiver.OnAnm2Event(evName);
				}
			}
			lastPos = double.MaxValue;
		}

		void Bind()
		{
			if (boundTree == null && GodotObject.IsInstanceValid(actor))
			{
				boundTree = actor.GetTree();
				if (boundTree != null)
				{
					boundTree.ProcessFrame += OnProcessFrame;
				}
			}
		}

		void Unbind()
		{
			if (boundTree != null)
			{
				boundTree.ProcessFrame -= OnProcessFrame;
				boundTree = null;
			}
		}

		animPlayer.AnimationFinished += OnFinished;
		actor.TreeEntered += Bind;
		actor.TreeExiting += Unbind;
		if (actor.IsInsideTree())
		{
			Bind();
		}
	}

	private static int CreateDiscreteTrack(Animation anim, string path)
	{
		int track = anim.AddTrack(Animation.TrackType.Value);
		anim.TrackSetPath(track, new NodePath(path));
		anim.ValueTrackSetUpdateMode(track, Animation.UpdateMode.Discrete);
		anim.TrackSetInterpolationType(track, Animation.InterpolationType.Nearest);
		return track;
	}

	private static int CreateContinuousTrack(Animation anim, string path)
	{
		int track = anim.AddTrack(Animation.TrackType.Value);
		anim.TrackSetPath(track, new NodePath(path));
		anim.ValueTrackSetUpdateMode(track, Animation.UpdateMode.Continuous);
		anim.TrackSetInterpolationType(track, Animation.InterpolationType.Linear);
		return track;
	}

	private static Color ComputeFrameColor(
		float rTint,
		float gTint,
		float bTint,
		float aTint,
		float rOff,
		float gOff,
		float bOff)
	{
		float r = Math.Clamp(rTint / 255f, 0f, 4f) + Math.Clamp(rOff / 255f, -1f, 2f);
		float g = Math.Clamp(gTint / 255f, 0f, 4f) + Math.Clamp(gOff / 255f, -1f, 2f);
		float b = Math.Clamp(bTint / 255f, 0f, 4f) + Math.Clamp(bOff / 255f, -1f, 2f);
		float a = Math.Clamp(aTint / 255f, 0f, 1f);
		return new Color(Math.Max(0f, r), Math.Max(0f, g), Math.Max(0f, b), a);
	}

	private static bool ColorsClose(Color a, Color b)
	{
		return Math.Abs(a.R - b.R) < 0.002f
			&& Math.Abs(a.G - b.G) < 0.002f
			&& Math.Abs(a.B - b.B) < 0.002f
			&& Math.Abs(a.A - b.A) < 0.002f;
	}

	private static int ParseInt(XAttribute? attr, int fallback)
	{
		if (attr == null)
		{
			return fallback;
		}
		if (int.TryParse(attr.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v))
		{
			return v;
		}
		if (double.TryParse(attr.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
		{
			return (int)Math.Round(d);
		}
		return fallback;
	}

	private static float ParseFloat(XAttribute? attr, float fallback)
	{
		if (attr == null)
		{
			return fallback;
		}
		return float.TryParse(attr.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
	}

	private static double ParseDouble(XAttribute? attr, double fallback)
	{
		if (attr == null)
		{
			return fallback;
		}
		return double.TryParse(attr.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : fallback;
	}

	private static bool ParseBool(XAttribute? attr, bool fallback)
	{
		if (attr == null)
		{
			return fallback;
		}
		return bool.TryParse(attr.Value, out bool v) ? v : fallback;
	}
}
