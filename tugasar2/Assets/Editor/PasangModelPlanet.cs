using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Vuforia;

public static class PasangModelPlanet
{
    private const string AssetsFolder = "Assets/ModelPlanet";
    private const string Database = "Vuforia/TataSurya.xml";

    private sealed class Planet
    {
        public string Id { get; }
        public string Name { get; }
        public string Texture { get; }
        public string Description { get; }

        public Planet(string id, string name, string texture, string description)
        {
            Id = id;
            Name = name;
            Texture = texture;
            Description = description;
        }
    }

    private static readonly Planet[] Planets =
    {
        new("bumi", "Bumi", "2k_earth_with_clouds.jpg", "Bumi adalah planet ketiga dari Matahari. Sebagian besar permukaannya tertutup air."),
        new("merkurius", "Merkurius", "2k_mercury.jpg", "Merkurius adalah planet terdekat dari Matahari. Permukaannya berbatu dan dipenuhi kawah tumbukan."),
        new("venus", "Venus", "2k_venus_surface.jpg", "Venus memiliki atmosfer tebal yang memerangkap panas. Permukaannya paling panas di antara planet Tata Surya."),
        new("mars", "Mars", "2k_mars.jpg", "Oksida besi pada permukaan membuat Mars tampak merah. Di Mars terdapat gunung berapi Olympus Mons."),
        new("jupiter", "Jupiter", "2k_jupiter.jpg", "Jupiter adalah planet terbesar di Tata Surya. Bintik Merah Besarnya merupakan badai raksasa."),
        new("saturnus", "Saturnus", "2k_saturn.jpg", "Saturnus adalah raksasa gas yang dikelilingi cincin dari partikel es dan batu."),
        new("uranus", "Uranus", "2k_uranus.jpg", "Uranus adalah raksasa es berwarna biru kehijauan. Sumbu rotasinya sangat miring."),
        new("neptunus", "Neptunus", "2k_neptune.jpg", "Neptunus adalah planet terluar di Tata Surya. Atmosfernya memiliki angin yang sangat kencang."),
        new("matahari", "Matahari", "2k_sun.jpg", "Matahari adalah bintang di pusat Tata Surya. Cahayanya menjadi sumber energi utama bagi Bumi."),
        new("bulan", "Bulan", "2k_moon.jpg", "Bulan adalah satelit alami Bumi. Permukaannya memiliki kawah dan dataran gelap bekas aliran lava."),
        new("cincin-saturnus", "Cincin Saturnus", "2k_saturn_ring_alpha.png", "Cincin Saturnus tersusun atas banyak partikel yang mengorbit planet, terutama es."),
        new("bumi-dan-bulan", "Bumi dan Bulan", "2k_earth_with_clouds.jpg", "Bulan mengorbit Bumi. Tarikan gravitasinya ikut memengaruhi pasang dan surut air laut."),
    };

    [MenuItem("Tools/Tata Surya/Pasang Model pada Semua Marker")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Keluar dari Play Mode dulu.");
        Scene scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var template = roots.SingleOrDefault(root => root.name == "MarkerBumi");
        var ui = roots.Select(root => root.GetComponent<AturDeskripsi>()).SingleOrDefault(component => component != null);
        if (template == null || template.GetComponent<ImageTargetBehaviour>() == null ||
            template.GetComponent<TracableAR>() == null || ui == null ||
            ui.txtNama == null || ui.txtDeskripsi == null)
        {
            throw new InvalidOperationException("Scene harus memiliki MarkerBumi dan pengaturan deskripsi yang sudah terhubung.");
        }

        var database = XDocument.Load(Path.Combine(Application.streamingAssetsPath, Database));
        var targetNames = new HashSet<string>(database.Descendants("ImageTarget").Select(node => (string)node.Attribute("name")));
        var models = new Dictionary<string, GameObject>();
        foreach (Planet planet in Planets)
        {
            if (!targetNames.Contains(planet.Id)) throw new InvalidOperationException("Target tidak ditemukan: " + planet.Id);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{AssetsFolder}/{planet.Id}.fbx");
            if (asset == null || asset.GetComponentsInChildren<MeshRenderer>(true).Length == 0)
                throw new InvalidOperationException("FBX gagal diimpor: " + planet.Id);
            models.Add(planet.Id, asset);
        }
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (lit == null || unlit == null) throw new InvalidOperationException("Shader URP belum tersedia.");

        Undo.IncrementCurrentGroup();
        int operation = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Pasang model marker Tata Surya");
        try
        {
            var markerByTarget = new Dictionary<string, GameObject>();
            foreach (GameObject root in roots)
            {
                var behaviour = root.GetComponent<ImageTargetBehaviour>();
                if (behaviour == null) continue;
                string id = new SerializedObject(behaviour).FindProperty("mTrackableName").stringValue;
                if (!string.IsNullOrEmpty(id)) markerByTarget.TryAdd(id, root);
            }
            for (int i = 0; i < Planets.Length; i++)
            {
                Planet planet = Planets[i];
                if (markerByTarget.ContainsKey(planet.Id)) continue;
                GameObject marker = UnityEngine.Object.Instantiate(template);
                Undo.RegisterCreatedObjectUndo(marker, "Tambah marker " + planet.Name);
                marker.name = "Marker" + planet.Name.Replace(" ", "");
                marker.transform.position = template.transform.position + new Vector3((i % 4) * 0.19f, 0f, (i / 4) * 0.19f);
                SetMarkerTarget(marker.GetComponent<ImageTargetBehaviour>(), planet.Id);
                markerByTarget.Add(planet.Id, marker);
            }

            var observers = new TracableAR[Planets.Length];
            var names = new string[Planets.Length];
            var descriptions = new string[Planets.Length];
            for (int i = 0; i < Planets.Length; i++)
            {
                Planet planet = Planets[i];
                GameObject marker = markerByTarget[planet.Id];
                var observer = marker.GetComponent<TracableAR>();
                if (observer == null) throw new InvalidOperationException("TracableAR belum tersedia pada " + marker.name);
                if (!HasVisualChild(marker.transform, planet.Id))
                    AddVisual(marker.transform, planet, models[planet.Id], lit, unlit);
                observers[i] = observer;
                int oldIndex = Array.IndexOf(ui.ar ?? Array.Empty<TracableAR>(), observer);
                names[i] = ExistingText(ui.nama, oldIndex, planet.Name);
                descriptions[i] = ExistingText(ui.deskripsi, oldIndex, planet.Description);
            }

            Undo.RecordObject(ui, "Hubungkan keterangan planet");
            ui.ar = observers;
            ui.nama = names;
            ui.deskripsi = descriptions;
            EditorUtility.SetDirty(ui);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Scene gagal disimpan.");
            Undo.CollapseUndoOperations(operation);
            Selection.activeGameObject = template;
            Debug.Log("Tata Surya: " + observers.Length + " Image Target, model, dan keterangan terhubung.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(operation);
            throw;
        }
    }

    private static string ExistingText(string[] values, int index, string fallback)
    {
        return values != null && index >= 0 && index < values.Length && !string.IsNullOrWhiteSpace(values[index])
            ? values[index] : fallback;
    }

    private static bool HasVisualChild(Transform marker, string target)
    {
        Transform holder = marker.Find(target) ?? marker.Find("bumi");
        return holder != null && holder.GetComponentInChildren<MeshRenderer>(true) != null;
    }

    private static void SetMarkerTarget(ImageTargetBehaviour behaviour, string target)
    {
        var data = new SerializedObject(behaviour);
        data.FindProperty("mTrackableName").stringValue = target;
        data.FindProperty("mDataSetPath").stringValue = Database;
        var preview = data.FindProperty("mPreview").objectReferenceValue;
        data.ApplyModifiedProperties();
        if (preview == null) return;
        var previewData = new SerializedObject(preview);
        previewData.FindProperty("mTargetName").stringValue = target;
        previewData.FindProperty("mDatasetName").stringValue = Database;
        previewData.ApplyModifiedProperties();
    }

    private static void AddVisual(Transform marker, Planet planet, GameObject asset, Shader lit, Shader unlit)
    {
        Transform holder = marker.Find(planet.Id) ?? marker.Find("bumi");
        if (holder == null)
        {
            var newHolder = new GameObject(planet.Id);
            Undo.RegisterCreatedObjectUndo(newHolder, "Buat penampung model " + planet.Name);
            holder = newHolder.transform;
            Undo.SetTransformParent(holder, marker, "Jadikan anak marker");
            holder.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
        else if (marker.name != "MarkerBumi")
        {
            Undo.RecordObject(holder.gameObject, "Nama objek planet");
            holder.gameObject.name = planet.Id;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, holder);
        Undo.RegisterCreatedObjectUndo(instance, "Pasang FBX " + planet.Name);
        instance.name = "Model " + planet.Name;
        var renderers = instance.GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer renderer in renderers)
        {
            string texture = planet.Texture;
            if (planet.Id == "saturnus" && renderer.name.Contains("Ring", StringComparison.OrdinalIgnoreCase))
                texture = "2k_saturn_ring_alpha.png";
            if (planet.Id == "bumi-dan-bulan" && renderer.name.Contains("Moon", StringComparison.OrdinalIgnoreCase))
                texture = "2k_moon.jpg";
            renderer.sharedMaterials = Enumerable.Repeat(
                GetSurface(texture, planet.Id == "matahari" ? unlit : lit), renderer.sharedMaterials.Length).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }

        Bounds bounds = Measure(holder, renderers);
        float diameter = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (diameter <= 0f) throw new InvalidOperationException("Ukuran model tidak valid: " + planet.Id);
        float scale = 0.083f / diameter;
        instance.transform.localScale *= scale;
        instance.transform.localPosition = (instance.transform.localPosition - bounds.center) * scale
                                          + Vector3.up * (bounds.extents.y * scale + 0.012f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
    }

    private static Bounds Measure(Transform holder, MeshRenderer[] renderers)
    {
        Bounds measured = default;
        bool first = true;
        foreach (MeshRenderer renderer in renderers)
        {
            Bounds local = renderer.localBounds;
            Matrix4x4 toHolder = holder.worldToLocalMatrix * renderer.localToWorldMatrix;
            for (int mask = 0; mask < 8; mask++)
            {
                Vector3 point = toHolder.MultiplyPoint3x4(new Vector3(
                    (mask & 1) == 0 ? local.min.x : local.max.x,
                    (mask & 2) == 0 ? local.min.y : local.max.y,
                    (mask & 4) == 0 ? local.min.z : local.max.z));
                if (first) { measured = new Bounds(point, Vector3.zero); first = false; }
                else measured.Encapsulate(point);
            }
        }
        return measured;
    }

    private static Material GetSurface(string textureName, Shader shader)
    {
        string materials = AssetsFolder + "/Materials";
        if (!AssetDatabase.IsValidFolder(materials)) AssetDatabase.CreateFolder(AssetsFolder, "Materials");
        string path = materials + "/" + Path.GetFileNameWithoutExtension(textureName) + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{AssetsFolder}/Textures/{textureName}");
        if (texture == null) throw new InvalidOperationException("Tekstur belum terimpor: " + textureName);
        material = new Material(shader) { name = Path.GetFileNameWithoutExtension(textureName) };
        material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.16f);
        if (textureName.EndsWith("_alpha.png", StringComparison.Ordinal))
        {
            material.SetFloat("_Surface", 1);
            material.SetFloat("_ZWrite", 0);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
