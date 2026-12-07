using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using WeaponLab;

public static class Task007HAnimationSetup
{
    private const string Art = "Assets/Art/Task007H/";
    private static readonly string[] Names = { "NormalEnemy006", "FastEnemy006", "Elite006", "Boss05", "Boss10", "Boss15" };

    public static string Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != "Assets/Scenes/WeaponLab_006.unity" || scene.isDirty)
            throw new InvalidOperationException("Requires saved 006 edit scene.");
        var shader = Shader.Find("WeaponLab/Animated Sprite Parts");
        if (shader == null || !shader.isSupported) throw new InvalidOperationException("Animation shader unavailable.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(Art + "ActorParts.mat");
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, Art + "ActorParts.mat");
        }
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
        var animation = Configure(player.gameObject, ActorMotionKind.Player, material);
        animation.stage = UnityEngine.Object.FindFirstObjectByType<StageManager>();
        animation.weaponAim = player.transform.Find("WeaponAim");
        var pages = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<GamePages>());
        pages.FindProperty("playerAnimation").objectReferenceValue = animation;
        pages.ApplyModifiedPropertiesWithoutUndo();
        for (int i = 0; i < Names.Length; i++)
        {
            string path = "Assets/Prefabs/Run006/" + Names[i] + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Configure(root, (ActorMotionKind)(i + 1), material);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return "Saved Player + six independent 006 Prefabs, GamePages death gate. Existing source sprites and physics untouched.";
    }

    private static ActorAnimation Configure(GameObject root, ActorMotionKind kind, Material material)
    {
        var motion = root.GetComponent<ActorAnimation>() ?? root.AddComponent<ActorAnimation>();
        motion.kind = kind;
        motion.source = root.transform.Find("Visual").GetComponent<SpriteRenderer>();
        motion.partMaterial = material;
        motion.weaponRect = new Vector4(2, 2, 3, 3);
        motion.cuts = new Vector4(.3f, .33f, .3f, .7f);
        motion.stepRate = 5;
        motion.stride = .035f;
        motion.deathDuration = .3f;
        switch (kind)
        {
            case ActorMotionKind.Player:
                motion.stepRate = 6; motion.weaponRect = new Vector4(.43f, .7f, .62f, 1); break;
            case ActorMotionKind.Normal:
                motion.cuts = new Vector4(.25f, .3f, .25f, .48f); break;
            case ActorMotionKind.Fast:
                motion.cuts = new Vector4(.3f, .36f, .28f, .46f);
                motion.stepRate = 10; motion.stride = .05f; motion.deathDuration = .24f; break;
            case ActorMotionKind.Elite:
                motion.cuts = new Vector4(.3f, .34f, .3f, .75f);
                motion.stepRate = 3; motion.stride = .025f; motion.deathDuration = .42f; break;
            case ActorMotionKind.Boss05:
            case ActorMotionKind.Boss15:
                motion.cuts = new Vector4(.24f, .31f, .24f, .64f);
                motion.stepRate = 3; motion.stride = .025f; motion.deathDuration = .5f;
                if (kind == ActorMotionKind.Boss15) motion.weaponRect = new Vector4(.3f, .65f, .7f, 1);
                break;
            case ActorMotionKind.Boss10:
                motion.stepRate = 3; motion.stride = .012f; motion.deathDuration = .5f; break;
        }
        EditorUtility.SetDirty(motion);
        return motion;
    }

    // Preview uses render-only clones in an isolated editor preview scene.
    public static string Preview()
    {
        var preview = EditorSceneManager.NewPreviewScene();
        var cameraObject = new GameObject("Animation Preview Camera", typeof(Camera));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, preview);
        var camera = cameraObject.GetComponent<Camera>();
        camera.scene = preview;
        camera.orthographic = true; camera.orthographicSize = 2;
        camera.transform.position = new Vector3(0, 0, -10);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.045f,.05f,.075f);
        var target = new RenderTexture(1400, 400, 24);
        camera.targetTexture = target;
        var material = AssetDatabase.LoadAssetAtPath<Material>(Art + "ActorParts.mat");
        var actors = new ActorAnimation[7];
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerHealth>();
        try
        {
            for (int i = 0; i < actors.Length; i++)
            {
                var original = i == 0 ? player.gameObject : AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Run006/"+Names[i-1]+".prefab");
                var go = new GameObject("Preview " + i);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, preview);
                var visual = new GameObject("Visual", typeof(SpriteRenderer));
                visual.transform.SetParent(go.transform, false);
                var renderer = visual.GetComponent<SpriteRenderer>();
                renderer.sprite = original.transform.Find("Visual").GetComponent<SpriteRenderer>().sprite;
                float height = i >= 4 ? 2.4f : i == 3 ? 1.55f : 1.25f;
                visual.transform.localScale = Vector3.one * height / renderer.sprite.bounds.size.y;
                go.transform.position = new Vector3((i-3)*1.9f, 0, 0);
                actors[i] = Configure(go, (ActorMotionKind)i, material);
            }
            for (int frame = 0; frame < 6; frame++)
            {
                foreach(var actor in actors) actor.PreviewPose(frame * .08f, 1);
                camera.Render();
                var previous = RenderTexture.active; RenderTexture.active = target;
                var image = new Texture2D(1400, 400, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1400, 400), 0, 0); image.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes("Captures/Task007H/EditorPreview"+frame+".png", image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
        finally
        {
            camera.targetTexture = null; target.Release(); UnityEngine.Object.DestroyImmediate(target);
            EditorSceneManager.ClosePreviewScene(preview);
        }
        return "Six editor-only pose frames, seven source-pixel rigs. No physics simulation.";
    }
}
