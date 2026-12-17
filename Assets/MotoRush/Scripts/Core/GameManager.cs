// =============================================================================
// GameManager.cs
// The heart of the game:
//   - builds the scene (lighting, track world, player, AI rivals, camera)
//   - runs the game states: Menu -> Countdown -> Racing -> Finished (+ Paused)
//   - game mechanics: 3 laps, countdown timer, checkpoints/respawn,
//     race position, nitro pickups, score and best time.
// =============================================================================
using System.Collections.Generic;
using MotoRush.Audio;
using MotoRush.CameraSystem;
using MotoRush.Track;
using MotoRush.UI;
using MotoRush.Vehicle;
using MotoRush.Visuals;
using UnityEngine;

namespace MotoRush.Core
{
    public enum GameState { Menu, Countdown, Racing, Paused, Finished }

    public class GameManager : MonoBehaviour
    {
        // ------------------------------------------------------------ settings
        public const int Laps = 3;
        private const float RoadHalfWidth = 7f;
        private const float TrackScale = 1.3f;
        private const int CheckpointsPerLap = 10;
        private const float StartGap = 8f;

        // Track shape (top view, metres). The spline goes through these points.
        private static readonly Vector2[] ControlPoints =
        {
            new Vector2(0, 0), new Vector2(90, 0), new Vector2(150, 10), new Vector2(185, 55),
            new Vector2(180, 110), new Vector2(140, 140), new Vector2(90, 130), new Vector2(60, 95),
            new Vector2(20, 90), new Vector2(-20, 120), new Vector2(-70, 135), new Vector2(-120, 110),
            new Vector2(-135, 60), new Vector2(-110, 15), new Vector2(-60, 0),
        };

        // --------------------------------------------------------- public state
        public static GameManager Instance { get; private set; }
        public GameState State { get; private set; } = GameState.Menu;
        public TrackPath Track { get; private set; }
        public TrackWorld World { get; private set; }
        public BikeController Player { get; private set; }
        public BikeCamera Cam { get; private set; }
        public readonly List<AIRider> Rivals = new List<AIRider>();

        public float TimeLimit { get; private set; }
        public float TimeLeft { get; private set; }
        public float RaceTime { get; private set; }
        public float CountdownLeft { get; private set; }
        public float PlayerTotalDistance { get; private set; }
        public int PickupsCollected { get; private set; }
        public bool PlayerWon { get; private set; }
        public int FinishPosition { get; private set; }
        public int Score { get; private set; }
        public float BestTime { get; private set; }
        public bool NewBest { get; private set; }

        public int CurrentLap => Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0f, PlayerTotalDistance) / Track.Length) + 1, 1, Laps);
        public int RiderCount => Rivals.Count + 1;

        public int Position
        {
            get
            {
                if (State == GameState.Finished && FinishPosition > 0) return FinishPosition;
                int ahead = 0;
                foreach (var r in Rivals) if (r.TotalDistance > PlayerTotalDistance) ahead++;
                return ahead + 1;
            }
        }

        // Short message in the middle of the screen ("FINAL LAP!", "NITRO +45%" ...)
        public string FlashText { get; private set; }
        public float FlashTimer { get; private set; }

        // -------------------------------------------------------------- private
        private GameAudio audioFx;
        private int trackHint = -1;
        private float lastTrackPos;
        private float maxDistance;
        private float lastCheckpoint;
        private int lastShownLap = 1;
        private int lastBeep;

        // ================================================================ setup
        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Time.fixedDeltaTime = 1f / 60f;
            BestTime = PlayerPrefs.GetFloat("MotoRush_BestTime", 0f);

            RemoveDefaultSceneObjects();
            SetupLighting();

            // 1) Track centre line from the control points.
            var pts = new Vector3[ControlPoints.Length];
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector3(ControlPoints[i].x, 0f, ControlPoints[i].y) * TrackScale;
            Track = new TrackPath(pts, RoadHalfWidth);
            TimeLimit = Mathf.Round(Track.Length * Laps / 27f + 15f);

            // 2) The world around it.
            var worldRoot = new GameObject("World").transform;
            World = new TrackBuilder(Track, worldRoot).Build();

            // 3) Player bike.
            var playerGo = new GameObject("PlayerBike");
            Player = playerGo.AddComponent<BikeController>();
            Player.Init(BikeVisual.Create("PlayerModel", new Color(0.85f, 0.08f, 0.08f), new Color(0.1f, 0.1f, 0.12f), true));
            playerGo.AddComponent<BikeEffects>().Init(Player);

            // 4) AI rivals.
            AddRival("Turbo Tarek", new Color(0.1f, 0.35f, 0.9f), 35.5f, 11);
            AddRival("Speedy Salma", new Color(0.1f, 0.7f, 0.25f), 34f, 22);
            AddRival("Nitro Nour", new Color(0.95f, 0.75f, 0.05f), 32.5f, 33);

            // 5) Camera + audio listener + sounds.
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            Cam = camGo.AddComponent<BikeCamera>();
            Cam.Init(Player);
            audioFx = camGo.AddComponent<GameAudio>();
            audioFx.Init(Player);

            Player.OnCrash += () => { audioFx.PlayCrash(); Cam.Shake(0.8f); Flash("CRASH!", 1.2f); };
            Player.OnPickup += () => { PickupsCollected++; audioFx.PlayPickup(); Flash("NITRO +45%", 1f); };

            // 6) HUD.
            gameObject.AddComponent<RaceHUD>().Init(this);

            ResetRace();
            SetState(GameState.Menu);
        }

        private void AddRival(string riderName, Color paint, float topSpeed, int seed)
        {
            var go = new GameObject("Rival_" + riderName);
            var ai = go.AddComponent<AIRider>();
            ai.Init(Track, BikeVisual.Create("Model", paint, new Color(0.9f, 0.9f, 0.9f), false), riderName, topSpeed, seed);
            Rivals.Add(ai);
        }

        /// <summary>The default scene has its own camera and light; we create our own.</summary>
        private static void RemoveDefaultSceneObjects()
        {
            foreach (var c in UnityCompat.FindAll<Camera>()) Destroy(c.gameObject);
            foreach (var l in UnityCompat.FindAll<Light>()) Destroy(l.gameObject);
        }

        private static void SetupLighting()
        {
            // Sun: directional light with soft shadows.
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            sunGo.transform.rotation = Quaternion.Euler(38f, -35f, 0f);
            RenderSettings.sun = sun;

            // Ambient light: sky / horizon / ground colours.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.65f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.46f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.22f, 0.18f);

            // Distance fog for depth.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.72f, 0.8f, 0.9f);
            RenderSettings.fogStartDistance = 160f;
            RenderSettings.fogEndDistance = 750f;

            QualitySettings.shadowDistance = 140f;
        }

        // ============================================================ game flow
        /// <summary>Puts everyone on the starting grid and resets timers and score.</summary>
        public void ResetRace()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            TimeLeft = TimeLimit;
            RaceTime = 0f;
            PickupsCollected = 0;
            PlayerWon = false;
            FinishPosition = 0;
            Score = 0;
            NewBest = false;
            FlashTimer = 0f;
            lastShownLap = 1;

            // Grid: two columns, the player in front on the left.
            float startDist = -StartGap;
            PlaceOnTrack(startDist, -3f);
            Player.ResetNitro(0.3f);
            float[] gridDist = { -StartGap, -StartGap * 2f, -StartGap * 2f };
            float[] gridLane = { 3f, -3f, 3f };
            for (int i = 0; i < Rivals.Count; i++) Rivals[i].ResetTo(gridDist[i % 3] - (i / 3) * StartGap, gridLane[i % 3]);
            foreach (var p in World.Pickups) p.ResetPickup();

            PlayerTotalDistance = startDist;
            maxDistance = startDist;
            lastCheckpoint = startDist;
            Cam.SnapBehind();
        }

        private void PlaceOnTrack(float totalDistance, float lane)
        {
            Track.GetFrame(totalDistance, out var p, out var f, out var r);
            Player.Respawn(p + r * lane, f);
            trackHint = -1;
            lastTrackPos = Mathf.Repeat(totalDistance, Track.Length);
            PlayerTotalDistance = totalDistance;
        }

        public void StartCountdown()
        {
            ResetRace();
            CountdownLeft = 3f;
            lastBeep = 4;
            SetState(GameState.Countdown);
        }

        public void TogglePause()
        {
            if (State == GameState.Racing) SetState(GameState.Paused);
            else if (State == GameState.Paused) SetState(GameState.Racing);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetState(GameState s)
        {
            State = s;
            bool paused = s == GameState.Paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            Player.InputEnabled = s == GameState.Racing;

            // Lock the mouse while driving (mouse look); free it on menus.
            bool driving = s == GameState.Racing || s == GameState.Countdown;
            Cursor.lockState = driving ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !driving;
            Cam.MouseLookEnabled = driving;
        }

        public void Flash(string text, float seconds)
        {
            FlashText = text;
            FlashTimer = seconds;
        }

        // ============================================================== update
        private void Update()
        {
            float dt = Time.deltaTime;
            if (FlashTimer > 0f) FlashTimer -= Time.unscaledDeltaTime;

            switch (State)
            {
                case GameState.Menu:
                    if (GameInput.ConfirmPressed) StartCountdown();
                    break;

                case GameState.Countdown:
                    CommonDrivingInput();
                    CountdownLeft -= dt;
                    int sec = Mathf.CeilToInt(CountdownLeft);
                    if (sec < lastBeep && sec > 0) { lastBeep = sec; audioFx.PlayBeep(); }
                    if (CountdownLeft <= 0f)
                    {
                        audioFx.PlayGo();
                        Flash("GO!", 1f);
                        SetState(GameState.Racing);
                    }
                    break;

                case GameState.Racing:
                    if (GameInput.PausePressed) { TogglePause(); break; }
                    CommonDrivingInput();
                    UpdateRace(dt);
                    break;

                case GameState.Paused:
                    if (GameInput.PausePressed) TogglePause();
                    break;

                case GameState.Finished:
                    foreach (var r in Rivals) r.Drive(dt, PlayerTotalDistance, Laps, RaceTime);
                    UpdatePlayerTrackPosition();
                    if (GameInput.ConfirmPressed || GameInput.RespawnPressed) StartCountdown();
                    break;
            }
        }

        private void CommonDrivingInput()
        {
            if (GameInput.CameraTogglePressed) Cam.ToggleMode();
            if (GameInput.HornClicked) audioFx.PlayHorn();
        }

        private void UpdateRace(float dt)
        {
            RaceTime += dt;
            TimeLeft -= dt;

            UpdatePlayerTrackPosition();
            foreach (var r in Rivals) r.Drive(dt, PlayerTotalDistance, Laps, RaceTime);

            // Respawn after a crash, on R, or after falling off the world.
            if (Player.CrashFinished || GameInput.RespawnPressed || Player.transform.position.y < -5f)
                RespawnAtCheckpoint();

            // Lap messages.
            if (CurrentLap != lastShownLap)
            {
                lastShownLap = CurrentLap;
                Flash(CurrentLap == Laps ? "FINAL LAP!" : "LAP " + CurrentLap, 1.6f);
            }

            if (PlayerTotalDistance >= Laps * Track.Length) FinishRace(true);
            else if (TimeLeft <= 0f) { TimeLeft = 0f; FinishRace(false); }
        }

        /// <summary>
        /// Works out how far along the track the player is, using the track centre line.
        /// Total distance goes up by the change in track position (handles crossing the start line).
        /// </summary>
        private void UpdatePlayerTrackPosition()
        {
            float s = Track.Project(Player.transform.position, ref trackHint, out float lateral);
            float ds = s - lastTrackPos;
            if (ds < -Track.Length / 2f) ds += Track.Length;   // crossed the start line forwards
            if (ds > Track.Length / 2f) ds -= Track.Length;    // crossed it backwards
            PlayerTotalDistance += ds;
            lastTrackPos = s;

            Player.IsOffRoad = Mathf.Abs(lateral) > Track.HalfWidth + 1.2f; // curbs still count as road

            // Checkpoints every 1/10 of a lap: the furthest one reached is the respawn point.
            if (PlayerTotalDistance > maxDistance)
            {
                maxDistance = PlayerTotalDistance;
                float spacing = Track.Length / CheckpointsPerLap;
                lastCheckpoint = Mathf.Max(lastCheckpoint, Mathf.Floor(maxDistance / spacing) * spacing);
            }
        }

        private void RespawnAtCheckpoint()
        {
            PlaceOnTrack(lastCheckpoint, 0f);
            Cam.SnapBehind();
        }

        private void FinishRace(bool finished)
        {
            PlayerWon = finished;
            if (finished)
            {
                int ahead = 0;
                foreach (var r in Rivals) if (r.Finished) ahead++;
                FinishPosition = ahead + 1;
                Score = Mathf.RoundToInt(TimeLeft * 10f) + PickupsCollected * 50 + (RiderCount + 1 - FinishPosition) * 500;
                if (BestTime <= 0f || RaceTime < BestTime)
                {
                    BestTime = RaceTime;
                    NewBest = true;
                    PlayerPrefs.SetFloat("MotoRush_BestTime", BestTime);
                    PlayerPrefs.Save();
                }
            }
            else
            {
                FinishPosition = Position;
                Score = PickupsCollected * 50;
            }
            SetState(GameState.Finished);
        }

        public static string FormatTime(float t)
        {
            t = Mathf.Max(0f, t);
            int m = Mathf.FloorToInt(t / 60f);
            float s = t - m * 60f;
            return m.ToString("00") + ":" + s.ToString("00.0");
        }
    }
}
