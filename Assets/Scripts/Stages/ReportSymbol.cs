using UnityEngine;
using UnityEngine.UI;
namespace WeaponLab
{
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class ReportSymbol : MaskableGraphic
 {
  public bool pulse;
  protected override void OnPopulateMesh(VertexHelper mesh)
  {
   mesh.Clear();
   if(pulse){Vector2[] points={new Vector2(-.45f,0),new Vector2(-.22f,0),new Vector2(-.1f,.3f),new Vector2(.02f,-.25f),new Vector2(.16f,.12f),new Vector2(.25f,0),new Vector2(.45f,0)};for(int i=1;i<points.Length;i++)Line(mesh,points[i-1],points[i]);}
   else for(int i=0;i<3;i++){float y=.25f-i*.22f;Line(mesh,new Vector2(-.4f,y),new Vector2(0,y-.15f));Line(mesh,new Vector2(0,y-.15f),new Vector2(.4f,y));}
  }
  void Line(VertexHelper mesh,Vector2 a,Vector2 b)
  {
   var size=rectTransform.rect.size;a=Vector2.Scale(a,size);b=Vector2.Scale(b,size);var normal=new Vector2(-(b-a).y,(b-a).x).normalized*2;int first=mesh.currentVertCount;
   mesh.AddVert(a-normal,color,Vector2.zero);mesh.AddVert(a+normal,color,Vector2.zero);mesh.AddVert(b+normal,color,Vector2.zero);mesh.AddVert(b-normal,color,Vector2.zero);mesh.AddTriangle(first,first+1,first+2);mesh.AddTriangle(first,first+2,first+3);
  }
 }
}
