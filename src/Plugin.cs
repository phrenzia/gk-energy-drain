using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace GKEnergyDrain
{
    /// <summary>
    /// A moon slot right of the hotbar (right of the item chest when that mod is installed). One click empties your energy,
    /// and the next sleep lasts until morning.
    /// </summary>
    [BepInPlugin("gkenergydrain.button", "GK Energy Drain", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource Log;
        public static bool BlockGameInput;

        Rect _toolbar, _slot;
        float _nextMeasure, _toastUntil, _flashUntil;
        string _toast;
        int _skip;

        static readonly Color SlotEdge = Hex("17120D"), SlotFill = Hex("2E2924"), SlotRim = Hex("6C6253"), Flash = Hex("3E7FD6");
        static readonly Color Parch2 = Hex("F4EBD6"), Dark = Hex("3A2E22");

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        void Awake()
        {
            Log = Logger;
            new Harmony("gkenergydrain.button").PatchAll();
            Log.LogInfo("GK Energy Drain 0.1.0 loaded.");
        }

        // the chest slot sits right next to the hotbar
        void Start() => _skip = BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("gkitemchest.chest") ? 1 : 0;

        static bool InGame => MainGame.game_started && MainGame.me != null && MainGame.me.player != null && MainGame.me.save != null;

        void Update()
        {
            if (!InGame) { BlockGameInput = false; LongSleep.Armed = false; return; }
            if (!BaseGUI.all_guis_closed) { BlockGameInput = false; return; }
            // energy filled up again while awake (a tonic, for one): the next sleep is a normal one
            if (LongSleep.Armed && MainGame.me.player.energy >= MainGame.me.save.max_energy - 0.5f) LongSleep.Armed = false;
            BlockGameInput = _slot.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y));
        }

        // ---------- the drain ----------

        void Drain()
        {
            var p = MainGame.me.player;
            float had = p.energy;
            if (had < 0.5f && LongSleep.Armed) { Toast("Your energy is already empty. Go to bed."); return; }
            // not through player.energy: that counts as work, adds hidden tiredness and can bring on the Tired debuff
            p.SetParam("energy", 0f);
            LongSleep.Armed = true;
            _flashUntil = Time.unscaledTime + 0.35f;
            if (had >= 0.5f) try { EffectBubblesManager.ShowStackedEnergy(p, -Mathf.Round(had)); } catch { }
            try { Sounds.PlaySound("gui_click"); } catch { }
            Toast("Energy drained. Go to bed to sleep until morning.");
            Log.LogInfo("Drained " + Mathf.Round(had) + " energy.");
        }

        // ---------- the slot ----------

        void OnGUI()
        {
            if (!InGame || !BaseGUI.all_guis_closed) return;
            GUI.depth = -50;
            if (Time.unscaledTime >= _nextMeasure)
            {
                _nextMeasure = Time.unscaledTime + 1f;
                try { _toolbar = Hud.ScreenRectOf(GUIElements.me.hud.toolbar.keyboard.transform); } catch { _toolbar = Rect.zero; }
            }
            if (_toolbar.width < 10) { _slot = Rect.zero; return; }
            float k = Mathf.Max(1, Mathf.Min(Screen.height / 1080, Screen.width / 1280)); // like the game's HUD: same pixel size up to 1440p
            Hud.Slots(_toolbar, k, out float size, out float gap);
            _slot = new Rect(_toolbar.xMax + gap + _skip * (gap + size), _toolbar.y + (_toolbar.height - size) / 2f, size, size);
            DrawSlot(k);
            DrawToast(k);
        }

        void DrawSlot(float k)
        {
            var r = _slot;
            bool ready = !LongSleep.Armed || MainGame.me.player.energy >= 0.5f, hover = r.Contains(Event.current.mousePosition);
            Fill(r, Time.unscaledTime < _flashUntil ? Flash : SlotEdge);
            Fill(Inset(r, 3 * k), hover && ready ? Color.Lerp(SlotFill, SlotRim, 0.35f) : SlotFill);
            Fill(new Rect(r.x + 3 * k, r.y + 3 * k, r.width - 6 * k, 2 * k), SlotRim);

            // whole-pixel scaled so it stays crisp
            var area = Inset(r, 6 * k);
            float scale = Mathf.Max(1f, Mathf.Floor(Mathf.Min(area.width / MoonArt.W, area.height / MoonArt.H)));
            var old = GUI.color;
            GUI.color = ready ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.6f);
            GUI.DrawTexture(new Rect(Mathf.Round(area.center.x - MoonArt.W * scale / 2f), Mathf.Round(area.center.y - MoonArt.H * scale / 2f), MoonArt.W * scale, MoonArt.H * scale), MoonArt.Get());
            GUI.color = old;

            if (hover) Tooltip(new Vector2(r.x, r.y - 30 * k), ready ? "Drain energy · then sleep until morning (" + LongSleep.HoursLeft + " h)" : "Energy drained · go to bed to sleep until morning (" + LongSleep.HoursLeft + " h)", k);

            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) { e.Use(); Drain(); }
        }

        void Toast(string t) { _toast = t; _toastUntil = Time.unscaledTime + 2f; }

        void DrawToast(float k)
        {
            if (_toast == null || Time.unscaledTime >= _toastUntil) return;
            var st = S(Mathf.RoundToInt(14 * k), Parch2, FontStyle.Bold, TextAnchor.MiddleCenter);
            var size = st.CalcSize(new GUIContent(_toast));
            var r = new Rect(Screen.width / 2f - size.x / 2f - 14 * k, _toolbar.y - 150 * k, size.x + 28 * k, 32 * k);
            Fill(r, new Color(0.1f, 0.08f, 0.06f, 0.85f));
            GUI.Label(r, _toast, st);
        }

        // ---------- small IMGUI helpers ----------
        static readonly Dictionary<Color, Texture2D> Tex = new Dictionary<Color, Texture2D>();
        static readonly Dictionary<string, GUIStyle> Styles = new Dictionary<string, GUIStyle>();

        static Rect Inset(Rect r, float d) => new Rect(r.x + d, r.y + d, r.width - 2 * d, r.height - 2 * d);

        static void Fill(Rect r, Color c)
        {
            if (!Tex.TryGetValue(c, out var t) || t == null)
            {
                t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                t.SetPixel(0, 0, c); t.Apply(); Tex[c] = t;
            }
            GUI.DrawTexture(r, t);
        }

        static GUIStyle S(int size, Color c, FontStyle fs, TextAnchor a)
        {
            string key = size + "|" + c + "|" + fs + "|" + a;
            if (Styles.TryGetValue(key, out var st)) return st;
            st = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = fs, alignment = a, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            st.normal.textColor = c;
            Styles[key] = st;
            return st;
        }

        static void Tooltip(Vector2 at, string tip, float k)
        {
            var st = S(Mathf.RoundToInt(12 * k), Parch2, FontStyle.Bold, TextAnchor.MiddleCenter);
            var size = st.CalcSize(new GUIContent(tip));
            var r = new Rect(at.x, at.y, size.x + 16 * k, 24 * k);
            r.x = Mathf.Max(4, Mathf.Min(r.x, Screen.width - r.width - 4));
            Fill(r, SlotEdge);
            Fill(Inset(r, 1), Dark);
            GUI.Label(r, tip, st);
        }
    }

    /// <summary>Clicking the slot doesn't swing a tool or walk the Keeper.</summary>
    [HarmonyPatch]
    static class InputBlock
    {
        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetKeyDown)), HarmonyPrefix]
        static bool KeyDown(GameKey key, ref bool __result)
        {
            if (!Plugin.BlockGameInput || (key != GameKey.LeftClick && key != GameKey.RightClick)) return true;
            __result = false; return false;
        }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetKey)), HarmonyPrefix]
        static bool Key(GameKey key, ref bool __result)
        {
            if (!Plugin.BlockGameInput || (key != GameKey.LeftClick && key != GameKey.RightClick)) return true;
            __result = false; return false;
        }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.AnyClick)), HarmonyPrefix]
        static bool Click(ref bool __result) { if (!Plugin.BlockGameInput) return true; __result = false; return false; }
    }
}
