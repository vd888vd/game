using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Match3.Core;
using Match3.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Игрок: загружает ресурсы, нажимает на экран, сохраняет кадры.</summary>
public sealed class Player
{
    /// <summary>На каком языке идут все экраны.</summary>
    public static bool Russian;
    /// <summary>Надписи, которым не хватило места.</summary>
    public static readonly List<string> Tight = new List<string>();
    public readonly App App;
    private readonly string root, output;
    private static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    public Player(string root, string output, int width, int height, int top, int bottom, string save = null)
    {
        // язык хранится в сохранении игрока, как в самой игре
        var data = save == null ? new SaveData() : JsonUtility.FromJson<SaveData>(save);
        data.russian = Russian; save = JsonUtility.ToJson(data);
        this.root = root; this.output = output;
        Screen.width = width; Screen.height = height; Screen.safeArea = new Rect(0, bottom, width, height - top - bottom);
        PlayerPrefs.Data.Clear();
        if (save != null) PlayerPrefs.SetString("match3-save", save);
        World_Reset();
        var go = new GameObject("App");
        go.SetActive(false);
        App = (App)Activator.CreateInstance(typeof(App));
        Set(App, "assets", LoadAssets()); Set(App, "settings", new GameSettings { privacyPolicyUrl = "https://example.com/privacy" });
        App.gameObject = go;
        go.SetActive(true);
        // сначала поля, потом Awake: так же делает сцена
        var all = (List<Component>)typeof(World).GetField("All", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        all.Add(App);
        try { typeof(App).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(App, null); }
        catch (TargetInvocationException e) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw(); }
        Wait(.1f);
    }

    private static void World_Reset() => ((List<Component>)typeof(World).GetField("All", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).Clear();
    private static void Set(object o, string field, object value) => o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, value);
    public static T Get<T>(object o, string field) => (T)o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o);

    private GameAssets LoadAssets()
    {
        var a = new GameAssets();
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "tools/art.json")));
        var art = new List<Art>();
        foreach (var p in doc.RootElement.EnumerateObject())
        {
            if (p.Name == "flies") { a.flies = p.Value.EnumerateArray().Select(f => new FlyPath { seconds = f.GetProperty("seconds").GetSingle(), points = f.GetProperty("points").EnumerateArray().Select(x => x.GetSingle()).ToArray() }).ToArray(); continue; }
            float[] pad = p.Value.GetProperty("pad").EnumerateArray().Select(x => x.GetSingle()).ToArray(), border = p.Value.GetProperty("border").EnumerateArray().Select(x => x.GetSingle()).ToArray();
            float Opt(string n) => p.Value.TryGetProperty(n, out var v) ? v.GetSingle() : 0;
            string file = Path.Combine(root, "Assets/Art", p.Value.GetProperty("file").GetString());
            if (!File.Exists(file)) throw new FileNotFoundException(file);
            art.Add(new Art { name = p.Name, size = new Vector2(Opt("w"), Opt("h")), pad = new Vector4(pad[0], pad[1], pad[2], pad[3]), at = new Vector2(Opt("x"), Opt("y")), sliced = border.Any(x => x > 0), sprite = new Sprite { name = p.Name, File = file, Border = new Vector4(border[0], border[1], border[2], border[3]) } });
        }
        a.art = art.ToArray();
        a.sounds = Directory.GetFiles(Path.Combine(root, "Assets/Audio"), "*.wav").Select(f => new AudioClip { name = Path.GetFileNameWithoutExtension(f) }).ToArray();
        using var widths = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "tests/Preview/font-widths.json")));
        UnityEngine.Font F(string n, int weight) { var e = widths.RootElement.GetProperty("Rubik-" + n); return new UnityEngine.Font { name = n, Weight = weight, Line = e.GetProperty("line").GetSingle(), Widths = e.GetProperty("w").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetSingle()) }; }
        a.medium = F("Medium", 500); a.bold = F("Bold", 700); a.extraBold = F("ExtraBold", 800); a.black = F("Black", 900);
        a.levels = new TextAsset { text = File.ReadAllText(Path.Combine(root, "Assets/Data/levels.json")) };
        return a;
    }

    public void Wait(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) World.Frame(); }
    public bool WaitFor(Func<bool> done, float limit) { for (float t = 0; t < limit; t += Time.deltaTime) { if (done()) return true; World.Frame(); } return done(); }
    public void Back() { Input.Escape = true; World.Frame(); }

    /* ---------- касания ---------- */

    private static IEnumerable<(Graphic g, bool touch)> Drawn(Transform t, bool touch = true)
    {
        if (!t.gameObject.activeSelf) yield break;
        var group = t.gameObject.GetComponent<CanvasGroup>();
        if (group is object && !group.blocksRaycasts) touch = false;
        var g = t.gameObject.GetComponent<Graphic>();
        if (g is object) yield return (g, touch);
        for (int i = 0; i < t.childCount; i++) foreach (var x in Drawn(t.GetChild(i), touch)) yield return x;
    }

    public GameObject Under(Vector2 screen)
    {
        GameObject top = null;
        foreach (var (g, touch) in Drawn(World.Canvas)) if (touch && g.raycastTarget && g.rectTransform.rect.Contains(g.rectTransform.InverseTransformPoint(screen))) top = g.gameObject;
        return top;
    }

    private static T Handler<T>(GameObject o) where T : class { for (var t = o?.transform; t is object; t = t.parent) if (t.gameObject.GetComponent<T>() is T h) return h; return null; }

    public void Touch(Vector2 from, Vector2? to = null)
    {
        var e = new PointerEventData { position = from };
        var o = Under(from);
        Handler<IPointerDownHandler>(o)?.OnPointerDown(e);
        World.Frame();
        var click = Handler<IPointerClickHandler>(o);
        if (to is Vector2 end)
        {
            var drag = Handler<IDragHandler>(o);
            for (int i = 1; i <= 4; i++) { e.position = Vector2.Lerp(from, end, i / 4f); drag?.OnDrag(e); World.Frame(); }
        }
        Handler<IPointerUpHandler>(o)?.OnPointerUp(e);
        if (to == null && click != null && ReferenceEquals(click, Handler<IPointerClickHandler>(Under(from)))) click.OnPointerClick(e);
        World.Frame();
    }

    public Text Find(string text) => Drawn(World.Canvas).Select(x => x.g).OfType<Text>().LastOrDefault(t => t.text == text);
    /// <summary>text: ключ из Words или готовая надпись.</summary>
    public bool Sees(string text) => Find(Say(text)) is object;
    private static string Say(string text) => Words.Has(text) ? Words.T(text) : text;

    /// <summary>Нажимает на то, где написано text; падает, если такой надписи нет или её загородили.</summary>
    public void Press(string text)
    {
        text = Say(text);
        var t = Find(text) ?? throw new Exception($"На экране нет надписи «{text}». Есть: " + string.Join(" | ", Texts()));
        Vector2 at = t.rectTransform.TransformPoint(t.rectTransform.rect.center);
        var b = Handler<PressButton>(Under(at));
        if (b == null || !IsInside(t.transform, b.transform)) throw new Exception($"Надпись «{text}» загорожена: {Under(at)?.name}");
        Touch(at);
    }

    private static bool IsInside(Transform t, Transform parent) { for (; t is object; t = t.parent) if (ReferenceEquals(t, parent)) return true; return false; }
    public List<string> Texts() => Drawn(World.Canvas).Select(x => x.g).OfType<Text>().Where(t => t.text != "").Select(t => t.text).ToList();

    /* ---------- кадр ---------- */

    public void Shot(string name)
    {
        var s = new StringBuilder();
        string fonts = string.Concat(new[] { ("Medium", 500), ("Bold", 700), ("ExtraBold", 800), ("Black", 900) }.Select(f => $"@font-face{{font-family:R{f.Item2};src:url('file://{Path.GetFullPath(Path.Combine(root, "Assets/Fonts/Rubik-" + f.Item1 + ".ttf"))}')}}"));
        s.Append($"<!doctype html><meta charset=utf-8><style>{fonts}*{{box-sizing:border-box}}body{{margin:0;width:{Screen.width}px;height:{Screen.height}px;overflow:hidden;position:relative}}div{{position:absolute;transform-origin:0 0}}</style>");
        Draw(World.Canvas, s, true);
        Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(output, name + ".html"), s.ToString());
        Fits(name);
    }

    /// <summary>Записывает в Tight надписи, которым не хватило места.</summary>
    public void Fits(string name)
    {
        foreach (var t in Drawn(World.Canvas).Select(x => x.g).OfType<Text>())
        {
            var size = t.rectTransform.rect;
            if (t.Widest() > size.width + 2 || t.Lines().Count > 1 && t.preferredHeight > size.height + 2) Tight.Add($"«{t.text}» ({name}): {N(t.Widest())} × {N(t.preferredHeight)} в {N(size.width)} × {N(size.height)}");
        }
    }

    private static string Css(Color c) => $"rgba({N(c.r * 255)},{N(c.g * 255)},{N(c.b * 255)},{N(c.a)})";

    private void Draw(RectTransform t, StringBuilder s, bool isRoot)
    {
        if (!t.gameObject.activeSelf) return;
        var r = t.rect;
        float px, py;
        if (isRoot) { px = 0; py = Screen.height; }
        else { var o = (Vector2)typeof(RectTransform).GetProperty("Origin", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(t); var pr = ((RectTransform)t.parent).rect; px = o.x - pr.x; py = pr.yMax - o.y; }
        // начало координат div: левый верхний угол; ось вращения: опорная точка
        float ox = -r.x, oy = r.yMax;
        var group = t.gameObject.GetComponent<CanvasGroup>();
        string extra = (group is object && group.alpha < 1 ? $"opacity:{N(group.alpha)};" : "") + (t.gameObject.GetComponent<RectMask2D>() is object ? "overflow:hidden;" : "");
        s.Append($"<div style=\"left:{N(px - ox)}px;top:{N(py - oy)}px;width:{N(r.width)}px;height:{N(r.height)}px;transform-origin:{N(ox)}px {N(oy)}px;transform:rotate({N(-t.localRotation.angle)}deg) scale({N(t.localScale.x)},{N(t.localScale.y)});{extra}\">");
        var image = t.gameObject.GetComponent<Image>();
        if (image is object && image.color.a > 0) DrawImage(image, r, s);
        var text = t.gameObject.GetComponent<Text>();
        if (text is object && text.text != "") DrawText(text, r, s);
        for (int i = 0; i < t.childCount; i++) if (t.GetChild(i) is RectTransform c) Draw(c, s, false);
        s.Append("</div>");
    }

    private static void DrawImage(Image image, Rect r, StringBuilder s)
    {
        string size = "left:0;top:0;width:100%;height:100%;";
        if (image.sprite is null) { s.Append($"<div style=\"{size}background:{Css(image.color)}\"></div>"); return; }
        string url = "file://" + Path.GetFullPath(image.sprite.File);
        var c = image.color;
        bool tint = c.r < .999f || c.g < .999f || c.b < .999f;
        if (image.type == Image.Type.Sliced)
        {
            var b = image.sprite.Border; float k = 1 / image.pixelsPerUnitMultiplier;
            // как в Unity: если углы не помещаются, они сжимаются
            float fx = b.x + b.z > 0 ? Math.Min(1, r.width / ((b.x + b.z) * k)) : 1, fy = b.y + b.w > 0 ? Math.Min(1, r.height / ((b.y + b.w) * k)) : 1;
            string img = $"border-style:solid;border-width:{N(b.y * k * fy)}px {N(b.z * k * fx)}px {N(b.w * k * fy)}px {N(b.x * k * fx)}px;border-color:transparent;";
            string slice = $"url('{url}') {N(b.y * 3)} {N(b.z * 3)} {N(b.w * 3)} {N(b.x * 3)} fill stretch";
            if (tint && image.sprite.name.StartsWith("corner"))
            {
                int m = int.Parse(image.sprite.name.Substring(6)); string R(int bit) => (m & bit) != 0 ? N(24 * k) + "px" : "0";
                s.Append($"<div style=\"{size}background:{Css(c)};border-radius:{R(1)} {R(2)} {R(4)} {R(8)}\"></div>");
                return;
            }
            if (tint) { s.Append($"<div style=\"{size}background:{Css(c)};border-radius:10px\"></div>"); return; }
            s.Append($"<div style=\"{size}{img}border-image:{slice};opacity:{N(c.a)}\"></div>");
            return;
        }
        if (tint) s.Append($"<div style=\"{size}background:{Css(c)};-webkit-mask:url('{url}') 0 0/100% 100%\"></div>");
        else s.Append($"<div style=\"{size}background:url('{url}') 0 0/100% 100%;opacity:{N(c.a)}\"></div>");
    }

    private static void DrawText(Text t, Rect r, StringBuilder s)
    {
        int a = (int)t.alignment;
        string align = new[] { "left", "center", "right" }[a % 3];
        float line = t.font.Line * t.fontSize, height = t.Lines().Count * line, top = a / 3 == 0 ? 0 : a / 3 == 1 ? (r.height - height) / 2 : r.height - height;
        string lines = string.Join("<br>", t.Lines().Select(System.Net.WebUtility.HtmlEncode));
        string style = $"left:-500px;right:-500px;top:{N(top)}px;padding:0 500px;text-align:{align};font:{t.fontSize}px/{N(line)}px R{t.font.Weight};white-space:nowrap;";
        if (align == "center") style = style.Replace("padding:0 500px;", "");
        var stroke = t.gameObject.GetComponent<TextStroke>();
        if (stroke is object && stroke.width > 0)
        {
            string pen = $"color:{Css(stroke.color)};-webkit-text-stroke:{N(stroke.width * 2)}px {Css(stroke.color)};";
            if (stroke.drop > 0) s.Append($"<div style=\"{style.Replace($"top:{N(top)}px", $"top:{N(top + stroke.drop)}px")}{pen}\">{lines}</div>");
            s.Append($"<div style=\"{style}{pen}\">{lines}</div>");
        }
        s.Append($"<div style=\"{style}color:{Css(t.color)}\">{lines}</div>");
    }
}
