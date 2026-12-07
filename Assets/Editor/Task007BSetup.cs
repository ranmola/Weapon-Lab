using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WeaponLab;

public static class Task007BSetup
{
    private static void Reference(UnityEngine.Object target,string field,UnityEngine.Object value)
    {
        var data=new SerializedObject(target);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();
    }
    public static string Configure()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(Application.isPlaying||scene.path!="Assets/Scenes/WeaponLab_006.unity"||scene.isDirty)throw new InvalidOperationException("Requires saved 006 edit scene.");
        if(AssetDatabase.IsValidFolder("Assets/Data/BloodShop"))throw new InvalidOperationException("BloodShop output exists. Inspect before retry.");
        AssetDatabase.CreateFolder("Assets/Data","BloodShop");
        var buffs=UnityEngine.Object.FindAnyObjectByType<BuffManager>();var stage=UnityEngine.Object.FindAnyObjectByType<StageManager>();var health=buffs.GetComponent<PlayerHealth>();
        Reference(buffs,"health",health);Reference(buffs,"stage",stage);
        Reference(UnityEngine.Object.FindAnyObjectByType<StageHUD>(),"buffs",buffs);
        var entries=new[]{
            Definition("lifesteal","吸血弹头","实际伤害的3%/5%累计治疗，满血清空额度",BuffEffect.LifeSteal,new[]{.03f,.05f}),
            Definition("critical","暴击核心","每颗子弹10%/20%/30%概率造成2倍伤害",BuffEffect.Critical,new[]{.1f,.2f,.3f}),
            Definition("shield","纳米护盾","每关抵挡一次战斗伤害并触发无敌窗口",BuffEffect.Shield,new float[0])};
        var data=new SerializedObject(buffs);var definitions=data.FindProperty("definitions");int start=definitions.arraySize;definitions.arraySize+=3;
        for(int i=0;i<3;i++)definitions.GetArrayElementAtIndex(start+i).objectReferenceValue=entries[i];data.ApplyModifiedPropertiesWithoutUndo();
        var shop=UnityEngine.Object.FindAnyObjectByType<ShopManager>();data=new SerializedObject(shop);var items=data.FindProperty("items");start=items.arraySize;items.arraySize+=3;
        for(int i=0;i<3;i++)
        {
            var item=ScriptableObject.CreateInstance<ShopItemDefinition>();var itemData=new SerializedObject(item);
            itemData.FindProperty("id").stringValue="blood-"+entries[i].Id;itemData.FindProperty("buff").objectReferenceValue=entries[i];
            itemData.FindProperty("shop").enumValueIndex=(int)ShopKind.Blood;
            itemData.FindProperty("payment").enumValueIndex=(int)(i==1?ShopPayment.CurrentHealth:ShopPayment.MaxHealth);
            itemData.FindProperty("price").intValue=i==0?1:2;
            itemData.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(item,"Assets/Data/BloodShop/"+entries[i].Id+"-item.asset");items.GetArrayElementAtIndex(start+i).objectReferenceValue=item;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        var title=GameObject.Find("ProgressionCanvas").GetComponentsInChildren<UnityEngine.UI.Text>(true).First(t=>t.name=="ShopTitle");title.text="双商店 / 血量特殊 Buff";
        if(!buffs.ValidateCatalog(out string reason)||!shop.ValidateCatalog(out reason))throw new InvalidOperationException(reason);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        return "Three Buff definitions and Blood items configured. Existing test pool retained.";
    }
    private static BuffDefinition Definition(string id,string name,string text,BuffEffect effect,float[] rates)
    {
        var definition=ScriptableObject.CreateInstance<BuffDefinition>();var data=new SerializedObject(definition);
        data.FindProperty("id").stringValue=id;data.FindProperty("displayName").stringValue=name;data.FindProperty("description").stringValue=text;
        data.FindProperty("effect").enumValueIndex=(int)effect;data.FindProperty("maximumLevel").intValue=effect==BuffEffect.Shield?1:rates.Length;
        var array=data.FindProperty("rates");array.arraySize=rates.Length;for(int i=0;i<rates.Length;i++)array.GetArrayElementAtIndex(i).floatValue=rates[i];
        data.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.CreateAsset(definition,"Assets/Data/BloodShop/"+id+".asset");return definition;
    }
}
