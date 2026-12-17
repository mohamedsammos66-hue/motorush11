// =============================================================================
// TextureFactory.cs
// Makes every texture in the game with code (no image files needed):
//   asphalt road, grass, red/white curbs, hazard stripes, checkered flag,
//   soft particle dot, the Dr. Hataba banners (with a 5x7 pixel font)
//   and the mini-map.
// Textures use bilinear filtering + mipmaps + anisotropic filtering.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace MotoRush.Visuals
{
    public static class TextureFactory
    {
        private static Texture2D NewTexture(int w, int h, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.wrapMode = wrap;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 8;
            return t;
        }

        private static float Noise(float x, float y, float scale) => Mathf.PerlinNoise(x * scale, y * scale);

        // ------------------------------------------------------------- asphalt
        /// <summary>Road texture: U goes across the road (0 = left edge), V goes along it.</summary>
        public static Texture2D Asphalt()
        {
            const int w = 256, h = 512;
            var t = NewTexture(w, h);
            t.wrapModeU = TextureWrapMode.Clamp;
            var px = new Color[w * h];
            var rng = new System.Random(1);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h;
                float n = 0.22f + 0.06f * Noise(x, y, 0.05f) + 0.05f * (float)rng.NextDouble();
                Color c = new Color(n, n, n * 1.05f);
                bool edgeLine = (u > 0.035f && u < 0.06f) || (u > 0.94f && u < 0.965f);
                bool centreDash = Mathf.Abs(u - 0.5f) < 0.012f && v < 0.5f;
                if (edgeLine || centreDash) c = Color.Lerp(c, new Color(0.95f, 0.95f, 0.9f), 0.9f);
                px[y * w + x] = c;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        // --------------------------------------------------------------- grass
        public static Texture2D Grass()
        {
            const int s = 256;
            var t = NewTexture(s, s);
            var px = new Color[s * s];
            var rng = new System.Random(2);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float n = Noise(x, y, 0.04f) * 0.5f + Noise(x, y, 0.15f) * 0.3f + (float)rng.NextDouble() * 0.2f;
                px[y * s + x] = Color.Lerp(new Color(0.16f, 0.36f, 0.12f), new Color(0.32f, 0.55f, 0.2f), n);
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        // ------------------------------------------------------------- stripes
        /// <summary>Stripes along V (used for curbs, walls and hazards).</summary>
        public static Texture2D Stripes(Color a, Color b, int count = 2, bool diagonal = false)
        {
            const int s = 128;
            var t = NewTexture(s, s);
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float k = diagonal ? (x + y) / (float)s : y / (float)s;
                bool first = Mathf.FloorToInt(k * count) % 2 == 0;
                px[y * s + x] = first ? a : b;
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        public static Texture2D Checker(int cells = 8)
        {
            const int s = 128;
            var t = NewTexture(s, s);
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                bool white = ((x * cells / s) + (y * cells / s)) % 2 == 0;
                px[y * s + x] = white ? Color.white : new Color(0.05f, 0.05f, 0.05f);
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Soft round dot used by the smoke particles.</summary>
        public static Texture2D SoftDot()
        {
            const int s = 64;
            var t = NewTexture(s, s, TextureWrapMode.Clamp);
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x + 0.5f) / s * 2f - 1f, dy = (y + 0.5f) / s * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                px[y * s + x] = new Color(1f, 1f, 1f, a * a);
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        // ------------------------------------------------------------- banners
        // 5x7 pixel font. '#' = filled pixel. '*' is drawn as a heart.
        private static Dictionary<char, string[]> font;

        private static void BuildFont()
        {
            font = new Dictionary<char, string[]>
            {
                {'A', new[]{".###.","#...#","#...#","#####","#...#","#...#","#...#"}},
                {'B', new[]{"####.","#...#","#...#","####.","#...#","#...#","####."}},
                {'C', new[]{".###.","#...#","#....","#....","#....","#...#",".###."}},
                {'D', new[]{"####.","#...#","#...#","#...#","#...#","#...#","####."}},
                {'E', new[]{"#####","#....","#....","####.","#....","#....","#####"}},
                {'F', new[]{"#####","#....","#....","####.","#....","#....","#...."}},
                {'G', new[]{".###.","#...#","#....","#.###","#...#","#...#",".###."}},
                {'H', new[]{"#...#","#...#","#...#","#####","#...#","#...#","#...#"}},
                {'I', new[]{"#####","..#..","..#..","..#..","..#..","..#..","#####"}},
                {'J', new[]{"..###","...#.","...#.","...#.","#..#.","#..#.",".##.."}},
                {'K', new[]{"#...#","#..#.","#.#..","##...","#.#..","#..#.","#...#"}},
                {'L', new[]{"#....","#....","#....","#....","#....","#....","#####"}},
                {'M', new[]{"#...#","##.##","#.#.#","#.#.#","#...#","#...#","#...#"}},
                {'N', new[]{"#...#","##..#","#.#.#","#..##","#...#","#...#","#...#"}},
                {'O', new[]{".###.","#...#","#...#","#...#","#...#","#...#",".###."}},
                {'P', new[]{"####.","#...#","#...#","####.","#....","#....","#...."}},
                {'Q', new[]{".###.","#...#","#...#","#...#","#.#.#","#..#.",".##.#"}},
                {'R', new[]{"####.","#...#","#...#","####.","#.#..","#..#.","#...#"}},
                {'S', new[]{".####","#....","#....",".###.","....#","....#","####."}},
                {'T', new[]{"#####","..#..","..#..","..#..","..#..","..#..","..#.."}},
                {'U', new[]{"#...#","#...#","#...#","#...#","#...#","#...#",".###."}},
                {'V', new[]{"#...#","#...#","#...#","#...#","#...#",".#.#.","..#.."}},
                {'W', new[]{"#...#","#...#","#...#","#.#.#","#.#.#","##.##","#...#"}},
                {'X', new[]{"#...#","#...#",".#.#.","..#..",".#.#.","#...#","#...#"}},
                {'Y', new[]{"#...#","#...#",".#.#.","..#..","..#..","..#..","..#.."}},
                {'Z', new[]{"#####","....#","...#.","..#..",".#...","#....","#####"}},
                {'0', new[]{".###.","#...#","#..##","#.#.#","##..#","#...#",".###."}},
                {'1', new[]{"..#..",".##..","..#..","..#..","..#..","..#..",".###."}},
                {'2', new[]{".###.","#...#","....#","...#.","..#..",".#...","#####"}},
                {'3', new[]{"#####","...#.","..#..","...#.","....#","#...#",".###."}},
                {'4', new[]{"...#.","..##.",".#.#.","#..#.","#####","...#.","...#."}},
                {'5', new[]{"#####","#....","####.","....#","....#","#...#",".###."}},
                {'6', new[]{"..##.",".#...","#....","####.","#...#","#...#",".###."}},
                {'7', new[]{"#####","....#","...#.","..#..",".#...",".#...",".#..."}},
                {'8', new[]{".###.","#...#","#...#",".###.","#...#","#...#",".###."}},
                {'9', new[]{".###.","#...#","#...#",".####","....#","...#.",".##.."}},
                {'.', new[]{".....",".....",".....",".....",".....",".##..",".##.."}},
                {'-', new[]{".....",".....",".....","#####",".....",".....","....."}},
                {'!', new[]{"..#..","..#..","..#..","..#..","..#..",".....","..#.."}},
                {'\'',new[]{"..#..","..#..",".#...",".....",".....",".....","....."}},
                {'*', new[]{".....",".#.#.","#####","#####",".###.","..#..","....."}},
                {' ', new[]{".....",".....",".....",".....",".....",".....","....."}},
            };
        }

        /// <summary>
        /// Draws a banner with text using the pixel font.
        /// Letters marked '*' (hearts) are drawn in the heart colour.
        /// </summary>
        public static Texture2D Banner(string text, Color background, Color textColor, Color border)
        {
            if (font == null) BuildFont();
            text = text.ToUpperInvariant();
            const int w = 1024, h = 256, borderPx = 14, margin = 44;
            var t = NewTexture(w, h, TextureWrapMode.Clamp);
            var px = new Color[w * h];

            // Background: vertical gradient + border.
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bool isBorder = x < borderPx || y < borderPx || x >= w - borderPx || y >= h - borderPx;
                float g = 0.75f + 0.25f * (y / (float)h);
                px[y * w + x] = isBorder ? border : background * g;
            }

            // Text size: as big as fits.
            int cols = text.Length * 6 - 1;
            int scale = Mathf.Max(1, Mathf.Min((w - 2 * margin) / cols, (h - 2 * margin) / 7));
            int startX = (w - cols * scale) / 2;
            int topY = (h + 7 * scale) / 2; // texture y = 0 is the bottom row
            Color heart = new Color(1f, 0.25f, 0.35f);
            Color shadow = new Color(0f, 0f, 0f, 1f) * 0.6f;

            for (int c = 0; c < text.Length; c++)
            {
                if (!font.TryGetValue(text[c], out var glyph)) glyph = font[' '];
                Color col = text[c] == '*' ? heart : textColor;
                for (int row = 0; row < 7; row++)
                for (int gx = 0; gx < 5; gx++)
                {
                    if (glyph[row][gx] != '#') continue;
                    int x0 = startX + (c * 6 + gx) * scale;
                    int y0 = topY - (row + 1) * scale;
                    // drop shadow, then the letter pixel block
                    FillRect(px, w, h, x0 + scale / 4, y0 - scale / 4, scale, scale, shadow, true);
                    FillRect(px, w, h, x0, y0, scale, scale, col, false);
                }
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        private static void FillRect(Color[] px, int w, int h, int x0, int y0, int rw, int rh, Color c, bool blend)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y0 + rh); y++)
            for (int x = Mathf.Max(0, x0); x < Mathf.Min(w, x0 + rw); x++)
                px[y * w + x] = blend ? Color.Lerp(px[y * w + x], Color.black, 0.6f) : c;
        }

        // ------------------------------------------------------------ mini-map
        /// <summary>Top-down picture of the track. 'worldRect' tells how to map world XZ to the map.</summary>
        public static Texture2D Minimap(List<Vector3> points, int size, out Rect worldRect)
        {
            Vector3 min = points[0], max = points[0];
            foreach (var p in points) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
            float extent = Mathf.Max(max.x - min.x, max.z - min.z) * 1.12f;
            Vector2 centre = new Vector2((min.x + max.x) * 0.5f, (min.z + max.z) * 0.5f);
            worldRect = new Rect(centre.x - extent / 2f, centre.y - extent / 2f, extent, extent);

            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0f, 0f, 0f, 0.45f);

            for (int i = 0; i < points.Count; i++)
            {
                Vector3 a = points[i], b = points[(i + 1) % points.Count];
                for (int s = 0; s <= 4; s++)
                {
                    Vector3 p = Vector3.Lerp(a, b, s / 4f);
                    int cx = Mathf.RoundToInt((p.x - worldRect.x) / extent * (size - 1));
                    int cy = Mathf.RoundToInt((p.z - worldRect.y) / extent * (size - 1));
                    for (int oy = -2; oy <= 2; oy++)
                    for (int ox = -2; ox <= 2; ox++)
                    {
                        int x = cx + ox, y = cy + oy;
                        if (x < 0 || y < 0 || x >= size || y >= size) continue;
                        px[y * size + x] = i < 3 ? Color.white : new Color(0.85f, 0.85f, 0.85f, 1f);
                    }
                }
            }
            t.SetPixels(px);
            t.Apply(false);
            return t;
        }
    }
}
