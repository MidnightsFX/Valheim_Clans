using Clans.Core;
using Clans.Gameplay;
using Clans.Server;
using Clans.UI;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Clans.Client {
    // A "Clan coffer" button on the traders' store panel (Haldor, Hildir, the Bog Witch), so members away from home
    // can use the treasury there. It opens the coffer beside the inventory, as at the hall; the store panel closes,
    // as it does whenever the inventory opens. The server checks the player is at one of the traders' camps.
    internal static class TraderCoffer {
        private const string ButtonName = "Clans_CofferButton";
        private static readonly AccessTools.FieldRef<StoreGui, Trader> CurrentTrader = AccessTools.FieldRefAccess<StoreGui, Trader>("m_trader");

        private static bool MayUse => ClanClient.InClan
            && (ClanClient.HasPermission(ClanPermission.TreasuryDonate) || ClanClient.HasPermission(ClanPermission.TreasuryWithdraw));

        [HarmonyPatch(typeof(StoreGui), nameof(StoreGui.Show))]
        private static class ShowPatch {
            private static void Postfix(StoreGui __instance) {
                Button button = Ensure(__instance);
                if (button != null) { button.gameObject.SetActive(MayUse); }
            }
        }

        // A copy of the Buy button (the store's one labelled button), under the store panel, with none of its wiring.
        private static Button Ensure(StoreGui store) {
            Button buy = store.m_buyButton;
            RectTransform panel = store.m_rootPanel != null ? store.m_rootPanel.transform as RectTransform : null;
            if (buy == null || panel == null) { return null; }
            Transform existing = panel.Find(ButtonName);
            if (existing != null) { return existing.GetComponent<Button>(); }

            GameObject go = Object.Instantiate(buy.gameObject, panel, false);
            go.name = ButtonName;
            foreach (UIGamePad pad in go.GetComponentsInChildren<UIGamePad>(true)) { Object.Destroy(pad); }
            Button button = go.GetComponent<Button>();
            button.interactable = true;
            UiBind.OnClick(button, () => Open(store));
            TMP_Text label = go.GetComponentInChildren<TMP_Text>(true);
            if (label != null) { label.text = Localization.instance.Localize("$clans_coffer_button"); }
            RectTransform rect = (RectTransform)go.transform;
            Vector2 size = ((RectTransform)buy.transform).rect.size;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(0f, -6f);
            return button;
        }

        private static void Open(StoreGui store) {
            Trader trader = CurrentTrader(store);
            if (trader == null) { return; }
            GuildChest.OpenCoffer(trader, StorageService.Access.Trader);
        }
    }
}
