using UnityEngine;
using UnityEngine.UI;
namespace WeaponLab
{
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class RoundedPanelGraphic : MaskableGraphic
 {
  public float radius=8, borderWidth=2;
  public Color borderColor=new Color(.4f,.23f,.5f);
  [Range(0,1)] public float progress=1;
  public Image progressSource;
  void LateUpdate(){if(progressSource!=null&&progress!=progressSource.fillAmount){progress=progressSource.fillAmount;SetVerticesDirty();}}
  protected override void OnPopulateMesh(VertexHelper mesh)
  {
   mesh.Clear();var rect=rectTransform.rect;Draw(mesh,rect,radius,borderColor);
   rect.xMin+=borderWidth;rect.xMax-=borderWidth;rect.yMin+=borderWidth;rect.yMax-=borderWidth;
   if(progressSource!=null)Draw(mesh,rect,Mathf.Max(0,radius-borderWidth),new Color(.055f,.035f,.08f));
   rect.width*=progress;if(rect.width>0){Draw(mesh,rect,Mathf.Max(0,radius-borderWidth),color);if(progressSource!=null){rect.yMin=rect.yMax-rect.height*.3f;Draw(mesh,rect,Mathf.Max(0,radius-borderWidth),Color.Lerp(color,Color.white,.16f));}}
  }
  static void Draw(VertexHelper mesh,Rect rect,float radius,Color tint)
  {
   radius=Mathf.Min(radius,Mathf.Min(rect.width,rect.height)*.5f);int start=mesh.currentVertCount;mesh.AddVert(rect.center,tint,Vector2.zero);
   for(int corner=0;corner<4;corner++)for(int i=0;i<=6;i++){
    float angle=(corner*90+i*15)*Mathf.Deg2Rad;
    Vector2 center=new Vector2(corner==0||corner==3?rect.xMax-radius:rect.xMin+radius,corner<2?rect.yMax-radius:rect.yMin+radius);
    mesh.AddVert(center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius,tint,Vector2.zero);
   }
   for(int i=0;i<28;i++)mesh.AddTriangle(start,start+1+i,start+1+(i+1)%28);
  }
 }
}
