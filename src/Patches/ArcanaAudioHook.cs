using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Patches;

public class ArcanaAudioHook
{
	private const float Volume = 0.5f;

	private static readonly Dictionary<string, string> TarotSounds = new()
	{
		["JUDGEMENT"] = "res://BindingOfTheSpire/audio/sfx/judgement 3.wav",
		["THE_FOOL"] = "res://BindingOfTheSpire/audio/sfx/the fool 2.wav",
		["THE_HIGH_PRIESTESS"] = "res://BindingOfTheSpire/audio/sfx/the high priestess 3.wav",
		["THE_EMPEROR"] = "res://BindingOfTheSpire/audio/sfx/the emporer 1.wav",
		["THE_EMPRESS"] = "res://BindingOfTheSpire/audio/sfx/the empress 1.wav",
		["THE_HANGED_MAN"] = "res://BindingOfTheSpire/audio/sfx/the hanged man 1.wav",
		["THE_HIEROPHANT"] = "res://BindingOfTheSpire/audio/sfx/the hierophant 1.wav",
		["THE_CHARIOT"] = "res://BindingOfTheSpire/audio/sfx/the chariot 3.wav",
		["JUSTICE"] = "res://BindingOfTheSpire/audio/sfx/justice 3.wav",
		["THE_MAGICIAN"] = "res://BindingOfTheSpire/audio/sfx/the magician 2.wav",
		["THE_MOON"] = "res://BindingOfTheSpire/audio/sfx/the moon 3.wav",
		["THE_TOWER"] = "res://BindingOfTheSpire/audio/sfx/the tower 3.wav",
		["STRENGTH"] = "res://BindingOfTheSpire/audio/sfx/strength.wav",
		["DEATH"] = "res://BindingOfTheSpire/audio/sfx/death 3.wav",
		["TEMPERANCE"] = "res://BindingOfTheSpire/audio/sfx/temperance 2.wav",
		["THE_DEVIL"] = "res://BindingOfTheSpire/audio/sfx/the devil 2.wav",
		["THE_HERMIT"] = "res://BindingOfTheSpire/audio/sfx/the hermit 1.wav",
		["THE_LOVERS"] = "res://BindingOfTheSpire/audio/sfx/the lovers 1.wav",
		["THE_STAR"] = "res://BindingOfTheSpire/audio/sfx/the stars 1.wav",
		["THE_SUN"] = "res://BindingOfTheSpire/audio/sfx/the sun 3.wav",
		["THE_WORLD"] = "res://BindingOfTheSpire/audio/sfx/the world 1.wav",
		["WHEEL_OF_FORTUNE"] = "res://BindingOfTheSpire/audio/sfx/wheel of fortune 1.wav",
		["REVERSED_JUDGEMENT"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/judgement 3.wav"),
		["REVERSED_FOOL"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the fool 2.wav"),
		["REVERSED_HIGH_PRIESTESS"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the high priestess 3.wav"),
		["REVERSED_EMPEROR"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the emporer 1.wav"),
		["REVERSED_EMPRESS"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the empress 1.wav"),
		["REVERSED_HANGED_MAN"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the hanged man 1.wav"),
		["REVERSED_HIEROPHANT"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the hierophant 1.wav"),
		["REVERSED_CHARIOT"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the chariot 3.wav"),
		["REVERSED_JUSTICE"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/justice 3.wav"),
		["REVERSED_MAGICIAN"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the magician 2.wav"),
		["REVERSED_MOON"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the moon 3.wav"),
		["REVERSED_TOWER"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the tower 3.wav"),
		["REVERSED_STRENGTH"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/strength.wav"),
		["REVERSED_DEATH"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/death 3.wav"),
		["REVERSED_TEMPERANCE"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/temperance 2.wav"),
		["REVERSED_DEVIL"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the devil 2.wav"),
		["REVERSED_HERMIT"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the hermit 1.wav"),
		["REVERSED_LOVERS"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the lovers 1.wav"),
		["REVERSED_STAR"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the stars 1.wav"),
		["REVERSED_SUN"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the sun 3.wav"),
		["REVERSED_WORLD"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/the world 1.wav"),
		["REVERSED_WHEEL_OF_FORTUNE"] = AudioClipIds.Reversed("res://BindingOfTheSpire/audio/sfx/wheel of fortune 1.wav")
	};

	[HarmonyPatch(typeof(CardModel), "OnPlayWrapper")]
	public static class PatchOnPlayWrapper
	{
		public static void Prefix(CardModel __instance)
		{
			if (TarotSounds.TryGetValue(__instance.Id.Entry, out string? soundPath))
			{
				AudioPlaybackService.Instance?.PlaySound(soundPath, Volume);
			}
		}
	}
}
