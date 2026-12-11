using Clans.Client;
using Clans.Core;
using Clans.Net;
using Clans.Server;
using Clans.Settings;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Clans.UI.Pages {
    // The clan's storage tabs: what each holds room for, the next one the hall's level brings, and what storage
    // takes. Items go in and out at the Guild Chests in the clan's lit hall; here they can only be taken out.
    internal sealed class StoragePage : ClanPage {
        internal override string Id => "storage";
        internal override string Prefab => "Clans_Page_Storage";
        internal override bool AvailableNow() => ClanClient.InClan;

        private const int NamesShown = 6;

        private TemplateList list;

        protected override void Bind() {
            list = new TemplateList(UiBind.Find(T, "List"));
        }

        internal override void Refresh() {
            ClanDetailInfo clan = ClanClient.MyClan;
            if (clan == null) { return; }
            bool canTake = ClanClient.HasPermission(ClanPermission.StorageWithdraw);
            bool canPut = ClanClient.HasPermission(ClanPermission.StorageDeposit);
            UiBind.SetText(T, "Treasury", UiBind.Loc("$clans_overview_treasury", clan.Treasury));
            string access = canTake && canPut ? "$clans_storage_access_full"
                : canPut ? "$clans_storage_access_deposit"
                : canTake ? "$clans_storage_access_withdraw"
                : "$clans_storage_access_none";
            UiBind.SetText(T, "Access", UiBind.Loc(access));
            UiBind.SetText(T, "Note", UiBind.Loc("$clans_storage_at_chest") + " " + AcceptsNote(ClansSettings.Storage));

            int nextShared = NextLevelWith(clan.Level, l => l.StorageTabs > clan.SharedTabs);
            int nextPersonal = clan.PersonalUnlocked ? 0 : NextLevelWith(clan.Level, l => l.PersonalTab);
            int sharedRows = clan.SharedTabs + (nextShared > 0 ? 1 : 0);
            int rows = sharedRows + (clan.PersonalUnlocked || nextPersonal > 0 ? 1 : 0);
            list.Sync(rows, (item, i) => {
                Transform t = item.transform;
                if (i < sharedRows) {
                    FillShared(t, clan, i, nextShared, canTake);
                } else {
                    FillPersonal(t, clan, nextPersonal);
                }
            });
        }

        // The first hall level above the clan's that gives what is asked, 0 for none.
        private static int NextLevelWith(int level, System.Func<ClanLevelDef, bool> gives) {
            LevelsSettings levels = ClansSettings.Levels;
            for (int n = level + 1; n <= levels.MaxLevel; n++) {
                if (gives(levels.Get(n))) { return n; }
            }
            return 0;
        }

        private static void FillShared(Transform t, ClanDetailInfo clan, int index, int nextLevel, bool canTake) {
            bool have = index < clan.SharedTabs;
            UiBind.SetText(t, "Texts/Title", UiBind.Loc("$clans_storage_tab_name", index + 1));
            UiBind.SetText(t, "Texts/Info", have
                ? UiBind.Loc("$clans_storage_tab_open_info", StorageService.Width * StorageService.Height)
                : UiBind.Loc("$clans_storage_tab_later", nextLevel));
            UiBind.SetActive(t, "Open", have && canTake);
            UiBind.SetButtonText(UiBind.Get<UnityEngine.UI.Button>(t, "Open"), UiBind.Loc("$clans_storage_take_out"));
            int tab = index;
            UiBind.OnClick(t, "Open", () => ClanStorageClient.Open(StorageService.TabKind.Shared, tab, ClansWindow.ReportFailure));
        }

        private static void FillPersonal(Transform t, ClanDetailInfo clan, int nextLevel) {
            UiBind.SetText(t, "Texts/Title", UiBind.Loc("$clans_storage_personal"));
            UiBind.SetText(t, "Texts/Info", clan.PersonalUnlocked
                ? UiBind.Loc("$clans_storage_personal_info")
                : UiBind.Loc("$clans_storage_tab_later", nextLevel));
            UiBind.SetActive(t, "Open", clan.PersonalUnlocked);
            UiBind.SetButtonText(UiBind.Get<UnityEngine.UI.Button>(t, "Open"), UiBind.Loc("$clans_storage_take_out"));
            UiBind.OnClick(t, "Open", () => ClanStorageClient.Open(StorageService.TabKind.Personal, 0, ClansWindow.ReportFailure));
        }

        // What may be put in, when the server limits it. The note has room for one line.
        internal static string AcceptsNote(StorageSettings settings) {
            if (settings.RestrictItems == false) { return UiBind.Loc("$clans_storage_note"); }
            List<string> names = settings.AcceptedItems().Select(ItemName).ToList();
            if (names.Count == 0) { return UiBind.Loc("$clans_storage_accepts_nothing"); }
            string shown = string.Join(", ", names.Take(NamesShown));
            return names.Count > NamesShown
                ? UiBind.Loc("$clans_storage_accepts_more", shown, names.Count - NamesShown)
                : UiBind.Loc("$clans_storage_accepts", shown);
        }

        private static string ItemName(string prefab) {
            GameObject go = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab(prefab) : null;
            ItemDrop drop = go != null ? go.GetComponent<ItemDrop>() : null;
            return drop != null ? Localization.instance.Localize(drop.m_itemData.m_shared.m_name) : prefab;
        }
    }
}
