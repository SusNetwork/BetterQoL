using HarmonyLib;
using UnityEngine;

namespace BetterQoL.Patches;

/// <summary>Applies BetterQoL's configured appearance and input rules to chat.</summary>
[HarmonyPatch(typeof(ChatController), nameof(ChatController.Update))]
internal static class ChatInputSettingsPatch
{
	private const int NormalMessageLength = 120;
	private const int ExtendedMessageLength = 999999999;
	private static readonly Color NightBackground = new Color32(40, 40, 40, byte.MaxValue);

	private static void Postfix(ChatController __instance)
	{
		if(__instance == null) return;

		ApplyInputPalette(__instance);
		ApplyCooldownSetting(__instance);
		ApplyTextEntryRules(__instance);
	}

	private static void ApplyInputPalette(ChatController chat)
	{
		bool useNightColors = BetterQoLPlugin.ChatDarkTheme.Value;
		Color surface = useNightColors ? NightBackground : Color.white;
		Color ink = useNightColors ? Color.white : Color.black;

		if(chat.freeChatField != null)
		{
			if(chat.freeChatField.background != null)
				chat.freeChatField.background.color = surface;

			if(chat.freeChatField.textArea != null)
			{
				if(chat.freeChatField.textArea.compoText != null)
					chat.freeChatField.textArea.compoText.Color(ink);

				if(chat.freeChatField.textArea.outputText != null)
					chat.freeChatField.textArea.outputText.color = ink;
			}
		}

		if(chat.quickChatField != null)
		{
			if(chat.quickChatField.background != null)
				chat.quickChatField.background.color = surface;

			if(chat.quickChatField.text != null)
				chat.quickChatField.text.color = ink;
		}
	}

	private static void ApplyCooldownSetting(ChatController chat)
	{
		if(!BetterQoLPlugin.CustomChatCooldown.Value) return;

		float configuredDelay = BetterQoLPlugin.GetChatCooldown();
		if(chat.timeSinceLastMessage < configuredDelay)
			chat.timeSinceLastMessage = configuredDelay;
	}

	private static void ApplyTextEntryRules(ChatController chat)
	{
		if(chat.freeChatField == null || chat.freeChatField.textArea == null) return;

		var entry = chat.freeChatField.textArea;
		entry.AllowSymbols = true;
		entry.AllowEmail = true;
		entry.characterLimit = BetterQoLPlugin.BypassCharacterLimit.Value
			? ExtendedMessageLength
			: NormalMessageLength;
	}
}

/// <summary>Styles newly-created chat bubbles according to the selected palette.</summary>
[HarmonyPatch(typeof(ChatBubble), nameof(ChatBubble.SetName))]
internal static class ChatBubbleAppearancePatch
{
	private static readonly Color NightBubble = new Color(0.1f, 0.1f, 0.1f, 1f);
	private static readonly Color FadedNightBubble = new Color(0.1f, 0.1f, 0.1f, 0.7f);

	private static void Postfix(ChatBubble __instance)
	{
		if(!BetterQoLPlugin.ChatDarkTheme.Value || __instance == null) return;

		if(__instance.Background != null)
			__instance.Background.color = NightBubble;

		if(__instance.TextArea != null)
			__instance.TextArea.color = Color.white;

		if(__instance.playerInfo && __instance.playerInfo.Object &&
		   __instance.playerInfo.Object.Data && __instance.playerInfo.Object.Data.IsDead &&
		   __instance.Background != null)
			__instance.Background.color = FadedNightBubble;
	}
}
