using HarmonyLib;
using Photon.Pun;
using UnityEngine;
using UnityEngine.UI;
using Zorro.Core;
using TMPro;

namespace BetterPassport;

[HarmonyPatch(typeof(PassportManager))]
public static class PresetUI
{
    private static readonly Vector3[] corners = new Vector3[4];
    private static GameObject? presetButton;
    private static RawImage? icon;
    private static Image? border;
    private static TMP_Text? label;

    [HarmonyPatch("SetOption")]
    [HarmonyPostfix]
    private static void OptionsPost(PassportManager __instance)
    {
        if (CharPreset.ActiveSlot < 0) return;

        CharPreset.Save(__instance, CharPreset.ActiveSlot, silent: true);
        Refresh(__instance);
    }

    [HarmonyPatch("ToggleOpen")]
    [HarmonyPostfix]
    private static void ToggleOptionsPost(PassportManager __instance)
    {
        if (!__instance.uiObject.activeSelf) return;

        CharPreset.GetDefault(__instance);
        if (presetButton == null) Create(__instance);
        Refresh(__instance);
    }

    private static float GetGap(RectTransform space, PassportManager manager)
    {
        Canvas.ForceUpdateCanvases();

        float gap = LocalRect(space, (RectTransform) manager.buttons[1].transform).xMin - LocalRect(space, (RectTransform) manager.buttons[0].transform).xMax;

        return gap > 0f ? gap : 6f;
    }

    private static Rect LocalRect(RectTransform space, RectTransform target)
    {
        target.GetWorldCorners(corners);

        Vector3 min = space.InverseTransformPoint(corners[0]);
        Vector3 max = space.InverseTransformPoint(corners[2]);

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static void Create(PassportManager manager)
    {
        if (manager.medalButton?.transform.parent is not RectTransform space || manager.buttons is not { Length: >= 2 }) return;

        RectTransform medal = (RectTransform) manager.medalButton.transform;
        float gap = GetGap(space, manager);
        presetButton = Object.Instantiate(manager.buttons[0].gameObject, space, false);
        presetButton.name = "presetButton";

        presetButton.SetActive(true);
        presetButton.AddComponent<LayoutElement>().ignoreLayout = true;
        if (presetButton.TryGetComponent(out PassportButton passportBtn))
        {
            border = passportBtn.border;

            Object.Destroy(passportBtn);
        }

        border ??= presetButton.GetComponent<Image>();

        foreach (TMP_Text text in presetButton.GetComponentsInChildren<TMP_Text>(true)) Object.Destroy(text.gameObject);

        RectTransform rect = (RectTransform) presetButton.transform;

        rect.anchorMin = medal.anchorMin;
        rect.anchorMax = medal.anchorMax;
        rect.pivot = medal.pivot;
        rect.sizeDelta = medal.sizeDelta;
        rect.localScale = Vector3.one;
        rect.anchoredPosition = medal.anchoredPosition - new Vector2(medal.rect.width + gap, 0);
        icon = presetButton.GetComponentInChildren<RawImage>();

        if (icon == null)
        {
            GameObject iconObj = new("Icon", typeof(RectTransform), typeof(RawImage));
            iconObj.transform.SetParent(presetButton.transform, false);

            RectTransform iconRect = (RectTransform)iconObj.transform;

            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(3, 3);
            iconRect.offsetMax = new Vector2(-3, -3);
            icon = iconObj.GetComponent<RawImage>();
        }

        icon.raycastTarget = false;

        label = Object.Instantiate(manager.pageNumNext, presetButton.transform, false);
        label.name = "Preset";
        label.enableAutoSizing = false;
        label.fontSize = 18f;
        label.alignment = TextAlignmentOptions.TopLeft;
        label.raycastTarget = false;

        RectTransform labelRect = (RectTransform) label.transform;

        labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = new Vector2(0f, 1f);
        labelRect.sizeDelta = new Vector2(20f, 20f);
        labelRect.anchoredPosition = new Vector2(4f, 6f);
        labelRect.localScale = Vector3.one;
        labelRect.localRotation = Quaternion.identity;

        Button btn = presetButton.TryGetComponent(out Button existingBtn) ? existingBtn : presetButton.AddComponent<Button>();

        btn.interactable = true;
        btn.onClick = new Button.ButtonClickedEvent();
        btn.onClick.AddListener(() => Cycle(manager));
    }

    private static void Cycle(PassportManager manager)
    {
        int next = (CharPreset.ActiveSlot + 1) % CharPreset.TOTAL;
        CharPreset.ActiveSlot = next;

        if (CharPreset.Has(next)) CharPreset.Load(manager, next); else CharPreset.Save(manager, next);
        Refresh(manager);
    }

    private static void Refresh(PassportManager manager)
    {
        CustomizationOption[]? skins = Singleton<Customization>.Instance?.skins;
        if (presetButton == null || icon == null || label == null || skins == null) return;

        int slot = CharPreset.ActiveSlot;
        int skinIdx = CharPreset.Has(slot) ? CharPreset.GetSaved(slot) : GameHandler.GetService<PersistentPlayerDataService>() ?.GetPlayerData(PhotonNetwork.LocalPlayer)?.customizationData.currentSkin ?? 0;
        label.text = slot >= 0 ? (slot + 1).ToString() : "0";
        border?.color = slot < 0 ? manager.inactiveBorderColor : manager.activeBorderColor;

        if ((uint) skinIdx >= (uint) skins.Length) return;
        CustomizationOption skin = skins[skinIdx];

        icon.texture = skin.texture;
        icon.color = skin.color;
    }
}