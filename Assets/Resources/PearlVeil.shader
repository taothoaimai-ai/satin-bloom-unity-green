// Used only while a modal is open. The named grab is shared for this frame.
Shader "SatinBloom/PearlVeil" {
    Properties {
        [PerRendererData] _MainTex ("Graphic",2D)="white"{}
        _Radius ("Backdrop blur in pixels", Float)=4
    }
    SubShader {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent"}
        Cull Off Lighting Off ZWrite Off ZTest Always
        GrabPass { "_PearlBackground" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _PearlBackground;
            float4 _PearlBackground_TexelSize;
            float _Radius;
            struct V {float4 vertex:POSITION;fixed4 tint:COLOR;};
            struct F {float4 pos:SV_POSITION;float4 grab:TEXCOORD0;fixed4 tint:COLOR;};
            F vert(V v){
                F o;o.pos=UnityObjectToClipPos(v.vertex);o.grab=ComputeGrabScreenPos(o.pos);o.tint=v.tint;return o;
            }
            fixed4 frag(F i):SV_Target{
                float2 uv=i.grab.xy/i.grab.w;
                float2 r=_Radius*_PearlBackground_TexelSize.xy;
                // A per-pixel rotation smooths out outlines and thin text
                // without keeping another screen-sized texture alive.
                float spin=6.2831853*frac(52.982*frac(dot(i.pos.xy,float2(.06711056,.00583715))));
                float2 d=float2(cos(spin),sin(spin));
                half3 sum=0;
                [unroll] for(int j=0;j<16;j++){
                    float radius=sqrt(-2.*log(1.-(j+.5)/16.));
                    sum+=tex2D(_PearlBackground,uv+r*d*radius).rgb;
                    d=float2(-.737369*d.x-.67549*d.y,.67549*d.x-.737369*d.y);
                }
                return fixed4(lerp(sum*.0625,i.tint.rgb,i.tint.a),1);
            }
            ENDCG
        }
    }
}
