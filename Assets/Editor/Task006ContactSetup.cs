using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WeaponLab;

public static class Task006ContactSetup
{
    public static void Configure()
    {
        const string folder = "Assets/Prefabs/Run006";
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || scene.isDirty || scene.path != "Assets/Scenes/WeaponLab_006.unity")
            throw new InvalidOperationException("Open the saved 006 scene in edit mode after compilation.");
        if (AssetDatabase.IsValidFolder(folder)) throw new InvalidOperationException("Run006 output exists. Inspect before recovery.");
        AssetDatabase.CreateFolder("Assets/Prefabs", "Run006");
        foreach (string kind in new[] { "Normal", "Fast" })
        {
            string source = "Assets/Prefabs/Run005/" + kind + "Enemy005.prefab";
            string path = folder + "/" + kind + "Enemy006.prefab";
            if (!AssetDatabase.CopyAsset(source, path)) throw new InvalidOperationException("Could not copy " + source);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.name = kind + "Enemy006";
                root.GetComponent<Rigidbody2D>().sleepMode = RigidbodySleepMode2D.NeverSleep;
                var child = new GameObject("ContactDamage"); child.transform.SetParent(root.transform, false);
                child.layer = root.layer;
                var circle = child.AddComponent<CircleCollider2D>();
                circle.isTrigger = true; circle.radius = 0.8f;
                child.AddComponent<EnemyContactDamage>();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        var spawner = UnityEngine.Object.FindAnyObjectByType<EnemySpawner>();
        var data = new SerializedObject(spawner);
        data.FindProperty("stageOwner").objectReferenceValue = UnityEngine.Object.FindAnyObjectByType<StageManager>();
        data.FindProperty("normalPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/NormalEnemy006.prefab").GetComponent<EnemyChase>();
        data.FindProperty("fastPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/FastEnemy006.prefab").GetComponent<EnemyChase>();
        data.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
