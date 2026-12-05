using System;
using AmongUs.GameOptions;
using HarmonyLib;
using Il2CppSystem.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BetterQoL.Patches;

/// <summary>
/// Adds a "dlekS ehT" (reversed Skeld) button to the host map picker.
/// The game ships the mirrored Skeld prefab at <see cref="DleksMapId"/>, but only loads it
/// while <see cref="AprilFoolsMode.ShouldFlipSkeld"/> is true, so that is patched below too.
/// </summary>
[HarmonyPatch(typeof(GameOptionsMapPicker), "SetupMapButtons")]
internal static class ReversedSkeldButtonPatch
{
	internal const int DleksMapId = (int)MapNames.Dleks;

	/// <summary>The FindAGame picker filters maps instead of choosing one, so it is left alone.</summary>
	private static bool IsEnabled => BetterQoLPlugin.AddReversedSkeldMap.Value &&
		SceneManager.GetActiveScene().name != "FindAGame";

	/// <summary>
	/// Inserts a Dleks entry before the buttons are built, so the game spawns, positions
	/// and wires the extra button exactly like the vanilla ones.
	/// </summary>
	private static void Prefix(GameOptionsMapPicker __instance)
	{
		if(!IsEnabled || __instance == null) return;

		List<MapIconByName> icons = __instance.AllMapIcons;
		if(icons == null) return;

		MapIconByName skeld = null;
		int insertAt = -1;
		for(int i = 0; i < icons.Count; i++)
		{
			MapIconByName icon = icons[i];
			if(icon == null) continue;

			if(icon.Name == MapNames.Dleks) return;

			if(icon.Name == MapNames.Skeld) skeld = icon;
			if(insertAt < 0 && (int)icon.Name > DleksMapId) insertAt = i;
		}

		if(skeld == null) return;

		var dleks = new MapIconByName
		{
			Name = MapNames.Dleks,
			MapIcon = skeld.MapIcon,
			MapImage = skeld.MapImage,
			NameImage = skeld.NameImage,
		};

		// Keep the row in map-id order: Skeld, MIRA HQ, Polus, dlekS ehT, Airship, The Fungle.
		icons.Insert(insertAt < 0 ? icons.Count : insertAt, dleks);
	}

	/// <summary>Mirrors the Skeld thumbnail so the new button reads as the flipped map.</summary>
	private static void Postfix(GameOptionsMapPicker __instance)
	{
		if(!IsEnabled || __instance == null) return;

		List<MapSelectButton> buttons = __instance.MapButtons;
		if(buttons == null) return;

		for(int i = 0; i < buttons.Count; i++)
		{
			MapSelectButton button = buttons[i];
			if(button == null || button.MapID != DleksMapId) continue;

			foreach(SpriteRenderer sprite in button.GetComponentsInChildren<SpriteRenderer>(true))
			{
				if(sprite != null) sprite.flipX = true;
			}
		}
	}
}

/// <summary>Mirrors the map banner and name art while Dleks is the selected map.</summary>
[HarmonyPatch(typeof(GameOptionsMapPicker), nameof(GameOptionsMapPicker.SelectMap), new[] { typeof(int) })]
internal static class ReversedSkeldBannerPatch
{
	private static void Postfix(GameOptionsMapPicker __instance) => ReversedSkeldVisuals.ApplyBannerFlip(__instance);
}

[HarmonyPatch(typeof(GameOptionsMapPicker), nameof(GameOptionsMapPicker.SelectMap), new[] { typeof(MapIconByName) })]
internal static class ReversedSkeldIconSelectionPatch
{
	private static void Postfix(GameOptionsMapPicker __instance) => ReversedSkeldVisuals.ApplyBannerFlip(__instance);
}

internal static class ReversedSkeldVisuals
{
	internal static void ApplyBannerFlip(GameOptionsMapPicker picker)
	{
		if(picker == null || picker.MapImage == null || picker.MapName == null) return;

		bool isDleks = BetterQoLPlugin.AddReversedSkeldMap.Value &&
			picker.selectedMapId == ReversedSkeldButtonPatch.DleksMapId;

		picker.MapImage.flipX = isDleks;
		picker.MapName.flipX = isDleks;
	}
}

/// <summary>
/// Makes the game load the mirrored Skeld prefab instead of forcing MapId 3 back to the
/// regular Skeld when the host actually picked Dleks.
/// </summary>
[HarmonyPatch(typeof(AprilFoolsMode), "ShouldFlipSkeld")]
internal static class FlipSkeldWhenDleksSelectedPatch
{
	// ShouldFlipSkeld is polled roughly once a second, and CurrentGameOptions throws from
	// il2cpp while no game options exist yet (main menu, before hosting or joining). The
	// read has to be guarded, and logging the failure every second is what used to turn
	// LogOutput.log into megabytes of stack traces.
	private static bool warnedAboutMissingOptions;

	private static void Postfix(ref bool __result)
	{
		if(__result || !BetterQoLPlugin.AddReversedSkeldMap.Value) return;

		int mapId = SelectedMapId();
		if(mapId >= 0) __result = mapId == ReversedSkeldButtonPatch.DleksMapId;
	}

	/// <summary>Map id the host picked, or -1 while the game options cannot be read yet.</summary>
	private static int SelectedMapId()
	{
		try
		{
			GameOptionsManager manager = GameOptionsManager.Instance;
			if(manager == null) return -1;

			IGameOptions options = manager.CurrentGameOptions;
			return options == null ? -1 : options.MapId;
		}
		catch(Exception exception)
		{
			if(!warnedAboutMissingOptions)
			{
				warnedAboutMissingOptions = true;
				BetterQoLPlugin.Log?.LogDebug($"Reversed Skeld map check is waiting for game options ({exception.GetType().Name})");
			}

			return -1;
		}
	}
}
