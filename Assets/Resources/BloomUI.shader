// [INPUT]: uGUI 顶点与材质纹理。
// [OUTPUT]: 控件轮廓、等比头像取样与显影。
// [POS]: SatinBloom 界面着色器。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
Shader "SatinBloom/Illustration" {
 Properties {
   [PerRendererData] _MainTex ("Art",2D)="white"{}
   _Shape("Corners, Aspect, Arch, Edge",Vector)=(0,1,0,1)
   _Paint("Tone",Vector)=(0,0,0,0)
   _Crop("Texture origin and extent",Vector)=(0,0,1,1)
 }
 SubShader {
   Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
   Cull Off Lighting Off ZWrite Off ZTest Always
   Blend SrcAlpha OneMinusSrcAlpha
   Pass {
     CGPROGRAM
     #pragma vertex vert
     #pragma fragment frag
     #include "UnityCG.cginc"
     struct vertex {float4 pos:POSITION; float4 color:COLOR;float2 uv:TEXCOORD0;};
     struct pixel {float4 pos:SV_POSITION; float4 color:COLOR;float2 uv:TEXCOORD0;};
     sampler2D _MainTex;float4 _Shape,_Paint,_Crop;
     pixel vert(vertex v){pixel o;o.pos=UnityObjectToClipPos(v.pos);o.color=v.color;o.uv=v.uv;return o;}
     fixed4 frag(pixel i):SV_Target{
        float2 uv=i.uv;
        float2 halfSize=float2(_Shape.y,1)*.5;
        float2 pt=(uv-.5)*2*halfSize;
        float r=_Shape.x;
        if(_Shape.z>.5&&pt.y>0)r=min(halfSize.x,.5);
        float2 d=abs(pt)-halfSize+r;
        float dist=length(max(d,0))+min(max(d.x,d.y),0)-r;
        float a=1-smoothstep(-max(.0009,fwidth(dist)),.0001,dist);
        // The round mask uses local UVs even when sampling part of a portrait.
        fixed4 c=tex2D(_MainTex,_Crop.xy+uv*_Crop.zw)*i.color;
        if(_Paint.x>0){
           float light=lerp(.77,1.1,uv.y)+.12*pow(uv.y,5)+.048*saturate(1-length(pt)*1.85);
           c.rgb*=light;
        }
        if(_Shape.w<.9999){
            float edge=1-uv.y+.009*sin(uv.x*17+_Time.y*1.6);
            float alpha=_Shape.w<=0?0:1-smoothstep(_Shape.w-.018,_Shape.w+.018,edge);
            c.rgb=lerp(float3(.102,.081,.178),c.rgb,alpha);
            if(_Shape.w>0)c.rgb+=float3(.9,.65,.25)*exp(-160.*abs(edge-_Shape.w));
        }
        c.a*=a;
        return c;
     }
     ENDCG
   }
 }
}
