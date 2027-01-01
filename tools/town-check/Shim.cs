// Only CPU pixel operations are modeled. No GPU, importer, physics or Unity lifecycle.
using System;
using System.IO;
using System.Runtime.InteropServices;
class Program { static void Main() => PixeliveTownWalkCheck.Run(); }
namespace Pixelive
{
    static class PixeliveRoles
    {
        public const string Boy="boy", Girl="girl";
        public static string Normalize(string role) => role == Girl ? Girl : Boy;
    }
    static class PixeliveProtocol { public const int MaxNicknameLength=12; }
}
namespace UnityEngine
{
    public class MonoBehaviour : Object { public bool enabled=true; }
    public class GameObject : Object { public T AddComponent<T>() where T : new() => new T(); }
    public class SpriteRenderer : Object
    {
        public Sprite sprite;
        public Color color;
        public Transform transform=new Transform();
    }
    public class Transform { public Vector3 localPosition; }
    public struct Color { public static Color white => default; }
    public static class Time { public static float deltaTime => 0.05f; }
    public class Object
    {
        public static void Destroy(Object obj) => DestroyImmediate(obj);
        public static void DestroyImmediate(Object obj)
        {
            if (obj is Sprite s) s.texture = null;
            if (obj is Texture2D t) t.data = null;
        }
    }
    public static class Application { public const bool isEditor=true; public static bool isPlaying => false; }
    public static class Debug { public static void LogWarning(string text) => Console.WriteLine(text); public static void Log(string text) => Console.WriteLine(text); }
    public static class Random { public static int Range(int a,int b) => throw new NotSupportedException(); }
    public class UnityException : Exception {}
    public enum FilterMode { Point }
    public enum TextureWrapMode { Clamp }
    public enum TextureFormat { RGBA32 }
    public enum SpriteMeshType { FullRect }
    public record struct Vector2(float x,float y)
    {
        public static Vector2 zero => default;
        public float sqrMagnitude => x*x+y*y;
        public Vector2 normalized => this * (1/MathF.Sqrt(sqrMagnitude));
        public static Vector2 operator *(Vector2 p,float f) => new(p.x*f,p.y*f);
        public static Vector2 operator -(Vector2 p,Vector2 q) => new(p.x-q.x,p.y-q.y);
        public static Vector2 operator -(Vector2 p) => new(-p.x,-p.y);
    }
    public record struct Vector3(float x,float y,float z)
    {
        public static Vector3 up => new(0,1,0);
        public static Vector3 operator *(Vector3 v,float f) => new(v.x*f,v.y*f,v.z*f);
        public float magnitude => MathF.Sqrt(x*x+y*y+z*z);
    }
    public record struct Rect(float x,float y,float w,float h);
    public record struct Color32(byte r,byte g,byte b,byte a);
    public static class Mathf
    {
        public static int Clamp(int x,int a,int b) => Math.Clamp(x,a,b);
        public static float Clamp01(float x) => Math.Clamp(x,0,1);
        public static float Abs(float x) => MathF.Abs(x);
        public static int RoundToInt(float x) => (int)MathF.Round(x);
        public static int FloorToInt(float x) => (int)MathF.Floor(x);
        public static int CeilToInt(float x) => (int)MathF.Ceiling(x);
    }
    public class Texture2D : Object
    {
        public int width,height;
        public FilterMode filterMode;
        public TextureWrapMode wrapMode;
        public Color32[] data;
        public Texture2D(int w,int h,TextureFormat fmt,bool mip) {width=w; height=h;}
        public void SetPixels32(Color32[] src) => data=src;
        public Color32[] GetPixels32() => (Color32[])data.Clone();
        public void Apply(bool mip,bool discard) {}
    }
    public class Sprite : Object
    {
        public Texture2D texture;
        public Vector2 pivot;
        public float pixelsPerUnit;
        public static Sprite Create(Texture2D tex,Rect rect,Vector2 p,float ppu,int extrude,SpriteMeshType mesh)
            => new Sprite {texture=tex,pivot=new Vector2(p.x*rect.w,p.y*rect.h),pixelsPerUnit=ppu};
    }
    static class Resources
    {
        public static T Load<T>(string path) where T : Object
        {
            if (!File.Exists(path+".rgba")) return null;
            var bytes=File.ReadAllBytes(path+".rgba");
            var tex=new Texture2D(BitConverter.ToInt32(bytes,0),BitConverter.ToInt32(bytes,4),TextureFormat.RGBA32,false);
            tex.data=MemoryMarshal.Cast<byte,Color32>(bytes.AsSpan(8)).ToArray();
            return tex as T;
        }
    }
}
