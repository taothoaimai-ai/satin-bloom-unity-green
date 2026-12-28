// [INPUT]: Luin 三幅 592 × 888 原画在各自单元内的像素坐标。
// [OUTPUT]: 左右胸和两翼的顶点权重。轮廓以外恒为零。
// [POS]: PortraitRig 首次构网时采样，测试可直接验证固定区域。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;

namespace SatinBloom {
public static class LuinWeights {
    // The contours follow the visible parts in each pose. Fade only on the
    // inside of a contour so hair, the pointing arm and the hands stay pinned.
    sealed class Region {
        readonly float[] points;
        readonly float fade;
        readonly float minX,maxX,minY,maxY;
        public Region(float inset,params float[] p){
            points=p;fade=inset;
            minX=maxX=p[0];minY=maxY=p[1];
            for(int i=2;i<p.Length;i+=2){
                minX=Math.Min(minX,p[i]);maxX=Math.Max(maxX,p[i]);
                minY=Math.Min(minY,p[i+1]);maxY=Math.Max(maxY,p[i+1]);
            }
        }
        public float Weight(float x,float y){
            if(x<=minX||x>=maxX||y<=minY||y>=maxY)return 0;
            bool inside=false;
            float nearest=fade*fade;
            for(int i=0,j=points.Length-2;i<points.Length;j=i,i+=2){
                float ax=points[j],ay=points[j+1],dx=points[i]-ax,dy=points[i+1]-ay;
                if((ay>y)!=(points[i+1]>y)&&x<ax+(y-ay)*dx/dy)inside=!inside;
                float t=Math.Max(0,Math.Min(1,((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy)));
                float a=x-ax-t*dx,b=y-ay-t*dy;
                nearest=Math.Min(nearest,a*a+b*b);
            }
            if(!inside)return 0;
            float f=(float)Math.Sqrt(nearest)/fade;
            return f*f*(3-2*f);
        }
    }
    // Each row contains the bust and the two wing fans.
    static readonly Region[][] Shapes={
        new[]{
            new Region(23, 293,199,316,176,349,177,402,195,423,210,417,243,390,257,367,264,332,273,302,252,292,227),
            new Region(16, 112,309,124,197,198,129,211,149,207,166,225,197,225,218,202,242,194,262,159,273),
            new Region(16, 398,147,410,129,473,164,512,298,462,275,436,263,422,242,427,205,399,193,407,176)
        },
        new[]{
            new Region(24, 231,238,252,200,275,201,317,218,337,226,334,264,320,293,295,309,265,312,238,285),
            new Region(16, 62,309,77,211,139,128,150,146,154,164,157,181,153,206,157,224,140,235,129,262),
            new Region(14, 326,134,350,118,407,148,445,242,423,237,402,208,377,193,358,184,339,160)
        },
        new[]{
            new Region(23, 180,199,201,177,233,174,282,185,307,205,303,232,284,259,251,270,219,268,187,247),
            new Region(15, 24,287,35,197,123,130,146,133,125,166,112,205,109,230,94,237,65,263),
            new Region(16, 309,146,318,121,389,159,430,278,386,252,359,263,334,224,318,192)
        }
    };
    static readonly float[] Center={365,285,249};
    static readonly float[] WingRoot={222,156,115}, WingRootRight={408,343,316};
    static float Clamp(float x)=>Math.Max(0,Math.Min(1,x));
    public static (float left,float right,float wing) Sample(int pose,float x,float y){
        var r=Shapes[pose];
        float bust=r[0].Weight(x,y),blend=Clamp(.5f+(x-Center[pose])/42);
        float wing=r[2].Weight(x,y)*Clamp((x-WingRootRight[pose])/77)-
                   r[1].Weight(x,y)*Clamp((WingRoot[pose]-x)/77);
        return (bust*(1-blend),bust*blend,wing);
    }
}
}
