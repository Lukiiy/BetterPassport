using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BetterPassport;

[BepInAutoPlugin]
public partial class Plugin : BaseUnityPlugin
{
    internal static ManualLogSource Log { get; private set; } = null!;

    private static readonly FieldInfo PageHandlerAccess = typeof(PauseMenuMainPage).GetField("pageHandler", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    private static readonly FieldInfo PreviousWindowAccess = typeof(MenuWindow).GetField("previousWindow", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

    private void Awake()
    {
        Log = Logger;

        new Harmony(Info.Metadata.GUID).PatchAll();
    }

    [HarmonyPatch(typeof(PauseMenuMainPage), "Start")]
    internal static class PauseMenuPassportButton
    {
        private static void Postfix(PauseMenuMainPage __instance)
        {
            Button template = __instance.m_settingsButton;
            if (template == null) return;

            Button clone = Instantiate(template, template.transform.parent);

            clone.name = "PassportButton";
            clone.gameObject.SetActive(true);
            clone.GetComponentInChildren<LocalizedText>()?.currentText = "PASSPORT";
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