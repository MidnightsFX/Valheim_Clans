using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace Clans.Settings {
    // banquets.yaml: the Guild Banquets, one per biome. A banquet is cooked at the Guild Kitchen from that biome's
    // vanilla feasts and plenty of its other food, then set out in the clan's lit hall like a feast. Its Guild Feast
    // effect is stronger and lasts longer than a vanilla feast's.
    public class BanquetsSettings {
        public List<BanquetDef> Banquets { get; set; } = new List<BanquetDef>();

        internal static BanquetsSettings BuildDefaults() {
            return new BanquetsSettings {
                Banquets = new List<BanquetDef> {
                    Def("Meadows", ("FeastMeadows", 3), ("CookedMeat", 10), ("CookedDeerMeat", 10), ("NeckTailGrilled", 10), ("Honey", 10)),
                    Def("BlackForest", ("FeastBlackforest", 3), ("DeerStew", 10), ("CarrotSoup", 10), ("QueensJam", 10), ("Blueberries", 20)),
                    Def("Swamp", ("FeastSwamps", 3), ("MinceMeatSauce", 10), ("TurnipStew", 10), ("ShocklateSmoothie", 10), ("BlackSoup", 10)),
                    Def("Ocean", ("FeastOceans", 3), ("SerpentStew", 10), ("SerpentMeatCooked", 10), ("FishCooked", 20)),
                    Def("Mountain", ("FeastMountains", 3), ("OnionSoup", 10), ("WolfJerky", 10), ("WolfMeatSkewer", 10), ("Eyescream", 10)),
                    Def("Plains", ("FeastPlains", 3), ("BloodPudding", 10), ("Bread", 10), ("FishWraps", 10), ("LoxPie", 10)),
                    Def("Mistlands", ("FeastMistlands", 3), ("Salad", 10), ("MushroomOmelette", 10), ("YggdrasilPorridge", 10), ("MisthareSupreme", 10)),
                    Def("Ashlands", ("FeastAshlands", 3), ("PiquantPie", 10), ("RoastedCrustPie", 10), ("MarinatedGreens", 10), ("ScorchingMedley", 10)),
                    Def("DeepNorth", ("FeastDeepNorth", 5)),
                },
            };
        }

        private static BanquetDef Def(string biome, params (string Item, int Amount)[] ingredients) {
            return new BanquetDef { Biome = biome, Ingredients = ingredients.ToDictionary(i => i.Item, i => i.Amount) };
        }

        internal static ValidationReport Validate(BanquetsSettings next, BanquetsSettings previous) {
            ValidationReport report = new ValidationReport();
            next.Banquets ??= new List<BanquetDef>();
            next.Banquets.RemoveAll(b => b == null || string.IsNullOrWhiteSpace(b.Biome));
            bool checkItems = ZNetScene.instance != null && ObjectDB.instance != null;
            foreach (BanquetDef banquet in next.Banquets) {
                Gameplay.ClansPrefabs.BanquetVariant variant = Gameplay.ClansPrefabs.BanquetOf(banquet.Biome);
                if (variant == null) {
                    report.Warn($"there is no {banquet.Biome} banquet; the biomes are {string.Join(", ", Gameplay.ClansPrefabs.Banquets.Select(b => b.Biome))}.");
                }
                if (banquet.Strength < 0f) { banquet.Strength = 0f; }
                if (banquet.Minutes < 0f) { banquet.Minutes = 0f; }
                // A banquet whose feast the game does not have yet (the Deep North's) is not offered, so its items are not checked.
                bool offered = variant != null && checkItems && ObjectDB.instance.GetItemPrefab(variant.Base) != null;
                banquet.Ingredients = LevelsSettings.CleanItems(report, $"the {banquet.Biome} banquet's Ingredients", banquet.Ingredients, offered);
            }
            return report;
        }

        internal BanquetDef Find(string biome) => Banquets.FirstOrDefault(b => string.Equals(b.Biome, biome, System.StringComparison.OrdinalIgnoreCase));
    }

    public class BanquetDef {
        public string Biome { get; set; } = "";

        [DefaultValue(true)]
        public bool Enabled { get; set; } = true;

        // Times the hall level's Guild Feast bonus, and times its minutes per point of comfort.
        [DefaultValue(2f)]
        public float Strength { get; set; } = 2f;

        [DefaultValue(1.5f)]
        public float Minutes { get; set; } = 1.5f;

        // What the Guild Kitchen cooks it from: prefab name -> amount.
        public Dictionary<string, int> Ingredients { get; set; } = new Dictionary<string, int>();
    }
}
