// [INPUT]: uGUI 顶点与材质纹理。
// [OUTPUT]: 遮挡牌面。
// [POS]: SatinBloom 界面着色器。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
Shader "SatinBloom/BlockedTile" {
 Properties { [PerRendererData] _MainTex("Garment",2D)="white"{} }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Cull Off Lighting Off ZWrite Off ZTest Always
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   Out vert(appdata_base v){Out o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
   fixed4 frag(Out i):SV_Target{
     fixed4 c=tex2D(_MainTex,i.uv);
     c.rgb=.74*lerp(dot(c.rgb,float3(.213,.715,.072)).xxx,c.rgb,.68);
     return c;
   }
   ENDCG
  }
 }
}