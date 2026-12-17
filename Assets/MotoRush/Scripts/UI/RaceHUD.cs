// =============================================================================
// RaceHUD.cs
// Everything drawn on top of the 3D view (Unity's immediate-mode GUI):
//   main menu, countdown, lap / position / timer, speedometer, nitro bar,
//   mini-map, pause menu and results screen. Buttons are clicked with the mouse.
// =============================================================================
using MotoRush.Core;
using UnityEngine;

namespace MotoRush.UI
{
    public class RaceHUD : MonoBehaviour
    {
        private GameManager gm;
        private GUIStyle big, medium, small, huge, title, button, centered;
        private float scale;
        private int stylesForHeight;

        private static readonly Color[] RivalColors =
        {
            new Color(0.2f, 0.45f, 1f), new Color(0.2f, 0.85f, 0.35f), new Color(1f, 0.85f, 0.1f),
        };

        public void Init(GameManager manager) => gm = manager;

        private void BuildStyles()
        {
            scale = Screen.height / 1080f;
            stylesForHeight = Screen.height;
            big = Style(46, FontStyle.Bold, TextAnchor.UpperLeft);
            medium = Style(30, FontStyle.Bold, TextAnchor.UpperLeft);
            small = Style(21, FontStyle.Normal, TextAnchor.UpperLeft);
            centered = Style(30, FontStyle.Bold, TextAnchor.MiddleCenter);
            huge = Style(150, FontStyle.Bold, TextAnchor.MiddleCenter);
            title = Style(96, FontStyle.Bold, TextAnchor.MiddleCenter);
            button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(34 * scale), fontStyle = FontStyle.Bold };
        }

        private GUIStyle Style(int size, FontStyle fs, TextAnchor anchor)
        {
            var s = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, Mathf.RoundToInt(size * scale)),
                fontStyle = fs,
                alignment = anchor,
                wordWrap = false,
            };
            s.normal.textColor = Color.white;
            return s;
        }

        /// <summary>Text with a dark shadow so it is readable on any background.</summary>
        private void Text(Rect r, string text, GUIStyle style, Color color)
        {
            Color old = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.75f);
            GUI.Label(new Rect(r.x + 3 * scale, r.y + 3 * scale, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
        }

        private void Box(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private float S(float v) => v * scale;

        private void OnGUI()
        {
            if (gm == null) return;
            if (big == null || stylesForHeight != Screen.height) BuildStyles();

            switch (gm.State)
            {
                case GameState.Menu: DrawMenu(); break;
                case GameState.Countdown:
                    DrawRaceHud();
                    Text(new Rect(0, 0, Screen.width, Screen.height * 0.8f), Mathf.CeilToInt(gm.CountdownLeft).ToString(), huge, new Color(1f, 0.85f, 0.2f));
                    break;
                case GameState.Racing: DrawRaceHud(); break;
                case GameState.Paused: DrawRaceHud(); DrawPause(); break;
                case GameState.Finished: DrawResults(); break;
            }
        }

        // ---------------------------------------------------------- race HUD
        private void DrawRaceHud()
        {
            float w = Screen.width, h = Screen.height;

            // Top-left: lap, position, time left.
            Box(new Rect(S(20), S(20), S(360), S(190)), new Color(0f, 0f, 0f, 0.4f));
            Text(new Rect(S(40), S(30), S(400), S(60)), "LAP  " + gm.CurrentLap + " / " + GameManager.Laps, big, Color.white);
            Text(new Rect(S(40), S(85), S(400), S(60)), "POS  " + gm.Position + " / " + gm.RiderCount, big, new Color(1f, 0.85f, 0.2f));
            Color timeColor = gm.TimeLeft < 15f && Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f ? Color.red : Color.white;
            Text(new Rect(S(40), S(140), S(400), S(60)), "TIME " + GameManager.FormatTime(gm.TimeLeft), big, timeColor);

            // Bottom-right: speedometer + nitro bar.
            float kmh = Mathf.Abs(gm.Player.Speed) * 3.6f;
            Box(new Rect(w - S(340), h - S(190), S(320), S(170)), new Color(0f, 0f, 0f, 0.4f));
            Text(new Rect(w - S(320), h - S(185), S(300), S(100)), Mathf.RoundToInt(kmh).ToString(), Style(80, FontStyle.Bold, TextAnchor.UpperLeft), Color.white);
            Text(new Rect(w - S(140), h - S(150), S(140), S(60)), "km/h", medium, new Color(0.8f, 0.8f, 0.8f));
            Text(new Rect(w - S(320), h - S(90), S(300), S(40)), gm.Player.IsBoosting ? "NITRO!" : "NITRO [SPACE]", small,
                 gm.Player.IsBoosting ? new Color(1f, 0.6f, 0.1f) : Color.white);
            Rect bar = new Rect(w - S(320), h - S(55), S(280), S(22));
            Box(bar, new Color(1f, 1f, 1f, 0.2f));
            Box(new Rect(bar.x, bar.y, bar.width * gm.Player.Nitro, bar.height), new Color(0.2f, 0.85f, 1f, 0.95f));

            DrawMinimap();

            // Bottom-left: controls reminder.
            Text(new Rect(S(20), h - S(45), S(1200), S(40)),
                 "W/S throttle-brake   A/D steer   Mouse look   SPACE nitro   C camera   R respawn   Click horn   ESC pause", small, new Color(1f, 1f, 1f, 0.85f));

            if (gm.Player.IsOffRoad && gm.State == GameState.Racing)
                Text(new Rect(0, h * 0.68f, w, S(50)), "OFF ROAD - SLOW!", centered, new Color(1f, 0.6f, 0.2f));

            // Centre messages.
            if (gm.FlashTimer > 0f)
                Text(new Rect(0, h * 0.18f, w, S(120)), gm.FlashText, Style(84, FontStyle.Bold, TextAnchor.MiddleCenter), new Color(1f, 0.9f, 0.3f));
        }

        private void DrawMinimap()
        {
            var map = gm.World.Minimap;
            if (map == null) return;
            float size = S(240);
            Rect r = new Rect(Screen.width - size - S(20), S(20), size, size);
            GUI.DrawTexture(r, map);

            Rect wr = gm.World.MinimapWorldRect;
            for (int i = 0; i < gm.Rivals.Count; i++)
                Dot(r, wr, gm.Rivals[i].transform.position, RivalColors[i % RivalColors.Length], S(12));
            Dot(r, wr, gm.Player.transform.position, Color.red, S(16));
        }

        private void Dot(Rect map, Rect world, Vector3 pos, Color c, float size)
        {
            float u = (pos.x - world.x) / world.width;
            float v = (pos.z - world.y) / world.height;
            // GUI y goes down, world z goes "up" on the map.
            float x = map.x + u * map.width, y = map.y + (1f - v) * map.height;
            Box(new Rect(x - size / 2f - 1, y - size / 2f - 1, size + 2, size + 2), Color.black);
            Box(new Rect(x - size / 2f, y - size / 2f, size, size), c);
        }

        // ------------------------------------------------------------- menus
        private void Overlay(float alpha) => Box(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, alpha));

        private bool Button(float y, string label)
        {
            float bw = S(420), bh = S(80);
            return GUI.Button(new Rect((Screen.width - bw) / 2f, y, bw, bh), label, button);
        }

        private void DrawMenu()
        {
            float w = Screen.width, h = Screen.height;
            Overlay(0.55f);
            Text(new Rect(0, h * 0.08f, w, S(130)), "MOTO RUSH 3D", title, new Color(1f, 0.3f, 0.2f));
            Text(new Rect(0, h * 0.08f + S(115), w, S(50)), "CSC 317 Computer Graphics  -  In Dr. Hataba We Trust", centered, new Color(1f, 0.85f, 0.2f));
            Text(new Rect(0, h * 0.08f + S(160), w, S(40)), "Mohamed Sameh  &  Youssef Wael", Style(24, FontStyle.Normal, TextAnchor.MiddleCenter), Color.white);

            string goal = "Finish " + GameManager.Laps + " laps in " + GameManager.FormatTime(gm.TimeLimit) +
                          " and beat the 3 rivals.\nCollect blue crystals for nitro, avoid swinging barriers and rolling barrels.";
            var goalStyle = Style(27, FontStyle.Normal, TextAnchor.MiddleCenter);
            goalStyle.wordWrap = true;
            Text(new Rect(w * 0.15f, h * 0.36f, w * 0.7f, S(100)), goal, goalStyle, Color.white);

            Text(new Rect(w * 0.15f, h * 0.36f + S(110), w * 0.7f, S(40)),
                 "W/S throttle & brake  |  A/D steer  |  Mouse look  |  SPACE nitro  |  C camera  |  R respawn  |  ESC pause",
                 Style(22, FontStyle.Normal, TextAnchor.MiddleCenter), new Color(0.8f, 0.9f, 1f));

            if (Button(h * 0.62f, "START RACE")) gm.StartCountdown();
            if (Button(h * 0.62f + S(100), "QUIT")) gm.QuitGame();
            Text(new Rect(0, h * 0.62f + S(195), w, S(40)), "(or press ENTER)", Style(22, FontStyle.Normal, TextAnchor.MiddleCenter), new Color(1f, 1f, 1f, 0.7f));
            if (gm.BestTime > 0f)
                Text(new Rect(0, h - S(70), w, S(40)), "Best time: " + GameManager.FormatTime(gm.BestTime), centered, Color.white);
        }

        private void DrawPause()
        {
            float h = Screen.height;
            Overlay(0.5f);
            Text(new Rect(0, h * 0.22f, Screen.width, S(120)), "PAUSED", title, Color.white);
            if (Button(h * 0.45f, "RESUME")) gm.TogglePause();
            if (Button(h * 0.45f + S(100), "RESTART")) gm.StartCountdown();
            if (Button(h * 0.45f + S(200), "QUIT")) gm.QuitGame();
        }

        private void DrawResults()
        {
            float w = Screen.width, h = Screen.height;
            Overlay(0.6f);
            string head;
            Color headColor;
            if (!gm.PlayerWon) { head = "TIME'S UP!"; headColor = new Color(1f, 0.3f, 0.25f); }
            else if (gm.FinishPosition == 1) { head = "VICTORY!"; headColor = new Color(1f, 0.85f, 0.2f); }
            else { head = "FINISHED  P" + gm.FinishPosition; headColor = Color.white; }
            Text(new Rect(0, h * 0.1f, w, S(130)), head, title, headColor);
            Text(new Rect(0, h * 0.1f + S(115), w, S(50)), gm.PlayerWon ? "In Dr. Hataba we trust!" : "Dr. Hataba believes in you - try again!",
                 centered, new Color(1f, 0.85f, 0.2f));

            var line = Style(34, FontStyle.Bold, TextAnchor.MiddleCenter);
            float y = h * 0.36f;
            if (gm.PlayerWon) Text(new Rect(0, y, w, S(50)), "Race time:  " + GameManager.FormatTime(gm.RaceTime) + (gm.NewBest ? "   NEW BEST!" : ""), line, Color.white);
            else Text(new Rect(0, y, w, S(50)), "Laps done:  " + (gm.CurrentLap - 1) + " / " + GameManager.Laps, line, Color.white);
            Text(new Rect(0, y + S(55), w, S(50)), "Position:  " + gm.FinishPosition + " / " + gm.RiderCount, line, Color.white);
            Text(new Rect(0, y + S(110), w, S(50)), "Nitro crystals:  " + gm.PickupsCollected, line, Color.white);
            Text(new Rect(0, y + S(165), w, S(50)), "Score:  " + gm.Score, line, new Color(0.4f, 1f, 0.5f));

            if (Button(h * 0.66f, "RACE AGAIN")) gm.StartCountdown();
            if (Button(h * 0.66f + S(100), "QUIT")) gm.QuitGame();
        }
    }
}
