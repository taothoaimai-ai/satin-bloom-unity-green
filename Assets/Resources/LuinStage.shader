// [INPUT]: Luin 三姿势图集、胸部和翼尖权重与弹簧位移。
// [OUTPUT]: 角色局部网格与景深，整体浮动由画面布局控制。
// [POS]: 新手引导与独立牌局场景层。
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
   float4 _VisibleUV;
   float2 sceneUV(float2 uv){uv.y=clamp(uv.y,_VisibleUV.x-_VisibleUV.y,_VisibleUV.x);return uv;}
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
       if(_Depth<=0)return tex2Dbias(_MainTex,float4(i.uv,0,_Blur))*i.color;
       // Always sample the original scene. A continuous aperture, not a
       // coarser mip level, controls the additional defocus below the HUD.
       float y=(_VisibleUV.x-i.uv.y)/max(.00001,_VisibleUV.y);
       float amount=smoothstep(_Depth-.035,_Depth+.24,y);
       float radius=(2.04+2.18*amount)*_VisibleUV.z;
       float2 a=ddx(i.uv)*radius,b=ddy(i.uv)*radius;
       half4 sum=tex2D(_MainTex,i.uv)*4;
       [unroll] for(int j=0;j<4;j++){
           float2 dir=float2(j%2==0?1:-1,j<2?1:-1);
           float2 dx=a*dir.x,dy=b*dir.y;
           sum+=tex2D(_MainTex,sceneUV(i.uv+.56*(dx+dy)))*2;
           sum+=tex2D(_MainTex,sceneUV(i.uv+1.39*dx+.27*dy));
           sum+=tex2D(_MainTex,sceneUV(i.uv+.27*dx+1.39*dy));
       }
       half4 garden=sum*.05*i.color;
       garden.rgb=lerp(garden.rgb,half3(.065,.215,.29),.07+.54*smoothstep(_Depth-.2,_Depth+.24,y));
       return garden;
   }
   ENDCG
  }
 }
}
