using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.Utils;

/// <summary>
/// 纯 Godot 内嵌音频与贴图资源加载器（从程序集内嵌资源读取）
/// </summary>
internal static class EmbeddedAssetHelper
{
	private static readonly Dictionary<string, AudioStreamWav?> WavCache = new Dictionary<string, AudioStreamWav?>();

	private static readonly Dictionary<string, Texture2D?> TexCache = new Dictionary<string, Texture2D?>();

	private static readonly Random LocalRng = new Random();

	private static byte[]? LoadEmbeddedResourceBytes(string logicalName)
	{
		Assembly asm = Assembly.GetExecutingAssembly();
		using Stream? stream = asm.GetManifestResourceStream(logicalName);
		if (stream == null)
		{
			return null;
		}
		using MemoryStream ms = new MemoryStream();
		stream.CopyTo(ms);
		return ms.ToArray();
	}

	internal static byte[]? LoadEmbeddedBytes(string fileName)
	{
		string resName = $"BindingOfTheSpire.assets.embedded.{fileName}";
		byte[]? bytes = LoadEmbeddedResourceBytes(resName);
		if (bytes == null)
		{
			Log.Warn($"[IsaacPlugin] Embedded asset not found: {resName}");
		}
		return bytes;
	}

	public static Texture2D? LoadConsumableTexture(string? resPath)
	{
		if (string.IsNullOrEmpty(resPath))
		{
			return null;
		}
		const string prefix = "res://BindingOfTheSpire/consumables/";
		if (!resPath.StartsWith(prefix, StringComparison.Ordinal))
		{
			return null;
		}
		string relative = resPath.Substring(prefix.Length);
		int slashIdx = relative.IndexOf('/');
		if (slashIdx <= 0 || slashIdx >= relative.Length - 1)
		{
			return null;
		}
		string subdir = relative.Substring(0, slashIdx);
		string fileName = relative.Substring(slashIdx + 1);
		string cacheKey = $"consumable:{subdir}/{fileName}";
		if (TexCache.TryGetValue(cacheKey, out Texture2D? cached) && cached != null && GodotObject.IsInstanceValid(cached))
		{
			return cached;
		}

		Texture2D? tex = null;
		try
		{
			string logicalName = $"BindingOfTheSpire.assets.consumables.{subdir}.{fileName}";
			byte[]? bytes = LoadEmbeddedResourceBytes(logicalName);
			if (bytes is { Length: > 0 })
			{
				Image img = new Image();
				if (img.LoadPngFromBuffer(bytes) == Error.Ok && !img.IsEmpty())
				{
					tex = ImageTexture.CreateFromImage(img);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Failed to load embedded consumable texture {resPath}: {ex.Message}");
		}

		TexCache[cacheKey] = tex;
		return tex;
	}

	public static Texture2D? LoadTexture(string fileName)
	{
		if (TexCache.TryGetValue(fileName, out Texture2D? cached) && cached != null && GodotObject.IsInstanceValid(cached))
		{
			return cached;
		}

		Texture2D? tex = null;
		try
		{
			byte[]? bytes = LoadEmbeddedBytes(fileName);
			if (bytes is { Length: > 0 })
			{
				Image img = new Image();
				if (img.LoadPngFromBuffer(bytes) == Error.Ok && !img.IsEmpty())
				{
					tex = ImageTexture.CreateFromImage(img);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Failed to load embedded texture {fileName}: {ex.Message}");
		}

		TexCache[fileName] = tex;
		return tex;
	}

	public static AudioStreamWav? LoadWav(string fileName)
	{
		if (WavCache.TryGetValue(fileName, out AudioStreamWav? cached) && cached != null && GodotObject.IsInstanceValid(cached))
		{
			return cached;
		}

		AudioStreamWav? wav = null;
		try
		{
			byte[]? bytes = LoadEmbeddedBytes(fileName);
			if (bytes is { Length: > 0 })
			{
				wav = AudioStreamWav.LoadFromBuffer(bytes);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Failed to load embedded wav {fileName}: {ex.Message}");
		}

		WavCache[fileName] = wav;
		return wav;
	}

	public static AudioStreamWav? LoadPckWav(string resPath)
	{
		if (string.IsNullOrEmpty(resPath))
		{
			return null;
		}
		string cacheKey = $"pck:{resPath}";
		if (WavCache.TryGetValue(cacheKey, out AudioStreamWav? cached) && cached != null && GodotObject.IsInstanceValid(cached))
		{
			return cached;
		}

		AudioStreamWav? wav = null;
		try
		{
			if (Godot.FileAccess.FileExists(resPath))
			{
				byte[] bytes = Godot.FileAccess.GetFileAsBytes(resPath);
				if (bytes is { Length: > 0 })
				{
					wav = AudioStreamWav.LoadFromBuffer(bytes);
				}
			}
			else
			{
				Log.Warn($"[IsaacPlugin] PCK wav not found: {resPath}");
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Failed to load PCK wav {resPath}: {ex.Message}");
		}

		WavCache[cacheKey] = wav;
		return wav;
	}

	public static void PlayEmbeddedWav(string fileName, float linearVolume = 0.7f, float pitchScale = 1.0f)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}
		AudioStreamWav? wav = LoadWav(fileName);
		if (wav != null)
		{
			PlayWavStream(wav, linearVolume, pitchScale, fileName);
		}
	}

	public static void PlayPckWav(string resPath, float linearVolume = 0.75f, float pitchScale = 1.0f)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}
		AudioStreamWav? wav = LoadPckWav(resPath);
		if (wav != null)
		{
			PlayWavStream(wav, linearVolume, pitchScale, resPath);
		}
	}

	private static void PlayWavStream(AudioStreamWav wav, float linearVolume, float pitchScale, string label)
	{
		try
		{
			Node? host = NGame.Instance;
			if (host == null || !GodotObject.IsInstanceValid(host))
			{
				return;
			}

			StringName bus = ResolveSfxBus();
			float effectiveVolume = linearVolume;
			if (bus.ToString() == "Master")
			{
				effectiveVolume *= SaveManager.Instance?.SettingsSave?.VolumeSfx ?? 1f;
			}
			if (effectiveVolume <= 0.001f)
			{
				return;
			}

			AudioStreamPlayer player = new AudioStreamPlayer
			{
				Stream = wav,
				VolumeDb = Mathf.LinearToDb(Math.Clamp(effectiveVolume, 0.01f, 2.0f)),
				PitchScale = pitchScale,
				Bus = bus
			};
			player.Finished += () =>
			{
				if (GodotObject.IsInstanceValid(player))
				{
					player.QueueFree();
				}
			};
			host.AddChild(player);
			player.Play();
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayWavStream({label}) failed: {ex.Message}");
		}
	}

	public static int NextVisualInt(int maxExclusive)
	{
		return LocalRng.Next(maxExclusive);
	}

	private static StringName ResolveSfxBus()
	{
		if (AudioServer.GetBusIndex("SFX") >= 0)
		{
			return new StringName("SFX");
		}
		if (AudioServer.GetBusIndex("Sfx") >= 0)
		{
			return new StringName("Sfx");
		}
		return new StringName("Master");
	}
}
