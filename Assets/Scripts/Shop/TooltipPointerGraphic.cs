using UnityEngine;
namespace WeaponLab
{
    public sealed class TooltipPointerGraphic : UnityEngine.UI.Graphic
    {
        private Vector2 tip;
        public void SetTip(Vector2 value){tip=value;SetVerticesDirty();}
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper helper)
        {
            helper.Clear();float x=Mathf.Clamp(tip.x,-155,155);
            var vertex=UnityEngine.UIVertex.simpleVert;vertex.color=color;
            vertex.position=new Vector3(x-9,70);helper.AddVert(vertex);
            vertex.position=new Vector3(x+9,70);helper.AddVert(vertex);
            vertex.position=tip;helper.AddVert(vertex);helper.AddTriangle(0,1,2);
        }
    }
}

