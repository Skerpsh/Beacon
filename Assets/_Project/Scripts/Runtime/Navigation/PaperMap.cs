using System.Collections.Generic;
using UnityEngine;

namespace Beacon.Navigation
{
    /// <summary>
    /// The district survey map as a sheet of paper you can write on. Pencil marks are kept as a list
    /// (so they can be undone and, later, saved) and rasterized over the printed base map.
    /// Map space: UV 0..1, x east, y north.
    /// </summary>
    public sealed class PaperMap : MonoBehaviour
    {
        enum MarkKind { Stroke, Cross, Label }

        sealed class Mark
        {
            public MarkKind Kind;
            public readonly List<Vector2> Points = new();
            public string Text;
        }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        [SerializeField] Texture2D printedMap;
        [Tooltip("World XZ point at the center of the sheet.")]
        [SerializeField] Vector2 worldCenter;
        [Tooltip("World meters covered by the sheet edge to edge.")]
        [SerializeField] float worldSize = 900f;
        [SerializeField] Renderer[] sheets;
        [SerializeField] Color32 pencil = new(48, 42, 40, 255);
        [SerializeField] int pencilRadius = 1;

        readonly List<Mark> marks = new();
        Texture2D canvas;
        Color32[] basePixels;
        Color32[] pixels;
        MaterialPropertyBlock block;
        bool dirty;
        float nextUpload;

        public int Width => canvas.width;
        public int Height => canvas.height;

        void Awake()
        {
            basePixels = printedMap.GetPixels32();
            pixels = (Color32[])basePixels.Clone();
            // Mipmapped: at arm's length the sheet shows fewer pixels than it has, and thin print would break up.
            canvas = new Texture2D(printedMap.width, printedMap.height, TextureFormat.RGBA32, true)
            {
                name = "PaperMapCanvas",
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                wrapMode = TextureWrapMode.Clamp,
            };
            canvas.SetPixels32(pixels);
            canvas.Apply(true);

            block = new MaterialPropertyBlock();
            SetBrightness(LitBrightness);
        }

        void OnDestroy() => Destroy(canvas);

        public Vector2 WorldToMap(Vector3 world) =>
            new((world.x - worldCenter.x) / worldSize + 0.5f, (world.z - worldCenter.y) / worldSize + 0.5f);

        /// <summary>Map units per world meter.</summary>
        public float Scale => 1f / worldSize;

        /// <summary>Tint of a well-lit sheet; unlit paper at 1.0 blooms to white after exposure.</summary>
        public const float LitBrightness = 0.55f;

        /// <summary>Tint for reading in the dark.</summary>
        public void SetBrightness(float brightness)
        {
            var tint = new Color(brightness, brightness, brightness, 1f);
            foreach (var sheet in sheets)
            {
                sheet.GetPropertyBlock(block);
                block.SetTexture(BaseMapId, canvas);
                block.SetColor(BaseColorId, tint);
                sheet.SetPropertyBlock(block);
            }
        }

        public void BeginStroke(Vector2 point)
        {
            var mark = new Mark { Kind = MarkKind.Stroke };
            mark.Points.Add(point);
            marks.Add(mark);
            DrawDot(point);
        }

        public void ExtendStroke(Vector2 point)
        {
            if (marks.Count == 0 || marks[^1].Kind != MarkKind.Stroke) { BeginStroke(point); return; }
            var points = marks[^1].Points;
            var last = points[^1];
            if ((point - last).sqrMagnitude < 1e-6f) return;
            points.Add(point);
            DrawSegment(last, point);
        }

        public void Line(Vector2 from, Vector2 to)
        {
            BeginStroke(from);
            ExtendStroke(to);
        }

        public void Cross(Vector2 point)
        {
            var mark = new Mark { Kind = MarkKind.Cross };
            mark.Points.Add(point);
            marks.Add(mark);
            Rasterize(mark);
        }

        public void Label(Vector2 point, string text)
        {
            var mark = new Mark { Kind = MarkKind.Label, Text = text };
            mark.Points.Add(point);
            marks.Add(mark);
            Rasterize(mark);
        }

        /// <summary>Removes the newest mark. Labels are undone together with the stroke drawn just before them.</summary>
        public void Undo()
        {
            if (marks.Count == 0) return;
            bool label = marks[^1].Kind == MarkKind.Label;
            marks.RemoveAt(marks.Count - 1);
            if (label && marks.Count > 0) marks.RemoveAt(marks.Count - 1);
            Redraw();
        }

        /// <summary>A pencil mark as the save file keeps it.</summary>
        [System.Serializable]
        public struct SavedMark
        {
            public int kind;
            public Vector2[] points;
            public string text;
        }

        public SavedMark[] SaveMarks() =>
            marks.ConvertAll(mark => new SavedMark { kind = (int)mark.Kind, points = mark.Points.ToArray(), text = mark.Text }).ToArray();

        public void LoadMarks(SavedMark[] saved)
        {
            marks.Clear();
            foreach (var entry in saved)
            {
                if (entry.points == null || entry.points.Length == 0 || !System.Enum.IsDefined(typeof(MarkKind), entry.kind)) continue;
                var mark = new Mark { Kind = (MarkKind)entry.kind, Text = entry.text ?? string.Empty };
                mark.Points.AddRange(entry.points);
                marks.Add(mark);
            }
            Redraw();
        }

        void Redraw()
        {
            System.Array.Copy(basePixels, pixels, pixels.Length);
            foreach (var mark in marks) Rasterize(mark);
            dirty = true;
        }

        void LateUpdate()
        {
            // Uploading a 1024px texture every frame while sketching is wasteful; 20 Hz still feels live.
            if (!dirty || Time.unscaledTime < nextUpload) return;
            canvas.SetPixels32(pixels);
            canvas.Apply(true);
            dirty = false;
            nextUpload = Time.unscaledTime + 0.05f;
        }

        void Rasterize(Mark mark)
        {
            switch (mark.Kind)
            {
                case MarkKind.Stroke:
                    DrawDot(mark.Points[0]);
                    for (int i = 1; i < mark.Points.Count; i++) DrawSegment(mark.Points[i - 1], mark.Points[i]);
                    break;
                case MarkKind.Cross:
                    const float arm = 0.008f;
                    var p = mark.Points[0];
                    DrawSegment(p + new Vector2(-arm, -arm), p + new Vector2(arm, arm));
                    DrawSegment(p + new Vector2(-arm, arm), p + new Vector2(arm, -arm));
                    break;
                case MarkKind.Label:
                    var at = ToPixel(mark.Points[0]);
                    MapFont.DrawCentered(pixels, Width, Height, at.x, at.y, mark.Text, 2, pencil);
                    dirty = true;
                    break;
            }
        }

        Vector2Int ToPixel(Vector2 point) => new(Mathf.RoundToInt(point.x * (Width - 1)), Mathf.RoundToInt(point.y * (Height - 1)));

        void DrawSegment(Vector2 from, Vector2 to)
        {
            var a = ToPixel(from);
            var b = ToPixel(to);
            int steps = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0f : i / (float)steps;
                Brush(Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t)), Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t)));
            }
            dirty = true;
        }

        void DrawDot(Vector2 point)
        {
            var p = ToPixel(point);
            Brush(p.x, p.y);
            dirty = true;
        }

        void Brush(int cx, int cy)
        {
            for (int y = -pencilRadius; y <= pencilRadius; y++)
            for (int x = -pencilRadius; x <= pencilRadius; x++)
            {
                if (x * x + y * y > pencilRadius * pencilRadius) continue;
                int px = cx + x, py = cy + y;
                if (px < 0 || py < 0 || px >= Width || py >= Height) continue;
                pixels[py * Width + px] = pencil;
            }
        }
    }
}
