using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using WeaponLab;

// Explicit editor API entry point. No automatic postprocessor or menu migration.
public static class Task007KSetup
{
    private const string Package = "C:/Users/ranmola/Documents/Codex/2026-11-07/referenced-chatgpt-conversation-this-is-an/outputs/Task007K_AllMonsterFX";
    private const string Destination = "Assets/Art/Task007K/Atlases";
    private static Type RuntimeType(string name)
    {
        var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("WeaponLab." + name)).FirstOrDefault(t => t != null);
        if (type == null || !typeof(MonoBehaviour).IsAssignableFrom(type)) throw new InvalidOperationException("Runtime type is not compiled: " + name);
        return type;
    }
    private static string Hash(string path)
    {
        using (var sha = SHA256.Create()) using (var stream = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
    }
    private static void CopyUnchanged(string source, string target)
    {
        if (File.Exists(target))
        {
            if (Hash(source) != Hash(target)) throw new InvalidOperationException("Existing imported asset differs; preserve and inspect: " + target);
            return;
        }
        File.Copy(source, target);
    }
    public static string Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || EditorApplication.isCompiling || scene.path != "Assets/Scenes/WeaponLab_006.unity" || scene.isDirty)
            throw new InvalidOperationException("Requires compiled saved 006 edit scene.");
        Type actorType = RuntimeType("MonsterFXActor"), libraryType = RuntimeType("MonsterFXLibrary"), playerType = RuntimeType("MonsterFXPlayer");
        var manifest = JObject.Parse(File.ReadAllText(Path.Combine(Package, "manifest.json")));
        var index = JArray.Parse(File.ReadAllText(Path.Combine(Package, "AtlasIndex.json")));
        var coverage = (JObject)manifest["coverage"];
        if (index.Count != 37 || coverage.Properties().Count() != 16) throw new InvalidOperationException("Expected 37 clips and 16 life objects.");
        foreach (var objectMapping in coverage.Properties())
            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Run007J/" + objectMapping.Name + ".prefab") == null)
                throw new InvalidOperationException("Missing current prefab: " + objectMapping.Name);
        var stages = UnityEngine.Object.FindObjectsByType<StageManager>(FindObjectsSortMode.None).Where(s => s.gameObject.scene == scene).ToArray();
        if (stages.Length != 1) throw new InvalidOperationException("Expected one current-scene StageManager.");
        Directory.CreateDirectory(Destination);
        var textures = new Texture2D[index.Count]; var metadata = new TextAsset[index.Count]; var ids = new string[index.Count];
        int totalFrames = 0; long textureBytes = 0;
        var rows = new JArray();
        for (int i = 0; i < index.Count; i++)
        {
            var atlas = index[i]; string id = (string)atlas["id"];
            if (!Regex.IsMatch(id, "^[a-z0-9-]+$") || ids.Take(i).Contains(id)) throw new InvalidOperationException("Invalid or duplicate atlas ID.");
            ids[i] = id;
            string sourcePng = Path.Combine(Package, "atlases", id + ".png"), sourceJson = Path.Combine(Package, "atlases", id + ".json");
            string targetPng = Destination + "/" + id + ".png", targetJson = Destination + "/" + id + ".json";
            var supplied = JObject.Parse(File.ReadAllText(sourceJson));
            if ((string)supplied["id"] != id || !JToken.DeepEquals(supplied, atlas)) throw new InvalidOperationException("AtlasIndex and per-atlas metadata differ: " + id);
            CopyUnchanged(sourcePng, targetPng); CopyUnchanged(sourceJson, targetJson);
            AssetDatabase.ImportAsset(targetJson, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(targetPng, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(targetPng) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("TextureImporter unavailable: " + targetPng);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true; importer.alphaSource = TextureImporterAlphaSource.FromInput; importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.isReadable = false;
            importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(targetPng); var json = AssetDatabase.LoadAssetAtPath<TextAsset>(targetJson);
            int width = (int)atlas["size"][0], height = (int)atlas["size"][1];
            if (texture == null || json == null || texture.width != width || texture.height != height || width > 2048 || height > 2048)
                throw new InvalidOperationException("Imported dimensions differ: " + id);
            var slices = (JArray)atlas["slices"];
            if (slices.Count != (int)atlas["frameCount"] || (int)atlas["fps"] != 30 || (float)atlas["pixelsPerUnit"] <= 0)
                throw new InvalidOperationException("Invalid animation frame metadata: " + id);
            foreach (var slice in slices)
            {
                var rect = slice["rect"]; float x = (float)rect[0], y = (float)rect[1], w = (float)rect[2], h = (float)rect[3];
                var pivot = slice["pivot"];
                if (x < 0 || y < 0 || w <= 0 || h <= 0 || x + w > width || y + h > height ||
                    !WeaponStats.Finite((float)pivot[0]) || !WeaponStats.Finite((float)pivot[1]))
                    throw new InvalidOperationException("Invalid exact slice geometry: " + id);
            }
            textures[i] = texture; metadata[i] = json; totalFrames += slices.Count; textureBytes += (long)width * height * 4;
            rows.Add(new JObject { ["id"] = id, ["frames"] = slices.Count, ["width"] = width, ["height"] = height, ["sourceSha256"] = Hash(sourcePng), ["importedSha256"] = Hash(targetPng) });
        }
        foreach (var objectMapping in coverage.Properties())
        {
            string path = "Assets/Prefabs/Run007J/" + objectMapping.Name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.GetComponent(actorType) == null) root.AddComponent(actorType);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        var existing = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(o => o.gameObject.scene == scene && o.GetType() == libraryType).ToArray();
        if (existing.Length > 1) throw new InvalidOperationException("Multiple current-scene monster FX libraries.");
        GameObject owner = existing.Length == 1 ? existing[0].gameObject : new GameObject("MonsterFX");
        if (owner.scene != scene) throw new InvalidOperationException("FX owner is in another scene.");
        var library = owner.GetComponent(libraryType) ?? owner.AddComponent(libraryType);
        var player = owner.GetComponent(playerType) ?? owner.AddComponent(playerType);
        var libraryObject = new SerializedObject(library); var array = libraryObject.FindProperty("atlases");
        if (array == null) throw new InvalidOperationException("MonsterFXLibrary.atlases unavailable.");
        array.arraySize = index.Count;
        for (int i = 0; i < index.Count; i++)
        {
            var entry = array.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("id").stringValue = ids[i]; entry.FindPropertyRelative("texture").objectReferenceValue = textures[i];
            entry.FindPropertyRelative("metadata").objectReferenceValue = metadata[i];
        }
        libraryObject.ApplyModifiedPropertiesWithoutUndo();
        var playerObject = new SerializedObject(player);
        playerObject.FindProperty("library").objectReferenceValue = library; playerObject.FindProperty("stage").objectReferenceValue = stages[0];
        playerObject.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(library); EditorUtility.SetDirty(player);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Directory.CreateDirectory("Reports/Task007K"); File.WriteAllText("Reports/Task007K/AtlasImport.json", rows.ToString());
        return "Imported " + index.Count + " exact atlases, " + totalFrames + " frames, " + textureBytes + " RGBA bytes; configured 16 Prefabs and one 006 FX owner.";
    }
}
