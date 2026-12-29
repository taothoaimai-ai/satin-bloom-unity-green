// [INPUT]: 按下时间与归一化飞牌进度。
// [OUTPUT]: 按压、离手弹起、抛物线和入槽回弹。
// [POS]: 牌面与花色共用同一动画曲线，原判定框保持不变。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;

namespace SatinBloom {
public static class TileMotion {
    public const float Flight=.205f;
    static float Smooth(float t){
        t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);
    }
    public static float Press(float seconds)=>1-.13f*Smooth(seconds/.062f);
    public static float Scale(float t){
        if(t<.24f)return .87f+.29f*Smooth(t/.24f);
        if(t<.76f)return 1.16f-.16f*Smooth((t-.24f)/.52f);
        if(t<.88f)return 1-.088f*Smooth((t-.76f)/.12f);
        if(t<.95f)return .912f+.134f*Smooth((t-.88f)/.07f);
        return 1.046f-.046f*Smooth((t-.95f)/.05f);
    }
    public static float Travel(float t)=>Smooth((t-.10f)/.72f);
    public static float Lift(float t){
        float f=Travel(t);
        return 4*f*(1-f)+.25f*Smooth(t/.18f)*(1-f);
    }
}
}
