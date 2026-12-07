using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WeaponLab;

public static class Task007FSetup
{
    const string Art = "Assets/Art/Task007F/";
    static Color Ink = new Color(.025f,.045f,.065f), Cyan = new Color(.25f,.85f,.95f), Gold = new Color(1,.72f,.25f), Blood = new Color(.95f,.32f,.42f);
    static Material actorMaterial;
    static void Ref(UnityEngine.Object target, string name, UnityEngine.Object value)
    {
        var data = new SerializedObject(target); data.FindProperty(name).objectReferenceValue = value; data.ApplyModifiedPropertiesWithoutUndo();
    }
    static T Component<T>(GameObject go) where T : UnityEngine.Component
    {
        var component=go.GetComponent<T>();
        if(component==null)component=go.AddComponent<T>();
        return component;
    }
    static GameObject Node(Transform parent, string name)
    {
        var found = parent.Find(name);
        if (found != null) return found.gameObject;
        var go = new GameObject(name); go.transform.SetParent(parent,false); return go;
    }
    static Sprite Import(string name)
    {
        string path=Art+name+".png";
        AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single; importer.spritePixelsPerUnit=100;
        importer.alphaIsTransparency=true; importer.mipmapEnabled=false; importer.isReadable=true;
        importer.textureCompression=TextureImporterCompression.Uncompressed; importer.maxTextureSize=1024;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    static Sprite Graphic(string name, Func<int,int,Color> pixel, int size=128)
    {
        string path=Art+name+".png";
        if(!File.Exists(path))
        {
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)pixels[y*size+x]=pixel(x,y);
            texture.SetPixels(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
        }
        return Import(name);
    }
    static void Actor(GameObject go, string name)
    {
        var sprite=Import(name);
        var root=go.GetComponent<SpriteRenderer>();
        var visual=Node(go.transform,"Visual");
        var renderer=Component<SpriteRenderer>(visual);renderer.sprite=sprite;renderer.color=Color.white;
        renderer.sharedMaterial=actorMaterial;renderer.sortingOrder=5;
        var texture=sprite.texture;var pixels=texture.GetPixels32();int left=texture.width,right=0,top=0,bottom=texture.height;
        for(int y=0;y<texture.height;y++)for(int x=0;x<texture.width;x++)if(pixels[y*texture.width+x].a>32){left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y);}
        var collider=go.GetComponent<BoxCollider2D>();
        var shape=collider!=null?collider.size:Vector2.one;
        float scale=Mathf.Min(shape.x/((right-left+1)/100f),shape.y/((top-bottom+1)/100f))*1.08f;
        visual.transform.localScale=Vector3.one*scale;
        visual.transform.localPosition=Vector3.zero;
        root.enabled=false;
        Ref(Component<ActorVisual>(go),"visual",renderer);
    }
    static UnityEngine.UI.Image Image(Transform parent,string name,Vector2 pos,Vector2 size,Color color,Sprite sprite=null)
    {
        var existing=parent.Find(name);GameObject go;
        if(existing!=null)go=existing.gameObject;else{go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);}
        var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=pos;rect.sizeDelta=size;
        var image=Component<UnityEngine.UI.Image>(go);image.color=color;image.sprite=sprite;image.raycastTarget=false;
        return image;
    }
    static UnityEngine.UI.Text Label(Transform parent,string name,string value,Vector2 pos,Vector2 size,int font,Color color)
    {
        var image=Image(parent,name,pos,size,Color.clear);
        UnityEngine.Object.DestroyImmediate(image);
        var text=Component<UnityEngine.UI.Text>(parent.Find(name).gameObject);text.text=value;text.fontSize=font;text.color=color;text.raycastTarget=false;
        text.font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Arial"},font);text.alignment=TextAnchor.MiddleCenter;return text;
    }
    static void Border(GameObject go,Color color)
    {
        var outline=Component<UnityEngine.UI.Outline>(go);outline.effectColor=new Color(color.r,color.g,color.b,.45f);outline.effectDistance=new Vector2(1,-1);outline.useGraphicAlpha=true;
    }
    static void Prefab(string path,Action<GameObject> configure)
    {
        var root=PrefabUtility.LoadPrefabContents(path);
        try{configure(root);PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    static void Trail(GameObject go, Color color)
    {
        var trail=Component<TrailRenderer>(go);trail.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Art+"Trail.mat");
        trail.time=.09f;trail.startWidth=.1f;trail.endWidth=0;trail.minVertexDistance=.05f;trail.startColor=color;trail.endColor=new Color(color.r,color.g,color.b,0);trail.sortingOrder=4;
    }
    static void BoltVisual(GameObject go,Sprite sprite,Color color)
    {
        var root=go.GetComponent<SpriteRenderer>();
        var visual=Node(go.transform,"Visual");var r=Component<SpriteRenderer>(visual);
        r.sprite=sprite;r.color=Color.white;r.sortingOrder=7;
        visual.transform.localScale=Vector3.one*(root.sprite.bounds.size.x/sprite.bounds.size.x);
        root.enabled=false;Trail(go,color);Component<WeaponLab.BoltVisual>(go);
    }
    static AudioClip Sound(FeedbackCue cue)
    {
        Directory.CreateDirectory(Art+"Audio");string path=Art+"Audio/"+cue+".wav";
        if(!File.Exists(path))
        {
            int rate=22050,count=(int)(rate*(cue==FeedbackCue.Warning?.36f:cue==FeedbackCue.Kill?.18f:.11f));
            var random=new System.Random(150+(int)cue);
            using(var writer=new BinaryWriter(File.Create(path)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+count*2);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(count*2);
                double phase=0;
                for(int i=0;i<count;i++)
                {
                    double t=(double)i/count;
                    double hz=cue==FeedbackCue.Shot?850-650*t:cue==FeedbackCue.Gold?1000+900*t:cue==FeedbackCue.Health?550+700*t:cue==FeedbackCue.Warning?250+500*t:cue==FeedbackCue.Hurt?130:cue==FeedbackCue.Shield?1600-1100*t:cue==FeedbackCue.Purchase?660+660*t:cue==FeedbackCue.Denied?170:400+150*(int)cue;
                    phase+=Math.PI*2*hz/rate;
                    double noise=(cue==FeedbackCue.Hit||cue==FeedbackCue.Kill||cue==FeedbackCue.Shot)?(random.NextDouble()*2-1)*.3:0;
                    double envelope=Math.Min(1,i/(rate*.004))*Math.Pow(1-t,2);
                    writer.Write((short)(Math.Clamp((Math.Sin(phase)*.55+noise)*envelope,-1,1)*22000));
                }
            }
            AssetDatabase.ImportAsset(path);
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }
    public static string Configure()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(Application.isPlaying||scene.path!="Assets/Scenes/WeaponLab_006.unity"||scene.isDirty)throw new InvalidOperationException("Requires saved 006 edit scene");
        actorMaterial=AssetDatabase.LoadAssetAtPath<Material>(Art+"Actor.mat");
        if(actorMaterial==null){actorMaterial=new Material(Shader.Find("WeaponLab/ActorFlash"));AssetDatabase.CreateAsset(actorMaterial,Art+"Actor.mat");}
        if(AssetDatabase.LoadAssetAtPath<Material>(Art+"Trail.mat")==null)AssetDatabase.CreateAsset(new Material(Shader.Find("Sprites/Default")),Art+"Trail.mat");
        var spark=Graphic("Spark",(x,y)=>{float r=new Vector2(x-63.5f,y-63.5f).magnitude;return r<60&&r>43?Color.white:Color.clear;});
        var coin=Graphic("Coin",(x,y)=>{float r=new Vector2(x-63.5f,y-63.5f).magnitude;return r>59?Color.clear:r>48?new Color(.65f,.34f,.05f):r>42?Gold:Math.Abs(x-64)<8&&Math.Abs(y-64)<30?new Color(1,.95f,.55f):new Color(.92f,.59f,.12f);});
        var health=Graphic("Medkit",(x,y)=>{bool panel=x>10&&x<118&&y>20&&y<108;bool cross=Math.Abs(x-64)<10&&Math.Abs(y-64)<33||Math.Abs(y-64)<10&&Math.Abs(x-64)<33;return !panel?Color.clear:cross?new Color(.3f,1,.55f):new Color(.035f,.2f,.14f);});
        var bullet=Graphic("PlayerBolt",(x,y)=>Math.Abs(x-64)<13&&y>8&&y<120?(Math.Abs(x-64)<5?Color.white:Cyan):Color.clear);
        var hostile=Graphic("EnemyBolt",(x,y)=>Math.Abs(x-64)+Math.Abs(y-64)<57?new Color(1,.2f,.45f):Color.clear);
        var floor=Graphic("LabFloor",(x,y)=>{bool line=x<2||y<2;bool corner=(x<14&&y<5)||(y<14&&x<5);float shade=((x/16+y/16)%2)*.004f;return corner?new Color(.075f,.17f,.19f):line?new Color(.06f,.105f,.13f):new Color(.035f+shade,.061f+shade,.08f+shade);},256);
        Actor(GameObject.Find("Player"),"Player");
        foreach(var pair in new[]{("NormalEnemy006","Normal"),("FastEnemy006","Fast"),("Elite006","Elite"),("Boss05","Boss05"),("Boss10","Boss10"),("Boss15","Boss15")})
            Prefab("Assets/Prefabs/Run006/"+pair.Item1+".prefab",go=>
            {
                Actor(go,pair.Item2);
                var warning=go.GetComponentInChildren<LineRenderer>(true);
                if(warning!=null){warning.startColor=new Color(1,.64f,.13f);warning.endColor=new Color(1,.15f,.22f);warning.startWidth=.14f;warning.endWidth=.14f;warning.sortingOrder=18;}
            });
        // Independent 006 player projectile leaves the 005 checkpoint visually unchanged.
        string shotPath="Assets/Prefabs/Run006/PlayerBullet.prefab";
        if(AssetDatabase.LoadMainAssetAtPath(shotPath)==null)AssetDatabase.CopyAsset("Assets/Prefabs/Combat/Projectile.prefab",shotPath);
        Prefab(shotPath,go=>BoltVisual(go,bullet,Cyan));
        Ref(UnityEngine.Object.FindAnyObjectByType<PlayerAutoWeapon>(),"projectilePrefab",AssetDatabase.LoadAssetAtPath<GameObject>(shotPath).GetComponent<Projectile>());
        Prefab("Assets/Prefabs/Run006/EnemyBullet.prefab",go=>BoltVisual(go,hostile,new Color(1,.2f,.4f)));
        foreach(var pair in new[]{("GoldPickup",coin),("HealthPickup",health)})
            Prefab("Assets/Prefabs/Loot007/"+pair.Item1+".prefab",go=>
            {
                var r=go.transform.Find("Visual").GetComponent<SpriteRenderer>();
                r.sprite=pair.Item2;r.color=Color.white;r.sortingOrder=3;r.transform.localScale=Vector3.one*(.4f/pair.Item2.bounds.size.x);
                foreach(var legacy in go.GetComponentsInChildren<SpriteRenderer>(true))if(legacy!=r)legacy.enabled=false;
            });
        var fr=GameObject.Find("Floor").GetComponent<SpriteRenderer>();fr.sprite=floor;fr.color=Color.white;fr.drawMode=SpriteDrawMode.Tiled;fr.size=new Vector2(40,24);fr.transform.localScale=Vector3.one;fr.sortingOrder=-10;
        foreach(var wall in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(x=>x.name.StartsWith("Wall_")))wall.color=new Color(.13f,.3f,.34f);
        Camera.main.backgroundColor=Ink;
        var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>();
        foreach(var text in canvas.GetComponentsInChildren<UnityEngine.UI.Text>(true)){text.color=new Color(.85f,.93f,.96f);text.raycastTarget=false;}
        foreach(var button in canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            var image=button.GetComponent<UnityEngine.UI.Image>();image.color=new Color(.065f,.145f,.19f);Border(button.gameObject,Cyan);Component<UIButtonFeedback>(button.gameObject);
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.25f,1.4f,1.4f);colors.pressedColor=new Color(.5f,.85f,.9f);colors.disabledColor=new Color(.38f,.4f,.44f,.75f);colors.fadeDuration=.1f;button.colors=colors;
        }
        var pages=UnityEngine.Object.FindAnyObjectByType<GamePages>();
        foreach(string n in new[]{"MainMenu","SettingsPanel","Result"})pages.transform.Find(n).GetComponent<UnityEngine.UI.Image>().color=Ink;
        var main=pages.transform.Find("MainMenu");
        var title=main.Find("Title").GetComponent<UnityEngine.UI.Text>();title.text="WEAPON\nLAB";title.fontSize=68;title.alignment=TextAnchor.MiddleLeft;title.rectTransform.anchoredPosition=new Vector2(-280,165);title.rectTransform.sizeDelta=new Vector2(480,180);
        for(int i=0;i<3;i++){var rect=(RectTransform)main.Find(new[]{"Start","Settings","Quit"}[i]);rect.anchoredPosition=new Vector2(-330,-5-i*74);rect.sizeDelta=new Vector2(380,54);}
        Label(main,"Brand","武器实验室  /  FIELD OPERATIONS",new Vector2(-280,292),new Vector2(480,35),18,Cyan);
        Label(main,"Build","实验体已就绪     ·     15 关生存挑战",new Vector2(-250,-280),new Vector2(540,35),17,new Color(.45f,.62f,.68f));
        Image(main,"Accent",new Vector2(-530,200),new Vector2(4,130),Cyan);
        Image(main,"HeroRing",new Vector2(300,25),new Vector2(370,370),new Color(.15f,.5f,.6f,.4f),spark);
        Image(main,"Hero",new Vector2(300,25),new Vector2(420,420),Color.white,Import("Player"));
        Label(main,"Specimen","01   /   CYAN SENTINEL",new Vector2(300,-225),new Vector2(400,35),18,Cyan);
        var shop=UnityEngine.Object.FindAnyObjectByType<ShopUI>();var panel=canvas.transform.Find("DualShopPanel");panel.GetComponent<UnityEngine.UI.Image>().color=Ink;
        var shopData=new SerializedObject(shop);var icons=shopData.FindProperty("buffIcons");icons.arraySize=9;
        for(int i=0;i<9;i++)
        {
            int kind=i;
            var icon=Graphic("Buff"+i,(x,y)=>
            {
                float dx=Math.Abs(x-64),dy=Math.Abs(y-64);bool draw;
                switch(kind)
                {
                    case 0: draw=Math.Abs(x-64+(y-64)*.3f)<10&&dy<42;break;
                    case 1: draw=(dx<6||Math.Abs(dx-dy*.65f)<5)&&dy<42;break;
                    case 2: draw=dy<6&&dx<46||dx<8&&dy<30;break;
                    case 3: draw=dx+dy<38&&dx+dy>22;break;
                    case 4: draw=Math.Abs(new Vector2(x-64,y-64).magnitude-35)<5||dx<4&&dy<48||dy<4&&dx<48;break;
                    case 5: draw=dx<10&&dy<38||dy<10&&dx<38;break;
                    case 6: draw=dx+dy<42&&dx+dy>29;break;
                    case 7: draw=dy<38&&Math.Abs(dx-(28-(y<64?dy*.4f:0)))<6||Math.Abs(y-96)<5&&dx<28;break;
                    default: draw=dx<10&&dy<38||dy<10&&dx<38;break;
                }
                return draw?Color.white:Color.clear;
            });
            icons.GetArrayElementAtIndex(i).objectReferenceValue=icon;
        }
        shopData.ApplyModifiedPropertiesWithoutUndo();
        foreach(string n in new[]{"GoldShopTitle","BloodShopTitle"})panel.Find(n).GetComponent<UnityEngine.UI.Text>().color=n.StartsWith("Gold")?Gold:Blood;
        for(int i=0;i<6;i++)
        {
            var card=panel.Find("ShopCard"+i);Color accent=i<3?Gold:Blood;
            card.GetComponent<UnityEngine.UI.Image>().color=i<3?new Color(.16f,.125f,.07f):new Color(.17f,.075f,.1f);Border(card.gameObject,accent);
            var label=card.GetComponentInChildren<UnityEngine.UI.Text>();label.rectTransform.sizeDelta=new Vector2(410,102);label.rectTransform.anchoredPosition=new Vector2(40,0);label.alignment=TextAnchor.MiddleLeft;label.fontSize=16;
            Image(card,"BuffIcon",new Vector2(-218,0),new Vector2(50,50),accent,spark);
            Image(card,"Accent",new Vector2(-259,0),new Vector2(3,100),accent);
        }
        foreach(string n in new[]{"GoldRefresh","BloodRefresh"}){var b=panel.Find(n);b.GetComponent<UnityEngine.UI.Image>().color=n.StartsWith("Gold")?new Color(.23f,.17f,.06f):new Color(.22f,.07f,.1f);Border(b.gameObject,n.StartsWith("Gold")?Gold:Blood);}
        var boss=pages.transform.Find("BossBar");boss.GetComponent<UnityEngine.UI.Image>().color=new Color(.08f,.035f,.07f,.95f);Border(boss.gameObject,Blood);
        var br=(RectTransform)boss;br.anchorMin=br.anchorMax=new Vector2(.5f,1);br.anchoredPosition=new Vector2(0,-110);
        boss.Find("Fill").GetComponent<UnityEngine.UI.Image>().color=new Color(.65f,.12f,.29f);
        var hud=canvas.transform.Find("HUD");hud.GetComponent<UnityEngine.UI.Image>().color=new Color(.03f,.07f,.09f,.94f);
        var feedback=Label(panel,"PurchaseFeedback","",new Vector2(0,-278),new Vector2(650,30),18,Cyan);
        var flash=Image(canvas.transform,"DamageFlash",Vector2.zero,Vector2.zero,Color.clear);var f=flash.rectTransform;f.anchorMin=Vector2.zero;f.anchorMax=Vector2.one;f.offsetMin=f.offsetMax=Vector2.zero;
        flash.transform.SetAsLastSibling();
        var hubGo=GameObject.Find("CombatPresentation")??new GameObject("CombatPresentation");var hub=Component<CombatPresentation>(hubGo);
        Ref(hub,"stage",UnityEngine.Object.FindAnyObjectByType<StageManager>());Ref(hub,"spark",spark);Ref(hub,"hudFlash",flash);Ref(hub,"shopFeedback",feedback);
        var hd=new SerializedObject(hub);var clips=hd.FindProperty("clips");clips.arraySize=12;
        foreach(FeedbackCue cue in Enum.GetValues(typeof(FeedbackCue)))clips.GetArrayElementAtIndex((int)cue).objectReferenceValue=Sound(cue);
        hd.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return "006 visuals, UI and scene-local feedback configured";
    }
}
