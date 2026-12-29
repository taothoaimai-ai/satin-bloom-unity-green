// [INPUT]: Unity 运行时的布局与题库计算、编辑器检查、项目内 JSON。
// [OUTPUT]: 托管机的槽位尺寸、布局、闯关和广告检查结果。
// [POS]: 托管机的无图形检查。引擎类型只在 UnityEngine 命名空间内可见。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System;
using System.IO;
using System.Text.Json;

SlotChecks.Verify();
CampaignChecks.Run();
AlbumLayout.Write();

// Small value-type and asset adapters for the calculation-only checks.
// Rendering, input events and Unity serialization are tested in the player.
namespace UnityEngine {
    public static class Mathf {
        public static float Abs(float x)=>Math.Abs(x);
        public static int Min(int a,int b)=>Math.Min(a,b);
        public static int Max(int a,int b)=>Math.Max(a,b);
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static float Min(float a,float b)=>Math.Min(a,b);
        public static int Clamp(int x,int lo,int hi)=>Math.Clamp(x,lo,hi);
    }
    public readonly record struct Vector2(float x,float y) {
        public float sqrMagnitude=>x*x+y*y;
        public static Vector2 operator -(Vector2 a,Vector2 b)=>new(a.x-b.x,a.y-b.y);
    }
    public readonly record struct Rect(float x,float y,float width,float height) {
        public float xMin=>x;
        public float yMin=>y;
        public float xMax=>x+width;
        public float yMax=>y+height;
        public Vector2 min=>new(x,y);
        public Vector2 size=>new(width,height);
        public Vector2 max=>new(xMax,yMax);
        public Vector2 center=>new(x+width/2,y+height/2);
        public static Rect MinMaxRect(float x,float y,float right,float bottom)=>new(x,y,right-x,bottom-y);
    }
    public static class Debug { public static void Log(string line)=>Console.WriteLine(line); }
    public class TextAsset { public string text; }
    public static class Resources {
        public static T Load<T>(string key) where T:TextAsset,new() =>
            new T{text=File.ReadAllText("Assets/Resources/"+key+".json")};
    }
    public static class JsonUtility {
        public static T FromJson<T>(string text)=>JsonSerializer.Deserialize<T>(text,new JsonSerializerOptions{IncludeFields=true});
    }
}
