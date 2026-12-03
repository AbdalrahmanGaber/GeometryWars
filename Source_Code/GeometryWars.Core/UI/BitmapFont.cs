using System;
using System.Collections.Generic;
using GeometryWars.GraphicsEngine;

namespace GeometryWars.UI
{
    /// <summary>Built-in 5x7 pixel font (no system fonts needed, so the whole UI renders into the PixelRenderer).</summary>
    public static class BitmapFont
    {
        static readonly Dictionary<char, string[]> G = new Dictionary<char, string[]>();
        static void D(char c, string rows) { G[c] = rows.Split('/'); }
        static BitmapFont()
        {
            D('A', ".###./#...#/#...#/#####/#...#/#...#/#...#"); D('B', "####./#...#/#...#/####./#...#/#...#/####.");
            D('C', ".####/#..../#..../#..../#..../#..../.####"); D('D', "####./#...#/#...#/#...#/#...#/#...#/####.");
            D('E', "#####/#..../#..../####./#..../#..../#####"); D('F', "#####/#..../#..../####./#..../#..../#....");
            D('G', ".####/#..../#..../#.###/#...#/#...#/.###."); D('H', "#...#/#...#/#...#/#####/#...#/#...#/#...#");
            D('I', "#####/..#../..#../..#../..#../..#../#####"); D('J', "..###/...#./...#./...#./...#./#..#./.##..");
            D('K', "#...#/#..#./#.#../##.../#.#../#..#./#...#"); D('L', "#..../#..../#..../#..../#..../#..../#####");
            D('M', "#...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#"); D('N', "#...#/##..#/#.#.#/#..##/#...#/#...#/#...#");
            D('O', ".###./#...#/#...#/#...#/#...#/#...#/.###."); D('P', "####./#...#/#...#/####./#..../#..../#....");
            D('Q', ".###./#...#/#...#/#...#/#.#.#/#..#./.##.#"); D('R', "####./#...#/#...#/####./#.#../#..#./#...#");
            D('S', ".####/#..../#..../.###./....#/....#/####."); D('T', "#####/..#../..#../..#../..#../..#../..#..");
            D('U', "#...#/#...#/#...#/#...#/#...#/#...#/.###."); D('V', "#...#/#...#/#...#/#...#/#...#/.#.#./..#..");
            D('W', "#...#/#...#/#...#/#.#.#/#.#.#/##.##/#...#"); D('X', "#...#/#...#/.#.#./..#../.#.#./#...#/#...#");
            D('Y', "#...#/#...#/.#.#./..#../..#../..#../..#.."); D('Z', "#####/....#/...#./..#../.#.../#..../#####");
            D('0', ".###./#...#/#..##/#.#.#/##..#/#...#/.###."); D('1', "..#../.##../..#../..#../..#../..#../.###.");
            D('2', ".###./#...#/....#/...#./..#../.#.../#####"); D('3', "####./....#/....#/.###./....#/....#/####.");
            D('4', "...#./..##./.#.#./#..#./#####/...#./...#."); D('5', "#####/#..../####./....#/....#/#...#/.###.");
            D('6', ".###./#..../#..../####./#...#/#...#/.###."); D('7', "#####/....#/...#./..#../.#.../.#.../.#...");
            D('8', ".###./#...#/#...#/.###./#...#/#...#/.###."); D('9', ".###./#...#/#...#/.####/....#/....#/.###.");
            D(' ', "...../...../...../...../...../...../....."); D('.', "...../...../...../...../...../.##../.##..");
            D(',', "...../...../...../...../.##../..#../.#..."); D(':', "...../.##../.##../...../.##../.##../.....");
            D(';', "...../.##../.##../...../.##../..#../.#..."); D('!', "..#../..#../..#../..#../..#../...../..#..");
            D('?', ".###./#...#/....#/...#./..#../...../..#.."); D('-', "...../...../...../#####/...../...../.....");
            D('+', "...../..#../..#../#####/..#../..#../....."); D('/', "....#/....#/...#./..#../.#.../#..../#....");
            D('(', "...#./..#../.#.../.#.../.#.../..#../...#."); D(')', ".#.../..#../...#./...#./...#./..#../.#...");
            D('[', ".###./.#.../.#.../.#.../.#.../.#.../.###."); D(']', ".###./...#./...#./...#./...#./...#./.###.");
            D('%', "##..#/##..#/...#./..#../.#.../#..##/#..##"); D('\'', "..#../..#../.#.../...../...../...../.....");
            D('"', ".#.#./.#.#./...../...../...../...../....."); D('=', "...../...../#####/...../#####/...../.....");
            D('<', "...#./..#../.#.../#..../.#.../..#../...#."); D('>', ".#.../..#../...#./....#/...#./..#../.#...");
            D('_', "...../...../...../...../...../...../#####"); D('*', "...../#.#.#/.###./#####/.###./#.#.#/.....");
            D('#', ".#.#./.#.#./#####/.#.#./#####/.#.#./.#.#."); D('x', "...../...../#...#/.#.#./..#../.#.#./#...#");
            D('|', "..#../..#../..#../..#../..#../..#../..#.."); D('^', "..#../.#.#./#...#/...../...../...../.....");
            D('&', ".##../#..#./#.#../.#.../#.#.#/#..#./.##.#"); D('@', ".###./#...#/#.###/#.#.#/#.###/#..../.####");
            D('~', "...../...../.#..#/#.##./...../...../.....");
            D('\u039B', "..#../..#../.#.#./.#.#./#...#/#...#/#...#");   // Greek capital lambda
            D('\u00D8', ".##.#/#..##/#.#.#/#.#.#/#.#.#/##..#/#.##.");   // O with stroke
            L['e'] = ".....,.....,.###.,#...#,#####,#....,.###.".Split(','); L['v'] = ".....,.....,#...#,#...#,#...#,.#.#.,..#..".Split(',');
            L['l'] = ".##..,..#..,..#..,..#..,..#..,..#..,.###.".Split(','); L['o'] = ".....,.....,.###.,#...#,#...#,#...#,.###.".Split(',');
            L['p'] = ".....,.....,####.,#...#,####.,#....,#....".Split(','); L['d'] = "....#,....#,.####,#...#,#...#,#...#,.####".Split(',');
            L['b'] = "#....,#....,####.,#...#,#...#,#...#,####.".Split(','); L['y'] = ".....,.....,#...#,#...#,.####,....#,.###.".Split(',');
        }
        static readonly Dictionary<char, string[]> L = new Dictionary<char, string[]>();
        [ThreadStatic] static bool mixed;
        /// <summary>Draws text keeping lower-case letters (only the glyphs needed for credits exist; others fall back to upper case).</summary>
        public static void DrawMixed(PixelRenderer r, string s, int x, int y, int scale, uint color, int spacing = 1)
        { mixed = true; try { Draw(r, s, x, y, scale, color, spacing); } finally { mixed = false; } }
        public const int GlyphW = 5, GlyphH = 7;

        public static int Measure(string s, int scale, int spacing = 1)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            return s.Length * (GlyphW + spacing) * scale - spacing * scale;
        }

        public static void Draw(PixelRenderer r, string s, int x, int y, int scale, uint color, int spacing = 1)
        {
            if (s == null) return;
            int cx = x;
            foreach (char ch0 in s)
            {
                char ch = char.ToUpperInvariant(ch0);
                if (ch0 == 'x') ch = 'x';
                string[] rows;
                if (mixed && L.TryGetValue(ch0, out rows)) { }
                else if (!G.TryGetValue(ch == 'X' && ch0 == 'x' ? 'x' : ch, out rows)) rows = G['?'];
                for (int j = 0; j < GlyphH; j++)
                    for (int i = 0; i < GlyphW; i++)
                        if (rows[j][i] == '#') r.FillRect(cx + i * scale, y + j * scale, scale, scale, color);
                cx += (GlyphW + spacing) * scale;
            }
        }

        public static void DrawCentered(PixelRenderer r, string s, int cx, int y, int scale, uint color, int spacing = 1)
        {
            Draw(r, s, cx - Measure(s, scale, spacing) / 2, y, scale, color, spacing);
        }
        public static void DrawRight(PixelRenderer r, string s, int rx, int y, int scale, uint color, int spacing = 1)
        {
            Draw(r, s, rx - Measure(s, scale, spacing), y, scale, color, spacing);
        }

        /// <summary>Text with a soft neon glow (additive offsets) behind it.</summary>
        public static void DrawGlow(PixelRenderer r, string s, int x, int y, int scale, uint color, int spacing = 1)
        {
            bool add = r.Additive; r.Additive = true;
            uint g = Colors.WithAlpha(color, 0.16);
            Draw(r, s, x - 1, y, scale, g, spacing); Draw(r, s, x + 1, y, scale, g, spacing);
            Draw(r, s, x, y - 1, scale, g, spacing); Draw(r, s, x, y + 1, scale, g, spacing);
            r.Additive = add;
            Draw(r, s, x, y, scale, color, spacing);
        }
        public static void DrawGlowCentered(PixelRenderer r, string s, int cx, int y, int scale, uint color, int spacing = 1)
        {
            DrawGlow(r, s, cx - Measure(s, scale, spacing) / 2, y, scale, color, spacing);
        }
    }
}
