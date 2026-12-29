// [INPUT]: uGUI 顶点与材质纹理。
// [OUTPUT]: 瓷牌亚像素过滤、图案清晰度与遮挡颜色。
// [POS]: SatinBloom 界面着色器。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
Shader "SatinBloom/BlockedTile" {
 Properties { [PerRendererData] _MainTex("Garment",2D)="white"{} _Blocked("Blocked",Float)=0 }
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
   half _Blocked;
   struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   Out vert(appdata_full v){Out o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.color=v.color;return o;}
   half4 premul(float2 uv){
     half4 c=tex2D(_MainTex,uv);
     return half4(c.rgb*c.a,c.a);
   }
   half4 frag(Out i):SV_Target{
     // Filter coverage before multiplying by the fade of the moving tile.
     float2 a=ddx(i.uv)*.215,b=ddy(i.uv)*.215;
     half4 c=(premul(i.uv+a+b)+premul(i.uv+a-b)+premul(i.uv-a+b)+premul(i.uv-a-b))*.25;
     c.rgb/=max(c.a,.0001);
     c.rgb=lerp(c.rgb,dot(c.rgb,half3(.213,.715,.072)).xxx,.2*step(.9,_Blocked))*(1-.24*_Blocked);
     return c*i.color;
   }
   ENDCG
  }
 }
}