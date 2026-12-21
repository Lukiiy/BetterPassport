using System;
using System.IO;
using Newtonsoft.Json;
using Photon.Pun;
using UnityEngine;

namespace BetterPassport;

public struct SlotData
{
    public int skin;
    public int accessory;
    public int eyes;
    public int mouth;
    public int outfit;
    public int hat;
    public int sash;
    public int medal;
}

public static class CharPreset
{
    public const int TOTAL = 3;
    private static SlotData?[]? slots;
    public static int ActiveSlot
    {
        get => Mathf.Clamp(Plugin.activeSlot.Value, 0, TOTAL) - 1;
        set => Plugin.activeSlot.Value = Mathf.Clamp(value, -1, TOTAL - 1) + 1;
    }
    public static string SaveFilePath => Path.Combine(Application.persistentDataPath, "charPresets.json");

    private static SlotData?[] Slots
    {
        get
        {
            if (slots != null) return slots;

            try {
                if (File.Exists(SaveFilePath)) slots = JsonConvert.DeserializeObject<SlotData?[]>(File.ReadAllText(SaveFilePath));
            } catch (Exception e) {
                Debug.LogError("Failed to load presets. " + e.Message);
            }

            if (slots == null || slots.Length != TOTAL) slots = new SlotData?[TOTAL];

            return slots;
        }
    }

    private static void Save()
    {
        try {
            File.WriteAllText(SaveFilePath, JsonConvert.SerializeObject(Slots, Formatting.Indented));
        } catch (Exception e) {
            Debug.LogError("Failed to save presets. " + e.Message);
        }
    }

    private static bool InRange(int slot) => (uint) slot < TOTAL;
    public static bool Has(int slot) => InRange(slot) && Slots[slot] != null;
    public static int GetSaved(int slot) => Has(slot) ? Slots[slot]!.Value.skin : -1;

    public static void Save(PassportManager manager, int slot, bool silent = false)
    {
        if (!InRange(slot)) return;

        PersistentPlayerData? pData = GameHandler.GetService<PersistentPlayerDataService>()?.GetPlayerData(PhotonNetwork.LocalPlayer);
        if (pData == null) return;

        CharacterCustomizationData data = pData.customizationData;
        CharacterCustomization? custom = Character.localCharacter?.refs?.customization;

        Slots[slot] = new SlotData
        {
            skin = data.currentSkin,
            accessory = data.currentAccessory,
            eyes = data.currentEyes,
            mouth = data.currentMouth,
            outfit = data.currentOutfit,
            hat = data.currentHat,
            sash = data.currentSash,
            medal = custom != null ? custom.currentMedal : 0
        };

        Save();

        if (!silent) Debug.Log($"Saved preset {slot + 1}");
    }

    public static void Load(PassportManager manager, int slot)
    {
        if (!InRange(slot) || !(Slots[slot] is { } data)) return;

        CharacterCustomization.SetCharacterSkinColor(data.skin);
        CharacterCustomization.SetCharacterAccessory(data.accessory);
        CharacterCustomization.SetCharacterEyes(data.eyes);
        CharacterCustomization.SetCharacterMouth(data.mouth);
        CharacterCustomization.SetCharacterOutfit(data.outfit);
        CharacterCustomization.SetCharacterHat(data.hat);
        CharacterCustomization.SetCharacterSash(data.sash);
        CharacterCustomization.SetCharacterMedal(data.medal);

        if (manager != null)
        {
            if (manager.medalButton?.border is { } border) border.color = data.medal == 1 ? manager.activeBorderColor : manager.inactiveBorderColor;

            manager.SetButtons();
            manager.dummy?.UpdateDummy();
        }

        Debug.Log($"Loaded preset {slot + 1}");
    }

    public static void GetDefault(PassportManager manager)
    {
        if (!Has(0)) Save(manager, 0, silent: true);

        if (Has(0) && ActiveSlot < 0) ActiveSlot = 0;
    }
}