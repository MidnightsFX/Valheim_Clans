using Clans.Client;
using Clans.Net;
using Clans.Settings;
using Clans.UI;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using System.Globalization;
using UnityEngine;

namespace Clans.Gameplay {
    // Feasts in a Guild Hall. A feast set out inside its builder's lit hall serves 10 plus 2 per clan member, and a
    // member of that clan who eats from it while the hall is lit gets the Guild Feast effect on top of the food: more
    // health, stamina and eitr (the hall level's, times the feast's strength), for minutes set by the eater's comfort,
    // the hall level and the feast. Anyone else eats it as a plain feast.
    internal static class GuildFeast {
        internal const string EffectName = "Clans_SE_GuildFeast";
        internal static readonly int EffectHash = EffectName.GetStableHashCode();
        // Feast object keys: the servings it was set out with, and the clan whose hall it stands in.
        internal const string ServingsKey = "clans_feast_servings";
        // The effect's time left, kept in the character's data over a logout, as food is.
        private const string SavedKey = "Clans.GuildFeast";
        private const int BaseServings = 10;
        private const int ServingsPerMember = 2;

        internal static void Init() {
            PrefabManager.OnVanillaPrefabsAvailable += Register;
        }

        private static void Register() {
            PrefabManager.OnVanillaPrefabsAvailable -= Register;
            SE_GuildFeast effect = ScriptableObject.CreateInstance<SE_GuildFeast>();
            effect.name = EffectName;
            effect.m_name = "$clans_se_feast";
            effect.m_tooltip = "$clans_se_feast_tooltip";
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(effect, fixReference: false));
            // Every feast, other mods' too, serves more in a hall.
            AddToAll();
            PrefabManager.OnPrefabsRegistered += AddToAll;
        }

        private static void AddToAll() {
            if (ZNetScene.instance == null) { return; }
            foreach (GameObject prefab in ZNetScene.instance.m_prefabs) { AddHallFeast(prefab); }
        }

        internal static HallFeast AddHallFeast(GameObject prefab) {
            if (prefab == null || prefab.GetComponent<Feast>() == null) { return null; }
            HallFeast hall = prefab.GetComponent<HallFeast>();
            return hall != null ? hall : prefab.AddComponent<HallFeast>();
        }

        internal static int ServingsFor(ClanDetailInfo clan) => BaseServings + ServingsPerMember * (clan?.Members.Count ?? 0);

        private static int Servings(Feast feast) {
            ZNetView view = feast.GetComponent<ZNetView>();
            return view != null && view.IsValid() ? view.GetZDO().GetInt(ServingsKey, 0) : 0;
        }

        // Gives the effect to the local player, unless what they have already is stronger and lasts longer.
        private static void Give(Feast feast) {
            Player player = Player.m_localPlayer;
            ClanDetailInfo clan = ClanClient.MyClan;
            if (player == null || clan == null) { return; }
            ClanLevelDef level = ClansSettings.Levels.Get(clan.Level);
            BanquetDef banquet = GuildKitchen.DefOf(feast.gameObject);
            float strength = banquet != null ? banquet.Strength : 1f;
            float minutes = Mathf.Max(1, player.GetComfortLevel()) * level.FeastMinutesPerComfort * (banquet != null ? banquet.Minutes : 1f);
            Give(player, level.FeastHealth * strength, level.FeastStamina * strength, level.FeastEitr * strength, minutes * 60f);
        }

        private static void Give(Player player, float health, float stamina, float eitr, float seconds) {
            if (seconds <= 0f) { return; }
            SEMan seman = player.GetSEMan();
            if (seman.GetStatusEffect(EffectHash) is SE_GuildFeast held && held.GetRemaningTime() >= seconds && held.Health >= health) { return; }
            seman.RemoveStatusEffect(EffectHash, quiet: true);
            if (seman.AddStatusEffect(EffectHash, resetTime: true) is SE_GuildFeast effect) {
                effect.Health = health;
                effect.Stamina = stamina;
                effect.Eitr = eitr;
                effect.m_ttl = seconds;
            }
        }

        [HarmonyPatch(typeof(Player), "GetTotalFoodValue")]
        private static class FoodValuePatch {
            private static void Postfix(Player __instance, ref float hp, ref float stamina, ref float eitr) {
                if (__instance.GetSEMan()?.GetStatusEffect(EffectHash) is SE_GuildFeast effect) {
                    hp += effect.Health;
                    stamina += effect.Stamina;
                    eitr += effect.Eitr;
                }
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.Save))]
        private static class SavePatch {
            private static void Prefix(Player __instance) {
                if (__instance != Player.m_localPlayer) { return; }
                if (__instance.GetSEMan()?.GetStatusEffect(EffectHash) is SE_GuildFeast effect && effect.GetRemaningTime() > 0f) {
                    __instance.m_customData[SavedKey] = string.Join("|",
                        Number(effect.GetRemaningTime()), Number(effect.Health), Number(effect.Stamina), Number(effect.Eitr));
                } else {
                    __instance.m_customData.Remove(SavedKey);
                }
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.OnSpawned))]
        private static class SpawnPatch {
            private static void Postfix(Player __instance) {
                if (__instance != Player.m_localPlayer || __instance.m_customData.TryGetValue(SavedKey, out string saved) == false) { return; }
                if (ClansConfig.EnableFeasts.Value == false) { return; }
                string[] parts = saved.Split('|');
                if (parts.Length == 4 && Parse(parts[0], out float left) && Parse(parts[1], out float health)
                    && Parse(parts[2], out float stamina) && Parse(parts[3], out float eitr)) {
                    Give(__instance, health, stamina, eitr, left);
                }
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.OnDeath))]
        private static class DeathPatch {
            private static void Postfix(Player __instance) {
                if (__instance != Player.m_localPlayer) { return; }
                __instance.GetSEMan()?.RemoveStatusEffect(EffectHash, quiet: true);
                __instance.m_customData.Remove(SavedKey);
            }
        }

        private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
        private static bool Parse(string text, out float value) => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        // More servings stand for a bigger share of the feast: what a removed feast gives back follows this.
        [HarmonyPatch(typeof(Feast), nameof(Feast.GetStackPercentige))]
        private static class StackPatch {
            private static bool Prefix(Feast __instance, ref float __result) {
                int servings = Servings(__instance);
                if (servings <= 0) { return true; }
                __result = Mathf.Max(__instance.GetStack(), 0) / (float)servings;
                return false;
            }
        }

        [HarmonyPatch(typeof(Feast), nameof(Feast.GetHoverText))]
        private static class HoverPatch {
            private static void Postfix(Feast __instance, ref string __result) {
                int servings = Servings(__instance);
                int stack = __instance.GetStack();
                if (servings <= 0 || stack <= 0 || Player.m_localPlayer == null) { return; }
                if (Vector3.Distance(Player.m_localPlayer.transform.position, __instance.transform.position) >= __instance.m_useDistance) { return; }
                ClanSummary clan = ClanClient.Clan(GuildHall.ClanOf(__instance));
                __result = Localization.instance.Localize(__instance.GetHoverName() + $"\n[<color=yellow><b>$KEY_Use</b></color>] $item_eat ( {stack}/{servings} )");
                if (clan != null) { __result += "\n" + UiBind.Loc("$clans_feast_hall_line", clan.Name); }
            }
        }

        // Runs on the eater's machine once the feast's owner has taken a serving away.
        [HarmonyPatch(typeof(Feast), "RPC_EatConfirmation")]
        private static class EatPatch {
            private static void Postfix(Feast __instance) {
                if (ClansConfig.EnableFeasts.Value == false) { return; }
                long clanId = GuildHall.ClanOf(__instance);
                if (clanId == 0 || clanId != ClanClient.Me.ClanId || GuildHall.InMyLitHall(__instance.transform.position) == false) { return; }
                Give(__instance);
            }
        }
    }

    // On every feast: sets out more servings, and claims it for the hall, when it is placed inside its builder's lit
    // hall.
    internal sealed class HallFeast : MonoBehaviour, IPlaced {
        public void OnPlaced() {
            if (ClansConfig.EnableFeasts.Value == false || GuildHall.InMyLitHall(transform.position) == false) { return; }
            ZNetView view = GetComponent<ZNetView>();
            ZDO zdo = view != null ? view.GetZDO() : null;
            if (zdo == null) { return; }
            int servings = GuildFeast.ServingsFor(ClanClient.MyClan);
            zdo.Set(ZDOVars.s_value, servings);
            zdo.Set(GuildFeast.ServingsKey, servings);
            zdo.Set(ClansPrefabs.ClanKey, ClanClient.Me.ClanId);
            GetComponent<Feast>()?.UpdateVisual();
        }
    }

    // The Guild Feast effect: what it adds is set when it is given (GuildFeast.Give), and read by the food patch.
    internal sealed class SE_GuildFeast : SE_Stats {
        internal float Health;
        internal float Stamina;
        internal float Eitr;

        public override void Setup(Character character) {
            if (m_icon == null) { m_icon = Icon(); }
            base.Setup(character);
        }

        public override string GetTooltipString() {
            string text = Localization.instance.Localize(m_tooltip);
            text += "\n" + UiBind.Loc("$clans_se_feast_adds", Mathf.RoundToInt(Health), Mathf.RoundToInt(Stamina), Mathf.RoundToInt(Eitr));
            return text;
        }

        private static Sprite Icon() {
            GameObject feast = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab("FeastMeadows") : null;
            ItemDrop drop = feast != null ? feast.GetComponent<ItemDrop>() : null;
            return drop != null && drop.m_itemData.m_shared.m_icons.Length > 0 ? drop.m_itemData.m_shared.m_icons[0] : null;
        }
    }
}
