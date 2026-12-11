using Clans.Gameplay;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace Clans.Settings {
    // storage.yaml: which items may be put into clan storage. The shared tabs and the personal tab come with the
    // Guild Hall's level (levels.yaml), and members use them at the Guild Chests in their lit hall, so stored items
    // stay at the hall. Taking items out is never limited by this, so items stored before the list changed can
    // always come back out.
    public class StorageSettings {
        public bool RestrictItems { get; set; }
        [DefaultValue(true)]
        public bool AllowUpgradeItems { get; set; } = true;
        public List<string> AllowedItems { get; set; } = new List<string>(DefaultAllowedItems);

        // Read from files written before 1.2.0 only (tabs bought from the treasury), so they still parse.
        public List<Dictionary<string, int>> SharedTabs { get; set; }
        public Dictionary<string, int> PersonalTab { get; set; }

        // Common building materials. Also what a file written before AllowedItems existed gets.
        private static readonly string[] DefaultAllowedItems = {
            "Wood", "FineWood", "RoundLog", "Stone", "Flint", "Resin", "LeatherScraps", "DeerHide",
        };

        // Built on first use; a reload brings a new instance, and a change to levels.yaml clears it.
        private HashSet<int> allowedHashes;

        internal static StorageSettings BuildDefaults() => new StorageSettings();

        internal static ValidationReport Validate(StorageSettings next, StorageSettings previous) {
            ValidationReport report = new ValidationReport();
            next.SharedTabs = null;
            next.PersonalTab = null;
            if (next.AllowedItems == null) { next.AllowedItems = new List<string>(); }
            next.AllowedItems.RemoveAll(string.IsNullOrWhiteSpace);
            for (int i = 0; i < next.AllowedItems.Count; i++) { next.AllowedItems[i] = next.AllowedItems[i].Trim(); }
            // Item names can only be checked once every mod has added its items, which is in a world.
            if (ZNetScene.instance != null && ObjectDB.instance != null) {
                foreach (string name in next.AllowedItems) {
                    if (ObjectDB.instance.GetItemPrefab(name) == null) {
                        report.Warn($"AllowedItems has '{name}', which is no item in this game (names are prefab names and case matters).");
                    }
                }
            }
            return report;
        }

        // Prefab names of the items the hall levels ask for (levels.yaml), so members can gather them in storage.
        internal IEnumerable<string> UpgradeItems() {
            return ClansSettings.Levels.ResourceItems();
        }

        // The levels changed: the list of accepted items is rebuilt on next use.
        internal void ForgetAccepted() => allowedHashes = null;

        // Prefab names of the items that may be put in while RestrictItems is on.
        internal IEnumerable<string> AcceptedItems() {
            IEnumerable<string> names = AllowedItems ?? Enumerable.Empty<string>();
            if (AllowUpgradeItems) { names = names.Concat(UpgradeItems()); }
            return names.Distinct();
        }

        // Whether an item may be put into clan storage, by the stable hash of its prefab name (which is what the
        // server reads from a tab's contents). Race chests never may: they are only allowed to travel by hand,
        // cart or ship.
        internal bool Accepts(int prefabHash) {
            for (int tier = 0; tier < ClansPrefabs.RaceTiers; tier++) {
                if (prefabHash == ClansPrefabs.RaceChest(tier).GetStableHashCode()) { return false; }
            }
            if (RestrictItems == false) { return true; }
            allowedHashes ??= new HashSet<int>(AcceptedItems().Select(name => name.GetStableHashCode()));
            return allowedHashes.Contains(prefabHash);
        }

        internal bool Accepts(ItemDrop.ItemData item) {
            if (item == null) { return false; }
            return Accepts(item.m_dropPrefab != null ? item.m_dropPrefab.name.GetStableHashCode() : 0);
        }
    }
}
