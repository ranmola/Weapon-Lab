using System.IO;
using UnityEngine;
using UnityEditor;
using WeaponLab;

public static class Task007KRSetup
{
    public static void Run()
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Edit mode required");
        SplitSmallActor("drone", "Assets/Art/Task007J/split-shell/Drone.png", false);
        SplitSmallActor("pod", "Assets/Art/Task007J/boss-prism-hive/Pod.png", true);
        SplitOverseerChest();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Run007J" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var animation = root.GetComponent<ActorAnimation>();
                var skill = root.GetComponent<EnemySkill>();
                if (skill.archetype == EnemyArchetype.Hive)
                    for (int i = 0; i < animation.articulatedRoles.Length; i++)
                        if (animation.articulatedRoles[i] == ActorPartRole.Pack) animation.articulatedRoles[i] = ActorPartRole.Shell;
                animation.deathDuration = skill.IsBoss ? 1f : skill.archetype >= EnemyArchetype.Charger && skill.archetype <= EnemyArchetype.Interdictor ? .6f : .4f;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
    }
    private static void SplitOverseerChest()
    {
        string folder = "Assets/Art/Task007KR/overseer";
        Directory.CreateDirectory(folder);
        var input = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        input.LoadImage(File.ReadAllBytes("Assets/Art/Task007J/boss-zero-overseer/RigPart0.png"));
        Vector2[][] polygons = {
            new[] { new Vector2(.23f,.90f), new Vector2(.55f,.80f), new Vector2(.57f,.55f), new Vector2(.28f,.59f) },
            new[] { new Vector2(.82f,.91f), new Vector2(.96f,.77f), new Vector2(.89f,.57f), new Vector2(.79f,.52f) }
        };
        var sprites = new Sprite[3];
        for (int part = 0; part < 3; part++)
        {
            var pixels = input.GetPixels();
            for (int y = 0; y < input.height; y++) for (int x = 0; x < input.width; x++)
            {
                Vector2 point = new Vector2((float)x / input.width, (float)y / input.height);
                bool left = Inside(point, polygons[0]), right = Inside(point, polygons[1]);
                if (part == 0 ? left || right : part == 1 ? !left : !right) pixels[y * input.width + x] = Color.clear;
            }
            var texture = new Texture2D(input.width, input.height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels); texture.Apply(); string path = folder + "/Chest" + part + ".png";
            File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture); AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.npotScale = TextureImporterNPOTScale.None;
            importer.spritePixelsPerUnit = 100; importer.SaveAndReimport(); sprites[part] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        Object.DestroyImmediate(input);
        string prefab = "Assets/Prefabs/Run007J/boss-zero-overseer.prefab";
        var root = PrefabUtility.LoadPrefabContents(prefab);
        try
        {
            var actor = root.GetComponent<ActorAnimation>();
            System.Array.Resize(ref actor.articulatedSprites, 10); System.Array.Resize(ref actor.articulatedPositions, 10);
            System.Array.Resize(ref actor.articulatedHeights, 10); System.Array.Resize(ref actor.articulatedRoles, 10); System.Array.Resize(ref actor.articulatedOrders, 10);
            actor.articulatedSprites[0] = sprites[0];
            for (int i = 8; i < 10; i++)
            {
                actor.articulatedSprites[i] = sprites[i - 7]; actor.articulatedPositions[i] = actor.articulatedPositions[0];
                actor.articulatedPositions[i].x = i == 8 ? -.00001f : .00001f;
                actor.articulatedHeights[i] = actor.articulatedHeights[0]; actor.articulatedRoles[i] = ActorPartRole.Shell; actor.articulatedOrders[i] = 1;
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    private static bool Inside(Vector2 point, Vector2[] polygon)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            if ((polygon[i].y > point.y) != (polygon[j].y > point.y) && point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x) inside = !inside;
        return inside;
    }
    private static void SplitSmallActor(string id, string sourcePath, bool pod)
    {
        string folder = "Assets/Art/Task007KR/" + id;
        Directory.CreateDirectory(folder);
        var input = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        input.LoadImage(File.ReadAllBytes(sourcePath));
        int count = pod ? 3 : 4;
        var sprites = new Sprite[count]; var heights = new float[count]; var positions = new Vector3[count];
        var roles = new ActorPartRole[count]; var orders = new int[count];
        for (int part = 0; part < count; part++)
        {
            int left = input.width, bottom = input.height, right = -1, top = -1;
            var pixels = input.GetPixels();
            for (int y = 0; y < input.height; y++) for (int x = 0; x < input.width; x++)
            {
                bool include = pod ? part == 0 ? y < input.height * .50f : y >= input.height * .46f && (part == 1 ? x <= input.width * .52f : x >= input.width * .48f) :
                    part == 0 ? y >= input.height * .34f : y < input.height * .39f && x >= input.width * (part - 1) / 3f && x <= input.width * part / 3f;
                int index = y * input.width + x;
                if (!include) pixels[index] = Color.clear;
                if (pixels[index].a > .01f) { left = Mathf.Min(left, x); right = Mathf.Max(right, x); bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y); }
            }
            int width = right - left + 1, height = top - bottom + 1;
            var cut = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) cut.SetPixel(x, y, pixels[(bottom + y) * input.width + left + x]);
            cut.Apply(); string path = folder + "/Part" + part + ".png";
            File.WriteAllBytes(path, cut.EncodeToPNG()); Object.DestroyImmediate(cut);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.npotScale = TextureImporterNPOTScale.None;
            importer.filterMode = FilterMode.Bilinear; importer.spritePixelsPerUnit = 100;
            importer.SaveAndReimport(); sprites[part] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            heights[part] = (float)height / input.height;
            positions[part] = new Vector3((left + width * .5f - input.width * .5f) / input.height, (bottom + height * .5f - input.height * .5f) / input.height, 0);
            roles[part] = part == 0 ? ActorPartRole.Body : pod ? ActorPartRole.Shell : ActorPartRole.Drive;
            orders[part] = part == 0 ? 1 : 0;
        }
        Object.DestroyImmediate(input);
        string prefab = "Assets/Prefabs/Run007J/" + id + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(prefab);
        try
        {
            var actor = root.GetComponent<ActorAnimation>();
            actor.articulatedSprites = sprites; actor.articulatedHeights = heights; actor.articulatedPositions = positions;
            actor.articulatedRoles = roles; actor.articulatedOrders = orders;
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
