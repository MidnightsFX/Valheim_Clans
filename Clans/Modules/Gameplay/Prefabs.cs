using Clans.Settings;
using Jotunn.Entities;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Clans.Gameplay {
    // Registers the activity totems, their placer, the race chests, the clan banners, the Guild Hall's pieces (the
    // kitchen and banquets included) and the Guild Feast effect, on every machine (a dedicated server included: it
    // places placers as bare ZDOs, and every prefab must exist for anyone to spawn them).
    //
    // Totems are copies of vanilla objects with everything interactive stripped (pieces, wear, item stands,
    // runestones, boss stones and any nested networked child), so they keep the look and nothing else.
    internal static class Prefabs {
        private static bool registered;

        private static readonly string[] RaceStartBases = { "BossStone_Eikthyr", "piece_chest_wood" };
        private static readonly string[] WorldBossBases = { "BossStone_Bonemass", "BossStone_Eikthyr", "piece_chest_wood" };
        private static readonly string[] RaceEndBases = { "piece_chest_blackmetal", "piece_chest", "piece_chest_wood" };
        private static readonly string[] ChestBases = { "chest_hildir1", "chest_hildir2", "chest_hildir3" };
        // Beside the destination's chest when the forged finish runestone is not there (a build without the bundle).
        private const string DestinationTotemBase = "BossStone_Eikthyr";
        private const float DestinationTotemGap = 0.3f;

        internal const int DestinationWidth = 8;
        internal const int DestinationHeight = 5;

        private static readonly List<CustomItem> chests = new List<CustomItem>();

        // A clan banner as the hammer offers it: its colour, and the icon it keeps for players outside a clan.
        internal sealed class BannerPiece {
            internal Piece Piece;
            internal ClansPrefabs.BannerVariant Variant;
            internal Sprite VanillaIcon;
        }

        internal static readonly List<BannerPiece> BannerPieces = new List<BannerPiece>();

        internal static void Init() {
            PrefabManager.OnVanillaPrefabsAvailable += Register;
            ClansSettings.Changed += ApplyChestSettings;
            ClanBanner.Init();
            ClanPieces.Init();
            GuildFeast.Init();
        }

        private static void Register() {
            if (registered) { return; }
            registered = true;
            try {
                GameObject start = MakeTotem(ClansPrefabs.RaceStart, RaceStartBases, keepContainer: false);
                if (start != null) { start.AddComponent<ClanTotem>(); }
                GameObject boss = MakeTotem(ClansPrefabs.WorldBoss, WorldBossBases, keepContainer: false);
                if (boss != null) {
                    LookLikePortal(boss);
                    boss.AddComponent<ClanTotem>();
                }
                GameObject end = MakeTotem(ClansPrefabs.RaceEnd, RaceEndBases, keepContainer: true);
                if (end != null) {
                    Container container = end.GetComponentInChildren<Container>(true);
                    if (container == null) { container = end.AddComponent<Container>(); }
                    container.m_name = "$clans_race_destination";
                    container.m_width = DestinationWidth;
                    container.m_height = DestinationHeight;
                    container.m_privacy = Container.PrivacySetting.Public;
                    container.m_checkGuardStone = false;
                    end.AddComponent<RaceDestination>();
                    AddDestinationTotem(end);
                }
                GameObject placer = MakePlacer();
                foreach (GameObject prefab in new[] { start, boss, end, placer }) {
                    if (prefab != null) { PrefabManager.Instance.AddPrefab(new CustomPrefab(prefab, false)); }
                }
                RegisterChests();
                foreach (ClansPrefabs.BannerVariant variant in ClansPrefabs.Banners) { RegisterBanner(variant); }
                GuildHall.Register();
            } catch (Exception e) {
                Logger.LogError($"Could not register the Clans activity prefabs: {e}");
            } finally {
                PrefabManager.OnVanillaPrefabsAvailable -= Register;
            }
        }

        // The totem placer: a networked object with nothing to see or touch. Built under an inactive holder, so its
        // ZNetView does not wake (and make a world object) while it is only a prefab.
        private static GameObject MakePlacer() {
            GameObject holder = new GameObject("Clans_PrefabHolder");
            holder.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(holder);
            GameObject placer = new GameObject(ClansPrefabs.Placer);
            placer.transform.SetParent(holder.transform, false);
            ZNetView view = placer.AddComponent<ZNetView>();
            view.m_persistent = true;
            view.m_type = ZDO.ObjectType.Default;
            view.m_distant = false;
            placer.AddComponent<TotemPlacer>();
            return placer;
        }

        private static GameObject MakeTotem(string name, string[] bases, bool keepContainer) {
            GameObject prefab = null;
            foreach (string baseName in bases) {
                if (PrefabManager.Instance.GetPrefab(baseName) == null) { continue; }
                prefab = PrefabManager.Instance.CreateClonedPrefab(name, baseName);
                if (prefab != null) { break; }
            }
            if (prefab == null) {
                Logger.LogError($"None of {string.Join(", ", bases)} exist; the {name} totem is unavailable.");
                return null;
            }
            Strip(prefab, keepContainer);
            ZNetView view = prefab.GetComponent<ZNetView>();
            if (view == null) { view = prefab.AddComponent<ZNetView>(); }
            view.m_persistent = true;
            view.m_type = ZDO.ObjectType.Default;
            view.m_distant = false;
            return prefab;
        }

        // Everything that makes the original a building piece or something to use.
        private static void Strip(GameObject prefab, bool keepContainer) {
            // A nested networked child (an item stand on a boss stone) would get a world object of its own.
            foreach (ZNetView child in prefab.GetComponentsInChildren<ZNetView>(true)) {
                if (child.gameObject != prefab) { UnityEngine.Object.DestroyImmediate(child.gameObject); }
            }
            foreach (Component component in prefab.GetComponentsInChildren<Component>(true)) {
                if (component == null || component is Transform || component is ZNetView) { continue; }
                if (keepContainer && component is Container) { continue; }
                if (component is Piece || component is WearNTear || component is Destructible || component is ItemStand || component is BossStone
                    || component is Hoverable || component is Interactable || component is Container || component is ImpactEffect) {
                    UnityEngine.Object.DestroyImmediate(component);
                }
            }
        }

        // The World Boss gate, and the totem its fight stands on in an arena, is the forged stone portal.
        private static void LookLikePortal(GameObject totem) {
            GameObject portal = ClanModels.Add(ClanModels.StonePortal, totem.transform);
            if (portal == null) { return; }
            ClanModels.ClearLook(totem, portal);
            ClanModels.AddPortalSwirl(totem.transform);
        }

        // A chest is easy to miss: the forged finish runestone stands beside it, or a copy of the start's boss stone
        // without the bundle. Only meshes and colliders, so it is part of the destination (using it opens the chest).
        // The destination prefab is held inactive, so the marker wakes only with each destination in the world.
        private static void AddDestinationTotem(GameObject destination) {
            Bounds chest = MeshBounds(destination, destination.transform);
            GameObject runestone = ClanModels.Add(ClanModels.FinishRunestone, destination.transform);
            GameObject totem = runestone ?? CopyLook(DestinationTotemBase, destination.transform);
            if (totem == null) {
                Logger.LogWarning($"{DestinationTotemBase} does not exist; the race destination has no totem beside it.");
                return;
            }
            totem.name = "Clans_DestinationTotem";
            totem.transform.localPosition = Vector3.zero;
            // The runestone's carved face is on its +z side and the chest opens on -z; turned, both face the same way.
            totem.transform.localRotation = runestone != null ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;

            // Edge to edge with the chest, a little apart, and within the ground the placer clears (ClansPrefabs.Footprint).
            Bounds marker = MeshBounds(totem, destination.transform);
            float shift = Mathf.Clamp(chest.min.x - DestinationTotemGap - marker.max.x, -2f, -0.8f);
            totem.transform.localPosition = new Vector3(shift, 0f, 0f);
        }

        private static GameObject CopyLook(string sourceName, Transform parent) {
            GameObject source = PrefabManager.Instance.GetPrefab(sourceName);
            if (source == null) { return null; }
            GameObject copy = UnityEngine.Object.Instantiate(source, parent, false);
            foreach (ZNetView child in copy.GetComponentsInChildren<ZNetView>(true)) {
                if (child.gameObject != copy) { UnityEngine.Object.DestroyImmediate(child.gameObject); }
            }
            // Last first, so a component another one needs goes after it.
            MonoBehaviour[] behaviours = copy.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = behaviours.Length - 1; i >= 0; i--) {
                if (behaviours[i] != null) { UnityEngine.Object.DestroyImmediate(behaviours[i]); }
            }
            foreach (Rigidbody body in copy.GetComponentsInChildren<Rigidbody>(true)) { UnityEngine.Object.DestroyImmediate(body); }
            return copy;
        }

        // The box an object's meshes fill, in another's space. Read from the meshes: the renderers of an inactive
        // prefab report no bounds.
        private static Bounds MeshBounds(GameObject of, Transform space) {
            Matrix4x4 toSpace = space.worldToLocalMatrix;
            Bounds bounds = new Bounds();
            bool any = false;
            foreach (MeshFilter filter in of.GetComponentsInChildren<MeshFilter>(true)) {
                if (filter.sharedMesh == null) { continue; }
                Matrix4x4 toLocal = toSpace * filter.transform.localToWorldMatrix;
                Bounds mesh = filter.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++) {
                    Vector3 sign = new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f);
                    Vector3 point = toLocal.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, sign));
                    if (any) {
                        bounds.Encapsulate(point);
                    } else {
                        bounds = new Bounds(point, Vector3.zero);
                        any = true;
                    }
                }
            }
            return bounds;
        }

        // Each banner keeps everything its vanilla one has (recipe and dyes, workbench, comfort, wear); ClanBanner adds
        // the blank cloth and the emblem.
        private static void RegisterBanner(ClansPrefabs.BannerVariant variant) {
            if (PrefabManager.Instance.GetPrefab(variant.Base) == null) {
                Logger.LogError($"{variant.Base} does not exist; the {variant.Colour} clan banner is unavailable.");
                return;
            }
            CustomPiece banner = new CustomPiece(variant.Prefab, variant.Base, "Hammer");
            if (banner.PiecePrefab == null || banner.Piece == null) {
                Logger.LogError($"Could not copy {variant.Base} for the {variant.Colour} clan banner.");
                return;
            }
            banner.Piece.m_name = variant.Name;
            banner.Piece.m_description = "$clans_banner_description";
            banner.PiecePrefab.AddComponent<ClanBanner>();
            PieceManager.Instance.AddPiece(banner);
            ClanPieces.Add(banner.Piece, () => ClanBanner.CanBuild, _ => null, protect: false);
            BannerPieces.Add(new BannerPiece { Piece = banner.Piece, Variant = variant, VanillaIcon = banner.Piece.m_icon });
        }

        private static void RegisterChests() {
            for (int tier = 0; tier < ClansPrefabs.RaceTiers; tier++) {
                string baseName = ChestBases[tier];
                List<RaceTier> tiers = ClansSettings.Activities.Race.Tiers;
                if (tier < tiers.Count && string.IsNullOrEmpty(tiers[tier].BasePrefab) == false && PrefabManager.Instance.GetPrefab(tiers[tier].BasePrefab) != null) {
                    baseName = tiers[tier].BasePrefab;
                }
                CustomItem item = new CustomItem(ClansPrefabs.RaceChest(tier), baseName);
                if (item.ItemDrop == null) {
                    Logger.LogError($"Could not copy {baseName} for race chest tier {tier}.");
                    continue;
                }
                ItemDrop.ItemData.SharedData shared = item.ItemDrop.m_itemData.m_shared;
                shared.m_name = "$clans_race_chest_" + tier;
                shared.m_description = "$clans_race_chest_description";
                shared.m_teleportable = false;
                // Vanilla refuses any item of tool tier 1000 or more at a portal, even with "teleport all".
                shared.m_toolTier = 1000;
                shared.m_maxStackSize = 1;
                shared.m_questItem = false;
                item.ItemDrop.m_autoDestroy = false;
                ItemManager.Instance.AddItem(item);
                chests.Add(item);
            }
            ApplyChestSettings();
        }

        // Weights follow activities.yaml, including the server's copy once it arrives.
        private static void ApplyChestSettings() {
            List<RaceTier> tiers = ClansSettings.Activities.Race.Tiers;
            for (int tier = 0; tier < chests.Count && tier < tiers.Count; tier++) {
                ItemDrop drop = chests[tier].ItemDrop;
                if (drop != null) { drop.m_itemData.m_shared.m_weight = Mathf.Max(1f, tiers[tier].Weight); }
                GameObject live = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab(ClansPrefabs.RaceChest(tier)) : null;
                ItemDrop liveDrop = live != null ? live.GetComponent<ItemDrop>() : null;
                if (liveDrop != null) { liveDrop.m_itemData.m_shared.m_weight = Mathf.Max(1f, tiers[tier].Weight); }
            }
        }
    }
}
