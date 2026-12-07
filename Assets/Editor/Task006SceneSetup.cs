using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WeaponLab;

public static class Task006SceneSetup
{
    public static void Create()
    {
        const string scenePath = "Assets/Scenes/WeaponLab_006.unity";
        const string configFolder = "Assets/Data/Stages006";
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play Mode and finish compiling first.");
        foreach (var scene in new[] { SceneManager.GetActiveScene() })
            if (scene.isDirty) throw new InvalidOperationException("Current scene has unsaved changes.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null || AssetDatabase.IsValidFolder(configFolder))
            throw new InvalidOperationException("006 output exists. Inspect it before any recovery.");
        if (!AssetDatabase.CopyAsset("Assets/Scenes/WeaponLab_005.unity", scenePath))
            throw new InvalidOperationException("Could not copy the saved 005 scene.");
        EditorSceneManager.OpenScene(scenePath);
        AssetDatabase.CreateFolder("Assets/Data", "Stages006");
        var configs = new StageConfig[15];
        for (int i = 0; i < configs.Length; i++)
        {
            var config = ScriptableObject.CreateInstance<StageConfig>();
            var data = new SerializedObject(config);
            data.FindProperty("number").intValue = i + 1;
            data.FindProperty("kind").enumValueIndex = (i + 1) % 5 == 0 ? 1 : 0;
            data.FindProperty("duration").floatValue = (i + 1) % 5 == 0 ? 120 : 45;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(config, configFolder + "/Stage" + (i + 1).ToString("00") + ".asset");
            configs[i] = config;
        }
        var player = GameObject.Find("Player");
        var shop = UnityEngine.Object.FindAnyObjectByType<ShopManager>();
        var stage = new GameObject("RunStages").AddComponent<StageManager>();
        var stageData = new SerializedObject(stage);
        Set(stageData, "shop", shop);
        Set(stageData, "health", player.GetComponent<PlayerHealth>());
        Set(stageData, "wallet", shop.Wallet);
        Set(stageData, "buffs", shop.Buffs);
        Set(stageData, "movement", player.GetComponent<PlayerMovement>());
        Set(stageData, "weapon", player.GetComponent<PlayerAutoWeapon>());
        Set(stageData, "spawner", UnityEngine.Object.FindAnyObjectByType<EnemySpawner>());
        var array = stageData.FindProperty("stages"); array.arraySize = configs.Length;
        for (int i = 0; i < configs.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = configs[i];
        stageData.ApplyModifiedPropertiesWithoutUndo();
        var shopData = new SerializedObject(shop);
        Set(shopData, "stageOwner", stage); shopData.ApplyModifiedPropertiesWithoutUndo();
        var shopUI = UnityEngine.Object.FindAnyObjectByType<ShopUI>();
        var continueButton = (Button)new SerializedObject(shopUI).FindProperty("continueButton").objectReferenceValue;
        continueButton.gameObject.AddComponent<ShopInteraction>();
        continueButton.GetComponentInChildren<Text>().text = "继续下一关";
        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        var status = Label("StageStatus", canvas.transform, new Vector2(650, 28), new Vector2(0, -18));
        status.rectTransform.anchorMin = status.rectTransform.anchorMax = new Vector2(0.5f, 1);
        var feedback = Label("StageFeedback", canvas.transform, new Vector2(700, 44), new Vector2(0, -53));
        feedback.rectTransform.anchorMin = feedback.rectTransform.anchorMax = new Vector2(0.5f, 1);
        feedback.fontSize = 14; feedback.color = new Color(1, 0.65f, 0.45f);
        var panel = Rect("StageActionPanel", canvas.transform, new Vector2(600, 220), Vector2.zero);
        panel.AddComponent<Image>().color = new Color(0.025f, 0.06f, 0.08f, 0.97f);
        var heading = Label("StageHeading", panel.transform, new Vector2(560, 66), new Vector2(0, 48));
        heading.fontSize = 25;
        var buttonObject = Rect("StageActionButton", panel.transform, new Vector2(300, 64), new Vector2(0, -48));
        buttonObject.AddComponent<Image>().color = new Color(0.08f, 0.42f, 0.36f);
        buttonObject.AddComponent<Button>();
        var action = buttonObject.AddComponent<ShopInteraction>();
        var actionLabel = Label("StageActionLabel", buttonObject.transform, new Vector2(280, 56), Vector2.zero);
        var hud = canvas.gameObject.AddComponent<StageHUD>();
        var hudData = new SerializedObject(hud);
        Set(hudData, "stage", stage); Set(hudData, "status", status); Set(hudData, "feedback", feedback);
        Set(hudData, "actionPanel", panel); Set(hudData, "heading", heading); Set(hudData, "actionLabel", actionLabel); Set(hudData, "action", action);
        hudData.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }

    private static void Set(SerializedObject target, string field, UnityEngine.Object value) => target.FindProperty(field).objectReferenceValue = value;

    private static GameObject Rect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>(); rect.sizeDelta = size; rect.anchoredPosition = position;
        return go;
    }

    private static Text Label(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var text = Rect(name, parent, size, position).AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 20; text.color = Color.white; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
        return text;
    }
}
