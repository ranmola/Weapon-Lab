Shader "WeaponLab/Animated Sprite Parts"
{
 Properties
 {
  [PerRendererData] _MainTex("Sprite",2D)="white" {}
  _Color("Color",Color)=(1,1,1,1)
  _Part("Part",Float)=0
  _Cuts("Leg, side, arm bottom, arm top",Vector)=(.3,.33,.3,.7)
  _WeaponRect("Weapon rectangle",Vector)=(.43,.7,.62,1)
  _Radial("Radial body",Float)=0
  _Glow("Core brightness",Float)=0
 }
 SubShader
 {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
  Cull Off
  ZWrite Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
   struct Attributes { COMMON_2D_INPUTS half4 color:COLOR; };
   struct Varyings { COMMON_2D_OUTPUTS half4 color:COLOR; };
   #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _Color;
   float4 _Cuts, _WeaponRect;
   float _Part, _Radial, _Glow;
   CBUFFER_END
   Varyings Vert(Attributes input)
   {
    SetUpSpriteInstanceProperties();
    input.positionOS=UnityFlipSprite(input.positionOS,unity_SpriteProps.xy);
    Varyings output=CommonUnlitVertex(input);
    output.color=input.color*_Color*unity_SpriteColor;
    return output;
   }
   bool DrawPart(float2 uv)
   {
    // Hidden joint overlap keeps the original ink connected while limbs bend.
    const float joint = .035;
    int part = (int)_Part;
    if(_Radial>.5)
    {
     if(part==0)return uv.x>.34-joint&&uv.x<.66+joint&&uv.y>.34-joint&&uv.y<.66+joint;
     if(part==3)return uv.x<.34+joint;
     if(part==4)return uv.x>.66-joint;
     if(part==5)return uv.y>.66-joint&&uv.x>.34-joint&&uv.x<.66+joint;
     if(part==1)return uv.y<.34+joint&&uv.x>.34-joint&&uv.x<.66+joint;
     return false;
    }
    bool weapon=uv.x>_WeaponRect.x&&uv.y>_WeaponRect.y&&uv.x<_WeaponRect.z&&uv.y<_WeaponRect.w;
    if(part==5)return uv.x>_WeaponRect.x-joint&&uv.y>_WeaponRect.y-joint&&uv.x<_WeaponRect.z+joint&&uv.y<_WeaponRect.w+joint;
    if(part==1)return uv.y<_Cuts.x+joint&&uv.x<.5+joint;
    if(part==2)return uv.y<_Cuts.x+joint&&uv.x>.5-joint;
    bool armHeight=uv.y>_Cuts.z-joint&&uv.y<_Cuts.w+joint;
    if(part==3)return armHeight&&uv.x<_Cuts.y+joint;
    if(part==4)return armHeight&&uv.x>1-_Cuts.y-joint;
    bool insideArmHeight=uv.y>_Cuts.z+joint&&uv.y<_Cuts.w-joint;
    bool insideArm=insideArmHeight&&(uv.x<_Cuts.y-joint||uv.x>1-_Cuts.y+joint);
    bool insideWeapon=weapon&&uv.y>_WeaponRect.y+joint;
    return uv.y>_Cuts.x-joint&&!insideArm&&!insideWeapon;
   }
   half4 Frag(Varyings input):SV_Target
   {
    if(!DrawPart(input.uv))discard;
    half4 sample=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,input.uv);
    float saturation=max(sample.r,max(sample.g,sample.b))-min(sample.r,min(sample.g,sample.b));
    sample.rgb*=1+_Glow*saturate(saturation*2);
    return sample*input.color;
   }
   ENDHLSL
  }
 }
}
