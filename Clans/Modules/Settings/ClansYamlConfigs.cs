using Clans.Settings;
using System;

#pragma warning disable IDE0130
namespace Clans {
#pragma warning restore IDE0130

    internal static partial class YamlConfigManager {
        internal static YamlConfigFile<RanksSettings> RanksFile;
        internal static YamlConfigFile<LevelsSettings> LevelsFile;
        internal static YamlConfigFile<EmblemSettings> EmblemsFile;
        internal static YamlConfigFile<StorageSettings> StorageFile;
        internal static YamlConfigFile<ActivitiesSettings> ActivitiesFile;
        internal static YamlConfigFile<BanquetsSettings> BanquetsFile;

        // Called from Init().
        private static void RegisterConfigFiles() {
            RanksFile = Register(new YamlConfigFile<RanksSettings>("ranks.yaml") {
                Header = RanksHeader,
                Defaults = RanksSettings.BuildDefaults,
                Apply = parsed => ClansSettings.Apply(parsed),
                Validate = RanksSettings.Validate,
                AllowAdminEdit = true,
            });
            LevelsFile = Register(new YamlConfigFile<LevelsSettings>("levels.yaml") {
                Header = LevelsHeader,
                Defaults = LevelsSettings.BuildDefaults,
                Apply = parsed => ClansSettings.Apply(parsed),
                Validate = LevelsSettings.Validate,
                AllowAdminEdit = true,
            });
            EmblemsFile = Register(new YamlConfigFile<EmblemSettings>("emblems.yaml") {
                Header = EmblemsHeader,
                Defaults = EmblemSettings.BuildDefaults,
                Apply = parsed => ClansSettings.Apply(parsed),
                Validate = EmblemSettings.Validate,
                AllowAdminEdit = true,
            });
            StorageFile = Register(new YamlConfigFile<StorageSettings>("storage.yaml") {
                Header = StorageHeader,
                Defaults = StorageSettings.BuildDefaults,
                Apply = parsed => ClansSettings.Apply(parsed),
                Validate = StorageSettings.Validate,
                AllowAdminEdit = true,
            });
            ActivitiesFile = Register(new YamlConfigFile<ActivitiesSettings>("activities.yaml") {
                Header = ActivitiesHeader,
                Defaults = ActivitiesSettings.BuildDefaults,
                Apply = parsed => ClansSettings.Apply(parsed),
                Validate = ActivitiesSettings.Validate,
                AllowAdminEdit = true,
            });
            BanquetsFile = Register(new YamlConfigFile<BanquetsSettings>("banquets.yaml") {
                Header = BanquetsHeader,
                Defaults = BanquetsSettings.BuildDefaults,
                Apply = parsed => ClansSettings.Apply(parsed),
                Validate = BanquetsSettings.Validate,
                AllowAdminEdit = true,
            });
        }

        private const string RanksHeader = @"#################################################
# Clans - Ranks
#
# The ranks a newly founded clan starts with. Each clan keeps its own copy, which its leader can
# rename, reorder, extend or trim, so editing this file only changes clans founded afterwards.
#
#   MaxRanks       int    Most ranks a clan may have (leader and entry rank included). 2 - 16.
#   DefaultRanks   list   Top to bottom. The first rank is the leader rank and always has every
#                         permission. The last is the rank new members join at.
#     Name         string Shown to players. A $token is translated; anything else is shown as typed.
#     Permissions  list   Any of: ManageApplications, Invite, Kick, Promote, Demote, EditInfo,
#                         EditEmblem, ManageWar, StartActivities, StorageDeposit,
#                         StorageWithdraw, TreasuryDonate, TreasuryWithdraw, EditRanks, UpgradeClan,
#                         ClanHall, ManagePortals
#
# Nobody can kick, promote or demote a member of their own rank or higher.
#################################################";

        private const string LevelsHeader = @"#################################################
# Clans - Hall levels
#
# A clan's level is its Guild Hall's. A clan builds one Guild Hearth; the hearth burns, and the
# area around it is the clan's hall, while the pieces and stations its level asks for stand
# within its radius. Members raise the hall by putting the next level's resources into the
# hearth. It rises once they are all in, the treasury holds TreasuryCost and the next level's
# pieces and stations stand within the next level's radius. Each entry is one level, from 1.
#
#   XpRequired              int    Clan experience (from activities and wars) also needed to
#                                  reach this level, when the .cfg setting [Guild Hall] Require
#                                  Clan Experience is on. Level 1 must be 0.
#   MaxMembers              int    Most members a clan of this level can have.
#   Resources               list   prefab: amount. Items put into the hearth to reach this level
#                                  (prefab names as the spawn command takes them; case matters).
#   TreasuryCost            int    Coins taken from the clan treasury when the hall rises.
#   MinPieces               int    Player-built pieces that must stand within Radius.
#   Radius                  metres How far from the hearth the hall reaches. 5 - 200.
#   Stations                list   Crafting station prefabs that must stand within Radius
#                                  (each level's full list), e.g. piece_workbench, forge.
#   StorageTabs             int    Shared storage tabs the clan has.
#   PersonalTab             bool   Every member also has a personal storage tab.
#   FeastHealth             number Health a feast eaten in the lit hall adds (Guild Feast).
#   FeastStamina            number Stamina it adds.
#   FeastEitr               number Eitr it adds.
#   FeastMinutesPerComfort  number Minutes the Guild Feast lasts per point of the eater's
#                                  comfort.
#################################################";

        private const string EmblemsHeader = @"#################################################
# Clans - Emblems
#
# A clan emblem is a background with a symbol on top, each in a colour from the palette.
#
#   Backgrounds / Symbols   list of parts
#     Id       string  The part's identity, stored in each clan's emblem. Renaming one resets the
#                      emblems that use it to the default.
#     Sprite   string  bundle:<name>   a white image shipped with this mod
#                      vanilla:<name>  an image already in the game, by sprite name
#                      item:<prefab>   an item's inventory icon
#     Tint     bool    Colour the image with the chosen colour. Turn off for coloured images.
#   Palette   list     #RRGGBB colours offered in the emblem editor.
#   Default            The emblem a new clan starts with: BackId, BackColor, FrontId, FrontColor.
#################################################";

        private const string StorageHeader = @"#################################################
# Clans - Storage
#
# Clan storage tabs hold 20 slots each. A clan has the shared tabs and the personal tab its
# Guild Hall's level gives (StorageTabs and PersonalTab in levels.yaml), and members use them at
# the Guild Chests in their lit hall, so stored items stay at the hall. From the Storage tab of
# the Clans window, items can only be taken out.
#
# Which items may be put into clan storage (shared and personal tabs). Taking items out is never
# limited, and race chests are never allowed in.
#
#   RestrictItems      bool   Only the items below may be put in. Off: any item may.
#   AllowUpgradeItems  bool   Every item a hall level asks for (Resources in levels.yaml) may be
#                             put in, so members can gather them in storage before offering them.
#   AllowedItems       list   More items that may be put in, by prefab name (as the spawn
#                             command takes them; case matters), e.g. Wood, Stone, Resin.
#
# Turning clan storage off entirely, so clans only keep coins in their treasury, is the
# [Features] Clan Storage setting in the .cfg.
#################################################";

        private const string BanquetsHeader = @"#################################################
# Clans - Guild Banquets
#
# One Guild Banquet per biome. Members cook a banquet at the Guild Kitchen in their lit Guild
# Hall, from that biome's vanilla feasts and plenty of its other food, and set it out in the hall
# with the serving tray, like a feast. It serves 10 plus 2 per clan member, and gives the clan's
# members who eat from it a stronger, longer Guild Feast effect than a vanilla feast does.
#
#   Banquets           list   One entry per biome:
#     Biome            string Meadows, BlackForest, Swamp, Ocean, Mountain, Plains, Mistlands,
#                             Ashlands or DeepNorth (the vanilla feast it looks like).
#     Enabled          bool   Whether the Guild Kitchen cooks it.
#     Strength         number Times the hall level's Guild Feast bonus (levels.yaml).
#     Minutes          number Times the Guild Feast's minutes per point of comfort.
#     Ingredients      list   prefab: amount. What the Guild Kitchen cooks it from.
#
# The .cfg setting [Features] Guild Feasts turns hall feasts and banquets off entirely.
#################################################";

        private const string ActivitiesHeader = @"#################################################
# Clans - Activities
#
# Clan activities. A clan runs at most one of each at a time. Lists marked 'per difficulty' have
# three entries: Easy, Medium, Hard.
#
#   DifficultyMultipliers   per difficulty   How much harder Medium and Hard are than Easy.
#
#   Rewards (per difficulty, for every activity):
#     ClanXp              Clan experience.
#     TreasuryCoins       Coins added to the clan treasury.
#     ParticipantCoins    Coins for every participant.
#     ParticipantItems    prefab: amount, for every participant.
#     MagicItems          Random Epic Loot items for every participant (World Boss only).
#     MagicRarityWeights  Relative chance of Magic, Rare, Epic, Legendary, Mythic.
#
#   StartOffering (per difficulty, for every activity): prefab: amount, coins included. What
#     starting it costs, paid at the Guild Hearth, or for a World Boss at its raid gate as the
#     fight begins. Left out: the defaults. [] makes starting free.
#
#   TrophyHunt
#     TargetCounts        per difficulty   Creature types to hunt.
#     KillsPerTarget      per difficulty   Kills of each type needed.
#     KillsPerExtraMember float            Extra kills per clan member beyond five.
#     BossKills           int              Kills needed when a target is a boss.
#     BossChance          0-1              Chance a target is a boss the server has beaten.
#     HighestBiomeShare   0-1              Share of targets from the highest biome reached.
#     Biomes              list             Biome, RequiredKey (global key), Creatures, Bosses.
#
#   Race
#     Tiers               per difficulty   Name, BasePrefab (copied item), Weight.
#     ChestsPerMember     per difficulty   Chests per member present at the start.
#     DistanceFraction    0-1              Start to destination, as a share of the world's width.
#     MinDistance         metres           Never closer than this.
#     AllowedBiomes       list             Where the start and destination may be placed.
#     TimeLimitMinutes    int
#
#   WorldBoss (needs Star Level System, Epic Loot and Valheim Fortress)
#     Bosses              list    Id, Prefab, FortressCreature (Valheim Fortress' name for it),
#                                 Biome, RequiredKey (only offered once beaten), Enabled, and
#                                 Offering: prefab: amount asked on top of StartOffering, e.g.
#                                 its trophy. Left out: the default boss's; {} asks nothing more.
#     Waves               int     Waves, the boss's included. With Valheim Fortress API schema 5
#                                 the boss comes first, then a wave every WaveIntervalSeconds
#                                 while it stands (the others repeating), at most
#                                 MaxAliveCreatures alive; its death ends the fight. Before
#                                 schema 5, the boss is the last wave.
#     WaveIntervalSeconds int     Seconds between waves while the boss stands (schema 5).
#     MaxAliveCreatures   int     No new wave while this many creatures are alive (schema 5).
#                                 0: no limit.
#     SpawnPoints         per difficulty   Portals around the totem.
#     MaxCreatures        per difficulty   Most creatures in one wave.
#     BossHealthMultiplier float  Boss health compared to normal.
#     BossModifiers       per difficulty   Star Level System boss abilities.
#     BossStars           per difficulty
#     PerParticipantScale float   Extra boss health and wave size per participant beyond one.
#     TimeLimitMinutes    int
#################################################";
    }
}

namespace Clans.Settings {
    // The live values of every yaml file. Always non-null: the defaults are in place until a file loads.
    internal static class ClansSettings {
        internal static RanksSettings Ranks = RanksSettings.BuildDefaults();
        internal static LevelsSettings Levels = LevelsSettings.BuildDefaults();
        internal static EmblemSettings Emblems = EmblemSettings.BuildDefaults();
        internal static StorageSettings Storage = StorageSettings.BuildDefaults();
        internal static ActivitiesSettings Activities = ActivitiesSettings.BuildDefaults();
        internal static BanquetsSettings Banquets = BanquetsSettings.BuildDefaults();

        // Raised on the main thread after any of them changes, for UI and caches built from them.
        internal static event Action Changed;

        internal static void Apply(RanksSettings value) { Ranks = value; Changed?.Invoke(); }
        // Storage accepts what the levels ask for, so its list is rebuilt with them.
        internal static void Apply(LevelsSettings value) { Levels = value; Storage.ForgetAccepted(); Changed?.Invoke(); }
        internal static void Apply(EmblemSettings value) { Emblems = value; Changed?.Invoke(); }
        internal static void Apply(StorageSettings value) { Storage = value; Changed?.Invoke(); }
        internal static void Apply(ActivitiesSettings value) { Activities = value; Changed?.Invoke(); }
        internal static void Apply(BanquetsSettings value) { Banquets = value; Changed?.Invoke(); }
    }
}
