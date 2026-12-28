// [INPUT]: Luin 三姿势图集、胸部和翼尖权重与弹簧位移。
// [OUTPUT]: 角色局部网格与景深，整体浮动由画面布局控制。
// [POS]: 只供新手引导及其立绘特写使用。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
Shader "SatinBloom/LuinStage" {
 Properties {
   [PerRendererData] _MainTex ("Pose atlas",2D)="white"{}
   _Frame ("Size, wing lift and wing fold",Vector)=(1,1,0,0)
   _Lag ("Secondary motion",Vector)=(0,0,0,0)
   _Blur ("Backdrop focus bias",Float)=0
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
  Cull Off Lighting Off ZWrite Off ZTest Always
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Frame,_Lag;
   float _Blur,_Depth;
   float2 _VisibleUV;
   struct V {float4 p:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float4 local:TEXCOORD1;};
   struct F {float4 p:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   F vert(V v){
       F o;
       // UV1 is exactly zero at every pinned vertex. Hull and wing base do not translate.
       float4 w=v.local;
       float2 offset=float2(0,dot(_Lag.xy,w.xy));
       offset+=float2(w.z*_Frame.w,abs(w.z)*_Frame.z);
       v.p.xy+=offset*_Frame.xy*float2(1,-1);
       o.p=UnityObjectToClipPos(v.p);o.color=v.color;o.uv=v.uv;
       return o;
   }
   fixed4 frag(F i):SV_Target {
       float blur=_Blur;
       if(_Depth>0){
           // Atlas UVs have the same orientation on screen and in render textures.
           float y=(_VisibleUV.x-i.uv.y)/max(.00001,_VisibleUV.y);
           blur=_Blur+3.65*smoothstep(_Depth-.015,_Depth+.16,y);
       }
       return tex2Dbias(_MainTex,float4(i.uv,0,blur))*i.color;
   }
   ENDCG
  }
 }
}
