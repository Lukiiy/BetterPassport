using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using BepInEx.Configuration;

namespace BetterPassport;

[BepInAutoPlugin]
public partial class Plugin : BaseUnityPlugin
{
    internal static ManualLogSource Log { get; private set; } = null!;

    private static readonly FieldInfo PageHandlerAccess = AccessTools.Field(typeof(PauseMenuMainPage), "pageHandler");
    private static readonly FieldInfo PreviousWindowAccess = typeof(MenuWindow).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(f => f.FieldType == typeof(MenuWindow)); // this sucks
    private static readonly FieldInfo SettingsBtn = AccessTools.Field(typeof(PauseMenuMainPage), "m_settingsButton");
    internal static ConfigEntry<int> activeSlot = null!;

    private void Awake()
    {
        Log = Logger;

        new Harmony(Info.Metadata.GUID).PatchAll();

        activeSlot = Config.Bind("Slots", "Active Slot", 1, "Last selected skin slot!");
    }

    [HarmonyPatch(typeof(PauseMenuMainPage), "Start")]
    internal static class PauseMenuPassportButton
    {
        private static void Postfix(PauseMenuMainPage __instance)
        {
            Button? template = SettingsBtn?.GetValue(__instance) as Button;
            if (template == null) return;

            Button clone = Instantiate(template, template.transform.parent);

            clone.name = "PassportButton";
            clone.GetComponentInChildren<LocalizedText>()?.SetIndex("PASSPORT");
            clone.gameObject.SetActive(true);
            clone.onClick.RemoveAllListeners();
            clone.transform.SetSiblingIndex(template.transform.GetSiblingIndex() + 2);
            clone.onClick.AddListener(() => {
                if (PassportManager.instance == null) return;

                (PageHandlerAccess?.GetValue(__instance) as Component)?.gameObject.SetActive(false);
                PassportManager.instance.ToggleOpen();
                PreviousWindowAccess?.SetValue(PassportManager.instance, null);
            });

            if (template.transform.parent.GetComponent<VerticalLayoutGroup>() == null) clone.GetComponent<RectTransform>().anchoredPosition += new Vector2(0f, -50f);
        }
    }
}