using UnityEngine;
namespace WeaponLab
{
    [DefaultExecutionOrder(500)]
    public sealed class ShopDepth : MonoBehaviour
    {
        public StageManager stage;
        public float footOffset;
        public bool idle;
        private Renderer[] renderers;
        private int[] original;
        private Vector3 scale;
        private void Awake()
        {
            renderers=GetComponentsInChildren<Renderer>(true);original=new int[renderers.Length];
            for(int i=0;i<renderers.Length;i++)original[i]=renderers[i].sortingOrder;
            scale=transform.localScale;
        }
        private void LateUpdate()
        {
            bool shopping=stage!=null&&stage.State==RunStageState.Shop;
            for(int i=0;i<renderers.Length;i++)if(renderers[i]!=null)
                renderers[i].sortingOrder=shopping?1000-Mathf.RoundToInt((transform.position.y+footOffset)*100)+i:original[i];
            if(idle&&shopping&&Time.timeScale>0)transform.localScale=new Vector3(scale.x,scale.y*(1+Mathf.Sin(Time.time*2)*.012f),scale.z);
        }
    }
}
