using System;
using Beacon.Navigation;
using UnityEngine;

namespace Beacon.Player
{
    /// <summary>
    /// A small pixel canvas for the phone's screen and photos. Coordinates run top-down, from the top-left
    /// corner; the pixels are stored bottom-up, as a Texture2D wants them. Colours with alpha blend.
    /// </summary>
    public sealed class PhoneCanvas
    {
        public readonly int Width, Height;
        public readonly Color32[] Pixels;

        public PhoneCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            Pixels = new Color32[width * height];
        }

        public void Clear(Color32 color) => Array.Fill(Pixels, color);

        public void Plot(int x, int y, Color32 color)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            int i = (Height - 1 - y) * Width + x;
            Pixels[i] = color.a == 255 ? color : Color32.Lerp(Pixels[i], new Color32(color.r, color.g, color.b, 255), color.a / 255f);
        }

        public void Rect(int x, int y, int w, int h, Color32 color)
        {
            for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++)
                Plot(i, j, color);
        }

        public void RoundRect(int x, int y, int w, int h, int r, Color32 color)
        {
            for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                int dx = Mathf.Max(r - i, i - (w - 1 - r), 0), dy = Mathf.Max(r - j, j - (h - 1 - r), 0);
                if (dx * dx + dy * dy <= r * r) Plot(x + i, y + j, color);
            }
        }

        public void Disc(int cx, int cy, int r, Color32 color)
        {
            for (int j = -r; j <= r; j++)
            for (int i = -r; i <= r; i++)
                if (i * i + j * j <= r * r + r / 2) Plot(cx + i, cy + j, color);
        }

        public void Ring(int cx, int cy, int r, Color32 color)
        {
            for (int j = -r; j <= r; j++)
            for (int i = -r; i <= r; i++)
            {
                int d = i * i + j * j;
                if (d <= r * r + r && d >= (r - 1) * (r - 1)) Plot(cx + i, cy + j, color);
            }
        }

        public void Line(int x0, int y0, int x1, int y1, Color32 color, int thickness = 1)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), 1);
            for (int s = 0; s <= steps; s++)
            {
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, s / (float)steps)), y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, s / (float)steps));
                if (thickness == 1) Plot(x, y, color);
                else Rect(x - thickness / 2, y - thickness / 2, thickness, thickness, color);
            }
        }

        /// <summary>A vertical gradient across the full width.</summary>
        public void Gradient(int y0, int y1, Color32 top, Color32 bottom)
        {
            for (int y = y0; y < y1; y++)
                Rect(0, y, Width, 1, Color32.Lerp(top, bottom, (y - y0) / (float)Mathf.Max(1, y1 - y0 - 1)));
        }

        public void Text(int x, int y, string text, Color32 color, int scale = 1)
        {
            if (y < 0 || y + MapFont.GlyphHeight * scale > Height) return;
            MapFont.Draw(Pixels, Width, Height, x, Height - y - MapFont.GlyphHeight * scale, text, scale, color);
        }

        public void TextCentered(int cx, int y, string text, Color32 color, int scale = 1) =>
            Text(cx - MapFont.Width(text, scale) / 2, y, text, color, scale);

        public void TextRight(int right, int y, string text, Color32 color, int scale = 1) =>
            Text(right - MapFont.Width(text, scale), y, text, color, scale);

        /// <summary>Draws a bottom-up picture into a rectangle, nearest neighbour; src picks the part of the picture (top-down).</summary>
        public void Blit(Color32[] picture, int pw, int ph, int x, int y, int w, int h, RectInt? src = null, byte alpha = 255)
        {
            var part = src ?? new RectInt(0, 0, pw, ph);
            for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                int sx = part.x + i * part.width / w, sy = part.y + j * part.height / h;
                var c = picture[(ph - 1 - sy) * pw + sx];
                c.a = alpha;
                Plot(x + i, y + j, c);
            }
        }

        public void Heart(int cx, int cy, Color32 color)
        {
            Disc(cx - 2, cy - 1, 2, color);
            Disc(cx + 2, cy - 1, 2, color);
            for (int j = 0; j < 4; j++) Rect(cx - 4 + j, cy + j, 9 - 2 * j, 1, color);
        }
    }
}
