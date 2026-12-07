using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WeaponLab;

public static class Task008ASetup
{
    private const string Art = "Assets/Art/Task008A/";
    private static Font font;
    private static readonly Color Ink = new Color(.97f, .92f, .77f);
    private static readonly Color Gold = new Color(1, .7f, .13f);
    private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(w, h); rect.anchoredPosition = new Vector2(x, y); return rect;
    }
    private static UnityEngine.UI.Image Box(Transform p, string n, float x, float y, float w, float h, Color color)
    {
        var image = Rect(p,n,x,y,w,h).gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color=color; image.raycastTarget=false; return image;
    }
    private static UnityEngine.UI.Text Label(Transform p,string n,string value,float x,float y,float w,float h,int size,Color color)
    {
        var text=Rect(p,n,x,y,w,h).gameObject.AddComponent<UnityEngine.UI.Text>();
        text.font=font; text.text=value; text.fontSize=size; text.color=color; text.alignment=TextAnchor.MiddleCenter;
        text.raycastTarget=false; text.horizontalOverflow=HorizontalWrapMode.Wrap; return text;
    }
    private static UnityEngine.UI.Button Button(Transform p,string n,string value,float x, bool primary)
    {
        var image=Box(p,n,x,-294,180,48,Color.white);
        image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Task007GR2/"+(primary?"PrimaryButton.png":"SecondaryButton.png"));
        image.raycastTarget=true; var button=image.gameObject.AddComponent<UnityEngine.UI.Button>();
        image.gameObject.AddComponent<TutorialNavigation>();
        button.targetGraphic=image; var colors=button.colors; colors.highlightedColor=new Color(1,.9f,.65f); button.colors=colors;
        Label(image.transform,"Label",value,0,0,160,40,25,primary?new Color(.17f,.1f,.05f):Ink);
        return button;
    }
    private static void Assign(Object obj,string field,Object value)
    { var so=new SerializedObject(obj); so.FindProperty(field).objectReferenceValue=value; so.ApplyModifiedPropertiesWithoutUndo(); }
    private static void Array(Object obj,string field,Object[] values)
    { var so=new SerializedObject(obj); var array=so.FindProperty(field);array.arraySize=values.Length;for(int i=0;i<values.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=values[i];so.ApplyModifiedPropertiesWithoutUndo(); }
    private static void ScreenshotCrop(string source,string target,RectInt crop)
    {
        if(File.Exists(target))return;
        var input=new Texture2D(2,2);input.LoadImage(File.ReadAllBytes(source));
        var output=new Texture2D(crop.width,crop.height,TextureFormat.RGB24,false);
        output.SetPixels(input.GetPixels(crop.x,crop.y,crop.width,crop.height));output.Apply();
        File.WriteAllBytes(target,output.EncodeToPNG());Object.DestroyImmediate(input);Object.DestroyImmediate(output);
        AssetDatabase.ImportAsset(target);
        var importer=(TextureImporter)AssetImporter.GetAtPath(target);importer.textureType=TextureImporterType.Default;
        importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
    }
    public static string Configure()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(Application.isPlaying||scene.path!="Assets/Scenes/WeaponLab_006.unity"||scene.isDirty)return "Refused: wrong scene, Play mode or unsaved edits.";
        var canvas=Object.FindFirstObjectByType<Canvas>();var stage=Object.FindFirstObjectByType<StageManager>();
        if(canvas.transform.Find("Tutorial008A")!=null)return "Already configured; existing tutorial preserved.";
        Directory.CreateDirectory(Art);
        ScreenshotCrop("Captures/Task007K-R/Frames/000062_Assembly-Boss5.jpg",Art+"Combat.png",new RectInt(0,100,1920,760));
        ScreenshotCrop("Captures/Task007G-R3/ShopGold.png",Art+"Shop.png",new RectInt(0,100,1920,850));
        font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSansSC/NotoSansCJKsc-Bold.otf");
        var host=new GameObject("Tutorial008A",typeof(RectTransform));host.transform.SetParent(canvas.transform,false);
        var hostRect=(RectTransform)host.transform;hostRect.anchorMin=Vector2.zero;hostRect.anchorMax=Vector2.one;hostRect.sizeDelta=Vector2.zero;
        var guide=host.AddComponent<TutorialGuide>();
        var shade=Box(host.transform,"Modal",0,0,1280,720,new Color(.015f,.02f,.04f,.88f));
        var screen=(RectTransform)shade.transform;screen.anchorMin=Vector2.zero;screen.anchorMax=Vector2.one;screen.sizeDelta=Vector2.zero;
        shade.raycastTarget=true;var modalCanvas=shade.gameObject.AddComponent<Canvas>();modalCanvas.overrideSorting=true;modalCanvas.sortingOrder=3000;
        shade.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        var frame=Box(shade.transform,"Frame",0,0,1164,680,Gold);
        var panel=Box(frame.transform,"Card",0,0,1160,676,new Color(.055f,.05f,.08f));
        var title=Label(panel.transform,"Title","",0,290,850,55,37,Ink);
        var progress=Label(panel.transform,"Progress","",450,290,210,35,16,new Color(.66f,.61f,.49f));
        Box(panel.transform,"Rule",0,252,1080,2,new Color(.52f,.34f,.12f));
        var photoFrame=Box(panel.transform,"PhotoFrame",0,28,1084,432,new Color(.32f,.29f,.35f));
        var raw=Rect(photoFrame.transform,"ActualGameView",0,0,1080,428).gameObject.AddComponent<UnityEngine.UI.RawImage>();raw.raycastTarget=false;
        var fitter=raw.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();fitter.aspectMode=UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;fitter.aspectRatio=1920f/850f;
        // Each page keeps the photograph proportional; combat uses its own crop ratio at runtime.
        var body=Label(panel.transform,"Body","",0,-225,1080,115,23,Ink);body.lineSpacing=1.12f;
        var dots=Label(panel.transform,"Pages","",0,-294,160,35,22,Gold);
        var previous=Button(panel.transform,"Previous","上一页",-425,false);
        var next=Button(panel.transform,"Next","知道了",425,true);
        var annotations=new GameObject[3];
        for(int i=0;i<3;i++)annotations[i]=Rect(photoFrame.transform,"Annotations"+i,0,0,1080,428).gameObject;
        var combat=annotations[0].transform;
        Label(combat,"Player","你",-100,70,60,35,24,new Color(.5f,1,1));
        Label(combat,"SafeArrow","↖",-225,115,100,100,64,new Color(.5f,1,1));
        Label(combat,"SafeDirection","横向躲避",-310,170,180,35,23,new Color(.5f,1,1));
        Label(combat,"Danger","冲刺危险区",130,-130,230,40,25,Gold);
        foreach(var key in new[]{new Vector3(-432,-25,0),new Vector3(-477,-70,1),new Vector3(-432,-70,2),new Vector3(-387,-70,3)})
        {
            var cap=Box(combat,"Keycap",key.x,key.y,40,39,Ink);
            Label(cap.transform,"Key",new[]{"W","A","S","D"}[(int)key.z],0,1,35,35,23,new Color(.12f,.1f,.15f));
        }
        var purchase=annotations[1].transform;
        Label(purchase,"GoldPayment","金币支付",-280,164,220,38,23,Gold);
        Label(purchase,"HealthPayment","当前生命 / 生命上限",280,164,310,38,22,new Color(1,.66f,.71f));
        var f=Box(purchase,"PurchaseHint",-280,-176,330,42,new Color(.065f,.03f,.07f,.96f));
        Label(f.transform,"Hint","F  购买选中的商品",0,0,320,40,23,Gold);
        var refresh=annotations[2].transform;
        foreach(float x in new[]{-453f,453f})
        {
            Box(refresh,"HighlightTop",x,115,86,3,Gold);Box(refresh,"HighlightBottom",x,-52,86,3,Gold);
            Box(refresh,"HighlightLeft",x-43,31,3,170,Gold);Box(refresh,"HighlightRight",x+43,31,3,170,Gold);
            var hint=Box(refresh,"RefreshHint",x,-88,160,60,new Color(.065f,.03f,.07f,.96f));
            Label(hint.transform,"Hint","首次免费\nF 刷新",0,0,155,58,21,Gold);
        }
        Assign(guide,"stage",stage);Assign(guide,"overlay",shade.gameObject);Assign(guide,"title",title);Assign(guide,"body",body);Assign(guide,"progress",progress);Assign(guide,"dots",dots);Assign(guide,"illustration",raw);
        Array(guide,"illustrations",new Object[]{AssetDatabase.LoadAssetAtPath<Texture>(Art+"Combat.png"),AssetDatabase.LoadAssetAtPath<Texture>(Art+"Shop.png"),AssetDatabase.LoadAssetAtPath<Texture>(Art+"Shop.png")});
        Array(guide,"annotations",annotations);Assign(guide,"previous",previous);Assign(guide,"next",next);Assign(guide,"nextLabel",next.GetComponentInChildren<UnityEngine.UI.Text>());Assign(stage,"tutorial",guide);
        shade.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        return "Tutorial configured and 006 saved; existing UI unchanged.";
    }
}
