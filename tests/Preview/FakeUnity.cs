// Маленькая замена движка для проверки экранов без редактора. Повторяет только то, чем пользуется игра.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.All)] public class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    [AttributeUsage(AttributeTargets.All)] public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    [AttributeUsage(AttributeTargets.All)] public class CreateAssetMenuAttribute : Attribute { public string menuName, fileName; }

    public struct Vector2 : IEquatable<Vector2>
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0); public static Vector2 one => new Vector2(1, 1);
        public static Vector2 up => new Vector2(0, 1); public static Vector2 down => new Vector2(0, -1); public static Vector2 left => new Vector2(-1, 0); public static Vector2 right => new Vector2(1, 0);
        public float magnitude => MathF.Sqrt(x * x + y * y);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k);
        public static Vector2 operator /(Vector2 a, float k) => new Vector2(a.x / k, a.y / k);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).magnitude < 1e-5f; public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y); public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
        public bool Equals(Vector2 o) => this == o;
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 zero => default;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
    }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public struct Quaternion { public float angle; public static Quaternion Euler(float x, float y, float z) => new Quaternion { angle = z }; }
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public float xMin => x; public float yMin => y; public float xMax => x + width; public float yMax => y + height;
        public Vector2 center => new Vector2(x + width / 2, y + height / 2); public Vector2 size => new Vector2(width, height);
        public bool Contains(Vector2 p) => p.x >= x && p.y >= y && p.x < xMax && p.y < yMax;
        public static bool operator ==(Rect a, Rect b) => a.x == b.x && a.y == b.y && a.width == b.width && a.height == b.height; public static bool operator !=(Rect a, Rect b) => !(a == b);
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1); public static Color clear => new Color(0, 0, 0, 0);
        public static implicit operator Color32(Color c) => new Color32 { a = (byte)(c.a * 255) };
    }
    public struct Color32 { public byte r, g, b, a; }
    public struct UIVertex { public Vector3 position; public Color32 color; }

    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = PI / 180, Rad2Deg = 180 / PI;
        public static float Min(float a, float b) => Math.Min(a, b); public static float Max(float a, float b) => Math.Max(a, b); public static int Min(int a, int b) => Math.Min(a, b); public static int Max(int a, int b) => Math.Max(a, b);
        public static float Abs(float a) => Math.Abs(a); public static float Sin(float a) => MathF.Sin(a); public static float Cos(float a) => MathF.Cos(a); public static float Atan2(float a, float b) => MathF.Atan2(a, b); public static float Sqrt(float a) => MathF.Sqrt(a); public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Clamp01(float a) => Math.Clamp(a, 0, 1); public static float Repeat(float a, float n) => a - MathF.Floor(a / n) * n; public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static int RoundToInt(float a) => (int)MathF.Round(a); public static int FloorToInt(float a) => (int)MathF.Floor(a); public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
    }
    public static class Random
    {
        private static System.Random r = new System.Random(5);
        public static void InitState(int s) { r = new System.Random(s); }
        public static float value => (float)r.NextDouble(); public static int Range(int a, int b) => r.Next(a, b); public static float Range(float a, float b) => a + (b - a) * value;
    }
    public static class Time { public static float deltaTime = 1 / 60f, unscaledDeltaTime = 1 / 60f, time, realtimeSinceStartup; }
    public static class Debug { public static readonly List<string> Log_ = new List<string>(); public static bool isDebugBuild => true; public static void Log(object o) { Console.WriteLine(o); } public static void LogWarning(object o) { Log_.Add("" + o); Console.WriteLine("ПРЕДУПРЕЖДЕНИЕ " + o); } }
    public enum KeyCode { Escape }
    public static class Input { public static bool multiTouchEnabled; public static bool Escape; public static bool GetKeyDown(KeyCode k) => Escape; }
    public static class SleepTimeout { public const int SystemSetting = -2; }
    public static class Screen { public static int width = 1170, height = 2532, sleepTimeout; public static Rect safeArea = new Rect(0, 102, 1170, 2289); }
    public static class Application { public static int targetFrameRate; public static bool Quitted; public static void Quit() { Quitted = true; } public static void OpenURL(string s) { Console.WriteLine("Открыть " + s); } }
    public static class PlayerPrefs { public static readonly Dictionary<string, string> Data = new Dictionary<string, string>(); public static string GetString(string k, string d) => Data.TryGetValue(k, out var v) ? v : d; public static void SetString(string k, string v) { Data[k] = v; } public static void Save() { } }
    public static class JsonUtility
    {
        private static readonly JsonSerializerOptions O = new JsonSerializerOptions { IncludeFields = true };
        public static T FromJson<T>(string s) => string.IsNullOrEmpty(s) ? default : JsonSerializer.Deserialize<T>(s, O);
        public static string ToJson(object o) => JsonSerializer.Serialize(o, o.GetType(), O);
    }

    public class Object
    {
        public string name;
        internal bool Dead;
        internal static readonly List<Object> Doomed = new List<Object>();
        public static void Destroy(Object o) { if (o is null || o.Dead) return; Doomed.Add(o); }
        public static void DontDestroyOnLoad(Object o) { }
        public static bool operator ==(Object a, Object b) => (a is null || a.Dead) ? (b is null || b.Dead) : ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !(a == b);
    }
    public class ScriptableObject : Object { }
    public class Sprite : Object { public string File; public Vector4 Border; }
    public class Font : Object { public float Line; public Dictionary<string, float> Widths; public int Weight; }
    public class TextAsset : Object { public string text; }
    public class AudioClip : Object { }

    public sealed class GameObject : Object
    {
        internal readonly List<Component> Components = new List<Component>();
        public Transform transform; public bool activeSelf = true;
        public GameObject(string name, params Type[] types) { this.name = name; foreach (var t in types) Add(t); if (transform is null) Add(typeof(Transform)); }
        internal Component Add(Type t)
        {
            var c = (Component)Activator.CreateInstance(t, true); c.gameObject = this;
            if (c is Transform tr) transform = tr;
            Components.Add(c); World.All.Add(c);
            t.GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(c, null);
            return c;
        }
        public T AddComponent<T>() where T : Component
        {
            if (typeof(UI.Graphic).IsAssignableFrom(typeof(T)) && GetComponent<UI.Graphic>() is object) throw new InvalidOperationException("Две картинки на одном объекте: " + name); // в Unity вторая не добавится
            return (T)Add(typeof(T));
        }
        public T GetComponent<T>() where T : class => Components.OfType<T>().FirstOrDefault();
        public void SetActive(bool v) { activeSelf = v; }
        public bool activeInHierarchy { get { for (var t = transform; t is object; t = t.parent) if (!t.gameObject.activeSelf) return false; return true; } }
    }
    public class Component : Object
    {
        public GameObject gameObject; public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class Coroutine { internal Stack<IEnumerator> Stack = new Stack<IEnumerator>(); }
    public class MonoBehaviour : Behaviour
    {
        internal readonly List<Coroutine> Routines = new List<Coroutine>();
        internal bool Started;
        public Coroutine StartCoroutine(IEnumerator e)
        {
            if (!gameObject.activeInHierarchy) throw new InvalidOperationException("Сопрограмма на выключенном объекте " + gameObject.name); // так же падает Unity
            var c = new Coroutine(); c.Stack.Push(e); Routines.Add(c); World.Step(c); return c;
        }
        public void StopAllCoroutines() { foreach (var c in Routines) c.Stack.Clear(); Routines.Clear(); }
    }

    public class Transform : Component
    {
        public Transform parent; internal readonly List<Transform> Children = new List<Transform>();
        public Vector3 localScale = Vector3.one; public Quaternion localRotation;
        public int childCount => Children.Count; public Transform GetChild(int i) => Children[i];
        public void SetParent(Transform p, bool keep) { parent?.Children.Remove(this); parent = p; p?.Children.Add(this); }
        public void SetAsLastSibling() { var p = parent; if (p is null) return; p.Children.Remove(this); p.Children.Add(this); }
        internal virtual Vector2 Origin => Vector2.zero;
        internal Vector2 ToParent(Vector2 p) { float a = localRotation.angle * Mathf.Deg2Rad, c = MathF.Cos(a), s = MathF.Sin(a); p = new Vector2(p.x * localScale.x, p.y * localScale.y); return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c) + Origin; }
        internal Vector2 FromParent(Vector2 p) { p -= Origin; float a = -localRotation.angle * Mathf.Deg2Rad, c = MathF.Cos(a), s = MathF.Sin(a); p = new Vector2(p.x * c - p.y * s, p.x * s + p.y * c); return new Vector2(localScale.x == 0 ? 0 : p.x / localScale.x, localScale.y == 0 ? 0 : p.y / localScale.y); }
        public Vector3 TransformPoint(Vector3 v) { Vector2 p = v; for (var t = this; t is object; t = t.parent) p = t.ToParent(p); return p; }
        public Vector3 InverseTransformPoint(Vector3 v) => Inverse(v);
        private Vector2 Inverse(Vector2 p) { if (parent is object) p = parent.Inverse(p); return FromParent(p); }
    }
    public sealed class RectTransform : Transform
    {
        public Vector2 anchorMin = new Vector2(.5f, .5f), anchorMax = new Vector2(.5f, .5f), pivot = new Vector2(.5f, .5f), sizeDelta = new Vector2(100, 100), anchoredPosition;
        private Vector2 ParentSize => (parent as RectTransform)?.rect.size ?? Vector2.zero;
        internal Vector2? Fixed;
        public Rect rect { get { var s = Fixed ?? new Vector2(ParentSize.x * (anchorMax.x - anchorMin.x) + sizeDelta.x, ParentSize.y * (anchorMax.y - anchorMin.y) + sizeDelta.y); return new Rect(-s.x * pivot.x, -s.y * pivot.y, s.x, s.y); } }
        public Vector2 offsetMin { get => anchoredPosition - new Vector2(sizeDelta.x * pivot.x, sizeDelta.y * pivot.y); set { var d = value - offsetMin; sizeDelta -= d; anchoredPosition += new Vector2(d.x * (1 - pivot.x), d.y * (1 - pivot.y)); } }
        public Vector2 offsetMax { get => anchoredPosition + new Vector2(sizeDelta.x * (1 - pivot.x), sizeDelta.y * (1 - pivot.y)); set { var d = value - offsetMax; sizeDelta += d; anchoredPosition += new Vector2(d.x * pivot.x, d.y * pivot.y); } }
        internal override Vector2 Origin
        {
            get
            {
                if (!(parent is RectTransform p)) return Vector2.zero;
                var r = p.rect; float ax = anchorMin.x + (anchorMax.x - anchorMin.x) * pivot.x, ay = anchorMin.y + (anchorMax.y - anchorMin.y) * pivot.y;
                return new Vector2(r.x + r.width * ax, r.y + r.height * ay) + anchoredPosition;
            }
        }
    }
    public class Camera : Behaviour { }
    public enum RenderMode { ScreenSpaceOverlay }
    public class Canvas : Behaviour { public RenderMode renderMode; public static void ForceUpdateCanvases() { World.Scale(); } }
    public class CanvasGroup : Behaviour { public float alpha = 1; public bool blocksRaycasts = true, interactable = true; }
    public class AudioListener : Behaviour { public static bool pause; }
    public class AudioSource : Behaviour { public bool playOnAwake, loop, isPlaying; public AudioClip clip; public static readonly Dictionary<string, int> Played = new Dictionary<string, int>(); public void Play() { isPlaying = true; } public void Stop() { isPlaying = false; } public void PlayOneShot(AudioClip c) { Played[c.name] = Played.TryGetValue(c.name, out int n) ? n + 1 : 1; } }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow }
    public enum VerticalWrapMode { Truncate, Overflow }
    public static class RectTransformUtility
    {
        public static bool ScreenPointToLocalPointInRectangle(RectTransform rt, Vector2 screen, Camera cam, out Vector2 p) { p = rt.InverseTransformPoint(screen); return true; }
    }

    /// <summary>Мир: все компоненты, время, холст.</summary>
    public static class World
    {
        internal static readonly List<Component> All = new List<Component>();
        public static RectTransform Canvas;

        internal static void Scale()
        {
            foreach (var c in All.OfType<Canvas>())
            {
                Canvas = (RectTransform)c.transform;
                float k = Math.Min(Screen.width / 390f, Screen.height / 844f); // CanvasScaler: Expand
                Canvas.Fixed = new Vector2(Screen.width / k, Screen.height / k);
                Canvas.pivot = Vector2.zero; Canvas.localScale = new Vector3(k, k, 1);
            }
        }

        internal static void Step(Coroutine c)
        {
            while (c.Stack.Count > 0)
            {
                var top = c.Stack.Peek();
                if (!top.MoveNext()) { if (c.Stack.Count > 0 && ReferenceEquals(c.Stack.Peek(), top)) c.Stack.Pop(); continue; }
                if (top.Current is IEnumerator inner) { c.Stack.Push(inner); continue; }
                return;
            }
        }

        public static void Frame()
        {
            Scale();
            Time.time += Time.deltaTime; Time.realtimeSinceStartup += Time.deltaTime;
            foreach (var m in All.OfType<MonoBehaviour>().ToList())
            {
                if (m.Dead || !m.gameObject.activeInHierarchy) continue;
                if (!m.Started) { m.Started = true; Call(m, "Start"); }
                Call(m, "Update");
                foreach (var r in m.Routines.ToList()) Step(r);
                m.Routines.RemoveAll(r => r.Stack.Count == 0);
            }
            foreach (var o in Object.Doomed.ToList()) Kill(o);
            Object.Doomed.Clear();
            All.RemoveAll(c => c.Dead);
            Input.Escape = false;
        }

        private static void Call(object o, string method)
        {
            for (var t = o.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
            {
                var m = t.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                if (m == null) continue;
                try { m.Invoke(o, null); } catch (TargetInvocationException e) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw(); }
                return;
            }
        }

        private static void Kill(Object o)
        {
            if (o.Dead) return;
            o.Dead = true;
            if (!(o is GameObject g)) return;
            foreach (var c in g.Components) c.Dead = true;
            foreach (var t in g.transform.Children.ToList()) Kill(t.gameObject);
            g.transform.SetParent(null, false);
        }
    }
}

namespace UnityEngine.EventSystems
{
    public class EventSystem : Behaviour { }
    public class StandaloneInputModule : Behaviour { }
    public class PointerEventData { public Vector2 position; public Camera pressEventCamera; }
    public interface IPointerDownHandler { void OnPointerDown(PointerEventData e); }
    public interface IPointerUpHandler { void OnPointerUp(PointerEventData e); }
    public interface IPointerClickHandler { void OnPointerClick(PointerEventData e); }
    public interface IDragHandler { void OnDrag(PointerEventData e); }
}

namespace UnityEngine.UI
{
    public abstract class Graphic : Behaviour { public Color color = Color.white; public bool raycastTarget = true; public RectTransform rectTransform => (RectTransform)transform; public void SetVerticesDirty() { } }
    public sealed class Image : Graphic { public enum Type { Simple, Sliced } public Sprite sprite; public Type type; public float pixelsPerUnitMultiplier = 1; }
    public sealed class Text : Graphic
    {
        public Font font; public int fontSize; public TextAnchor alignment; public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow; public bool supportRichText; public string text = "";
        private float Measure(string s) => s.Sum(c => font.Widths.TryGetValue(c.ToString(), out float w) ? w : throw new Exception($"В шрифте {font.name} нет знака «{c}» ({text})")) * fontSize;
        public float preferredWidth => Measure(text);
        public List<string> Lines()
        {
            var list = new List<string>();
            if (horizontalOverflow == HorizontalWrapMode.Overflow) { list.Add(text); return list; }
            string line = "";
            foreach (string word in text.Split(' ')) { string next = line == "" ? word : line + " " + word; if (line != "" && Measure(next) > rectTransform.rect.width + .01f) { list.Add(line); line = word; } else line = next; }
            list.Add(line);
            return list;
        }
        public float Widest() => Lines().Max(Measure);
        public float preferredHeight => Lines().Count * font.Line * fontSize;
    }
    public class VertexHelper { public void GetUIVertexStream(List<UIVertex> l) { } public void Clear() { } public void AddUIVertexTriangleStream(List<UIVertex> l) { } }
    public abstract class BaseMeshEffect : Behaviour { protected Graphic graphic => GetComponent<Graphic>(); public bool IsActive() => true; public abstract void ModifyMesh(VertexHelper vh); }
    public class RectMask2D : Behaviour { }
    public class GraphicRaycaster : Behaviour { }
    public class CanvasScaler : Behaviour { public enum ScaleMode { ScaleWithScreenSize } public enum ScreenMatchMode { Expand } public ScaleMode uiScaleMode; public ScreenMatchMode screenMatchMode; public Vector2 referenceResolution; }
}
