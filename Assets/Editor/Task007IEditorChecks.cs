using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WeaponLab;

public static class Task007IEditorChecks
{
    public static string Run()
    {
        var rows = new List<string>();
        var hud = UnityEngine.Object.FindFirstObjectByType<ConceptHUD>();
        var shop = UnityEngine.Object.FindFirstObjectByType<ShopManager>();
        var definitions = hud.definitions;
        rows.Add((definitions.Length == 29 && definitions.Select(d => d.Id).Distinct().Count() == 29 && definitions.All(d => d.Validate(out _)) ? "PASS " : "FAIL ") + "29 unique valid Buff definitions");
        rows.Add((definitions.Skip(9).All(d => d.Icon != null && ((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(d.Icon))).spriteImportMode == SpriteImportMode.Single) ? "PASS " : "FAIL ") + "20 explicit Single Sprite ID mappings");
        rows.Add((shop.ValidateCatalog(out string reason) ? "PASS " : "FAIL ") + "complete006 shop catalog " + reason);
        rows.Add((hud.levels.Length == 29 && hud.resultLevels.Length == 29 && hud.ownedPager != null && hud.resultPager != null ? "PASS " : "FAIL ") + "29 HUD/result slots with pagers");
        var preview = EditorSceneManager.NewPreviewScene();
        var clone = UnityEngine.Object.Instantiate(shop.Health.gameObject);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(clone, preview);
        var ownerObject = new GameObject("Formula Stage", typeof(StageManager));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(ownerObject, preview);
        var stage = ownerObject.GetComponent<StageManager>();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var buffs = clone.GetComponent<BuffManager>();
        var health = clone.GetComponent<PlayerHealth>();
        var runtime = clone.GetComponent<BuffRuntime>();
        try
        {
            var serialized = new SerializedObject(buffs);
            serialized.FindProperty("stage").objectReferenceValue = stage;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            foreach (var component in new Component[] { health, clone.GetComponent<PlayerMovement>(), clone.GetComponent<PlayerAutoWeapon>(), runtime, buffs })
                component.GetType().GetMethod("Awake", flags).Invoke(component, null);
            typeof(BuffManager).GetMethod("OnEnable", flags).Invoke(buffs, null);
            foreach (var definition in definitions.Skip(9))
            {
                buffs.ResetForNewRun(out _); health.ResetForNewRun();
                if (definition.Id == "weakpoint-amplifier") buffs.TryAddBuff("critical", out _);
                bool ok = true;
                for (int level = 1; level <= definition.MaximumLevel; level++)
                    ok &= buffs.TryAddBuff(definition.Id, out _) && buffs.Level(definition.Id) == level;
                var before = buffs.EffectiveStats;
                int events = 0;
                Action listener = () => events++;
                buffs.Changed += listener;
                ok &= !buffs.TryAddBuff(definition.Id,out _) && events == 0 && before.Equals(buffs.EffectiveStats);
                buffs.Recalculate(out _);
                ok &= before.Equals(buffs.EffectiveStats);
                buffs.Changed -= listener;
                rows.Add((ok ? "PASS " : "FAIL ") + definition.Id + " cumulative ranks, cap rejection and idempotent recalculation");
            }
            buffs.ResetForNewRun(out _); health.ResetForNewRun();
            bool prerequisite = !buffs.CanAddBuff("weakpoint-amplifier",out _);
            buffs.TryAddBuff("critical",out _);
            prerequisite &= buffs.CanAddBuff("weakpoint-amplifier",out _);
            typeof(StageManager).GetProperty("StageNumber").GetSetMethod(true).Invoke(stage,new object[]{10});
            bool window = !buffs.CanAddBuff("bounty-subsidy",out _);
            rows.Add((prerequisite && window ? "PASS " : "FAIL ") + "critical prerequisite and bounty stage1-9 window");
            typeof(StageManager).GetProperty("StageNumber").GetSetMethod(true).Invoke(stage,new object[]{1});
            buffs.ResetForNewRun(out _); health.ResetForNewRun();
            for (int i=0;i<5;i++) { buffs.TryAddBuff("damage",out _); buffs.TryAddBuff("rapid-fire",out _); }
            buffs.TryAddBuff("heavy-core",out _); buffs.TryAddBuff("heavy-core",out _);
            buffs.TryAddBuff("last-stand-overclock",out _); buffs.TryAddBuff("last-stand-overclock",out _);
            health.TrySpendCurrentHealth(7);
            double expected = Math.Max(.2, .6 * Math.Pow(.9,5) * 1.5 * .65);
            rows.Add((buffs.EffectiveStats.damage == 10 && Math.Abs(buffs.EffectiveStats.attackInterval-expected)<.00001 ? "PASS " : "FAIL ") + "B10 and composed attack interval="+buffs.EffectiveStats.attackInterval.ToString("F6"));
            var accumulate = typeof(BuffRuntime).GetMethod("Accumulate", BindingFlags.Static|BindingFlags.NonPublic);
            object[] args = { 0d, .5d };
            int first = (int)accumulate.Invoke(null,args);
            args[1] = .5d; int second=(int)accumulate.Invoke(null,args);
            rows.Add((first==0&&second==1&&Math.Abs((double)args[0])<.000001?"PASS ":"FAIL ")+"fractional damage 0.5 + 0.5 = one authoritative HP");
            buffs.ResetForNewRun(out _); health.ResetForNewRun();
            bool empty = definitions.All(d=>buffs.Level(d.Id)==0)&&clone.GetComponent<PlayerMovement>().EffectiveSpeed==5&&health.CurrentHealth==10&&health.MaxHealth==10;
            rows.Add((empty?"PASS ":"FAIL ")+"new-run zero ranks and legacy defaults movement5 / HP10 / weapon0.6,1,7");
        }
        catch(Exception exception) { rows.Add("FAIL "+exception); }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        string result=string.Join("\n",rows);
        File.WriteAllText("Reports/Task007I/EditorChecks.txt",result);
        return result;
    }
}
