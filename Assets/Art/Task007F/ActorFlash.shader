Shader "WeaponLab/ActorFlash"
{
    Properties { [PerRendererData] _MainTex("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            Output vert(Input i) { Output o; o.vertex=UnityObjectToClipPos(i.vertex); o.uv=i.uv; o.color=i.color; return o; }
            float4 frag(Output i):SV_Target
            {
                float4 t=tex2D(_MainTex,i.uv);
                float flash=saturate(i.color.r-1);
                return float4(lerp(t.rgb*min(i.color.rgb,1),float3(1,1,1),flash),t.a*min(i.color.a,1));
            }
            ENDCG
        }
    }
}
