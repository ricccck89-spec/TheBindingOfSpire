using HarmonyLib;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;

namespace BindingOfTheSpire.Patches;

internal static class AscensionClampHook
{
	[HarmonyPatch(typeof(ProgressSaveManager), "IncrementSingleplayerAscension")]
	private static class IncrementAscensionPrefix
	{
		private static void Prefix(SerializableRun run, CharacterStats charStats)
		{
			int maxAllowed = charStats.MaxAscension;
			if (run.Ascension > maxAllowed)
			{
				run.Ascension = maxAllowed;
			}
		}
	}
}
