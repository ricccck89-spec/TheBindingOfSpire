using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Saves;

namespace BindingOfTheSpire.Utils;

/// <summary>
/// Standalone pooled audio manager for BindingOfTheSpire.
/// Loads raw WAV and OGG Vorbis streams directly from PCK bytes without Godot .import metadata.
/// </summary>
public sealed class AudioPlaybackService : Node
{
	private const int DefaultPoolSize = 20;

	private readonly List<AudioStreamPlayer> _pool = new();
	private readonly Dictionary<AudioStreamPlayer, long> _voiceStartTicks = new();
	private AudioStreamPlayer? _voiceoverPlayer;
	private readonly Dictionary<string, AudioStream?> _streamCache = new(StringComparer.OrdinalIgnoreCase);

	public static AudioPlaybackService? Instance { get; private set; }

	public AudioPlaybackService()
	{
		Name = "IsaacSoundManager";
		Ready += OnReady;
		TreeExiting += OnExiting;
	}

	private void OnReady()
	{
		if (Instance != null && Instance != this && GodotObject.IsInstanceValid(Instance))
		{
			QueueFree();
			return;
		}
		Instance = this;
		EnsurePool();
	}

	private void OnExiting()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	private void EnsurePool()
	{
		StringName bus = ResolveSfxBus();
		if (_pool.Count < DefaultPoolSize)
		{
			for (int i = _pool.Count; i < DefaultPoolSize; i++)
			{
				AudioStreamPlayer player = new AudioStreamPlayer { Name = $"AudioVoice_{i}", Bus = bus };
				AddChild(player);
				_pool.Add(player);
			}
		}
		if (_voiceoverPlayer == null || !GodotObject.IsInstanceValid(_voiceoverPlayer))
		{
			_voiceoverPlayer = new AudioStreamPlayer { Name = "AudioVoiceover_Dedicated", Bus = bus };
			AddChild(_voiceoverPlayer);
		}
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

	private AudioStream? ResolveStream(string audioPath)
	{
		if (string.IsNullOrWhiteSpace(audioPath))
		{
			return null;
		}
		if (_streamCache.TryGetValue(audioPath, out AudioStream? cached) && (cached == null || GodotObject.IsInstanceValid(cached)))
		{
			return cached;
		}

		AudioStream? loaded = LoadRawStream(audioPath);
		if (loaded == null && audioPath.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
		{
			string wavAlt = audioPath.Substring(0, audioPath.Length - 4) + ".wav";
			loaded = LoadRawStream(wavAlt);
		}

		_streamCache[audioPath] = loaded;
		return loaded;
	}

	private static AudioStream? LoadRawStream(string path)
	{
		try
		{
			if (!Godot.FileAccess.FileExists(path))
			{
				return null;
			}
			byte[] bytes = Godot.FileAccess.GetFileAsBytes(path);
			if (bytes is not { Length: > 4 })
			{
				return null;
			}
			// Detect format from magic header rather than extension alone
			if (bytes[0] == (byte)'R' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F' && bytes[3] == (byte)'F')
			{
				return AudioStreamWav.LoadFromBuffer(bytes);
			}
			if (bytes[0] == (byte)'O' && bytes[1] == (byte)'g' && bytes[2] == (byte)'g' && bytes[3] == (byte)'S')
			{
				return AudioStreamOggVorbis.LoadFromBuffer(bytes);
			}
			return ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null;
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire] Failed loading audio '{path}': {ex.Message}");
			return null;
		}
	}

	private static float ComputeEffectiveVolume(float requestedVolume)
	{
		float effectiveVolume = Math.Max(0f, requestedVolume);
		// Match EmbeddedAssetHelper: only multiply by VolumeSfx when falling back to Master bus
		if (ResolveSfxBus().ToString() == "Master")
		{
			effectiveVolume *= SaveManager.Instance?.SettingsSave?.VolumeSfx ?? 1f;
		}
		return effectiveVolume;
	}

	private AudioStreamPlayer? AcquireVoice()
	{
		AudioStreamPlayer? freeVoice = _pool.Find(p => GodotObject.IsInstanceValid(p) && !p.Playing);
		if (freeVoice != null)
		{
			return freeVoice;
		}
		// Voice stealing: reuse the oldest playing voice instead of silently dropping audio
		AudioStreamPlayer? oldest = null;
		long oldestTick = long.MaxValue;
		foreach (AudioStreamPlayer p in _pool)
		{
			if (!GodotObject.IsInstanceValid(p))
			{
				continue;
			}
			long tick = _voiceStartTicks.TryGetValue(p, out long t) ? t : 0L;
			if (tick < oldestTick)
			{
				oldestTick = tick;
				oldest = p;
			}
		}
		return oldest;
	}

	public void PlaySound(string audioPath, float volume = 0.8f, float pitch = 1f)
	{
		EnsurePool();
		AudioStreamPlayer? voice = AcquireVoice();
		if (voice == null)
		{
			return;
		}
		AudioStream? stream = ResolveStream(audioPath);
		if (stream == null)
		{
			return;
		}
		float effectiveVolume = ComputeEffectiveVolume(volume);
		if (effectiveVolume <= 0.001f)
		{
			return;
		}
		if (stream is AudioStreamWav wav)
		{
			wav.LoopMode = AudioStreamWav.LoopModeEnum.Disabled;
		}
		else if (stream is AudioStreamOggVorbis ogg)
		{
			ogg.Loop = false;
		}
		voice.Bus = ResolveSfxBus();
		voice.Stream = stream;
		voice.VolumeDb = Mathf.LinearToDb(Math.Clamp(effectiveVolume, 0.01f, 2.0f));
		voice.PitchScale = pitch;
		_voiceStartTicks[voice] = System.Environment.TickCount64;
		voice.Play();
	}

	/// <summary>
	/// Dedicated voiceover channel so Tarot/Soul/Card announcers are never drowned out or dropped by combat SFX.
	/// </summary>
	public void PlayVoiceover(string audioPath, float volume = 0.65f, float pitch = 1f)
	{
		EnsurePool();
		if (_voiceoverPlayer == null || !GodotObject.IsInstanceValid(_voiceoverPlayer))
		{
			PlaySound(audioPath, volume, pitch);
			return;
		}
		AudioStream? stream = ResolveStream(audioPath);
		if (stream == null)
		{
			return;
		}
		float effectiveVolume = ComputeEffectiveVolume(volume);
		if (effectiveVolume <= 0.001f)
		{
			return;
		}
		if (stream is AudioStreamWav wav)
		{
			wav.LoopMode = AudioStreamWav.LoopModeEnum.Disabled;
		}
		else if (stream is AudioStreamOggVorbis ogg)
		{
			ogg.Loop = false;
		}
		_voiceoverPlayer.Bus = ResolveSfxBus();
		_voiceoverPlayer.Stream = stream;
		_voiceoverPlayer.VolumeDb = Mathf.LinearToDb(Math.Clamp(effectiveVolume, 0.01f, 2.0f));
		_voiceoverPlayer.PitchScale = pitch;
		_voiceoverPlayer.Play();
	}

	public int PlaySoundLoop(string audioPath, float volume = 0.5f, float pitch = 1f)
	{
		EnsurePool();
		int idx = _pool.FindIndex(p => GodotObject.IsInstanceValid(p) && !p.Playing);
		if (idx < 0)
		{
			return -1;
		}
		AudioStream? stream = ResolveStream(audioPath);
		if (stream == null)
		{
			return -1;
		}
		if (stream is AudioStreamWav wav)
		{
			wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
			wav.LoopBegin = 0;
			int sampleCount = wav.Data.Length / Math.Max(1, (wav.Stereo ? 2 : 1) * (wav.Format == AudioStreamWav.FormatEnum.Format16Bits ? 2 : 1));
			wav.LoopEnd = sampleCount;
		}
		else if (stream is AudioStreamOggVorbis ogg)
		{
			ogg.Loop = true;
		}
		AudioStreamPlayer voice = _pool[idx];
		voice.Stream = stream;
		voice.VolumeLinear = ComputeEffectiveVolume(volume);
		voice.PitchScale = pitch;
		voice.Play();
		return idx;
	}

	public void StopLoopSound(int playerIndex)
	{
		if (playerIndex < 0 || playerIndex >= _pool.Count)
		{
			return;
		}
		AudioStreamPlayer voice = _pool[playerIndex];
		if (GodotObject.IsInstanceValid(voice))
		{
			voice.Stop();
		}
	}

	public void PlaySoundAtPosition(string audioPath, Vector2 position, float volume = 0.8f)
	{
		AudioStream? stream = ResolveStream(audioPath);
		if (stream == null)
		{
			return;
		}
		AudioStreamPlayer2D spatial = new AudioStreamPlayer2D
		{
			Name = "SpatialAudioVoice",
			Stream = stream,
			VolumeLinear = ComputeEffectiveVolume(volume),
			GlobalPosition = position
		};
		spatial.Finished += () =>
		{
			if (GodotObject.IsInstanceValid(spatial))
			{
				spatial.QueueFree();
			}
		};
		AddChild(spatial);
		spatial.Play();
	}

	public void StopAllSounds()
	{
		foreach (AudioStreamPlayer voice in _pool)
		{
			if (GodotObject.IsInstanceValid(voice) && voice.Playing)
			{
				voice.Stop();
			}
		}
	}
}
