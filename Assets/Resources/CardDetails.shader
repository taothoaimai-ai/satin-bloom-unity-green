Shader "SatinBloom/CardDetails" {
 Properties {
   [PerRendererData] _MainTex("Art",2D)="white"{}
   _Style("Style",Float)=0
   _Sweep("Light position",Float)=0
 }
 SubShader {
   Tags {"Queue"="Transparent" "RenderType"="Transparent"}
   ZWrite Off ZTest Always Cull Off Lighting Off
   Blend SrcAlpha OneMinusSrcAlpha
   Pass {
     CGPROGRAM
     #pragma vertex vert
     #pragma fragment frag
     #include "UnityCG.cginc"
     float _Style,_Sweep;
     float4 _Outline;
     struct V {float4 pos:POSITION;float4 col:COLOR;float2 uv:TEXCOORD0;};
     struct F {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 col:COLOR;};
     F vert(V v){ F o; o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;o.col=v.col;return o; }
     float mask(float d){float w=max(.0005,fwidth(d));return 1-smoothstep(-w,w,d);}
     half4 frag(F i):SV_Target {
         float2 p=float2(i.uv.x,1-i.uv.y);
         float3 c=i.col.rgb;
         if(_Style<.5){
             // Ribbon with a turned corner, piped lower edge and a soft crease.
             float cut=p.y-1+abs(p.x-.5)*.34;
             float seam=p.x-1.23*p.y-.76;
             float a=mask(cut);
             c=lerp(c*1.12,c*.86,p.y)+.045*sin(p.x*3.14159);
             c=lerp(c,float3(.99,.87,.60),mask(abs(cut+.066)-.009)*.84);
             c*=1-.32*exp(-35*abs(seam));
             c=lerp(c,lerp(float3(.94,.73,.45),float3(1,.96,.82),saturate(seam*6)),mask(-seam));
             return half4(c,a*i.col.a);
         }
         // The same signed distance as the front face in BloomUI.
         float2 halfSize=float2(_Outline.x,1)*.5;
         float r=p.y<.5&&_Outline.z>.5?min(.5,halfSize.x):_Outline.y;
         float2 q=abs((p-.5)*2*halfSize)-halfSize+r;
         float dist=(length(max(q,0))+min(max(q.x,q.y),0)-r)/_Outline.x;
         if(_Style<1.5){
             float v=(p.x+.52*p.y)-_Sweep;
             float striation=.28*exp(-50*v*v)+.34*exp(-560*v*v)+.14*exp(-950*(v+.124)*(v+.124));
             float edge=exp(-75*abs(dist+.015));
             return half4(1,.964,.824,(striation+.38*edge)*mask(dist)*i.col.a);
         }
         float rim=mask(abs(dist+.03)-.004)+.45*mask(abs(dist+.049)-.002);
         c=lerp(c*.75,c*1.32,1-p.y);
         c=lerp(c,float3(1,.89,.65),saturate(rim));
         return half4(c,mask(dist)*i.col.a);
     }
     ENDCG
   }
 }
}
