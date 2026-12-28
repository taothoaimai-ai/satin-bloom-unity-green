// [INPUT]: 城堡原画、花园下游续画与独立的路线网格。
// [OUTPUT]: 连续山谷、桥下衔接与经过各关的金色虚线。
// [POS]: 章节地图专用，贴图和路线共用地图坐标。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
Shader "SatinBloom/GardenMap" {
 Properties {
    [PerRendererData] _MainTex ("Vale",2D)="white"{}
    _River ("River",2D)="white"{}
    _ExtraSky ("Sky",Float)=0
 }
 SubShader {
    Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
    Cull Off Lighting Off ZWrite Off ZTest Always
    Blend SrcAlpha OneMinusSrcAlpha
    Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_local __ GARDEN_TRAIL
        #include "UnityCG.cginc"
        struct V {float4 pos:POSITION;float2 uv:TEXCOORD0;};
        struct F {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
        F vert(V v){F o;o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;return o;}
        sampler2D _MainTex,_River;
        float _ExtraSky;
        fixed4 frag(F i):SV_Target{
        #ifdef GARDEN_TRAIL
            // Distances are measured along the curve, independent of scroll.
            float across=abs(i.uv.x);
            float along=abs(frac(i.uv.y/12+.5)-.5)*12;
            float dash=length(float2(across,max(0,along-1)));
            float aa=max(.25,fwidth(i.uv.x)*.55);
            float outer=1-smoothstep(3.5-aa,3.5+aa,across);
            float gold=1-smoothstep(2-aa,2+aa,dash);
            return fixed4(lerp(float3(.553,.353,.192),float3(1,.937,.667),gold),outer*lerp(.65,1.,gold));
        #else
            float y=(1-i.uv.y)*2065;
            // Preserve the castle framing of the original 117% wide canvas.
            float x=(i.uv.x+.0918)/1.17;
            float u=1-abs(frac(x*.5)*2-1);
            float top=y+_ExtraSky*saturate((110-y)/(110+_ExtraSky));
            float2 upper=float2(u,1-saturate(top/1110.22));
            // Align the arch and waterfall where both paintings overlap.
            // Relax the crop gradually below the falls to reveal the full pond.
            float t=saturate((y-629)/1436);
            float ease=smoothstep(.10,.53,t);
            float lowerX=lerp(u+.015,1-abs(frac(i.uv.x*.5)*2-1),ease);
            float2 lower=float2(lowerX,1-t*lerp(.76,1.,ease));
            float bank=707+12*sin(8*u)+6*sin(19*u);
            float mixWeight=smoothstep(bank-26,bank+26,y);
            return fixed4(lerp(tex2D(_MainTex,upper).rgb,tex2D(_River,lower).rgb,mixWeight),1);
        #endif
        }
        ENDCG
    }
 }
}
