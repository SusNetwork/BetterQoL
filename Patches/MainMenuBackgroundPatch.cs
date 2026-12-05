using HarmonyLib;
using UnityEngine;

namespace BetterQoL.Patches;

/// <summary>
/// Makes the home screen a plain background by switching off the objects that draw the menu's
/// backdrop, mirroring what AmongUsRevamped does in its MainMenuManager.Start patch:
/// "BackgroundTexture" for the animated art, "MainUI/Tint" for the dimmer the Play / Online /
/// Account / Credits screens switch on, and the sprites of "RightPanel" + "MaskedBlackScreen"
/// that show up grey once the art is gone.
/// </summary>
[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
internal static class MainMenuBackgroundPatch
{
	private static void Postfix(MainMenuManager __instance)
	{
		if(!BetterQoLPlugin.RemoveMainMenuBackground.Value || __instance == null) return;

		Hide("BackgroundTexture");
		HideSprite("RightPanel");
		HideSprite("MaskedBlackScreen");

		// The tint is only reachable through the menu hierarchy: the manager turns its
		// SpriteRenderer on for every submenu, so the object itself is switched off.
		Transform tint = __instance.transform.Find("MainUI/Tint");
		if(tint != null) tint.gameObject.SetActive(false);
	}

	private static void Hide(string path)
	{
		GameObject target = GameObject.Find(path);
		if(target != null) target.SetActive(false);
	}

	private static void HideSprite(string path)
	{
		GameObject target = GameObject.Find(path);
		if(target != null && target.TryGetComponent(out SpriteRenderer sprite)) sprite.enabled = false;
	}
}
