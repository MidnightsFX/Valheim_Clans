using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The AssetForge models under Assets/Clans/Models (each folder as published: the FBX, its textures, asset.json,
// README and NOTICES) become the prefabs under Assets/Clans/Bundle/Models that the mod puts in place of vanilla
// looks. Only the prefabs and what they use go into the bundle; the source folders stay out of it.
//
// From the editor: menu Clans/Build Model Prefabs. Headless, with the editor closed (prefabs, then the bundle):
//   Unity.exe -batchmode -quit -projectPath ClansUnity -executeMethod ClansModelBuilder.BuildFromCommandLine -logFile models.log
public static class ClansModelBuilder {
    internal const string Source = "Assets/Clans/Models/";
    private const string Output = "Assets/Clans/Bundle/Models";

    private sealed class Model {
        public string Folder;
        public string File;
        public string Prefab;
        public float Scale = 1f;
        // Collide with the LOD1 mesh instead of the convex hull, which would fill an opening.
        public bool WalkThrough;
        // Screen height below which the model is not drawn.
        public float Cull = 0.015f;
    }

    private static readonly Model[] Models = {
        new Model { Folder = "Stone Portal", File = "StonePortal", Prefab = "Clans_Model_StonePortal", WalkThrough = true, Cull = 0.008f },
        new Model { Folder = "Finish Runestone", File = "FinishRunestone", Prefab = "Clans_Model_FinishRunestone" },
        // Forged 13 m across: its brief's height was for a centre pillar that was later taken out.
        new Model { Folder = "Guild Hearth Core", File = "GuildHearthCore", Prefab = "Clans_Model_GuildHearth", Scale = 0.273f },
    };

    [MenuItem("Clans/Build Model Prefabs")]
    public static void BuildAll() {
        if (AssetDatabase.IsValidFolder(Output) == false) { AssetDatabase.CreateFolder("Assets/Clans/Bundle", "Models"); }
        foreach (Model model in Models) { Build(model); }
        AssetDatabase.SaveAssets();
    }

    public static void BuildFromCommandLine() {
        BuildAll();
        ClansBundleBuilder.Build();
    }

    private static void Build(Model m) {
        string folder = Source + m.Folder + "/";
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(folder + m.File + ".fbx");
        Texture2D baseColor = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "Textures/" + m.File + "_BaseColor.png");
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "Textures/" + m.File + "_Normal.png");
        if (fbx == null || baseColor == null || normal == null) {
            Debug.LogError($"[Clans] {m.Folder}: the FBX or a texture is missing under {folder}.");
            return;
        }

        // Standard here; the mod moves these textures onto Valheim's piece shader at runtime.
        string materialPath = $"{Output}/M_{m.File}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null) {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.SetTexture("_MainTex", baseColor);
        material.SetTexture("_BumpMap", normal);
        material.EnableKeyword("_NORMALMAP");
        material.SetFloat("_Glossiness", 0.15f);
        material.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(material);

        GameObject root = new GameObject(m.Prefab);
        GameObject model = Object.Instantiate(fbx, root.transform, false);
        model.name = "model";
        model.transform.localScale *= m.Scale;
        foreach (Animator animator in model.GetComponentsInChildren<Animator>(true)) { Object.DestroyImmediate(animator); }

        Transform lod0 = Find(model, "_LOD0");
        Transform lod1 = Find(model, "_LOD1");
        Transform hull = Find(model, "_Collider");
        // The forge keeps an LOD2 that passed its silhouette check, but on these models it is visibly broken.
        Transform lod2 = Find(model, "_LOD2");
        if (lod2 != null) { Object.DestroyImmediate(lod2.gameObject); }

        List<LOD> lods = new List<LOD>();
        foreach (Transform lod in new[] { lod0, lod1 }) {
            if (lod == null) { continue; }
            Renderer[] renderers = lod.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers) {
                renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
            lods.Add(new LOD(lods.Count == 0 ? 0.25f : m.Cull, renderers));
        }
        if (lods.Count == 1) { lods[0] = new LOD(m.Cull, lods[0].renderers); }
        LODGroup group = model.GetComponent<LODGroup>();
        if (group == null) { group = model.AddComponent<LODGroup>(); }
        group.SetLODs(lods.ToArray());
        group.RecalculateBounds();

        if (hull != null) {
            MeshFilter hullFilter = hull.GetComponent<MeshFilter>();
            Mesh hullMesh = hullFilter != null ? hullFilter.sharedMesh : null;
            Object.DestroyImmediate(hull.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(hull.GetComponent<MeshFilter>());
            if (m.WalkThrough == false && hullMesh != null) {
                hull.gameObject.AddComponent<MeshCollider>().sharedMesh = hullMesh;
                hull.GetComponent<MeshCollider>().convex = true;
            } else {
                Object.DestroyImmediate(hull.gameObject);
            }
        }
        if (m.WalkThrough && lod1 != null) {
            GameObject collider = new GameObject("collider");
            collider.transform.SetParent(lod1.parent, false);
            collider.transform.localPosition = lod1.localPosition;
            collider.transform.localRotation = lod1.localRotation;
            collider.transform.localScale = lod1.localScale;
            collider.AddComponent<MeshCollider>().sharedMesh = lod1.GetComponent<MeshFilter>().sharedMesh;
        }

        Bounds bounds = lod0 != null ? lod0.GetComponent<Renderer>().bounds : new Bounds();
        PrefabUtility.SaveAsPrefabAsset(root, $"{Output}/{m.Prefab}.prefab");
        Object.DestroyImmediate(root);
        Debug.Log($"[Clans] Built {m.Prefab}: {bounds.size.x:0.00} x {bounds.size.y:0.00} x {bounds.size.z:0.00} m, centre {bounds.center}, {lods.Count} LODs.");
    }

    private static Transform Find(GameObject model, string suffix) {
        return model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.EndsWith(suffix));
    }
}

// Import settings for the AssetForge models: no imported materials (the builder makes them), no animation, tangents
// for the normal map, meshes kept readable for the colliders; crunched textures to keep the bundle small.
public class ClansModelImporter : AssetPostprocessor {
    private void OnPreprocessModel() {
        if (assetPath.StartsWith(ClansModelBuilder.Source) == false) { return; }
        ModelImporter importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importBlendShapes = false;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.isReadable = true;
    }

    private void OnPreprocessTexture() {
        if (assetPath.StartsWith(ClansModelBuilder.Source) == false) { return; }
        TextureImporter importer = (TextureImporter)assetImporter;
        bool normal = Path.GetFileNameWithoutExtension(assetPath).EndsWith("_Normal");
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = normal == false;
        importer.mipmapEnabled = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.crunchedCompression = true;
        importer.compressionQuality = 50;
    }
}
