using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using WeaponLab;

public static class Task007JSetup
{
    private const string Art="Assets/Art/Task007J/";
    private const string Data="Assets/Data/Enemies007J/";
    private const string Prefabs="Assets/Prefabs/Run007J/";
    private static readonly string[] Ids={"rogue-patrol","swift-cutter","burst-sentry","acid-carrier","split-shell","pulse-bomber","armored-charger","prism-bastion","hatch-engineer","magnetic-interdictor","fleeing-courier","boss-breacher","boss-prism-hive","boss-zero-overseer","drone","pod"};
    private static readonly string[] Names={"失控巡逻机","急行切割机","点射哨兵","酸液搬运机","裂壳寄生机","脉冲自爆机","重装冲锋者","棱镜堡垒","孵化工程师","电磁禁区机","逃逸运金机","重锤·破阵试验体","棱镜·蜂巢中枢","零号·统御核心","召唤子机","孵化舱"};
    private static readonly int[][] Health={new[]{3,7,12},new[]{2,5,8},new[]{5,10,16},new[]{6,12,20},new[]{8,16,26},new[]{4,8,12},new[]{24,60,100},new[]{24,60,100},new[]{24,60,100},new[]{24,60,100},new[]{12,20,30},new[]{400,400,400},new[]{1000,1000,1000},new[]{2200,2200,2200},new[]{1,2,3},new[]{6,6,6}};
    private static readonly int[] Coins={2,4,4,5,2,3,8,10,12,12,18,40,60,100,1,1};
    private static readonly float[] Speeds={1.6f,2.5f,1.4f,1.2f,1.3f,2,1.5f,1,1.2f,1.3f,3.6f,1.5f,1,1.3f,2,0};
    private static void Set(UnityEngine.Object obj,string key,object value)
    {
        var so=new SerializedObject(obj); var p=so.FindProperty(key);
        if(p==null)throw new Exception(key+" missing on "+obj);
        if(value is UnityEngine.Object asset)p.objectReferenceValue=asset;
        else if(value is string text)p.stringValue=text;
        else if(value is bool flag)p.boolValue=flag;
        else if(value is int integer)p.intValue=integer;
        else if(value is float number)p.floatValue=number;
        else if(value is Vector3Int vector)p.vector3IntValue=vector;
        else throw new Exception("Unsupported serialized value");
        so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(obj);
    }
    private static Sprite Extract(string id,RectInt topRect,string name)
    {
        string input=Art+id+"-parts.png",output=Art+id+"/"+name+".png";
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        if(!File.Exists(output))
        {
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);texture.LoadImage(File.ReadAllBytes(input));
            var crop=new Texture2D(topRect.width,topRect.height,TextureFormat.RGBA32,false);
            crop.SetPixels(texture.GetPixels(topRect.x,texture.height-topRect.y-topRect.height,topRect.width,topRect.height));crop.Apply();
            File.WriteAllBytes(output,crop.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(crop);
        }
        AssetDatabase.ImportAsset(output,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(output);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;
        importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(output);
    }
    public static string Apply()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||scene.path!="Assets/Scenes/WeaponLab_006.unity"||scene.isDirty)throw new Exception("Requires saved 006 edit scene");
        Directory.CreateDirectory(Data);Directory.CreateDirectory(Prefabs);
        var bounds=Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string,int[][]>>(File.ReadAllText("Reports/Task007J/PartBounds.json"));
        var definitions=new EnemyDefinition[16];
        for(int i=0;i<16;i++)
        {
            string path=Data+Ids[i]+".asset";
            definitions[i]=AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if(definitions[i]==null){definitions[i]=ScriptableObject.CreateInstance<EnemyDefinition>();AssetDatabase.CreateAsset(definitions[i],path);}
        }
        var mapping=new List<object>();
        for(int i=0;i<16;i++)
        {
            string path=Prefabs+Ids[i]+".prefab";
            string template=i>=11&&i<=13?"Boss"+new[]{"05","10","15"}[i-11]:i==1?"FastEnemy006":i>=6&&i<=9?"Elite006":"NormalEnemy006";
            if(!File.Exists(path)&&!AssetDatabase.CopyAsset("Assets/Prefabs/Run006/"+template+".prefab",path))throw new Exception("Cannot copy "+template);
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.name=Ids[i];
                Set(root.GetComponent<EnemyHealth>(),"maximumHealth",Health[i][0]);
                Set(root.GetComponent<EnemyKillReward>(),"coins",Coins[i]);
                Set(root.GetComponent<EnemyChase>(),"moveSpeed",Speeds[i]);
                var skill=root.GetComponent<EnemySkill>()??root.AddComponent<EnemySkill>();skill.archetype=(EnemyArchetype)i;
                // Enum includes bosses immediately after Courier, then shared drone and pod.
                skill.projectile=AssetDatabase.LoadAssetAtPath<EnemyProjectile>("Assets/Prefabs/Run006/EnemyBullet.prefab");
                skill.drone=definitions[14];skill.pod=definitions[15];
                skill.cooldown=i==2?2.8f:i==6?4.5f:i==7?4:i==8?6:i==12?3.5f:4;
                skill.windup=i==2?.65f:i==6?.75f:i==7?.9f:i==8?1:.8f;
                skill.recovery=i==6?.9f:1;skill.shotSpeed=i==7?3.8f:i==9?2.8f:4;
                if(i==5||i==10||i==15)
                    foreach(var contact in root.GetComponentsInChildren<EnemyContactDamage>())UnityEngine.Object.DestroyImmediate(contact);
                var motion=root.GetComponent<ActorAnimation>();
                if(i<14)
                {
                    var boxes=bounds[Ids[i]+"-parts"];
                    var specs=Layout(i);
                    motion.articulatedSprites=new Sprite[specs.Length];
                    motion.articulatedPositions=new Vector3[specs.Length];motion.articulatedHeights=new float[specs.Length];
                    motion.articulatedRoles=new ActorPartRole[specs.Length];motion.articulatedOrders=new int[specs.Length];
                    for(int part=0;part<specs.Length;part++)
                    {
                        var spec=specs[part];var box=boxes[spec.index];
                        motion.articulatedSprites[part]=Extract(Ids[i],new RectInt(box[0],box[1],box[2],box[3]),"RigPart"+part);
                        motion.articulatedPositions[part]=new Vector3(spec.x,spec.y,0);
                        motion.articulatedHeights[part]=spec.height;motion.articulatedRoles[part]=spec.role;motion.articulatedOrders[part]=spec.order;
                    }
                }
                else
                {
                    // Shared miniature uses the separate child shown in the split-shell sheet.
                    var box=i==14?new RectInt(1379,43,170,146):new RectInt(1382,467,161,90);
                    var sprite=Extract(i==14?Ids[4]:Ids[12],box,i==14?"Drone":"Pod");
                    motion.source.sprite=sprite;motion.articulatedSprites=new[]{sprite};motion.articulatedPositions=new[]{Vector3.zero};motion.articulatedHeights=new[]{1f};
                    root.transform.localScale=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Run006/NormalEnemy006.prefab").transform.localScale * (i==14?.45f:.65f);
                }
                if (i == 9)
                {
                    int nozzleIndex = motion.articulatedSprites.Length;
                    Array.Resize(ref motion.articulatedSprites, nozzleIndex + 1);
                    Array.Resize(ref motion.articulatedPositions, nozzleIndex + 1);
                    Array.Resize(ref motion.articulatedHeights, nozzleIndex + 1);
                    Array.Resize(ref motion.articulatedRoles, nozzleIndex + 1);
                    Array.Resize(ref motion.articulatedOrders, nozzleIndex + 1);
                    motion.articulatedSprites[nozzleIndex] = Extract(Ids[i], new RectInt(20, 685, 198, 82), "AimNozzle");
                    motion.articulatedPositions[nozzleIndex] = new Vector3(.3f, .02f, 0);
                    motion.articulatedHeights[nozzleIndex] = .13f;
                    motion.articulatedRoles[nozzleIndex] = ActorPartRole.Barrel;
                    motion.articulatedOrders[nozzleIndex] = 2;
                }
                motion.articulatedForwards = new Vector2[motion.articulatedSprites.Length];
                for(int part=0;part<motion.articulatedForwards.Length;part++)
                    motion.articulatedForwards[part]=i==9?Vector2.left:(i==7||i==13)?Vector2.down:Vector2.right;
                motion.deathDuration=i>=11&&i<=13?1:i>=6&&i<=9?.55f:.35f;
                motion.stepRate=i==1?10:i>=6?3.5f:5;
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            var def=definitions[i];Set(def,"stableId",Ids[i]);Set(def,"displayName",Names[i]);Set(def,"archetype",i);
            Set(def,"prefab",AssetDatabase.LoadAssetAtPath<EnemyChase>(path));Set(def,"healthByEra",new Vector3Int(Health[i][0],Health[i][1],Health[i][2]));
            Set(def,"coinsByEra",i==10?new Vector3Int(18,24,30):new Vector3Int(Coins[i],Coins[i],Coins[i]));
            Set(def,"speed",Speeds[i]);Set(def,"elite",i>=6&&i<=9);Set(def,"eliteHealthMultiplier",i==7?1.25f:i==8?1.1f:i==9?1.3f:1f);
            mapping.Add(new {id=Ids[i],prefab=path,definition=AssetDatabase.GetAssetPath(def)});
        }
        for(int number=1;number<=15;number++)
        {
            var config=AssetDatabase.LoadAssetAtPath<StageConfig>("Assets/Data/Stages006/Stage"+number.ToString("00")+".asset");
            float[] weights=number<=2?new float[]{80,20,0,0,0,0}:number<=5?new float[]{60,25,15,0,0,0}:number==6?new float[]{50,25,15,10,0,0}:number==7?new float[]{45,25,15,10,5,0}:number<=9?new float[]{40,20,15,10,10,5}:number==10?new float[]{45,25,15,5,5,5}:new float[]{35,20,15,10,10,10};
            Pool(config,"normalPool",definitions,weights,0);
            float[] elite=number<=5?new float[]{100,0,0,0}:number<=7?new float[]{60,40,0,0}:number<=10?new float[]{45,30,25,0}:new float[]{35,25,20,20};
            Pool(config,"elitePool",definitions,elite,6);Set(config,"courier",definitions[10]);
            if(number%5==0)Set(config,"bossPrefab",definitions[10+number/5].Prefab);
        }
        var stage=UnityEngine.Object.FindFirstObjectByType<StageManager>();
        var spawner=UnityEngine.Object.FindFirstObjectByType<EnemySpawner>();
        Set(spawner,"normalPrefab",definitions[0].Prefab);Set(spawner,"fastPrefab",definitions[1].Prefab);Set(spawner,"elitePrefab",definitions[6].Prefab);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        File.WriteAllText("Reports/Task007J/ResourceMap.json",Newtonsoft.Json.JsonConvert.SerializeObject(mapping,Newtonsoft.Json.Formatting.Indented));
        return "Created 16 independent enemy resources and configured 15 stages in 006.";
    }
    private struct PartSpec
    {
        internal int index, order; internal float x,y,height; internal ActorPartRole role;
    }
    private static PartSpec P(int index,float x,float y,float height,ActorPartRole role,int order=0) =>
        new PartSpec{index=index,x=x,y=y,height=height,role=role,order=order};
    private static PartSpec[] Layout(int i)
    {
        var body=ActorPartRole.Body;var leg=ActorPartRole.Drive;var arm=ActorPartRole.Arm;var head=ActorPartRole.Head;
        var shell=ActorPartRole.Shell;var pack=ActorPartRole.Pack;var barrel=ActorPartRole.Barrel;
        switch(i)
        {
            case 0: return new[]{P(0,0,-.02f,.53f,body),P(5,-.17f,-.34f,.3f,leg,-1),P(4,.17f,-.34f,.3f,leg,-1),P(2,-.32f,-.02f,.46f,arm,1),P(3,.32f,-.02f,.46f,arm,1),P(1,0,.27f,.36f,head,2),P(6,-.21f,.41f,.18f,ActorPartRole.Lamp,3)};
            case 1: return new[]{P(1,0,-.03f,.4f,body),P(4,-.13f,-.31f,.38f,leg,-1),P(5,.13f,-.31f,.38f,leg,-1),P(9,-.23f,-.07f,.34f,arm,1),P(8,.23f,-.07f,.34f,arm,1),P(0,0,.24f,.41f,head,2),P(7,.35f,-.12f,.26f,ActorPartRole.Saw,3)};
            case 2: return new[]{P(4,0,-.02f,.38f,body),P(5,-.17f,-.32f,.32f,leg,-1),P(6,.17f,-.32f,.32f,leg,-1),P(11,-.3f,-.01f,.26f,pack,1),P(0,0,.22f,.45f,head,2),P(7,.26f,.04f,.15f,barrel,3)};
            case 3: return new[]{P(0,-.05f,.17f,.54f,pack,-2),P(1,0,-.05f,.4f,body),P(7,-.15f,-.34f,.3f,leg,-1),P(8,.15f,-.34f,.3f,leg,-1),P(4,-.29f,-.04f,.3f,arm,1),P(5,.29f,-.04f,.3f,arm,1),P(6,.39f,.03f,.19f,barrel,2)};
            case 4: return new[]{P(0,0,0,.65f,body),P(3,-.23f,-.3f,.27f,leg,-1),P(5,.23f,-.3f,.27f,leg,-1),P(2,-.16f,.07f,.52f,shell,1),P(1,.16f,.07f,.52f,shell,1)};
            case 5: return new[]{P(2,0,.04f,.59f,body),P(4,-.23f,-.3f,.3f,leg,-1),P(6,.23f,-.3f,.3f,leg,-1),P(8,0,-.26f,.29f,leg,-2),P(7,0,.4f,.2f,ActorPartRole.Lamp,2)};
            case 6: return new[]{P(0,0,0,.48f,body),P(3,-.17f,-.32f,.34f,leg,-1),P(2,.17f,-.32f,.34f,leg,-1),P(1,-.32f,-.04f,.44f,arm,1),P(4,.32f,-.04f,.44f,arm,1),P(5,0,.29f,.29f,head,2),P(7,-.31f,.24f,.27f,shell,2),P(6,.31f,.24f,.27f,shell,2)};
            case 7: return new[]{P(1,0,0,.5f,body),P(3,-.2f,-.32f,.3f,leg,-1),P(2,.2f,-.32f,.3f,leg,-1),P(6,-.24f,.02f,.56f,shell,1),P(4,.24f,.02f,.56f,shell,1),P(5,0,-.04f,.45f,shell,2),P(7,0,.27f,.25f,barrel,3)};
            case 8: return new[]{P(1,0,.16f,.59f,pack,-2),P(0,0,-.02f,.45f,body),P(4,-.15f,-.34f,.3f,leg,-1),P(3,.15f,-.34f,.3f,leg,-1),P(6,-.35f,.05f,.44f,arm,1),P(5,.35f,.05f,.44f,arm,1),P(2,0,.27f,.31f,head,2),P(7,0,-.17f,.17f,pack,3)};
            case 9: return new[]{P(1,0,.04f,.5f,body),P(4,-.21f,-.28f,.24f,pack,-1),P(5,.21f,-.28f,.24f,pack,-1),P(3,-.26f,.08f,.69f,ActorPartRole.Coil,1),P(2,.26f,.08f,.69f,ActorPartRole.Coil,1)};
            case 10:return new[]{P(0,-.16f,.1f,.62f,pack,-2),P(2,0,.03f,.42f,body),P(5,-.16f,-.32f,.32f,leg,-1),P(4,.16f,-.32f,.32f,leg,-1),P(1,0,.05f,.48f,head,1)};
            case 11:return new[]{P(0,0,.01f,.52f,body),P(4,-.2f,-.3f,.31f,leg,-1),P(3,.2f,-.3f,.31f,leg,-1),P(1,-.35f,-.07f,.49f,arm,1),P(2,.35f,-.07f,.49f,arm,1),P(5,0,.32f,.27f,head,3),P(6,-.3f,.23f,.25f,shell,2),P(7,.3f,.23f,.25f,shell,2),P(8,-.14f,.38f,.28f,pack,-2),P(9,.14f,.38f,.28f,pack,-2)};
            case 12:return new[]{P(1,0,-.07f,.36f,body),P(6,0,.04f,.18f,ActorPartRole.Coil,1),P(2,0,.14f,.4f,head,2),P(3,-.28f,.18f,.38f,ActorPartRole.Petal,-2),P(3,.28f,.18f,.38f,ActorPartRole.Petal,-2),P(3,-.28f,-.12f,.38f,ActorPartRole.Petal,3),P(3,.28f,-.12f,.38f,ActorPartRole.Petal,3),P(10,-.16f,-.24f,.15f,pack,-1),P(9,.16f,-.24f,.15f,pack,-1)};
            default:return new[]{P(0,0,.02f,.48f,body),P(4,-.17f,-.32f,.34f,leg,-1),P(3,.17f,-.32f,.34f,leg,-1),P(1,-.35f*.83f,-.03f,.48f*1.08f,arm,1),P(2,.35f*.83f,-.03f,.48f*1.08f,arm,1),P(8,0,.32f,.28f,head,3),P(7,-.3f,.31f,.23f,barrel,2),P(9,.3f,.31f,.23f,barrel,2)};
        }
    }

    private static void Pool(StageConfig config,string name,EnemyDefinition[] defs,float[] weights,int offset)
    {
        var so=new SerializedObject(config);var array=so.FindProperty(name);array.arraySize=weights.Count(w=>w>0);int index=0;
        for(int i=0;i<weights.Length;i++)if(weights[i]>0)
        {
            var entry=array.GetArrayElementAtIndex(index++);entry.FindPropertyRelative("definition").objectReferenceValue=defs[offset+i];entry.FindPropertyRelative("weight").floatValue=weights[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(config);
    }
}
