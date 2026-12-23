using UnityEngine;

namespace GKEnergyDrain
{
    /// <summary>A crescent moon with two sleepy Zs, drawn in code as pixel art (no image files to ship).</summary>
    public static class MoonArt
    {
        // h highlight, m moon, s shade, z big and small Z, . empty
        static readonly string[] Map =
        {
            "...........zzzzz",
            "....hhh.......z.",
            "...hmm.......z..",
            "..hmm.......z...",
            ".hmm.......zzzzz",
            ".hmm............",
            "hmmm............",
            "hmmm....zzzz....",
            "hmmm......z.....",
            "hmmmm....z......",
            "hmmmm...zzzz....",
            ".mmmmm..........",
            ".mmmmmm......s..",
            "..mmmmmmmmmms...",
            "...mmmmmmmms....",
            "....ssmmmss.....",
            "......sss.......",
        };
        public static readonly int W = Map[0].Length + 2, H = Map.Length + 2;
        static Texture2D _tex;

        static Color32 C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        public static Texture2D Get()
        {
            if (_tex != null) return _tex;
            var px = new Color32[W * H];
            bool Solid(int x, int y) => y >= 1 && y <= Map.Length && x >= 1 && x <= Map[0].Length && Map[y - 1][x - 1] != '.';
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var c = new Color32(0, 0, 0, 0);
                    if (Solid(x, y))
                        switch (Map[y - 1][x - 1])
                        {
                            case 'h': c = C("FFF3C4"); break;
                            case 's': c = C("B98A3E"); break;
                            case 'z': c = C("7EC0FF"); break;
                            default: c = C("F0CC74"); break;
                        }
                    else if (Solid(x - 1, y) || Solid(x + 1, y) || Solid(x, y - 1) || Solid(x, y + 1)) c = C("1B1410");
                    px[(H - 1 - y) * W + x] = c;
                }
            _tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            _tex.SetPixels32(px);
            _tex.Apply();
            return _tex;
        }
    }
}
