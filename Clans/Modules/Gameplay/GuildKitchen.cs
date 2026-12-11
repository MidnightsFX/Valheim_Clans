using Clans.Client;
using Clans.Settings;
using Clans.UI;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Clans.Gameplay {
    // The Guild Kitchen and the Guild Banquets. The kitchen is a cauldron of the hall's own that cooks only inside its
    // clan's lit hall; it cooks each biome's banquet from that biome's vanilla feasts and plenty of its other food
    // (banquets.yaml). A banquet is a feast of its own, set out with the serving tray, only in the builder's lit hall,
    // where it serves and feeds as a hall feast does, with a stronger, longer Guild Feast effect.
    internal static class GuildKitchen {
        private sealed class Banquet {
            internal ClansPrefabs.BanquetVariant Variant;
            internal CustomItem Item;
            internal CustomRecipe Recipe;
        }

        private static readonly List<Banquet> banquets = new List<Banquet>();

        internal static void Register() {
            RegisterKitchen();
            foreach (ClansPrefabs.BanquetVariant variant in ClansPrefabs.Banquets) { RegisterBanquet(variant); }
            ItemManager.OnItemsRegistered += OnItemsRegistered;
            ClansSettings.Changed += ApplySettings;
            ClansConfig.EnableFeasts.SettingChanged += (_, __) => ApplySettings();
        }

        private static void RegisterKitchen() {
            CustomPiece piece = new CustomPiece(ClansPrefabs.GuildKitchen, "piece_cauldron", "Hammer");
            if (piece.PiecePrefab == null || piece.Piece == null) {
                Logger.LogError("Could not copy the vanilla cauldron for the Guild Kitchen.");
                return;
            }
            piece.Piece.m_name = "$clans_kitchen";
            piece.Piece.m_description = "$clans_kitchen_description";
            // Its own station name, so its recipes are its own and no cauldron extension attaches to it.
            CraftingStation station = piece.PiecePrefab.GetComponent<CraftingStation>();
            if (station != null) { station.m_name = "$clans_kitchen"; }
            piece.PiecePrefab.AddComponent<HallPiece>();
            PieceManager.Instance.AddPiece(piece);
            ClanPieces.Add(piece.Piece, CanBuild, GuildHall.RefuseOutsideHall, protect: true);
        }

        private static bool CanBuild() => ClansConfig.EnableFeasts.Value && ClanClient.InClan && ClanClient.MyClan != null && ClanClient.MyClan.HasHearth;

        // A copy of the vanilla feast (the placed one, which is an item too, so the food it gives survives a relog)
        // under its own name, so it is a food of its own beside the vanilla feast. Placing it takes the banquet itself.
        private static void RegisterBanquet(ClansPrefabs.BanquetVariant variant) {
            GameObject vanilla = PrefabManager.Instance.GetPrefab(variant.Base);
            if (vanilla == null || vanilla.GetComponent<Feast>() == null || vanilla.GetComponent<ItemDrop>() == null) {
                Logger.LogInfo($"This game has no {variant.Base}; the {variant.Biome} banquet is not offered.");
                return;
            }
            CustomItem item = new CustomItem(variant.Prefab, variant.Base);
            if (item.ItemDrop == null) {
                Logger.LogError($"Could not copy {variant.Base} for the {variant.Biome} banquet.");
                return;
            }
            item.ItemDrop.m_itemData.m_shared.m_name = variant.Name;
            item.ItemDrop.m_itemData.m_shared.m_description = "$clans_banquet_description";
            Piece piece = item.ItemPrefab.GetComponent<Piece>();
            if (piece != null) {
                piece.m_name = variant.Name;
                piece.m_description = "$clans_banquet_description";
                piece.m_resources = new[] { new Piece.Requirement { m_resItem = item.ItemDrop, m_amount = 1, m_recover = true } };
                ClanPieces.Add(piece, CanBuild, GuildHall.RefuseOutsideHall, protect: false);
            }
            GuildFeast.AddHallFeast(item.ItemPrefab);
            ItemManager.Instance.AddItem(item);

            BanquetDef def = ClansSettings.Banquets.Find(variant.Biome);
            CustomRecipe recipe = new CustomRecipe(new RecipeConfig {
                Name = "Recipe_" + variant.Prefab,
                Item = variant.Prefab,
                Amount = 1,
                CraftingStation = ClansPrefabs.GuildKitchen,
                Enabled = def != null && def.Enabled && def.Ingredients.Count > 0,
                Requirements = Requirements(def),
            });
            ItemManager.Instance.AddRecipe(recipe);
            banquets.Add(new Banquet { Variant = variant, Item = item, Recipe = recipe });
        }

        // A banquet with no ingredients is never cooked; it keeps a placeholder cost meanwhile.
        private static RequirementConfig[] Requirements(BanquetDef def) {
            if (def == null || def.Ingredients.Count == 0) { return new[] { new RequirementConfig("Coins", 1) }; }
            return def.Ingredients.Select(i => new RequirementConfig(i.Key, i.Value)).ToArray();
        }

        // The serving tray places feasts; banquets join its list once the game's items are in.
        private static void OnItemsRegistered() {
            GameObject tray = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab("Feaster") : null;
            PieceTable table = tray != null ? tray.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_buildPieces : null;
            if (table == null) {
                Logger.LogWarning("The game has no serving tray (Feaster); Guild Banquets cannot be set out.");
                return;
            }
            foreach (Banquet banquet in banquets) {
                if (table.m_pieces.Contains(banquet.Item.ItemPrefab) == false) { table.m_pieces.Add(banquet.Item.ItemPrefab); }
            }
            ApplySettings();
        }

        // What each banquet costs and whether it is cooked follow banquets.yaml, including the server's copy once it
        // arrives.
        private static void ApplySettings() {
            if (ObjectDB.instance == null) { return; }
            foreach (Banquet banquet in banquets) {
                Recipe recipe = banquet.Recipe?.Recipe;
                if (recipe == null) { continue; }
                BanquetDef def = ClansSettings.Banquets.Find(banquet.Variant.Biome);
                List<Piece.Requirement> requirements = new List<Piece.Requirement>();
                foreach (KeyValuePair<string, int> ingredient in def?.Ingredients ?? new Dictionary<string, int>()) {
                    ItemDrop drop = ObjectDB.instance.GetItemPrefab(ingredient.Key)?.GetComponent<ItemDrop>();
                    if (drop == null) { continue; }
                    requirements.Add(new Piece.Requirement { m_resItem = drop, m_amount = ingredient.Value, m_recover = false });
                }
                if (requirements.Count > 0) { recipe.m_resources = requirements.ToArray(); }
                recipe.m_enabled = def != null && def.Enabled && ClansConfig.EnableFeasts.Value && requirements.Count > 0;
            }
        }

        // A banquet's own strength and length, or a plain feast's (1 and 1).
        internal static BanquetDef DefOf(GameObject feast) {
            ClansPrefabs.BanquetVariant variant = feast != null ? ClansPrefabs.BanquetByPrefab(Utils.GetPrefabName(feast)) : null;
            return variant != null ? ClansSettings.Banquets.Find(variant.Biome) : null;
        }

        // The kitchen only cooks for its own clan, inside their lit hall.
        [HarmonyPatch(typeof(CraftingStation), nameof(CraftingStation.Interact))]
        private static class InteractPatch {
            private static bool Prefix(CraftingStation __instance, Humanoid user, ref bool __result) {
                if (Utils.GetPrefabName(__instance.gameObject) != ClansPrefabs.GuildKitchen) { return true; }
                long clanId = GuildHall.ClanOf(__instance);
                string refusal = clanId != ClanClient.Me.ClanId ? "$clans_err_kitchen_not_yours"
                    : GuildHall.InMyLitHall(__instance.transform.position) == false ? "$clans_err_chest_hall_cold"
                    : null;
                if (refusal == null) { return true; }
                user.Message(MessageHud.MessageType.Center, UiBind.Loc(refusal));
                __result = false;
                return false;
            }
        }
    }

    // Stamps a Guild Hall piece with its builder's clan.
    internal sealed class HallPiece : MonoBehaviour, IPlaced {
        public void OnPlaced() => GuildHall.StampBuildersClan(GetComponent<ZNetView>());
    }
}
