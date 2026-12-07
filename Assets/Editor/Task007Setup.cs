using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WeaponLab;

public static class Task007Setup
{
    private static void Ref(Object target, string key, Object value)
    {
        var data = new SerializedObject(target);
        data.FindProperty(key).objectReferenceValue = value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }
    public static string Configure()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != "Assets/Scenes/WeaponLab_006.unity" || scene.isDirty)
            throw new System.InvalidOperationException("Requires saved 006 in edit mode.");
        if (Object.FindAnyObjectByType<RunLoot>() != null)
            throw new System.InvalidOperationException("007 output already present. Inspect before updating.");
        var spawn = Object.FindAnyObjectByType<EnemySpawner>();
        var stage = Object.FindAnyObjectByType<StageManager>();
        var health = Object.FindAnyObjectByType<PlayerHealth>();
        var wallet = Object.FindAnyObjectByType<CurrencyManager>();
        var loot = new GameObject("RunLoot").AddComponent<RunLoot>();
        Ref(loot,"stage",stage); Ref(loot,"arena",spawn); Ref(loot,"player",health); Ref(loot,"wallet",wallet);
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Loot007")) AssetDatabase.CreateFolder("Assets/Prefabs","Loot007");
        Sprite sprite = GameObject.Find("Arena/Floor").GetComponent<SpriteRenderer>().sprite;
        Ref(loot,"goldPrefab",CreatePickup("GoldPickup",sprite,false));
        Ref(loot,"healthPrefab",CreatePickup("HealthPickup",sprite,true));
        Ref(stage,"loot",loot); Ref(spawn,"loot",loot); Ref(spawn,"spawnCamera",Camera.main);
        var spawning = new SerializedObject(spawn); spawning.FindProperty("preferViewEdge").boolValue=true; spawning.ApplyModifiedPropertiesWithoutUndo();
        var follow = Camera.main.gameObject.AddComponent<ArenaCameraFollow>();
        Ref(follow,"player",health.transform);Ref(follow,"stage",stage);Ref(follow,"arena",spawn);
        GameObject.Find("Arena/Floor").transform.localScale=new Vector3(40,24,1);
        foreach (string side in new[]{"Left","Right"})
        {
            var wall=GameObject.Find("Arena/Wall_"+side).transform;
            wall.position=new Vector3(side=="Left"?-20.25f:20.25f,0,0);
            wall.localScale=new Vector3(.5f,25,1);
        }
        foreach (string side in new[]{"Top","Bottom"})
        {
            var wall=GameObject.Find("Arena/Wall_"+side).transform;
            wall.position=new Vector3(0,side=="Top"?12.25f:-12.25f,0);
            wall.localScale=new Vector3(40,.5f,1);
        }
        int[] anchors={1,4,6,9,11,14};
        float[] initial={1.2f,.9f,.8f,.65f,.55f,.45f}, minimum={.9f,.65f,.55f,.4f,.35f,.3f}, fast={.2f,.3f,.35f,.4f,.45f,.5f};
        int[] cap={35,45,50,60,65,75};
        foreach(string guid in AssetDatabase.FindAssets("t:StageConfig",new[]{"Assets/Data/Stages006"}))
        {
            var config=AssetDatabase.LoadAssetAtPath<StageConfig>(AssetDatabase.GUIDToAssetPath(guid));
            if(config.Kind==StageKind.Boss)continue;
            int lower=0;while(lower<anchors.Length-2&&config.Number>anchors[lower+1])lower++;
            float t=Mathf.InverseLerp(anchors[lower],anchors[lower+1],config.Number);
            var data=new SerializedObject(config);
            data.FindProperty("initialInterval").floatValue=Mathf.Lerp(initial[lower],initial[lower+1],t);
            data.FindProperty("minimumInterval").floatValue=Mathf.Lerp(minimum[lower],minimum[lower+1],t);
            data.FindProperty("maximumEnemies").intValue=Mathf.RoundToInt(Mathf.Lerp(cap[lower],cap[lower+1],t));
            float weight=Mathf.Lerp(fast[lower],fast[lower+1],t);
            data.FindProperty("normalWeight").floatValue=1-weight;data.FindProperty("fastWeight").floatValue=weight;
            data.FindProperty("rampDuration").floatValue=30;
            data.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(config);
        }
        Physics2D.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        return "Configured 006 loot, 40x24 arena, camera and ordinary-stage test curve.";
    }
    private static GroundPickup CreatePickup(string name,Sprite sprite,bool health)
    {
        string path="Assets/Prefabs/Loot007/"+name+".prefab";
        if(AssetDatabase.LoadMainAssetAtPath(path)!=null)throw new System.InvalidOperationException("Output exists: "+path);
        var root=new GameObject(name);
        var collider=root.AddComponent<CircleCollider2D>();collider.isTrigger=true;collider.radius=.45f;
        root.AddComponent<GroundPickup>();
        var visual=new GameObject("Visual");visual.transform.SetParent(root.transform,false);
        var renderer=visual.AddComponent<SpriteRenderer>();renderer.sprite=sprite;renderer.sortingOrder=3;
        renderer.color=health?Color.green:Color.yellow;visual.transform.localScale=health?new Vector3(.5f,.16f,1):new Vector3(.35f,.35f,1);
        if(health){var vertical=Object.Instantiate(visual,root.transform);vertical.transform.localScale=new Vector3(.16f,.5f,1);}
        var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);Object.DestroyImmediate(root);
        return prefab.GetComponent<GroundPickup>();
    }
}
