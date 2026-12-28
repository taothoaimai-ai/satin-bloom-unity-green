// A single enamel surface shared by the companion, storage and power row.
Shader "SatinBloom/ShellDock" {
 Properties { [PerRendererData] _MainTex("White",2D)="white"{} _Size("Size",Vector)=(390,200,0,0) }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off Lighting Off ZWrite Off ZTest Always
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct V{float4 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};
   struct F{float4 p:SV_POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};
   float4 _Size;
   F vert(V v){F o;o.p=UnityObjectToClipPos(v.p);o.c=v.c;o.uv=v.uv;return o;}
   fixed4 frag(F i):SV_Target{
       float x=i.uv.x, y=(1-i.uv.y)*_Size.y;
       float tail=max(0,1-min(x,1-x)*_Size.x/33);
       float crest=5.8+4.8*sin(6.283*(x-.17))+2.5*sin(12.566*(x-.1))+26*tail*tail;
       float d=y-crest;
       float t=saturate(d/160);
       float ripple=sin(6.283*(x+.04))*5;
       float3 glaze=lerp(i.c.rgb*1.37,i.c.rgb*.61,smoothstep(.0,1.,t));
       glaze+=float3(.096,.115,.118)*exp(-.055*max(d,0));
       glaze+=float3(.03,.064,.07)*smoothstep(70.,95.,d+ripple);
       glaze+=float3(.05,.07,.08)*exp(-2.*abs(d+ripple-74.)/36.);
       glaze=lerp(glaze,float3(.995,.89,.68),.78*(1-smoothstep(.65,1.95,d)));
       return fixed4(glaze,(.93+.07*t)*smoothstep(-.65,.35,d));
   }
   ENDCG
  }
 }
}
