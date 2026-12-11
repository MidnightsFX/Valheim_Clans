using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using UnityEngine;

namespace Clans.Settings {
    public class LevelsSettings {
        // Index 0 is level 1.
        public List<ClanLevelDef> Levels { get; set; } = new List<ClanLevelDef>();

        internal static LevelsSettings BuildDefaults() {
            int[] xp = { 0, 1000, 2500, 5000, 8500, 13000, 19000, 26000, 35000, 50000 };
            int[] members = { 10, 12, 15, 18, 20, 25, 30, 35, 40, 50 };
            int[] treasury = { 0, 250, 500, 1000, 1500, 2500, 3500, 5000, 7500, 10000 };
            int[] pieces = { 500, 700, 900, 1200, 1500, 1900, 2400, 3000, 3800, 5000 };
            float[] radius = { 30f, 32f, 35f, 38f, 40f, 43f, 46f, 49f, 52f, 55f };
            int[] tabs = { 1, 2, 2, 3, 3, 4, 4, 5, 5, 5 };
            float[] feast = { 5f, 6f, 7f, 8f, 9f, 10f, 11f, 12f, 13f, 15f };
            float[] minutesPerComfort = { 1f, 1.15f, 1.3f, 1.5f, 1.65f, 1.8f, 2f, 2.15f, 2.3f, 2.5f };
            // Each level asks for what the biome a clan of that level is likely working through gives.
            Dictionary<string, int>[] resources = {
                new Dictionary<string, int>(),
                new Dictionary<string, int> { { "Wood", 200 }, { "Stone", 150 }, { "Resin", 50 }, { "DeerHide", 20 } },
                new Dictionary<string, int> { { "FineWood", 150 }, { "RoundLog", 100 }, { "Bronze", 30 }, { "TrollHide", 10 } },
                new Dictionary<string, int> { { "ElderBark", 100 }, { "Iron", 50 }, { "Guck", 20 }, { "WitheredBone", 20 } },
                new Dictionary<string, int> { { "Silver", 50 }, { "WolfPelt", 30 }, { "Obsidian", 50 }, { "Crystal", 20 } },
                new Dictionary<string, int> { { "BlackMetal", 50 }, { "LinenThread", 50 }, { "Tar", 30 }, { "LoxPelt", 15 } },
                new Dictionary<string, int> { { "YggdrasilWood", 100 }, { "Eitr", 30 }, { "Carapace", 40 }, { "BlackCore", 10 } },
                new Dictionary<string, int> { { "Blackwood", 100 }, { "FlametalNew", 30 }, { "AskHide", 30 }, { "CeramicPlate", 40 } },
                new Dictionary<string, int> { { "FlametalNew", 60 }, { "CharredBone", 50 }, { "MorgenSinew", 10 }, { "Eitr", 60 } },
                new Dictionary<string, int> { { "FlametalNew", 100 }, { "BlackCore", 20 }, { "MorgenHeart", 5 }, { "CeramicPlate", 80 } },
            };
            // The crafting stations that must stand in the hall, each level's full list.
            string[][] stations = {
                new[] { "piece_workbench", "forge" },
                new[] { "piece_workbench", "forge", "piece_cauldron" },
                new[] { "piece_workbench", "forge", "piece_cauldron", "piece_stonecutter" },
                new[] { "piece_workbench", "forge", "piece_cauldron", "piece_stonecutter", "piece_artisanstation" },
                new[] { "piece_workbench", "forge", "piece_cauldron", "piece_stonecutter", "piece_artisanstation", "piece_spinningwheel" },
                new[] { "piece_workbench", "forge", "piece_cauldron", "piece_stonecutter", "piece_artisanstation", "piece_spinningwheel", "blackforge" },
                new[] { "piece_workbench", "forge", "piece_cauldron", "piece_stonecutter", "piece_artisanstation", "piece_spinningwheel", "blackforge", "piece_magetable" },
            };
            LevelsSettings settings = new LevelsSettings();
            for (int i = 0; i < xp.Length; i++) {
                settings.Levels.Add(new ClanLevelDef {
                    XpRequired = xp[i],
                    MaxMembers = members[i],
                    TreasuryCost = treasury[i],
                    Resources = resources[i],
                    MinPieces = pieces[i],
                    Radius = radius[i],
                    Stations = stations[System.Math.Min(i, stations.Length - 1)].ToList(),
                    StorageTabs = tabs[i],
                    PersonalTab = i >= 2,
                    FeastHealth = feast[i],
                    FeastStamina = feast[i],
                    FeastEitr = feast[i],
                    FeastMinutesPerComfort = minutesPerComfort[i],
                });
            }
            return settings;
        }

        internal static ValidationReport Validate(LevelsSettings next, LevelsSettings previous) {
            ValidationReport report = new ValidationReport();
            if (next.Levels == null || next.Levels.Count == 0) {
                return report.Error("Levels is empty; at least level 1 is needed");
            }
            next.Levels.RemoveAll(l => l == null);
            if (next.Levels.Count == 0) {
                return report.Error("Levels is empty; at least level 1 is needed");
            }
            if (next.Levels[0].XpRequired != 0) {
                report.Warn($"level 1 needs {next.Levels[0].XpRequired} experience; it should be 0, so 0 is used.");
                next.Levels[0].XpRequired = 0;
            }
            // A file written before 1.2.0 asks for no building at all; its levels take the defaults' hall values.
            if (next.Levels.All(l => l.MinPieces == 0 && (l.Stations == null || l.Stations.Count == 0))) {
                report.Warn("no level asks for any building (a levels.yaml from before the Guild Hall); using the default pieces, stations, radius, storage tabs and feast values.");
                FillHallValues(next.Levels, BuildDefaults().Levels);
            }
            // Item and piece names can only be checked once every mod has added its own, which is in a world.
            bool checkNames = ZNetScene.instance != null && ObjectDB.instance != null;
            for (int i = 0; i < next.Levels.Count; i++) {
                ClanLevelDef level = next.Levels[i];
                if (i > 0 && level.XpRequired < next.Levels[i - 1].XpRequired) {
                    report.Warn($"level {i + 1} needs less experience than level {i}; levels should climb.");
                }
                if (level.TreasuryCost < 0) { level.TreasuryCost = 0; }
                if (level.MinPieces < 0) { level.MinPieces = 0; }
                if (level.Radius < 5f || level.Radius > 200f) {
                    report.Warn($"level {i + 1} has Radius {level.Radius}; it must be 5 - 200 m.");
                    level.Radius = UnityEngine.Mathf.Clamp(level.Radius, 5f, 200f);
                }
                if (level.StorageTabs < 0) { level.StorageTabs = 0; }
                if (level.FeastMinutesPerComfort < 0f) { level.FeastMinutesPerComfort = 0f; }
                level.Resources = CleanItems(report, $"level {i + 1} Resources", level.Resources, checkNames);
                level.Stations = CleanPieces(report, $"level {i + 1} Stations", level.Stations, checkNames);
            }
            return report;
        }

        // Each level gets the values of the default level of the same number (the top default one past them).
        private static void FillHallValues(List<ClanLevelDef> levels, List<ClanLevelDef> defaults) {
            for (int i = 0; i < levels.Count; i++) {
                ClanLevelDef from = defaults[Mathf.Min(i, defaults.Count - 1)];
                ClanLevelDef level = levels[i];
                level.MinPieces = from.MinPieces;
                level.Radius = from.Radius;
                level.Stations = new List<string>(from.Stations);
                level.StorageTabs = from.StorageTabs;
                level.PersonalTab = from.PersonalTab;
                level.FeastHealth = from.FeastHealth;
                level.FeastStamina = from.FeastStamina;
                level.FeastEitr = from.FeastEitr;
                level.FeastMinutesPerComfort = from.FeastMinutesPerComfort;
            }
        }

        // Drops empty names and amounts below 1, and warns about names that are no item.
        internal static Dictionary<string, int> CleanItems(ValidationReport report, string where, Dictionary<string, int> items, bool checkItems) {
            Dictionary<string, int> clean = new Dictionary<string, int>();
            if (items == null) { return clean; }
            foreach (KeyValuePair<string, int> item in items) {
                string name = (item.Key ?? "").Trim();
                if (name.Length == 0 || item.Value <= 0) { continue; }
                if (checkItems && ObjectDB.instance.GetItemPrefab(name) == null) {
                    report.Warn($"{where} has '{name}', which is no item in this game (names are prefab names and case matters).");
                }
                clean[name] = item.Value;
            }
            return clean;
        }

        // Drops empty and repeated names, and warns about names that are no piece. A name the game does not have
        // stays, so a hall needing it never lights: the warning says why.
        private static List<string> CleanPieces(ValidationReport report, string where, List<string> pieces, bool checkPieces) {
            List<string> clean = new List<string>();
            if (pieces == null) { return clean; }
            foreach (string piece in pieces) {
                string name = (piece ?? "").Trim();
                if (name.Length == 0 || clean.Contains(name)) { continue; }
                GameObject prefab = checkPieces ? ZNetScene.instance.GetPrefab(name) : null;
                if (checkPieces && (prefab == null || prefab.GetComponent<Piece>() == null)) {
                    report.Warn($"{where} has '{name}', which is no building piece in this game (names are prefab names and case matters); a hall needing it cannot be lit.");
                }
                clean.Add(name);
            }
            return clean;
        }

        // Level for a total experience value, 1-based. Only used to give clans saved before levels were bought the
        // level their experience gave them then.
        internal int LevelFor(long xp) {
            int level = 1;
            for (int i = 1; i < Levels.Count; i++) {
                if (xp >= Levels[i].XpRequired) { level = i + 1; } else { break; }
            }
            return level;
        }

        internal ClanLevelDef Get(int level) {
            if (Levels.Count == 0) { return new ClanLevelDef(); }
            int index = level - 1;
            if (index < 0) { index = 0; }
            if (index >= Levels.Count) { index = Levels.Count - 1; }
            return Levels[index];
        }

        internal int MaxLevel => Levels.Count;

        // Every item any level asks for, by prefab name.
        internal IEnumerable<string> ResourceItems() {
            return Levels.Where(l => l.Resources != null).SelectMany(l => l.Resources.Keys).Distinct();
        }
    }

    public class ClanLevelDef {
        // Total clan experience needed, when the server asks for it ([Guild Hall] Require Clan Experience).
        public int XpRequired { get; set; }

        [DefaultValue(10)]
        public int MaxMembers { get; set; } = 10;

        // Items the members put into the hearth to reach this level: prefab name -> amount.
        public Dictionary<string, int> Resources { get; set; } = new Dictionary<string, int>();

        // Coins taken from the clan treasury when the hall rises to this level.
        public int TreasuryCost { get; set; }

        // Player-built pieces that must stand within Radius of the hearth, and the crafting stations among them.
        public int MinPieces { get; set; }

        [DefaultValue(30f)]
        public float Radius { get; set; } = 30f;

        public List<string> Stations { get; set; } = new List<string>();

        // Shared storage tabs the clan has at this level, and whether every member has a personal tab too.
        [DefaultValue(1)]
        public int StorageTabs { get; set; } = 1;

        public bool PersonalTab { get; set; }

        // What a feast eaten in the lit hall adds (the Guild Feast effect), and its minutes per point of the eater's
        // comfort.
        [DefaultValue(5f)]
        public float FeastHealth { get; set; } = 5f;

        [DefaultValue(5f)]
        public float FeastStamina { get; set; } = 5f;

        [DefaultValue(5f)]
        public float FeastEitr { get; set; } = 5f;

        [DefaultValue(1f)]
        public float FeastMinutesPerComfort { get; set; } = 1f;
    }
}
