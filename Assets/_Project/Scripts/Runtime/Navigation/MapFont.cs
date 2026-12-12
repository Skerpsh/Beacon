using System.Collections.Generic;
using UnityEngine;

namespace Beacon.Navigation
{
    /// <summary>
    /// Tiny 5x7 stencil font for lettering drawn straight into map pixels (labels, grid, bearing numbers).
    /// Unknown characters render as blanks.
    /// </summary>
    public static class MapFont
    {
        public const int GlyphWidth = 5;
        /// <summary>Cap height in rows; accents on Å, Ä and Ö stand up to three rows above it.</summary>
        public const int GlyphHeight = 7;
        public const int AccentHeight = 3;

        static readonly Dictionary<char, string[]> Glyphs = new()
        {
            ['A'] = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['B'] = new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." },
            ['C'] = new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." },
            ['D'] = new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." },
            ['E'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
            ['F'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." },
            ['G'] = new[] { ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####" },
            ['H'] = new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['I'] = new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." },
            ['J'] = new[] { "..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##.." },
            ['K'] = new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
            ['L'] = new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
            ['M'] = new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" },
            ['N'] = new[] { "#...#", "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#" },
            ['O'] = new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['P'] = new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." },
            ['Q'] = new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" },
            ['R'] = new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
            ['S'] = new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." },
            ['T'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
            ['U'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['V'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." },
            ['W'] = new[] { "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "#.#.#", ".#.#." },
            ['X'] = new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" },
            ['Y'] = new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." },
            ['Z'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" },
            ['0'] = new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." },
            ['1'] = new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
            ['2'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" },
            ['3'] = new[] { "####.", "....#", "....#", ".###.", "....#", "....#", "####." },
            ['4'] = new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
            ['5'] = new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
            ['6'] = new[] { "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###." },
            ['7'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
            ['8'] = new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
            ['9'] = new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." },
            ['-'] = new[] { ".....", ".....", ".....", "#####", ".....", ".....", "....." },
            ['?'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." },
            ['.'] = new[] { ".....", ".....", ".....", ".....", ".....", ".##..", ".##.." },
            // Swedish capitals keep full height; the ring and dots sit above the line, like accents in print.
            ['Å'] = new[] { "..#..", ".#.#.", "..#..", ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['Ä'] = new[] { ".#.#.", ".....", ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['Ö'] = new[] { ".#.#.", ".....", ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
        };

        public static bool Supports(char c) => c == ' ' || Glyphs.ContainsKey(char.ToUpperInvariant(c));

        public static int Width(string text, int scale) => text.Length == 0 ? 0 : (text.Length * (GlyphWidth + 1) - 1) * scale;

        /// <summary>Draws text with its baseline-left corner at (x, y). Pixel rows run bottom-up, as in Texture2D.</summary>
        public static void Draw(Color32[] pixels, int width, int height, int x, int y, string text, int scale, Color32 color)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (!Glyphs.TryGetValue(char.ToUpperInvariant(text[i]), out var rows)) continue;
                int left = x + i * (GlyphWidth + 1) * scale;
                for (int row = 0; row < rows.Length; row++)
                for (int column = 0; column < GlyphWidth; column++)
                {
                    if (rows[row][column] != '#') continue;
                    int px = left + column * scale, py = y + (rows.Length - 1 - row) * scale;
                    for (int sy = 0; sy < scale; sy++)
                    for (int sx = 0; sx < scale; sx++)
                        Plot(pixels, width, height, px + sx, py + sy, color);
                }
            }
        }

        /// <summary>Draws text with its capitals centered on (x, y).</summary>
        public static void DrawCentered(Color32[] pixels, int width, int height, int x, int y, string text, int scale, Color32 color) =>
            Draw(pixels, width, height, x - Width(text, scale) / 2, y - GlyphHeight * scale / 2, text, scale, color);

        static void Plot(Color32[] pixels, int width, int height, int x, int y, Color32 color)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return;
            pixels[y * width + x] = color;
        }
    }
}
