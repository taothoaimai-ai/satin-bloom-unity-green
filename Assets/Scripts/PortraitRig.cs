// [INPUT]: RawImage 和 Rigs 权重。
// [OUTPUT]: 立绘变形网格及 Luin 的双翼和胸部权重。
// [POS]: 游戏运行时中的PortraitRig。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using UnityEngine;
using UnityEngine.UI;
using System;

namespace SatinBloom {
[RequireComponent(typeof(RawImage))]
public sealed class PortraitRig : BaseMeshEffect {
    const int Columns=92,Rows=168;
    static readonly Vector4[][] guideWeights=new Vector4[3][];
    static Vector4[] GuideWeights(int pose){
        if(guideWeights[pose]!=null)return guideWeights[pose];
        var map=new Vector4[(Columns+1)*(Rows+1)];
        for(int j=0;j<=Rows;j++)for(int i=0;i<=Columns;i++){
            var w=LuinWeights.Sample(pose,i*592f/Columns,j*888f/Rows);
            map[j*(Columns+1)+i]=new Vector4(w.left,w.right,w.wing,0);
        }
        return guideWeights[pose]=map;
    }
    byte[] weights;
    int cachedPose=-1;
    public void GuidePose(int pose){
        cachedPose=-2-pose;weights=null;enabled=true;
        graphic.SetVerticesDirty();
    }
    public void Load(int id){
        if(cachedPose==id&&weights!=null){enabled=true;graphic.SetVerticesDirty();return;}
        cachedPose=id;
        var raw=Resources.Load<TextAsset>("Rigs/rig"+id);
        weights=raw.bytes;Resources.UnloadAsset(raw);enabled=true;
        graphic.SetVerticesDirty();
    }
    public override void ModifyMesh(VertexHelper stream){
        bool guide=cachedPose<=-2;
        if(!IsActive()||(!guide&&weights==null))return;
        var regions=guide?GuideWeights(-cachedPose-2):null;
        var r=graphic.rectTransform.rect;
        stream.Clear();
        for(int j=0,k=0;j<=Rows;j++)for(int i=0;i<=Columns;i++,k+=4){
            float x=i/(float)Columns,y=1-j/(float)Rows;
            var v=UIVertex.simpleVert;
            v.color=graphic.color;
            v.position=new Vector3(r.x+x*r.width,r.y+y*r.height,0);
            if(guide){
                int cell=-cachedPose-2;
                v.uv0=new Vector4((cell+.002f+.996f*x)/3,y,0,0);
                v.uv1=regions[k/4];
            }else{
                v.uv0=new Vector4(x,y,0,0);
                v.uv1=new Vector4(weights[k],weights[k+1],weights[k+2],weights[k+3])/255;
            }
            stream.AddVert(v);
        }
        for(int j=0;j<Rows;j++)for(int i=0;i<Columns;i++){
            int n=j*(Columns+1)+i;
            stream.AddTriangle(n,n+1,n+Columns+1);stream.AddTriangle(n+1,n+Columns+2,n+Columns+1);
        }
    }
}
public partial class BloomGame {
    Material cloth;
    PortraitRig rig;
    // A persistent rig survives HUD redraws, undo and individual tile flights.
    int activePose=-1;
    bool playingBoard;
    float elapsed,hq,hv,q,v,lastFrame,develop,targetDevelop,beat,lastContact=-10;
    Vector2 pointerAim;
    void BeginReveal(float initial=0){
        activePose=-1;develop=targetDevelop=initial;beat=0;
    }
    void AnimateOriginal(RawImage art,int i,int style,bool battle=false,bool silhouette=false){
        if(!save.motion&&!battle&&!silhouette)return;
        int pose=data.people[i].Pose(style);
        if(activePose!=pose||playingBoard!=battle){
            activePose=pose;playingBoard=battle;
            elapsed=hq=hv=q=v=lastFrame=0;gaze=Vector2.zero;
        }
        var info=data.poses[pose];
        var hip=info.hip;
        root.GetComponentInParent<Canvas>().additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1;
        rig=art.GetComponent<PortraitRig>()??art.gameObject.AddComponent<PortraitRig>();
        rig.Load(pose);
        if(!cloth)cloth=new Material(Resources.Load<Shader>("PortraitRig"));
        bool eyes=Array.IndexOf(new[]{2,3,4,5,8,9,11,14,15,16,20,22,23},pose)>=0;
        cloth.SetTexture("_Lids",eyes?Art("lid"+pose):Texture2D.blackTexture);
        cloth.SetVector("_Pelvis",new Vector4(hip[0]/230,hip[1]/418,hip[2]/230,hip[3]/418));
        cloth.SetVector("_Size",new Vector4(art.rectTransform.rect.width*scale,art.rectTransform.rect.height*scale,0,0));
        art.material=cloth;
        var rect=art.rectTransform;
        float artTop=-rect.anchoredPosition.y-rect.sizeDelta.y/2;
        cloth.SetVector("_Defocus",battle&&!peeking?new Vector4((layout.board.yMin-artTop-9)/rect.sizeDelta.y,136/rect.sizeDelta.y,layout.Unit*scale,0):Vector4.zero);
        cloth.SetFloat("_Reveal",silhouette?0:battle?develop:2);
        anim.Add(t=>{
            if(!save.motion){
                cloth.SetVector("_Springs",Vector4.zero);cloth.SetVector("_Motion",Vector4.zero);
                cloth.SetFloat("_Reveal",silhouette?0:battle?targetDevelop:2);develop=targetDevelop;beat=0;return;
            }
            if(t-lastFrame<.032f)return;
            float dt=Mathf.Min(.04f,t-lastFrame);lastFrame=t;elapsed+=dt;
            float phase=elapsed*1.85f+.18f*pose;
            float lift=.022f*Mathf.Sin(phase)+.003f*Mathf.Sin(phase*2);
            float acceleration=-.022f*Mathf.Sin(phase)*3.42f-.003f*Mathf.Sin(phase*2)*13.69f;
            if(battle){
                develop+=(targetDevelop-develop)*(1-Mathf.Exp(-8*dt));
                cloth.SetFloat("_Reveal",develop);
                gaze=Vector2.Lerp(gaze,t-lastContact<1.8f?pointerAim:new Vector2(Mathf.Sin(phase*.49f)*.58f,Mathf.Cos(phase*.47f)*.5f),.13f);
                v+=3.05f*beat;hv+=1.12f*beat;beat=0;
            }
            hv+=dt*(-46*hq-8.4f*hv-acceleration*.72f);
            hq=Mathf.Clamp(hq+hv*dt,-.007f,.007f);
            v+=dt*(-61*q-8.1f*v+acceleration*1.66f);
            q=Mathf.Clamp(q+v*dt,-.010f,.010f);
            float cycle=(elapsed+1.7f+pose*.12f)%(3.35f+.34f*(pose%5));
            float close=eyes?Mathf.Clamp01(Mathf.Min(cycle/.065f,(.21f-cycle)/.085f)):0;
            bool fitted=pose==50||pose==77||pose==52||pose==78;
            float follow=q-.012f*v+.0024f*Mathf.Sin(phase-.45f);
            float a=fitted?follow:q+.0058f*Mathf.Sin(phase*2-.6f);
            float b=fitted?follow:q-.016f*v+.0054f*Mathf.Sin(phase*2-.84f);
            float gain=info.points[4];
            // The youthful messenger uses only the hair, cloth, blink and breathing tracks.
            var secondary=i==9?Vector4.zero:new Vector4(gain*a,gain*b,.0054f*Mathf.Sin(phase-.7f)+hq*.63f,hq+.0018f*Mathf.Sin(phase*2-1.15f));
            cloth.SetVector("_Springs",secondary);
            cloth.SetVector("_Motion",new Vector4(gaze.x,lift,close,elapsed));
        });
    }
}
}
