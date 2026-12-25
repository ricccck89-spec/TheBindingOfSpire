using System;
using System.IO;
using System.Linq;
using System.Reflection;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;

namespace BindingOfTheSpire;

internal static class ModConflictGuard
{
	private static bool IsSameModFamilyId(string? id)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			return false;
		}
		return id.Equals("BindingOfTheSpire", StringComparison.OrdinalIgnoreCase)
			|| id.StartsWith("BindingOfTheSpire_", StringComparison.OrdinalIgnoreCase);
	}

	private static string? NormalizeDir(string? path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return null;
		}
		try
		{
			return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
		}
		catch
		{
			return path.Replace('/', '\\').TrimEnd('\\');
		}
	}

	public static bool EnsureExclusiveSelf(Assembly currentAssembly)
	{
		string? assemblyName = currentAssembly.GetName().Name;
		string? assemblyDir = NormalizeDir(Path.GetDirectoryName(currentAssembly.Location));

		Mod? selfMod = ModManager.Mods.FirstOrDefault(m =>
			string.Equals(m.manifest?.id, assemblyName, StringComparison.OrdinalIgnoreCase)
			&& assemblyDir != null
			&& string.Equals(NormalizeDir(m.path), assemblyDir, StringComparison.OrdinalIgnoreCase));

		selfMod ??= ModManager.Mods.FirstOrDefault(m =>
			string.Equals(m.manifest?.id, assemblyName, StringComparison.OrdinalIgnoreCase)
			&& m.state == ModLoadState.None);

		string selfId = selfMod?.manifest?.id ?? assemblyName ?? "BindingOfTheSpire";

		Mod? alreadyLoaded = ModManager.Mods.FirstOrDefault(m =>
			!ReferenceEquals(m, selfMod)
			&& IsSameModFamilyId(m.manifest?.id)
			&& m.state == ModLoadState.Loaded);

		if (alreadyLoaded != null)
		{
			string activeId = alreadyLoaded.manifest?.id ?? "<unknown>";
			Log.Warn($"[BindingOfTheSpire.ConflictGuard] '{activeId}' is already loaded; skipping initialization of '{selfId}' to prevent duplicate Godot scripts and ModelDb conflicts.");
			if (selfMod != null)
			{
				MarkDisabledInModSettings(selfMod);
			}

			Action<Mod>? onDetected = null;
			onDetected = detectedMod =>
			{
				if (!ReferenceEquals(detectedMod, selfMod) && !detectedMod.assemblies.Contains(currentAssembly))
				{
					return;
				}
				ModManager.OnModDetected -= onDetected;
				detectedMod.assemblies.Remove(currentAssembly);
				detectedMod.state = ModLoadState.DisabledDuplicate;
				detectedMod.errors?.Clear();
				Log.Warn($"[BindingOfTheSpire.ConflictGuard] Detached '{selfId}' assembly and marked state as DisabledDuplicate.");
			};
			ModManager.OnModDetected += onDetected;
			return false;
		}

		foreach (Mod other in ModManager.Mods.Where(m =>
			!ReferenceEquals(m, selfMod)
			&& IsSameModFamilyId(m.manifest?.id)
			&& m.state == ModLoadState.None))
		{
			other.state = ModLoadState.DisabledDuplicate;
			other.errors?.Clear();
			MarkDisabledInModSettings(other);
			string otherId = other.manifest?.id ?? "<unknown>";
			Log.Warn($"[BindingOfTheSpire.ConflictGuard] Keeping '{selfId}' active and auto-disabling sibling '{otherId}' ({other.modSource}, {other.path}).");
		}

		return true;
	}

	private static void MarkDisabledInModSettings(Mod mod)
	{
		ModSettings? modSettings = SaveManager.Instance?.SettingsSave?.ModSettings;
		string? id = mod.manifest?.id;
		if (modSettings == null || string.IsNullOrWhiteSpace(id))
		{
			return;
		}
		SettingsSaveMod? existing = modSettings.ModList.FirstOrDefault(m =>
			string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase) && m.Source == mod.modSource);
		if (existing != null)
		{
			existing.IsEnabled = false;
			return;
		}
		modSettings.ModList.Add(new SettingsSaveMod(mod)
		{
			IsEnabled = false
		});
	}
}
