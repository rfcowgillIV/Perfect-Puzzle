using System;
namespace UnityEngine{
public class Object{public string name="";static readonly System.Reflection.MethodInfo M=typeof(object).GetMethod("MemberwiseClone",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
 public static T Instantiate<T>(T t)where T:Object=>(T)M.Invoke(t,null);public static void Destroy(Object o){}}
public class ScriptableObject:Object{public static T CreateInstance<T>()where T:ScriptableObject,new()=>new T();}
public class Sprite:Object{} public class AudioClip:Object{} public class GameObject:Object{} public class Texture2D:Object{}
public static class Mathf{public static int Abs(int a)=>Math.Abs(a);public static float Abs(float a)=>Math.Abs(a);public static int Clamp(int v,int a,int b)=>Math.Max(a,Math.Min(b,v));public static int Max(int a,int b)=>Math.Max(a,b);public static int Min(int a,int b)=>Math.Min(a,b);}
public static class Debug{public static void Log(object o){}public static void LogWarning(object o){Console.WriteLine("NO WORDS "+o);}public static void LogError(object o){}}
[AttributeUsage(AttributeTargets.All,AllowMultiple=true)]public class TooltipAttribute:Attribute{public TooltipAttribute(string s){}}
[AttributeUsage(AttributeTargets.All,AllowMultiple=true)]public class HeaderAttribute:Attribute{public HeaderAttribute(string s){}}
public class TextAreaAttribute:Attribute{public TextAreaAttribute(){}public TextAreaAttribute(int a,int b){}}
public class RangeAttribute:Attribute{public RangeAttribute(float a,float b){}} public class MinAttribute:Attribute{public MinAttribute(float a){}}
public class SerializeField:Attribute{} public class HideInInspector:Attribute{}
public class CreateAssetMenuAttribute:Attribute{public string fileName,menuName;public int order;}}
