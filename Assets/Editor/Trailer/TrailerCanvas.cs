using System;
using System.Collections.Generic;
using System.IO;
using Deadline4Sec.Dev.Trailer;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Deadline4Sec.EditorTools.Trailer
{
    // Promo trailer renderer (2026-11-28): an immediate-mode drawing surface on
    // a UI canvas in an editor preview scene. Every frame the timeline calls the
    // draw methods in back-to-front order with a stable id per element; elements
    // not drawn this frame are hidden. Coordinates are 1920×1080 canvas pixels,
    // x right and y down from the top-left corner; angles in degrees,
    // counter-clockwise. Render() returns the frame as RGBA bytes (bottom row
    // first) or saves a PNG.
    public sealed class TrailerCanvas : IDisposable
    {
        public const float W = 1920f, H = 1080f;
        public static readonly Vector2 Size = new Vector2(W, H);

        private sealed class Element
        {
            public GameObject go;
            public RectTransform rect;
            public TrailerPoly poly;
            public RawImage raw;
            public TextMeshProUGUI text;
            public int lastFrame = -1;
        }

        private readonly Scene scene;
        private readonly Camera camera;
        private readonly Canvas canvas;
        private readonly RenderTexture target;
        private readonly Texture2D readback;
        private readonly Dictionary<string, Element> elements = new Dictionary<string, Element>();
        private readonly Dictionary<string, Material> textMaterials = new Dictionary<string, Material>();
        private readonly Dictionary<string, TMP_FontAsset> fonts = new Dictionary<string, TMP_FontAsset>();
        private int frame;
        private int order;

        public int PixelWidth => target.width;
        public int PixelHeight => target.height;

        public TrailerCanvas(float scale = 1f)
        {
            scene = EditorSceneManager.NewPreviewScene();
            int width = Mathf.RoundToInt(W * scale), height = Mathf.RoundToInt(H * scale);
            target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "Trailer Frame",
                antiAliasing = 4
            };
            target.Create();
            readback = new Texture2D(width, height, TextureFormat.RGBA32, false, false);

            GameObject cameraObject = new GameObject("Trailer Camera");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            camera = cameraObject.AddComponent<Camera>();
            camera.scene = scene;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.cullingMask = ~0;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.targetTexture = target;
            camera.enabled = false;

            GameObject canvasObject = new GameObject("Trailer Canvas", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(canvasObject, scene);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10f;
            canvas.scaleFactor = scale;
            canvas.pixelPerfect = false;
        }

        // ---------------- frame ----------------

        public void BeginFrame()
        {
            frame++;
            order = 0;
        }

        public byte[] EndFrame()
        {
            Draw();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            readback.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            readback.Apply(false);
            RenderTexture.active = previous;
            return readback.GetRawTextureData();
        }

        public void SavePng(string path)
        {
            Draw();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            readback.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            readback.Apply(false);
            RenderTexture.active = previous;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, readback.EncodeToPNG());
        }

        private void Draw()
        {
            FlushPolys();
            foreach (Element e in elements.Values)
                if (e.go.activeSelf && e.lastFrame != frame)
                    e.go.SetActive(false);
            Canvas.ForceUpdateCanvases();
            RenderPipeline.StandardRequest request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request))
                RenderPipeline.SubmitRenderRequest(camera, request);
            else
                camera.Render();
        }

        private Element Get(string id, Func<GameObject, Element> create)
        {
            if (!elements.TryGetValue(id, out Element e))
            {
                GameObject go = new GameObject(id, typeof(RectTransform));
                SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.SetParent(canvas.transform, false);
                e = create(go);
                e.go = go;
                e.rect = (RectTransform)go.transform;
                elements[id] = e;
            }
            if (!e.go.activeSelf)
                e.go.SetActive(true);
            e.lastFrame = frame;
            e.go.transform.SetSiblingIndex(order++);
            return e;
        }

        private static void Place(RectTransform rect, Vector2 center, Vector2 size, float degrees, float scale = 1f)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(center.x, -center.y);
            rect.sizeDelta = size;
            rect.localEulerAngles = new Vector3(0f, 0f, degrees);
            rect.localScale = new Vector3(scale, scale, 1f);
        }

        // ---------------- polygons ----------------

        public sealed class PolyBuilder
        {
            internal TrailerPoly poly;
            public PolyBuilder Add(IReadOnlyList<Vector2> points, Color color) { poly.Add(points, color); return this; }
            public PolyBuilder Add(IReadOnlyList<Vector2> points, IReadOnlyList<Color> colors) { poly.Add(points, colors); return this; }
            public PolyBuilder Rect(Vector2 center, Vector2 size, float degrees, Color color) =>
                Add(Shapes.Rect(center, size, degrees), color);
        }

        // Polygons drawn in the order they are added, under one id.
        public PolyBuilder Poly(string id, float alpha = 1f)
        {
            Element e = Get(id, go =>
            {
                // RequireComponent isn't honoured for this editor-only graphic: add it by hand.
                go.AddComponent<CanvasRenderer>();
                TrailerPoly p = go.AddComponent<TrailerPoly>();
                p.raycastTarget = false;
                return new Element { poly = p };
            });
            e.rect.anchorMin = Vector2.zero;
            e.rect.anchorMax = Vector2.one;
            e.rect.offsetMin = e.rect.offsetMax = Vector2.zero;
            e.rect.localEulerAngles = Vector3.zero;
            e.rect.localScale = Vector3.one;
            e.poly.color = new Color(1f, 1f, 1f, alpha);
            e.poly.Begin(Size);
            PolyBuilder builder = new PolyBuilder { poly = e.poly };
            pendingPolys.Add(e.poly);
            return builder;
        }

        private readonly List<TrailerPoly> pendingPolys = new List<TrailerPoly>();

        public void FlushPolys()
        {
            foreach (TrailerPoly p in pendingPolys)
                p.End();
            pendingPolys.Clear();
        }

        // ---------------- textures ----------------

        public void Texture(string id, Texture texture, Vector2 center, Vector2 size, float degrees = 0f,
            Color? tint = null, Rect? uv = null, float scale = 1f)
        {
            Element e = Get(id, go =>
            {
                RawImage r = go.AddComponent<RawImage>();
                r.raycastTarget = false;
                return new Element { raw = r };
            });
            e.raw.texture = texture;
            e.raw.color = tint ?? Color.white;
            e.raw.uvRect = uv ?? new Rect(0f, 0f, 1f, 1f);
            Place(e.rect, center, size, degrees, scale);
        }

        // ---------------- text ----------------

        public struct TextStyle
        {
            public string font;          // HiKR, RedSpirit, Callifont
            public float size;
            public Color color;
            public float outline;         // 0..0.5 (SDF units)
            public Color outlineColor;
            public float shadow;          // underlay offset (SDF units), 0 = none
            public Color shadowColor;
            public float spacing;
            public bool italic;
            public TextAlignmentOptions align;
        }

        public static TextStyle Style(string font, float size, Color color) => new TextStyle
        {
            font = font, size = size, color = color, outlineColor = Color.black, shadowColor = new Color(0f, 0f, 0f, 0.8f),
            align = TextAlignmentOptions.Center
        };

        public void Text(string id, string value, TextStyle style, Vector2 center, float degrees = 0f,
            float alpha = 1f, float scale = 1f, Vector2? box = null)
        {
            Element e = Get(id, go =>
            {
                TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
                t.raycastTarget = false;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.overflowMode = TextOverflowModes.Overflow;
                return new Element { text = t };
            });
            TMP_FontAsset font = Font(style.font);
            e.text.font = font;
            e.text.fontSharedMaterial = TextMaterial(font, style);
            e.text.text = value;
            e.text.fontSize = style.size;
            e.text.characterSpacing = style.spacing;
            e.text.fontStyle = style.italic ? FontStyles.Italic : FontStyles.Normal;
            e.text.alignment = style.align;
            Color c = style.color;
            c.a *= alpha;
            e.text.color = c;
            Place(e.rect, center, box ?? new Vector2(1800f, style.size * 1.6f), degrees, scale);
        }

        private TMP_FontAsset Font(string key)
        {
            if (fonts.TryGetValue(key, out TMP_FontAsset font))
                return font;
            string path = key == "RedSpirit" ? "Fonts/GFCRedSpirit-Bold SDF" :
                key == "Callifont" ? "Fonts/CallifontSharpie-Bold SDF" : "Fonts/HiKR-ExtraBold SDF";
            font = Resources.Load<TMP_FontAsset>(path);
            fonts[key] = font;
            return font;
        }

        private Material TextMaterial(TMP_FontAsset font, TextStyle s)
        {
            string key = $"{font.name}|{s.outline:F3}|{s.outlineColor}|{s.shadow:F2}|{s.shadowColor}";
            if (textMaterials.TryGetValue(key, out Material material))
                return material;
            material = new Material(font.material) { name = "Trailer " + key };
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, s.outline);
            material.SetColor(ShaderUtilities.ID_OutlineColor, s.outlineColor);
            if (s.shadow > 0f)
            {
                material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                material.SetColor(ShaderUtilities.ID_UnderlayColor, s.shadowColor);
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, s.shadow);
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -s.shadow);
                material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.1f);
            }
            textMaterials[key] = material;
            return material;
        }

        public void Dispose()
        {
            foreach (Material m in textMaterials.Values)
                Object.DestroyImmediate(m);
            EditorSceneManager.ClosePreviewScene(scene);
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(readback);
        }
    }

    // Geometry in canvas pixels (y down). Angles counter-clockwise on screen.
    public static class Shapes
    {
        public static Vector2 Rotate(Vector2 v, float degrees)
        {
            // y is down on the canvas: a counter-clockwise turn on screen is clockwise in these axes.
            float r = -degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        public static Vector2[] Rect(Vector2 center, Vector2 size, float degrees)
        {
            Vector2 h = size * 0.5f;
            return new[]
            {
                center + Rotate(new Vector2(-h.x, -h.y), degrees), center + Rotate(new Vector2(h.x, -h.y), degrees),
                center + Rotate(new Vector2(h.x, h.y), degrees), center + Rotate(new Vector2(-h.x, h.y), degrees)
            };
        }

        public static Vector2[] Quad(float x0, float y0, float x1, float y1) =>
            new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) };

        // A band of the given width along the segment a→b.
        public static Vector2[] Band(Vector2 a, Vector2 b, float width)
        {
            Vector2 n = new Vector2(-(b - a).y, (b - a).x).normalized * (width * 0.5f);
            return new[] { a + n, b + n, b - n, a - n };
        }

        // A blade: pointed at both ends, widest in the middle.
        public static Vector2[] Blade(Vector2 a, Vector2 b, float width)
        {
            Vector2 n = new Vector2(-(b - a).y, (b - a).x).normalized * (width * 0.5f);
            Vector2 m = (a + b) * 0.5f;
            return new[] { a, Vector2.Lerp(a, m, 0.6f) + n, b, Vector2.Lerp(a, m, 0.6f) - n };
        }

        public static float EaseOutCubic(float t) { t = Mathf.Clamp01(t); return 1f - Mathf.Pow(1f - t, 3f); }
        public static float EaseOutQuart(float t) { t = Mathf.Clamp01(t); return 1f - Mathf.Pow(1f - t, 4f); }
        public static float EaseInCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        public static float EaseInOut(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        public static float EaseOutBack(float t, float s = 1.7f) { t = Mathf.Clamp01(t) - 1f; return 1f + t * t * ((s + 1f) * t + s); }
        public static float Inv(float a, float b, float v) => Mathf.Clamp01((v - a) / (b - a));
    }
}
