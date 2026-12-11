namespace Clans.Gameplay {
    // Names shared by the server (which places these objects) and the clients (which register and run them).
    internal static class ClansPrefabs {
        internal const string RaceStart = "Clans_Totem_RaceStart";
        internal const string RaceEnd = "Clans_Totem_RaceEnd";
        internal const string WorldBoss = "Clans_Totem_WorldBoss";

        internal const int RaceTiers = 3;
        internal static string RaceChest(int tier) => "Clans_RaceChest_" + tier;

        internal enum TotemKind { RaceStart = 0, RaceEnd = 1, WorldBoss = 2 }

        // The clan banners (ClanBanner), one per colour: each a copy of the vanilla banner of that colour, keeping its
        // dyes, whose cloth becomes blank fabric of the same colour. FabricBottomV is where the plain fabric inside the
        // vanilla banner's frame starts in its texture (BannerArt): the yellow banner's is stained further down.
        // The white one keeps the name the first clan banner had.
        internal sealed class BannerVariant {
            internal readonly string Prefab;
            internal readonly string Base;
            internal readonly string Colour;
            internal readonly float FabricBottomV;

            internal BannerVariant(string prefab, string vanilla, string colour, float fabricBottomV) {
                Prefab = prefab;
                Base = vanilla;
                Colour = colour;
                FabricBottomV = fabricBottomV;
            }

            internal string Name => "$clans_banner_" + Colour;
        }

        internal static readonly BannerVariant[] Banners = {
            new BannerVariant("Clans_Banner", "piece_banner11", "white", 0.31f),
            new BannerVariant("Clans_Banner_Black", "piece_banner01", "black", 0.31f),
            new BannerVariant("Clans_Banner_Blue", "piece_banner02", "blue", 0.31f),
            new BannerVariant("Clans_Banner_Red", "piece_banner04", "red", 0.31f),
            new BannerVariant("Clans_Banner_Green", "piece_banner05", "green", 0.31f),
            new BannerVariant("Clans_Banner_Yellow", "piece_banner08", "yellow", 0.46f),
            new BannerVariant("Clans_Banner_Orange", "piece_banner10", "orange", 0.31f),
        };

        internal static BannerVariant BannerOf(string prefab) {
            foreach (BannerVariant variant in Banners) {
                if (variant.Prefab == prefab) { return variant; }
            }
            return null;
        }

        // The Guild Hall's pieces (GuildHall). The hearth is the hall; the others work only inside its clan's lit hall.
        internal const string GuildHearth = "Clans_GuildHearth";
        internal const string GuildChest = "Clans_GuildChest";
        internal const string GuildCoffer = "Clans_GuildCoffer";

        internal const string GuildKitchen = "Clans_GuildKitchen";

        // The Guild Banquets (GuildKitchen), one per vanilla feast: a copy of it under a name of its own, cooked at the
        // Guild Kitchen. Biome is the id banquets.yaml uses. A feast the game does not have is simply not offered.
        internal sealed class BanquetVariant {
            internal readonly string Biome;
            internal readonly string Base;
            internal readonly string Prefab;

            internal BanquetVariant(string biome, string vanilla) {
                Biome = biome;
                Base = vanilla;
                Prefab = "Clans_Banquet_" + biome;
            }

            internal string Name => "$clans_banquet_" + Biome.ToLowerInvariant();
        }

        internal static readonly BanquetVariant[] Banquets = {
            new BanquetVariant("Meadows", "FeastMeadows"),
            new BanquetVariant("BlackForest", "FeastBlackforest"),
            new BanquetVariant("Swamp", "FeastSwamps"),
            new BanquetVariant("Ocean", "FeastOceans"),
            new BanquetVariant("Mountain", "FeastMountains"),
            new BanquetVariant("Plains", "FeastPlains"),
            new BanquetVariant("Mistlands", "FeastMistlands"),
            new BanquetVariant("Ashlands", "FeastAshlands"),
            new BanquetVariant("DeepNorth", "FeastDeepNorth"),
        };

        internal static BanquetVariant BanquetOf(string biome) {
            foreach (BanquetVariant variant in Banquets) {
                if (string.Equals(variant.Biome, biome, System.StringComparison.OrdinalIgnoreCase)) { return variant; }
            }
            return null;
        }

        internal static BanquetVariant BanquetByPrefab(string prefab) {
            foreach (BanquetVariant variant in Banquets) {
                if (variant.Prefab == prefab) { return variant; }
            }
            return null;
        }

        // Guild feasts bought before 1.2.0, cleared from the world when it loads.
        internal static readonly string[] RetiredGuildFeasts = {
            "Clans_GuildFeast_Meadows", "Clans_GuildFeast_BlackForest", "Clans_GuildFeast_Swamp", "Clans_GuildFeast_Ocean",
            "Clans_GuildFeast_Mountain", "Clans_GuildFeast_Plains", "Clans_GuildFeast_Mistlands", "Clans_GuildFeast_Ashlands",
            "Clans_GuildFeast_DeepNorth",
        };

        // An invisible marker the server puts where a totem should go (TotemPlacer). It carries the same stamp as
        // the totem it will become, its kind being the totem's.
        internal const string Placer = "Clans_TotemPlacer";

        // How far from its placer a totem may stand: the placer looks this far for open ground, then twice and four
        // times as far.
        internal const float PlacerRadius = 30f;
        internal static readonly float[] PlacerRounds = { 1f, 2f, 4f };
        internal static float PlacerReach => PlacerRadius * PlacerRounds[PlacerRounds.Length - 1];

        internal static string TotemPrefab(TotemKind kind) {
            switch (kind) {
                case TotemKind.RaceStart: return RaceStart;
                case TotemKind.RaceEnd: return RaceEnd;
                default: return WorldBoss;
            }
        }

        // The open ground a totem needs: a box this wide (radius) and tall, nothing solid in it. The destination's
        // chest has a totem beside it (Prefabs.AddDestinationTotem), up to 2 m off its centre.
        internal static void Footprint(TotemKind kind, out float radius, out float height) {
            // The World Boss gate's stone portal stands on a platform 5.5 m across.
            radius = kind == TotemKind.RaceEnd || kind == TotemKind.WorldBoss ? 3f : 2.5f;
            height = 4f;
        }

        // Totem ZDO keys.
        internal const string ActivityKey = "clans_activity";
        internal const string KindKey = "clans_kind";
        // The clan a totem, a clan banner or a Guild Hall piece belongs to, or a tombstone's owner was in at death
        // (TombstoneLock).
        internal const string ClanKey = "clans_clan";
        internal const string SnappedKey = "clans_snapped";
        // On a placer: the biome the server chose its spot for, which the placer looks for open ground in first.
        internal const string BiomeKey = "clans_biome";
        internal const string FortressStartedKey = "clans_vf_started";
        internal const string FortressHandleKey = "clans_vf_handle";
        // Where a World Boss fight's waves come from, set by the totem's owner when it starts: "x,y,z;x,y,z;...".
        internal const string PortalsKey = "clans_portals";

        // Race chest item custom data.
        internal const string RaceIdData = "clans_race";
        internal const string RaceSerialData = "clans_serial";
    }
}
