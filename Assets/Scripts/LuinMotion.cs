// [INPUT]: 引导中的取牌、配对、姿势和时间增量。
// [OUTPUT]: Luin 轻运镜、随扇翅起落的全身位移和胸部惯性。
// [POS]: 仅供 Luin 原画的三套姿势使用，主线角色沿用各自的网格。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;

namespace SatinBloom {
public sealed class LuinMotion {
    public static readonly int[] Order={1,4,2,0,6};
    public static readonly int[] Poses={0,1,0,1,0,2};
    static readonly string[] Zh={
        "我是露茵。\n先配对这两朵\n粉色的小花吧。",
        "看上面那层，\n两只蝴蝶结\n正好是一对。",
        "轮到红舞鞋了。\n另一只在哪儿？",
        "礼裙露出来了。\n左右有一边空着，\n就能拿。",
        "就差这对项链了。\n这次你来！",
        "漂亮！\n花园的门开了。"
    };
    static readonly string[] En={
        "I’m Luin. Let’s match the two pink flowers.",
        "See the bows on top? Match those next.",
        "One red heel needs its partner. See it?",
        "The dresses are free now. One open side is enough.",
        "Just the necklaces left. You’ve got this!",
        "Beautiful!\nThe garden is open."
    };
    public static string Line(int step,bool stored,bool chinese){
        if(stored){
            if(step==0)return chinese?"小花放进槽里了。\n再点另一朵，\n就能消掉这一对。":
                "One flower’s in the tray. Tap the other to clear the pair.";
            if(step==1)return chinese?"这里有四格，\n记得给下一张\n留个位置。":
                "Four slots. Keep one free for your next tile.";
            return chinese?"再点另一张\n相同的牌。":"Now tap its match.";
        }
        return (chinese?Zh:En)[step];
    }

    // This move runs once on entry. A match or a trip to the gallery never
    // restarts the camera or shifts its resting position.
    public const float Duration=1.95f;
    public float time,left,right,lift,wing;
    float cameraTime,aSpeed,bSpeed;
    static float Ease(float t){
        if(t<=0)return 0;
        if(t>=1)return 1;
        return t*t*t*(10+t*(-15+6*t));
    }
    public float Pan=>Ease((cameraTime-.12f)/1.08f);
    public float Pull=>Ease((cameraTime-.34f)/(Duration-.34f));
    public void Begin(bool opening){
        time=aSpeed=bSpeed=left=right=lift=wing=0;
        cameraTime=opening?0:Duration;
    }
    public void RestCamera()=>cameraTime=Duration;
    public void Cue(bool paired){
        float kick=paired?1f:.37f;
        aSpeed+=.112f*kick;bSpeed+=.097f*kick;
    }
    static float Sin(float x)=>(float)Math.Sin(x);
    static void Follow(ref float x,ref float v,float goal,float frequency,float damping,float dt){
        v+=(frequency*frequency*(goal-x)-2*damping*frequency*v)*dt;
        x+=v*dt;
    }
    public void Advance(float dt){
        // Substep independently of the device refresh rate, including slow frames.
        float leftTime=Math.Min(.1f,dt);
        while(leftTime>0){
            float h=Math.Min(leftTime,1f/120);leftTime-=h;
            time+=h;cameraTime=Math.Min(Duration,cameraTime+h);
            // The wingtips lead the rise. Transfer lift to the entire sprite,
            // with one shared translation for all non-articulated points.
            float stroke=2.82f*time;
            wing=Sin(stroke)+.14f*Sin(2*stroke);
            lift=.021f*Sin(stroke-.66f)+.002f*Sin(2*stroke-.83f);
            float phase=1.93f*time;
            float chest=.0048f*Sin(2.36f*time-.3f)+.0028f*Sin(phase*2-.5f)+.10f*lift;
            Follow(ref left,ref aSpeed,chest-.0016f*Sin(phase),13.5f,.39f,h);
            Follow(ref right,ref bSpeed,chest+.0016f*Sin(phase),12.3f,.42f,h);
        }
    }
}
}
