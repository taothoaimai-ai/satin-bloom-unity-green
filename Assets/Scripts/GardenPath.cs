// [INPUT]: 章节的 24 个关卡坐标。
// [OUTPUT]: 跟随地图滚动的曲线路径，沿曲线记录虚线距离。
// [POS]: 首页地图背景与关卡按钮之间的独立图层。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using UnityEngine;
using UnityEngine.UI;

namespace SatinBloom {
public sealed class GardenPath : MaskableGraphic {
    static readonly int[] MapX={46,69,38,22,55,73,43,24,59,71,34,51,76,43,21,54,74,39,23,58,73,32,57,36};
    public static Vector2 Node(int n)=>new Vector2(MapX[n]*3.9f,255.3f+n*66.6f);
    protected override void OnPopulateMesh(VertexHelper v){
        v.Clear();
        const int steps=48;
        float length=0;
        var prev=Node(0);
        for(int n=1;n<MapX.Length;n++){
            // Original cubic handles from the garden map in 390 x 2065 units.
            var a=Node(n-1);var d=Node(n);
            var b=a+Vector2.up*22.2f;var c=d-Vector2.up*55.55f;
            for(int j=n==1?0:1;j<=steps;j++){
                float t=j/(float)steps,s=1-t;
                var p=s*s*s*a+3*s*s*t*b+3*s*t*t*c+t*t*t*d;
                var tangent=(s*s*(b-a)+2*s*t*(c-b)+t*t*(d-c)).normalized;
                var normal=new Vector2(tangent.y,tangent.x)*5;
                length+=Vector2.Distance(p,prev);prev=p;
                var center=new Vector2(p.x,-p.y);
                int k=v.currentVertCount;
                v.AddVert(center-normal,Color.white,new Vector2(-5,length));
                v.AddVert(center+normal,Color.white,new Vector2(5,length));
                if(k==0)continue;
                v.AddTriangle(k-2,k-1,k);v.AddTriangle(k,k-1,k+1);
            }
        }
    }
}
}
