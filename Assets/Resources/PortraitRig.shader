// [INPUT]: uGUI 顶点与材质纹理。
// [OUTPUT]: 立绘动态。
// [POS]: SatinBloom 界面着色器。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
Shader "SatinBloom/PortraitRig" {
 Properties {
   [PerRendererData] _MainTex ("Image",2D)="white"{}
   _Lids("Eyelids",2D)="black"{}
   _Size("Dimensions",Vector)=(1,1,0,0)
   _Pelvis("Pelvis",Vector)=(0.5,0.5,0.2,0.2)
   _Motion("Motion",Vector)=(0,0,0,0)
   _Reveal("Reveal front",Float)=2
   _Springs("Springs",Vector)=(0,0,0,0)
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Cull Off Lighting Off ZWrite Off ZTest Always
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex,_Lids;
   float4 _Size,_Pelvis,_Motion,_Springs;
   float _Reveal;
   float4 _Defocus;
   half4 source(float2 uv){
     half4 c=tex2D(_MainTex,uv);c.rgb*=c.a;return c;
   }
   struct vIn{float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float4 w:TEXCOORD1;};
   struct vOut{float4 pos:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   vOut vert(vIn i){
     vOut o;
     float2 uv=float2(i.uv.x,1-i.uv.y);
     float2 p=uv-.5;
     float a=2.12*_Motion.w-uv.y*10;
     float b=1.71*_Motion.w-uv.y*13+1.3;
     p.x+=i.w.z*(sin(a)+.34*sin(1.62*a))*.012+i.w.w*(sin(b)+.32*sin(1.8*b))*.011;
     p.y+=i.w.z*.003*cos(a)+i.w.w*.003*cos(b);
     float chest=dot(i.w.xy,_Springs.xy);
     float2 offset=(uv-_Pelvis.xy)/_Pelvis.zw;
     float hip=smoothstep(0,1,1-dot(offset,offset));
     p.y+=chest+hip*(_Springs.w+_Springs.z*offset.x*.42);
     p.x+=hip*_Springs.z+chest*(i.w.x-i.w.y)*.22;
     float depth=hip*(.006+.33*_Springs.w)+.012*(i.w.x+i.w.y)-.6*chest;
     float2 normalized=float2(p.x*1.945+_Motion.x*.011,-p.y*1.93+_Motion.y)*.5/(1-depth);
     i.vertex.xy+=(normalized-(i.uv-.5))*_Size.xy;
     o.pos=UnityObjectToClipPos(i.vertex);o.color=i.color;o.uv=i.uv;
     return o;
   }
   fixed4 frag(vOut i):SV_Target{
     float blur=_Defocus.y==0?0:smoothstep(_Defocus.x,_Defocus.x+_Defocus.y,1-i.uv.y);
     // Filter the silhouette in screen space so hair and fabric never
     // turn into a staircase at the transition into the play area.
     float2 dx=ddx(i.uv)*(.31+blur*2.5*_Defocus.z);
     float2 dy=ddy(i.uv)*(.31+blur*2.5*_Defocus.z);
     half4 c=source(i.uv)*4;
     c+=(source(i.uv+dx)+source(i.uv-dx)+source(i.uv+dy)+source(i.uv-dy))*2;
     c+=source(i.uv+dx+dy)+source(i.uv+dx-dy)+source(i.uv-dx+dy)+source(i.uv-dx-dy);
     c*=.0625;
     c.rgb/=max(.0001,c.a);
     fixed4 l=tex2D(_Lids,i.uv);
     c.rgb=lerp(c.rgb,l.rgb,l.a*_Motion.z);
     // Source images are straight-alpha in uGUI. Apply the same ink and gold
     // along the original, undeformed UV so the front follows the material.
     if(_Reveal<=1.0){
       float y=1-i.uv.y;
       float front=_Reveal-y+.012*sin(17*i.uv.x+7*_Reveal)+.006*sin(44*i.uv.x+21*_Reveal);
       float reveal=smoothstep(-.025,.035,front)*smoothstep(0.,.06,_Reveal);
       float rim=(1-smoothstep(0.,.009,abs(front)))*smoothstep(0.,.18,_Reveal);
       float3 ink=lerp(float3(.085,.064,.163),float3(.19,.19,.30),y);
       c.rgb=lerp(ink,c.rgb,reveal)+float3(.78,.58,.32)*rim;
     }
     return c*i.color;
   }
   ENDCG
  }
 }
}
