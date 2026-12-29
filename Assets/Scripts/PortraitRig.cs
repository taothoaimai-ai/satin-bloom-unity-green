// [INPUT]: RawImage、原版 Rigs 权重及画册逐张标注的位置。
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
    string printId;
    public void LoadPrint(Portrait print){
        if(cachedPose!=-1||weights==null||printId!=print.id){
            cachedPose=-1;printId=print.id;
            weights=new byte[(Columns+1)*(Rows+1)*4];
            if(print.who!=9&&print.focus[0]>0){
                float aspect=print.width/(float)print.height;
                float cx=print.focus[0]*.001f,cy=print.focus[1]*.001f;
                float span=Mathf.Clamp(aspect/.66f,.64f,1.24f);
                for(int j=0,k=0;j<=Rows;j++)for(int i=0;i<=Columns;i++,k+=4){
                    float dx=(i/(float)Columns-cx)*aspect/span,dy=(j/(float)Rows-cy)/span;
                    float envelope=1-dx*dx/(.145f*.145f)-dy*dy/(.092f*.092f);
                    float total=255*Mathf.SmoothStep(0,1,envelope);
                    float right=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.05f,.05f,dx));
                    weights[k]=(byte)(total*(1-right));weights[k+1]=(byte)(total*right);
                }
            }
        }
        enabled=true;graphic.SetVerticesDirty();
    }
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
    void AnimateOriginal(RawImage art,int i,int style,bool battle=false,bool silhouette=false,Portrait print=null){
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
        if(print==null)rig.Load(pose);else rig.LoadPrint(print);
        if(!cloth)cloth=new Material(Resources.Load<Shader>("PortraitRig"));
        bool eyes=print==null&&Array.IndexOf(new[]{2,3,4,5,8,9,11,14,15,16,20,22,23},pose)>=0;
        cloth.SetTexture("_Lids",eyes?Art("lid"+pose):Texture2D.blackTexture);
        var pelvis=new Vector4(hip[0]/230,hip[1]/418,hip[2]/230,hip[3]/418);
        chestPoint=new Vector2(info.points[2],info.points[3])*.01f;
        if(print!=null){
            chestPoint=new Vector2(print.focus[0],print.focus[1])*.001f;
            float aspect=print.width/(float)print.height;
            pelvis=new Vector4(print.focus[2]*.001f,print.focus[3]*.001f,.16f/Mathf.Clamp(aspect,.55f,1.6f),.126f);
        }
        if(i==9){pelvis=new Vector4(-2,-2,1,1);chestPoint=Vector2.zero;}
        hipPoint=new Vector2(pelvis.x,pelvis.y);
        cloth.SetVector("_Pelvis",pelvis);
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
            if(bare){
                float age=t-reactedAt;
                lift+=.016f*Mathf.Sin(13*age)*Mathf.Exp(-6*age);
                gaze=Vector2.Lerp(gaze,age<1?pointerAim:Vector2.zero,.15f);
                if(i!=9){v+=chestImpulse;hv+=hipImpulse;}
                chestImpulse=hipImpulse=0;
            }
            hv+=dt*(-46*hq-8.4f*hv-acceleration*.72f);
            float maxHip=bare?.023f:.007f,maxChest=bare?.025f:.010f;
            hq=Mathf.Clamp(hq+hv*dt,-maxHip,maxHip);
            v+=dt*(-61*q-8.1f*v+acceleration*1.66f);
            q=Mathf.Clamp(q+v*dt,-maxChest,maxChest);
            float cycle=(elapsed+1.7f+pose*.12f)%(3.35f+.34f*(pose%5));
            float close=eyes?Mathf.Clamp01(Mathf.Min(cycle/.065f,(.21f-cycle)/.085f)):0;
            bool fitted=pose==50||pose==77||pose==52||pose==78;
            float follow=q-.012f*v+.0024f*Mathf.Sin(phase-.45f);
            float a=fitted?follow:q+.0058f*Mathf.Sin(phase*2-.6f);
            float b=fitted?follow:q-.016f*v+.0054f*Mathf.Sin(phase*2-.84f);
            float gain=print==null?info.points[4]:1;
            // The youthful messenger uses only the hair, cloth, blink and breathing tracks.
            var secondary=i==9?Vector4.zero:new Vector4(gain*a,gain*b,.0054f*Mathf.Sin(phase-.7f)+hq*.63f,hq+.0018f*Mathf.Sin(phase*2-1.15f));
            cloth.SetVector("_Springs",secondary);
            cloth.SetVector("_Motion",new Vector4(gaze.x,lift,close,elapsed));
        });
    }
}
}
