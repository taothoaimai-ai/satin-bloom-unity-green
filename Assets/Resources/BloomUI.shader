// [INPUT]: uGUI 顶点与材质纹理。
// [OUTPUT]: 控件轮廓、等比头像取样与显影。
// [POS]: SatinBloom 界面着色器。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
Shader "SatinBloom/Illustration" {
 Properties {
   [PerRendererData] _MainTex ("Art",2D)="white"{}
   _Shape("Corners, Aspect, Arch, Edge",Vector)=(0,1,0,1)
   _Paint("Tone",Vector)=(0,0,0,0)
   _Cast("Aspect, radius, softness, gutter",Vector)=(0,0,0,0)
   _Focus("Album defocus",Float)=0
   _Scene("Backdrop LOD and window",Vector)=(0,0,0,0)
   _Crop("Texture origin and extent",Vector)=(0,0,1,1)
 }
 SubShader {
   Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
   Cull Off Lighting Off ZWrite Off ZTest Always
   Blend SrcAlpha OneMinusSrcAlpha
   Pass {
     CGPROGRAM
     #pragma target 3.0
     #pragma vertex vert
     #pragma fragment frag
     #include "UnityCG.cginc"
     struct vertex {float4 pos:POSITION; float4 color:COLOR;float2 uv:TEXCOORD0;};
     struct pixel {float4 pos:SV_POSITION; float4 color:COLOR;float2 uv:TEXCOORD0;};
     sampler2D _MainTex;float4 _Shape,_Paint,_Crop,_Cast,_Scene;float _Focus;
     // Alpha-weight the taps so clear margins cannot introduce dark fringes.
     float4 sampleLayer(float2 coord) {
        float4 col=tex2D(_MainTex,coord);
        col.a*=step(0,min(min(coord.x,coord.y),min(1-coord.x,1-coord.y)));
        return float4(col.rgb*col.a,col.a);
     }
     pixel vert(vertex v){pixel o;o.pos=UnityObjectToClipPos(v.pos);o.color=v.color;o.uv=v.uv;return o;}
     fixed4 frag(pixel i):SV_Target{
        float2 uv=i.uv;
        if(_Cast.z>0){
           // Isotropic falloff around the control, including its corners.
           float2 halfRect=float2(abs(_Cast.x),1)*.5;
           float r=_Cast.x<0&&uv.y>.5?min(halfRect.x,.5):_Cast.y;
           float2 q=abs((uv-.5)*2*(halfRect+_Cast.w))-halfRect+r;
           float sd=length(max(q,0))+min(max(q.x,q.y),0)-r;
           float coverage=1-smoothstep(-1.04*_Cast.z,1.04*_Cast.z,sd);
           return fixed4(i.color.rgb,i.color.a*coverage);
        }
        if(_Scene.x>0)return tex2Dbias(_MainTex,float4(_Crop.xy+uv*_Crop.zw,0,_Scene.x))*i.color;
        if(_Scene.y>0){
           float rad=length(uv*2-1);
           float alpha=1-smoothstep(1-fwidth(rad),1,rad);
           fixed4 col=tex2D(_MainTex,_Crop.xy+uv*_Crop.zw)*i.color;
           float edge=smoothstep(.55,1.25,length(uv*2-1-float2(0,.16)));
           col.rgb=lerp(col.rgb,float3(.071,.220,.263),.235*edge);
           col.a*=alpha;return col;
        }
        float2 halfSize=float2(_Shape.y,1)*.5;
        float2 pt=(uv-.5)*2*halfSize;
        float r=_Shape.x;
        if(_Shape.z>.5&&pt.y>0)r=min(halfSize.x,.5);
        float2 d=abs(pt)-halfSize+r;
        float dist=length(max(d,0))+min(max(d.x,d.y),0)-r;
        float aa=max(.00025,fwidth(dist));
        float a=1-smoothstep(-1.05*aa,.28*aa,dist);
        // The round mask uses local UVs even when sampling part of a portrait.
        float2 coord=_Crop.xy+uv*_Crop.zw;
        float2 px=fwidth(coord)*_Focus;
        fixed4 c=tex2D(_MainTex,coord)*i.color;
        if(_Focus>.001){
           float4 total=sampleLayer(coord)*4;
           float2 ax=float2(px.x,0),ay=float2(0,px.y);
           total+=(sampleLayer(coord+ax)+sampleLayer(coord-ax)+sampleLayer(coord+ay)+sampleLayer(coord-ay))*2;
           total+=sampleLayer(coord+px)+sampleLayer(coord-px)+sampleLayer(coord+ax-ay)+sampleLayer(coord-ax+ay);
           c=float4(total.rgb/max(.0001,total.a),total.a/16)*i.color;
        }else if(_Paint.y>.5){
           c.a*=step(0,min(min(coord.x,coord.y),min(1-coord.x,1-coord.y)));
        }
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
