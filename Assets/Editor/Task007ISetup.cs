using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WeaponLab;

public static class Task007ISetup
{
    private const string Package = "C:/Users/ranmola/Documents/Codex/2026-11-07/referenced-chatgpt-conversation-this-is-an/outputs/Task007I_BuffExpansion/";
    private const string Art = "Assets/Art/Task007I/BuffIcons/";
    private const string Data = "Assets/Data/Task007I/";
    private static void Folder(string path)
    {
        path = path.TrimEnd('/');
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\','/');
        Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
    private static void Put(UnityEngine.Object target, string key, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(key).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void Refs(UnityEngine.Object target, string key, IEnumerable<UnityEngine.Object> values)
    {
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(key);
        var array = values.ToArray(); property.arraySize = array.Length;
        for (int i = 0; i < array.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
    public static string Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != "Assets/Scenes/WeaponLab_006.unity" || scene.isDirty)
            throw new InvalidOperationException("Requires saved006 edit scene.");
        Folder(Art); Folder(Data + "Buffs"); Folder(Data + "Items");
        var manifest = JObject.Parse(File.ReadAllText(Package + "IconManifest.json"));
        var specs = (JArray)manifest["icons"];
        var hud = UnityEngine.Object.FindFirstObjectByType<ConceptHUD>();
        var world = UnityEngine.Object.FindFirstObjectByType<SceneShop>();
        var shop = world.shop;
        var definitions = hud.definitions.Take(9).ToList();
        var itemsProperty = new SerializedObject(shop).FindProperty("items");
        var items = new List<UnityEngine.Object>();
        for (int i = 0; i < itemsProperty.arraySize; i++)
        {
            var item = (ShopItemDefinition)itemsProperty.GetArrayElementAtIndex(i).objectReferenceValue;
            if (!AssetDatabase.GetAssetPath(item).StartsWith(Data)) items.Add(item);
        }
        var values = new Dictionary<string,float[]>
        {
            ["servo-boost"] = new[]{.08f,.16f,.24f}, ["magnetic-pickup"] = new[]{.25f,.5f,.75f},
            ["lucky-chip"] = new[]{.07f,.09f,.11f}, ["impact-rounds"] = new[]{.15f,.25f,.35f},
            ["cryo-rounds"] = new[]{.2f,.3f,.4f}, ["corrosive-rounds"] = new[]{.2f,.3f,.4f},
            ["homing-module"] = new[]{120f,180f}, ["weakpoint-amplifier"] = new[]{2.25f,2.5f,2.75f},
            ["field-maintenance"] = new[]{1f,2f}, ["bounty-subsidy"] = new[]{4f,6f},
            ["heavy-core"] = new[]{2f,4f}, ["fragmentation-magazine"] = new[]{.35f,.5f},
            ["ricochet-matrix"] = new[]{1f,2f}, ["explosive-rounds"] = new[]{.2f,.3f},
            ["last-stand-overclock"] = new[]{.8f,.65f}, ["combat-recycler"] = new[]{20f,14f},
            ["retaliation-capacitor"] = new[]{1.5f,2.5f}, ["orbital-blade"] = new[]{.6f},
            ["support-drone"] = new[]{1f,2f}, ["backup-battery"] = new[]{.3f}
        };
        foreach (JObject entry in specs)
        {
            string id = (string)entry["id"], filename = (string)entry["file"];
            string imagePath = Art + filename;
            var bytes = File.ReadAllBytes((string)entry["path"]);
            if (File.Exists(imagePath) && !File.ReadAllBytes(imagePath).SequenceEqual(bytes))
                throw new InvalidOperationException("Preserving differing existing icon " + imagePath);
            if (!File.Exists(imagePath)) File.WriteAllBytes(imagePath, bytes);
            AssetDatabase.ImportAsset(imagePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(imagePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 256;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(imagePath);
            string path = Data + "Buffs/" + id + ".asset";
            var definition = AssetDatabase.LoadAssetAtPath<BuffDefinition>(path);
            if (definition == null) { definition = ScriptableObject.CreateInstance<BuffDefinition>(); AssetDatabase.CreateAsset(definition, path); }
            else if (definition.Id != id) throw new InvalidOperationException("Conflicting Buff ID " + path);
            var data = new SerializedObject(definition);
            data.FindProperty("id").stringValue = id;
            data.FindProperty("displayName").stringValue = (string)entry["name"];
            data.FindProperty("description").stringValue = (string)entry["short"];
            data.FindProperty("maximumLevel").intValue = (int)entry["cap"];
            string effectName = string.Concat(id.Split('-').Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1)));
            data.FindProperty("effect").enumValueIndex = (int)(BuffEffect)Enum.Parse(typeof(BuffEffect), effectName);
            data.FindProperty("icon").objectReferenceValue = sprite;
            data.FindProperty("requiredBuffId").stringValue = id == "weakpoint-amplifier" ? "critical" : "";
            data.FindProperty("lastShopStage").intValue = id == "bounty-subsidy" ? 9 : 0;
            var rates = data.FindProperty("rates"); rates.arraySize = values[id].Length;
            for (int i = 0; i < rates.arraySize; i++) rates.GetArrayElementAtIndex(i).floatValue = values[id][i];
            var secondary = data.FindProperty("secondaryRates"); secondary.arraySize = id == "explosive-rounds" || id == "heavy-core" ? 2 : 0;
            if (secondary.arraySize == 2) { secondary.GetArrayElementAtIndex(0).floatValue = id == "heavy-core" ? 1.25f : .6f; secondary.GetArrayElementAtIndex(1).floatValue = id == "heavy-core" ? 1.5f : .8f; }
            data.ApplyModifiedPropertiesWithoutUndo();
            if (!definition.Validate(out string reason)) throw new Exception(id + " " + reason);
            definitions.Add(definition);
            path = Data + "Items/" + id + ".asset";
            var item = AssetDatabase.LoadAssetAtPath<ShopItemDefinition>(path);
            if (item == null) { item = ScriptableObject.CreateInstance<ShopItemDefinition>(); AssetDatabase.CreateAsset(item, path); }
            else if (item.Id != "007i-" + id) throw new Exception("Conflicting item ID " + path);
            data = new SerializedObject(item);
            data.FindProperty("id").stringValue = "007i-" + id;
            data.FindProperty("buff").objectReferenceValue = definition;
            bool gold = (string)entry["shop"] == "Gold";
            string price = (string)entry["price"];
            data.FindProperty("shop").enumValueIndex = (int)(gold ? ShopKind.Gold : ShopKind.Blood);
            data.FindProperty("payment").enumValueIndex = (int)(gold ? ShopPayment.Gold : price.Contains("最大") ? ShopPayment.MaxHealth : ShopPayment.CurrentHealth);
            data.FindProperty("price").intValue = int.Parse(price.Split(' ')[0]);
            data.FindProperty("weight").floatValue = 1;
            data.FindProperty("oncePerRun").boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo();
            items.Add(item);
        }
        Refs(shop.Buffs, "definitions", definitions);
        Refs(shop, "items", items);
        var player = shop.Health.gameObject;
        var runtime = player.GetComponent<BuffRuntime>() ?? player.AddComponent<BuffRuntime>();
        Put(runtime, "spawner", UnityEngine.Object.FindFirstObjectByType<EnemySpawner>());
        Put(runtime, "loot", UnityEngine.Object.FindFirstObjectByType<RunLoot>());
        var weapon = new SerializedObject(player.GetComponent<PlayerAutoWeapon>());
        Put(runtime, "auxiliaryPrefab", weapon.FindProperty("projectilePrefab").objectReferenceValue);
        Put(runtime, "bladeSprite", definitions.Single(d => d.Id == "orbital-blade").Icon);
        Put(runtime, "droneSprite", definitions.Single(d => d.Id == "support-drone").Icon);
        var levels = hud.levels.Take(9).ToList();
        var results = hud.resultLevels.Take(9).ToList();
        for (int i = 9; i < definitions.Count; i++)
        {
            levels.Add(Slot(levels[0], "Owned" + i, definitions[i].Icon));
            results.Add(Slot(results[0], "Owned" + i, definitions[i].Icon));
        }
        hud.definitions = definitions.ToArray(); hud.levels = levels.ToArray(); hud.resultLevels = results.ToArray();
        hud.ownedPager = Pager(hud.transform, "BuffPager", hud.ownedOrigin + new Vector2(78,-56), levels[0].font,
            () => hud.TurnOwned(-1), () => hud.TurnOwned(1), out hud.ownedPageText);
        hud.resultPager = Pager(results[0].transform.parent.parent, "BuffPager", hud.resultOrigin + new Vector2(200,-58), results[0].font,
            () => hud.TurnResult(-1), () => hud.TurnResult(1), out hud.resultPageText);
        // Persistent events remain valid after editor reload.
        BindPager(hud.ownedPager, hud, true); BindPager(hud.resultPager, hud, false);
        foreach (var text in hud.resultPager.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            text.color = new Color(.23f,.13f,.11f);
        EditorUtility.SetDirty(hud);
        if (!shop.ValidateCatalog(out string catalogReason)) throw new Exception(catalogReason);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        return "Imported20 transparent icons, configured20 Buffs/items, wired29-definition006 catalog and paged HUD/result";
    }
    private static UnityEngine.UI.Text Slot(UnityEngine.UI.Text template, string name, Sprite icon)
    {
        var parent = template.transform.parent.parent;
        var existing = parent.Find(name);
        var go = existing != null ? existing.gameObject : UnityEngine.Object.Instantiate(template.transform.parent.gameObject, parent);
        go.name = name;
        go.transform.Find("ArtIcon").GetComponent<UnityEngine.UI.Image>().sprite = icon;
        go.SetActive(false);
        return go.GetComponentsInChildren<UnityEngine.UI.Text>(true).First(t => t.name == template.name);
    }
    private static GameObject Pager(Transform parent, string name, Vector2 position, Font font, Action previous, Action next, out UnityEngine.UI.Text label)
    {
        var existing = parent.Find(name);
        var go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform; rect.anchoredPosition = position; rect.sizeDelta = new Vector2(130,24);
        for (int i = 0; i < 3; i++)
        {
            string childName = i == 0 ? "Previous" : i == 1 ? "Page" : "Next";
            var child = go.transform.Find(childName);
            if (child == null) { var node = new GameObject(childName, typeof(RectTransform), typeof(UnityEngine.UI.Text)); node.transform.SetParent(go.transform,false); child = node.transform; }
            var text = child.GetComponent<UnityEngine.UI.Text>(); text.font = font; text.fontSize = 15;
            text.alignment = TextAnchor.MiddleCenter; text.color = new Color(1,.9f,.7f);
            var r = (RectTransform)child; r.anchoredPosition = new Vector2((i-1)*45,0); r.sizeDelta = new Vector2(42,24);
            text.text = i == 0 ? "‹" : i == 1 ? "1 / 1" : "›"; text.raycastTarget = i != 1;
            if (i != 1) { var button = child.GetComponent<UnityEngine.UI.Button>() ?? child.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = text; }
        }
        label = go.transform.Find("Page").GetComponent<UnityEngine.UI.Text>();
        go.SetActive(false); return go;
    }
    private static void BindPager(GameObject go, ConceptHUD hud, bool owned)
    {
        var previous = go.transform.Find("Previous").GetComponent<UnityEngine.UI.Button>();
        var next = go.transform.Find("Next").GetComponent<UnityEngine.UI.Button>();
        while (previous.onClick.GetPersistentEventCount() > 0) UnityEditor.Events.UnityEventTools.RemovePersistentListener(previous.onClick,0);
        while (next.onClick.GetPersistentEventCount() > 0) UnityEditor.Events.UnityEventTools.RemovePersistentListener(next.onClick,0);
        UnityEditor.Events.UnityEventTools.AddIntPersistentListener(previous.onClick, owned ? hud.TurnOwned : hud.TurnResult, -1);
        UnityEditor.Events.UnityEventTools.AddIntPersistentListener(next.onClick, owned ? hud.TurnOwned : hud.TurnResult, 1);
    }
}
