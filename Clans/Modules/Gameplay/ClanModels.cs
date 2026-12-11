using Clans.UI;
using Jotunn.Managers;
using System.Collections.Generic;
using UnityEngine;

namespace Clans.Gameplay {
    // The forged models (ClansUnity, Assets/Clans/Models) that replace the vanilla look of the Guild Hearth, the World
    // Boss gate and the race finish. They come from the clans bundle, which only clients load: a dedicated server keeps
    // the vanilla look, which nobody sees there.
    internal static class ClanModels {
        internal const string StonePortal = "Clans_Model_StonePortal";
        internal const string FinishRunestone = "Clans_Model_FinishRunestone";
        internal const string GuildHearth = "Clans_Model_GuildHearth";

        // A vanilla piece on Valheim's piece shader, whose material the models' textures are moved onto, so rain wets
        // them and the world's light falls on them as on any building.
        private const string ShaderSource = "hearth";
        private const string PieceShader = "Custom/Piece";

        // The wooden portal's swirl, whose particles sit 1.37 m above its root; the stone portal's opening is 1.5 m
        // wide and runs from 0.5 to 3 m up.
        private const string SwirlSource = "portal_wood";
        private const string SwirlChild = "_target_found_red";
        private const float SwirlLift = 0.38f;

        private static Material template;
        private static bool lookedForTemplate;
        private static readonly Dictionary<Material, Material> reshaded = new Dictionary<Material, Material>();

        internal static GameObject Add(string name, Transform parent) {
            GameObject prefab = ClansAssets.Prefab(name);
            if (prefab == null) { return null; }
            GameObject model = Object.Instantiate(prefab, parent, false);
            model.name = name;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true)) {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) { materials[i] = Reshade(materials[i]); }
                renderer.sharedMaterials = materials;
            }
            return model;
        }

        // Everything a prefab draws and collides with but the model that takes its place.
        internal static void ClearLook(GameObject prefab, GameObject keep) {
            for (int i = prefab.transform.childCount - 1; i >= 0; i--) {
                GameObject child = prefab.transform.GetChild(i).gameObject;
                if (child != keep) { Object.DestroyImmediate(child); }
            }
            foreach (Component component in prefab.GetComponents<Component>()) {
                if (component is Renderer || component is MeshFilter || component is Collider || component is LODGroup) {
                    Object.DestroyImmediate(component);
                }
            }
        }

        // Only the meshes under a child, keeping its sounds, lights and particles.
        internal static void ClearMeshes(Transform under) {
            if (under == null) { return; }
            foreach (MeshRenderer renderer in under.GetComponentsInChildren<MeshRenderer>(true)) { Object.DestroyImmediate(renderer); }
            foreach (MeshFilter filter in under.GetComponentsInChildren<MeshFilter>(true)) { Object.DestroyImmediate(filter); }
        }

        internal static void AddPortalSwirl(Transform portal) {
            GameObject source = PrefabManager.Instance.GetPrefab(SwirlSource);
            Transform swirl = source != null ? source.transform.Find(SwirlChild) : null;
            if (swirl == null) {
                Logger.LogWarning($"{SwirlSource} has no {SwirlChild}; the stone portal has no swirl.");
                return;
            }
            GameObject copy = Object.Instantiate(swirl.gameObject, portal, false);
            copy.name = "swirl";
            // It wakes switched off and waits for the wooden portal to find its target; this one always burns.
            foreach (EffectFade fade in copy.GetComponentsInChildren<EffectFade>(true)) { Object.DestroyImmediate(fade); }
            copy.transform.localPosition = new Vector3(0f, SwirlLift, 0f);
            copy.transform.localRotation = Quaternion.identity;
        }

        private static Material Reshade(Material source) {
            if (source == null) { return null; }
            Material piece = Template();
            if (piece == null) { return source; }
            if (reshaded.TryGetValue(source, out Material done)) { return done; }
            Material material = new Material(piece) { name = source.name };
            material.SetTexture("_MainTex", source.GetTexture("_MainTex"));
            material.SetTextureScale("_MainTex", Vector2.one);
            material.SetTextureOffset("_MainTex", Vector2.zero);
            if (material.HasProperty("_BumpMap")) { material.SetTexture("_BumpMap", source.GetTexture("_BumpMap")); }
            if (material.HasProperty("_Color")) { material.SetColor("_Color", Color.white); }
            reshaded[source] = material;
            return material;
        }

        private static Material Template() {
            if (lookedForTemplate) { return template; }
            lookedForTemplate = true;
            GameObject source = PrefabManager.Instance.GetPrefab(ShaderSource);
            if (source != null) {
                foreach (MeshRenderer renderer in source.GetComponentsInChildren<MeshRenderer>(true)) {
                    Material material = renderer.sharedMaterial;
                    if (material != null && material.shader != null && material.shader.name == PieceShader) {
                        template = material;
                        break;
                    }
                }
            }
            if (template == null) { Logger.LogWarning($"No {PieceShader} material found on {ShaderSource}; the Clans models keep their own shader."); }
            return template;
        }
    }
}
