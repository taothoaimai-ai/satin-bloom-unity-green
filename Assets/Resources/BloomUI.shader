// [INPUT]: uGUI 顶点与材质纹理。
// [OUTPUT]: 青金雾光、原版爱心与徽章、折角书签和显影。
// [POS]: SatinBloom 界面着色器。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
Shader "SatinBloom/Illustration" {
 Properties {
   [PerRendererData] _MainTex ("Art",2D)="white"{}
   _Shape("Corners, Aspect, Arch, Edge",Vector)=(0,1,0,1)
   _Paint("Tone",Vector)=(0,0,0,0)
   _Finish("Enamel, design pixel, icon finish",Vector)=(0,0,0,0)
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
     sampler2D _MainTex;float4 _Finish,_Shape,_Paint,_Crop,_Cast,_Scene;float _Focus;
     // Alpha-weight the taps so clear margins cannot introduce dark fringes.
     float4 sampleLayer(float2 coord) {
        float4 col=tex2D(_MainTex,coord);
        col.a*=step(0,min(min(coord.x,coord.y),min(1-coord.x,1-coord.y)));
        return float4(col.rgb*col.a,col.a);
     }
     pixel vert(vertex v){pixel o;o.pos=UnityObjectToClipPos(v.pos);o.color=v.color;o.uv=v.uv;return o;}
     // Use the actual pink, gold and specular highlights of the stage artwork.
     float4 heartIcon(float2 uv,float4 tint){
        float4 art=tex2D(_MainTex,uv);
        float3 c=art.rgb;
        // Isolate both lobes, the tapered tip and its glint from the adjacent HUD trim.
        float2 p=float2(uv.x*184.-49.9,(1.-uv.y)*162.-110.);
        float lobes=length(float2(abs(p.x)-10.55,p.y))-12.2;
        float tip=max(6.5-p.y,.73*(abs(p.x)+.974*p.y-26.65));
        float2 glint=abs(p-float2(12.6,-7.5));
        float sparkle=(glint.x+glint.y-9.1)*.707;
        float contour=min(min(lobes,tip),sparkle);
        float w=max(.46,.54*fwidth(contour));
        float a=(1.-smoothstep(-w,w,contour))*smoothstep(.15,.45,c.r);
        if(tint.r<.8)c=tint.rgb*(.38+.65*dot(c,float3(.42,.43,.15)));
        return float4(c,a*tint.a*art.a);
     }
     float4 rankIcon(float2 uv,float4 tint){
        float2 p=float2(uv.x*360.-70.,64.-uv.y*128.);
        float2 t=abs(p);
        // Contour of the old hand-painted medal, before the name ribbon begins.
        float x=t.y<14.?46.-.79*t.y:t.y<27.?35.+.27*(t.y-14.):
                t.y<40.?38.5-1.85*(t.y-27.):14.45-1.445*(t.y-40.);
        float edge=t.x-x;
        float aa=max(.5,.57*fwidth(edge));
        float4 art=tex2D(_MainTex,uv);
        // Borrow neighboring intact enamel inside the baked letter S.
        float2 plain=float2((70.+(p.x<0.?-16.:16.))/360.,uv.y);
        float3 stone=lerp(art.rgb,tex2D(_MainTex,plain).rgb,
            (1.-smoothstep(11.,17.,t.x))*(1.-smoothstep(14.,19.,t.y)));
        float luminance=dot(stone,float3(.22,.56,.22));
        float3 color=tint.rgb*(.50+.94*luminance-.36*p.y/45.);
        color=lerp(color,float3(1,.925,.824),smoothstep(.47,1.,luminance)*.87);
        float metal=smoothstep(.02,.18,stone.r-stone.b)+smoothstep(.82,.96,luminance);
        float3 ink=lerp(color,stone,saturate(metal));
        return float4(ink,(1.-smoothstep(-aa,aa,edge))*art.a*tint.a);
     }
     // The original wardrobe ribbon uses a low point, folded corner and inset seam.
     float4 firstMeeting(float2 uv,float4 tint){
        float2 p=float2(uv.x,1-uv.y);
        float cut=p.y-1+abs(p.x-.5)*.34;
        float seam=p.x-1.23*p.y-.76;
        float aa=max(.0001,.56*fwidth(cut));
        float3 c=lerp(tint.rgb*1.12,tint.rgb*.86,p.y)+.045*sin(p.x*3.14159);
        c=lerp(c,float3(.99,.87,.60),.84*(1.-smoothstep(.009-aa,.009+aa,abs(cut+.066))));
        c*=1-.32*exp(-35*abs(seam));
        c=lerp(c,lerp(float3(.94,.73,.45),float3(1,.96,.82),saturate(seam*6)),smoothstep(-aa,aa,seam));
        return float4(c,tint.a*(1.-smoothstep(-aa,aa,cut)));
     }
     fixed4 frag(pixel i):SV_Target{
        float2 uv=i.uv;
        if(_Finish.z==12)return heartIcon(uv,i.color);
        if(_Finish.z==13)return rankIcon(uv,i.color);
        if(_Finish.z==16)return firstMeeting(uv,i.color);
        if(_Finish.z==17){
            float s=abs(length(uv-.5)-.381);
            float haze=.36*exp(-s*s*360.)+.20*exp(-s*s*2040.);
            return float4(1,.844,.504,haze*(.63+.37*uv.y)*i.color.a);
        }
        if(_Finish.z==14||_Finish.z==15){
            bool closeButton=_Finish.z==15;
            float2 p=closeButton?(uv-float2(.4844,.4923))*float2(128,130):(uv-float2(.4917,.5083))*120;
            float r=closeButton?37.2:37.7;
            float s=length(p)-r;
            float w=max(.1,.6*fwidth(s));
            fixed4 btn=tex2D(_MainTex,uv)*i.color;
            btn.a*=1-smoothstep(-w,w,s);
            return btn;
        }
        if(_Cast.z>0){
           // Isotropic falloff around the control, including its corners.
           float2 halfRect=float2(abs(_Cast.x),1)*.5;
           float r=_Cast.x<0&&uv.y>.5?min(halfRect.x,.5):_Cast.y;
           float2 q=abs((uv-.5)*2*(halfRect+_Cast.w))-halfRect+r;
           float sd=length(max(q,0))+min(max(q.x,q.y),0)-r;
           float coverage=1-smoothstep(-1.04*_Cast.z,1.04*_Cast.z,sd);
           return fixed4(i.color.rgb,i.color.a*coverage);
        }
        if(_Scene.x>0){
           half4 scene=tex2Dbias(_MainTex,float4(_Crop.xy+uv*_Crop.zw,0,_Scene.x))*i.color;
           if(_Scene.z>0){
              // Blur within this garden cell, using smaller mip levels for soft details.
              float2 coord=_Crop.xy+uv*_Crop.zw;
              float2 offset=_Crop.zw*float2(.021,.012);
              float2 lo=_Crop.xy,hi=lo+_Crop.zw;
              scene*=4;
              [unroll]for(int n=0;n<4;n++){
                  float2 delta=float2(n%2==0?offset.x:-offset.x,n<2?offset.y:-offset.y);
                  float2 edgeStep=n<2?float2(delta.x*1.3,0):float2(0,delta.x>0?offset.y*1.3:-offset.y*1.3);
                  scene+=tex2Dbias(_MainTex,float4(clamp(coord+delta,lo,hi),0,_Scene.x));
                  scene+=tex2Dbias(_MainTex,float4(clamp(coord+edgeStep,lo,hi),0,_Scene.x))*2;
              }
              scene*=.0625;
              float sky=saturate(1-length((uv-float2(.5,.8))*float2(1.42,2.)));
              scene.rgb=lerp(scene.rgb,float3(1,.957,.803),.22*sky);
              scene.rgb=lerp(scene.rgb,float3(.068,.225,.31),.945*smoothstep(.31,.88,1-uv.y));
           }
           return scene;
        }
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
        // A fixed-width bevel in design units, independent of the safe-area scale.
        if(_Finish.x>.5){
           // MSAA edge samples can lie just outside 0..1. Avoid pow on negative bases:
           // a single NaN will spread through the modal blur on D3D11.
           float v=saturate(uv.y);
           float v4=v*v*v*v;
           float pitch=max(.00001,_Finish.y);
           float depth=-dist/pitch;
           float3 face=i.color.rgb;
           float inner=exp2(-.37*max(0,depth-1));
           float3 rim=float3(.76,.97,1.);
           if(_Finish.x==2){
               face=lerp(face*float3(.975,.94,.90),min(1,face+float3(.035,.065,.09)),v);
           }else if(_Finish.x==7){
               // Only the next open well has a keyline.
               float halo=saturate(1.-length(uv-.5)*2.25);
               face=lerp(face,float3(.96,.82,.39),halo*halo*.41);
               face=lerp(face,float3(1,.84,.52),inner*.43);
               float feather=max(.36,aa/pitch*.68);
               face=lerp(float3(1,.91,.62),face,smoothstep(1.5-feather,1.5+feather,depth));
           }else if(_Finish.x==4){
               face*=(.76+.25*(1.-v))*(1.-inner*.52);
           }else if(_Finish.x==3||_Finish.x==6){
               face=lerp(face*(.92+.25*v),rim,.055+.19*v4+.055*inner*v);
               if(_Finish.x==6)face=lerp(face,float3(.79,.92,.89),.32);
           }else if(_Finish.x==10 || _Finish.x==11){
               // Broad refraction and a soft ceiling reflection, without a stroke.
               float inset=saturate(-dist/max(.001,r));
               float nearEdge=exp2(-inset*6.);
               float sky=pow(v,4.);
               float light=1.-smoothstep(.02,.84,length((uv-float2(.27,1.04))*float2(.91,1.8)));
               float bounce=saturate(1.-length((uv-float2(.68,-.06))*float2(1.08,3.1)));
               if(_Finish.x==11){
                   face=lerp(float3(.98,.755,.43),float3(1,.966,.795),smoothstep(-.14,.94,v));
                   face=lerp(face,float3(1,.998,.942),sky*.73+nearEdge*.12+light*.12);
                   face+=float3(.014,.055,.076)*bounce;
               }else{
                   face*=.53+.63*v;
                   face=lerp(face,float3(.50,.83,.89),bounce*.13+light*.105);
                   float gleam=.23*sky+.125*v4*v4+.24*nearEdge*v+.105*nearEdge;
                   face=lerp(face,float3(.88,.991,.964),gleam);
                   face+=float3(.041,.056,.058)*nearEdge*bounce;
               }
           }else{
               face=lerp(face*(.86+.22*v),rim,v4*.07);
               if(_Finish.x==5)
                   face=lerp(face,rim,.09*saturate(1-length(uv-float2(.18,.98))*1.6));
           }
           return fixed4(face,a*i.color.a);
        }
        if(_Finish.z>.5){
           if(_Finish.z==8){
               // One optically centered play mark at every density, including tiny corner badges.
               float2 q=uv-.5;
               float aaDisc=max(.001,fwidth(uv.x)*.54);
               float radius=length(q);
               float edge=max(-q.x-.172,(q.x-.313+abs(q.y)*1.88)*.47);
               float3 disc=lerp(float3(.92,.64,.25),float3(1,.86,.51),saturate(uv.y));
               disc=lerp(disc,float3(1,.93,.71),.77*smoothstep(.43-aaDisc,.46+aaDisc,radius));
               disc=lerp(float3(.21,.15,.20),disc,smoothstep(-aaDisc,aaDisc,edge));
               return fixed4(disc,i.color.a*(1.-smoothstep(.48-aaDisc,.48+aaDisc,radius)));
           }
           // Preserve all original symbol contours, cut-outs and relief shading.
           half4 icon=tex2D(_MainTex,uv);
           if(_Finish.z>=10){
               // This socket sprite has an opaque blue ground. Only its bright cut lines are the star.
               float stroke=smoothstep(.265,.437,icon.g);
               float4 ink=_Finish.z==10?float4(1,.95,.72,1):float4(.56,.81,.89,.52);
               return fixed4(ink.rgb,stroke*ink.a)*i.color;
           }
           if(_Finish.z==3 || _Finish.z==7){
               float cover=1.-smoothstep(.46,.88,icon.g);
               return fixed4(_Finish.z==7?float3(1,.91,.68):float3(.4,.25,.13),cover*icon.a)*i.color;
           }
           float t=saturate((dot(icon.rgb,float3(.25,.6,.15))-.36)*1.58);
           float3 low=float3(.52,.28,.10),high=float3(1,.83,.41);
           if(_Finish.z==2){low=float3(.45,.029,.15);high=float3(.99,.30,.45);}
           if(_Finish.z==6){low=float3(.02,.26,.36);high=float3(.6,.92,.88);}
           if(_Finish.z==4){low=float3(.9,.66,.35);high=float3(1,.97,.80);}
           if(_Finish.z==5){low=float3(.88,.42,.025);high=float3(1,.81,.17);}
           float3 metal=lerp(low,high,t);
           metal=lerp(metal,float3(1,.99,.85),smoothstep(.78,1,t)*.81);
           float rim=saturate(fwidth(icon.a)*1.1);
           metal=lerp(metal,float3(1,.89,.57),rim*.64);
           return fixed4(metal,icon.a)*i.color;
        }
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
