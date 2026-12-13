using Clans.Compat;
using Clans.Settings;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Clans.UI {
    // Puts the Clan button where the PvP toggle was, in the row of round buttons at the top right of the
    // inventory, and moves the vanilla PvP toggle itself into the Clans window's header.
    //
    // The activity tracker's button (TrackerMenu) goes in the same row, left of the compendium.
    //
    // The toggle is moved rather than copied: InventoryGui.UpdateCharacterStats keeps driving it (SetPVP from
    // isOn, interactable from the combat timer) through its m_pvp field wherever it sits, and the inventory
    // is always open when the window is.
    //
    // Auga replaces that row with its own row under the character's name: both buttons go there instead
    // (Compat/AugaLinks), and the PvP toggle stays in Auga's PvP tab.
    [HarmonyPatch(typeof(InventoryGui), "Awake")]
    internal static class InventoryHooks {
        private const string ButtonName = "Clans_Button";
        private static bool warnedAuga;

        private static void Postfix(InventoryGui __instance) {
            // Without the window there is nothing to open, so the PvP toggle stays where it is.
            if (ClansAssets.Prefab("Clans_UI_Window") == null) { return; }
            bool auga = ModPresence.Is(ModPresence.Capability.Auga);
            if (auga) {
                bool added = false;
                try {
                    added = AugaLinks.Register(__instance);
                } catch (System.Exception e) {
                    Logger.LogError($"Could not add the Clan button to Auga's inventory: {e}");
                }
                if (added == false && warnedAuga == false) {
                    warnedAuga = true;
                    Logger.LogInfo("This Auga has no place for the Clan button; open the Clans window with the 'Clans Window Hotkey' setting.");
                }
            }
            // The invite panel and the storage tabs need no round buttons: Auga's inventory screen gets them too,
            // the panel beside the Clans window and the tabs on Auga's container panel (InventoryGui.m_container).
            try {
                if (auga == false) { AddButton(__instance); }
                InvitePanel.Create(__instance);
                StorageTabStrip.Create(__instance);
                if (auga == false) { TrackerMenu.Create(__instance); }
            } catch (System.Exception e) {
                Logger.LogError($"Could not add Clans to the inventory: {e}");
            }
        }

        private static void AddButton(InventoryGui gui) {
            Toggle pvp = gui.m_pvp;
            Transform trophies = gui.m_info != null ? UiBind.Find(gui.m_info, "Trophies") : null;
            if (pvp == null || trophies == null) {
                Logger.LogWarning("The inventory screen has no PvP toggle or Trophies button; the Clan button was not added.");
                return;
            }
            GameObject button = Object.Instantiate(trophies.gameObject, trophies.parent, false);
            button.name = ButtonName;
            PlaceButton(gui);

            Transform icon = button.transform.Find("Image");
            Sprite sprite = ClansAssets.BundleSprite("clans_button");
            if (icon != null && sprite != null) { icon.GetComponent<Image>().sprite = sprite; }
            UITooltip tooltip = button.GetComponent<UITooltip>();
            if (tooltip != null) { tooltip.m_text = "$clans_button_tooltip"; }
            UiBind.OnClick(button.GetComponent<Button>(), ClansWindow.Toggle);

            // Hidden until the window is first built and takes it into its header.
            pvp.gameObject.SetActive(false);
        }

        // Where the PvP toggle is in the row, for as long as it is there: the window takes it out when first built.
        private static void PlaceButton(InventoryGui gui) {
            Transform button = gui.m_info != null ? gui.m_info.Find(ButtonName) : null;
            if (button == null || gui.m_pvp == null || gui.m_pvp.transform.parent != button.parent) { return; }
            RectTransform rect = (RectTransform)button;
            RectTransform pvpRect = (RectTransform)gui.m_pvp.transform;
            rect.anchorMin = pvpRect.anchorMin;
            rect.anchorMax = pvpRect.anchorMax;
            rect.pivot = pvpRect.pivot;
            rect.anchoredPosition = pvpRect.anchoredPosition;
            rect.sizeDelta = pvpRect.sizeDelta;
            rect.localScale = pvpRect.localScale;
        }

        // Path of Valheiman shrinks and respaces the vanilla buttons, the hidden PvP toggle among them, the first
        // time the inventory opens, to fit its loot filter at the end of the row. Low is after that, and before Aesir
        // Lineage (VeryLow) spreads out the whole row, where this button and the toggle must share a place.
        [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Show))]
        private static class FollowRow {
            [HarmonyPriority(Priority.Low)]
            private static void Postfix(InventoryGui __instance) => PlaceButton(__instance);
        }

        internal static void Tick() {
            PartyHud.Ensure();
            ActivityTracker.Ensure();
            if (ClansConfig.ClansHotkey == null || Player.m_localPlayer == null) { return; }
            if (ClansConfig.ClansHotkey.Value.IsDown() == false || ClansWindow.IsTyping) { return; }
            if (Console.IsVisible() || Menu.IsVisible() || Minimap.IsOpen() || (Chat.instance != null && Chat.instance.HasFocus())) { return; }
            if (ClansWindow.IsOpen == false && TextInput.IsVisible()) { return; }
            ClansWindow.Toggle();
        }
    }

    internal static class PvpToggleMover {
        internal static void MoveInto(Transform slot) {
            Toggle pvp = InventoryGui.instance != null ? InventoryGui.instance.m_pvp : null;
            if (pvp == null || slot == null) { return; }
            RectTransform rect = (RectTransform)pvp.transform;
            rect.SetParent(slot, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            // Path of Valheiman shrinks it with the rest of the row.
            rect.localScale = Vector3.one;
            pvp.gameObject.SetActive(true);
        }
    }
}
