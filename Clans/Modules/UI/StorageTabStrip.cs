using Clans.Client;
using Clans.Compat;
using Clans.Net;
using Clans.Server;
using Clans.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Clans.UI {
    // Tab buttons along the top of vanilla's container panel while a clan storage tab is open in it, to
    // switch between the clan's tabs (and the personal one) without going back to the Clans window, and a note
    // under the panel saying what clan storage takes.
    internal sealed class StorageTabStrip : MonoBehaviour {
        private InventoryGui gui;
        private TemplateList tabs;
        private TextMeshProUGUI note;
        private bool shown;
        private int builtFor = -1;

        internal static void Create(InventoryGui gui) {
            GameObject prefab = ClansAssets.Prefab("Clans_INV_StorageTabs");
            if (prefab == null || gui == null || gui.m_container == null) { return; }
            GameObject go = Instantiate(prefab, gui.m_container, false);
            go.name = "Clans_StorageTabs";
            ClansStyle.Apply(go);
            // Auga's tabs are bare captions; these sit over the world, between the inventory and the container.
            if (AugaSkin.Active) { AugaSkin.BoxTabs(go); }
            StorageTabStrip strip = go.AddComponent<StorageTabStrip>();
            strip.gui = gui;
            strip.tabs = new TemplateList(go.transform, "Tab");
            strip.note = MakeNote(gui.m_container);
            ClanClient.DetailChanged += strip.Invalidate;
            ClanStorageClient.Changed += strip.Invalidate;
            strip.SetShown(false);
        }

        private void OnDestroy() {
            ClanClient.DetailChanged -= Invalidate;
            ClanStorageClient.Changed -= Invalidate;
            if (note != null) { Destroy(note.transform.parent.gameObject); }
        }

        private void Invalidate() => builtFor = -1;

        private void LateUpdate() {
            bool show = gui != null && ClanStorageClient.IsOurs(gui.m_currentContainer) && ClanClient.MyClan != null;
            if (show != shown) { SetShown(show); }
            if (show == false) { return; }
            ClanDetailInfo clan = ClanClient.MyClan;
            int stamp = clan.SharedTabs * 2 + (clan.PersonalUnlocked ? 1 : 0) + ClanStorageClient.OpenIndex * 100 + (int)ClanStorageClient.OpenKind * 10000;
            if (stamp != builtFor) {
                builtFor = stamp;
                Rebuild(clan);
                UpdateNote();
            }
        }

        private void SetShown(bool show) {
            shown = show;
            for (int i = 0; i < transform.childCount; i++) {
                Transform child = transform.GetChild(i);
                if (child.name == "Tab") { continue; }
                child.gameObject.SetActive(show);
            }
            if (note != null) { note.transform.parent.gameObject.SetActive(show); }
            if (show) { builtFor = -1; }
        }

        // Under the container panel, outside it, across its width, on a dark band so it reads over the world.
        private static TextMeshProUGUI MakeNote(RectTransform panel) {
            GameObject go = new GameObject("Clans_StorageNote", typeof(RectTransform));
            go.layer = panel.gameObject.layer;
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(panel, false);
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -4f);
            rect.sizeDelta = new Vector2(0f, 44f);
            Image band = go.AddComponent<Image>();
            band.color = new Color(0f, 0f, 0f, 0.6f);
            band.raycastTarget = false;
            GameObject label = new GameObject("Text", typeof(RectTransform));
            label.layer = go.layer;
            RectTransform labelRect = (RectTransform)label.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(8f, 4f);
            labelRect.offsetMax = new Vector2(-8f, -4f);
            TextMeshProUGUI text = label.AddComponent<TextMeshProUGUI>();
            text.fontSize = 16f;
            text.color = new Color(0.9f, 0.9f, 0.9f, 1f);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            ClansStyle.Apply(go);
            go.SetActive(false);
            return text;
        }

        private void UpdateNote() {
            if (note == null) { return; }
            if (ClanStorageClient.IsCoffer) {
                note.text = UiBind.Loc("$clans_coffer_note", ClanClient.MyClan?.Treasury ?? 0);
                return;
            }
            string text = Pages.StoragePage.AcceptsNote(ClansSettings.Storage);
            if (ClanStorageClient.OpenFrom == StorageService.Access.Page) { text = UiBind.Loc("$clans_storage_take_only") + " " + text; }
            note.text = text;
        }

        private void Rebuild(ClanDetailInfo clan) {
            int count = ClanStorageClient.IsCoffer ? 0 : clan.SharedTabs + (clan.PersonalUnlocked ? 1 : 0);
            tabs.Sync(count, (item, i) => {
                bool personal = i >= clan.SharedTabs;
                StorageService.TabKind kind = personal ? StorageService.TabKind.Personal : StorageService.TabKind.Shared;
                int index = personal ? 0 : i;
                UiBind.SetButtonText(item.GetComponent<Button>(), personal ? UiBind.Loc("$clans_storage_personal_short") : (i + 1).ToString());
                bool current = ClanStorageClient.OpenKind == kind && ClanStorageClient.OpenIndex == index;
                UiBind.SetTabSelected(item.GetComponent<Button>(), current);
                UiBind.OnClick(item.GetComponent<Button>(), () => {
                    if (current) { return; }
                    ClanStorageClient.Switch(kind, index, Report);
                });
            });
        }

        private static void Report(NetResult result) {
            if (result.Ok == false) { ClanNotices.ShowError(result.Message()); }
        }
    }
}
