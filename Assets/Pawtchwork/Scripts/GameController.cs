using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Pawtchwork
{
    // Owns the game: builds the world at runtime, runs the state machine (Title, LevelSelect, Playing, Paused, Won),
    // turns touches into drag / rotate / tidy / unfold actions, evaluates wishes and celebrates wins.
    public sealed partial class GameController : MonoBehaviour
    {
        public static GameController I;
        public enum State { Title, LevelSelect, Playing, Paused, Won }
        public State Current { get; private set; } = State.Title;
        public LevelDef Level { get; private set; }
        public int LevelIndex { get; private set; } = -1;
        public Setting Scene { get; private set; }
        int _hintsUsed;
        // the bonus goal (third star): an extra wish, or "first try" = no cat is put down twice
        bool _bonusLost, _bonusNow;
        readonly HashSet<int> _placedOnce = new HashSet<int>();
        public const int DailyBase = 1000;      // level numbers from here on are Daily Quilts
        public bool IsDaily => LevelIndex >= DailyBase;
        public Board Board { get; private set; }
        public IReadOnlyList<CatView> Cats => _cats;
        public Camera Cam => _cam;
        public Bounds MatBounds => _quilt.QuiltBounds;
        public CatView HeldCat => _held;

        // tunables (visible so they can be tweaked live)
        public float TrayScale = 1f;      // the waiting cats on the floor are as big as on the quilt
        public float HoldHeight = 0.95f;
        public float TouchLift = 0.95f;
        public float CameraFov = 30f;
        public float CameraPitch = 80f;
        public const int TitleDemoLevel = 9;

        Camera _cam;
        Light _sun;
        QuiltView _quilt;
        RoomView _room;
        Transform _catRoot;
        readonly List<CatView> _cats = new List<CatView>();
        Rect _trayRect;
        float _trayTopZ;
        // where the waiting cats go: under the rug (tall screens) or beside it (wide ones), and how wide their rows are
        float _trayCenterX, _trayMaxW = 5.6f;
        bool _traySide, _demoLayout;
        Vector2Int _laidOutFor;

        // input
        bool _wasDown, _dragging;
        Vector2 _pressPos;
        float _pressTime;
        CatView _pressedCat, _held;
        WishTag _pressedWish;
        TapTag _pressedTap;
        Vector3 _grabOffset;
        Vector2Int _previewAnchor;
        bool _previewValid, _previewShown;
        Board.Rule _previewRule;
        int _heldFromRot;

        // camera
        Vector3 _camCenter;
        float _camDist;
        float _camYaw;
        bool _orbit;

        void Awake()
        {
            I = this;
            CloudSave.Boot();       // iCloud / Play Games progress sync (CloudSave.cs)
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            BuildWorld();
        }

        void Start()
        {
            ShowTitle(true);
        }

        void BuildWorld()
        {
            // camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(transform, false);
            _cam = camGo.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Palette.Wall;
            _cam.fieldOfView = CameraFov;
            _cam.nearClipPlane = 0.5f;
            _cam.farClipPlane = 120f;
            _cam.allowHDR = true;
            var data = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.Medium;
            data.renderShadows = true;
            camGo.AddComponent<AudioListener>();

            // key light
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.72f;
            _sun.shadowBias = 0.04f;
            _sun.shadowNormalBias = 0.35f;
            RenderSettings.sun = _sun;

            Look.SetupVolume(gameObject);
            Look.ApplyMood(Palette.ChapterMood(1), _sun);

            var fxGo = new GameObject("Fx");
            fxGo.transform.SetParent(transform, false);
            fxGo.AddComponent<Fx>();

            var audioGo = new GameObject("Audio");
            audioGo.transform.SetParent(transform, false);
            audioGo.AddComponent<GameAudio>();

            var roomGo = new GameObject("Room");
            roomGo.transform.SetParent(transform, false);
            _room = roomGo.AddComponent<RoomView>();

            var quiltGo = new GameObject("Quilt");
            quiltGo.transform.SetParent(transform, false);
            _quilt = quiltGo.AddComponent<QuiltView>();

            _catRoot = new GameObject("Cats").transform;
            _catRoot.SetParent(transform, false);

            var uiGo = new GameObject("Shell");
            uiGo.transform.SetParent(transform, false);
            uiGo.AddComponent<GameUI>();
        }

        // ------------------------------------------------------------------ shell flow
        void ShowTitle(bool first)
        {
            if (first)
            {
                LoadLevel(TitleDemoLevel, true);
                Current = State.Title;
                GameUI.I.ShowTitle();
                GameUI.I.Transition(null);
                return;
            }
            GameUI.I.Transition(() =>
            {
                Time.timeScale = 1f;
                LoadLevel(TitleDemoLevel, true);
                Current = State.Title;
                GameUI.I.ShowTitle();
            });
        }

        public void GoToTitle() { GameAudio.I?.Whoosh(); ShowTitle(false); }

        public void GoToLevelSelect()
        {
            GameAudio.I?.Whoosh();
            GameUI.I.Transition(() =>
            {
                Time.timeScale = 1f;
                GameAudio.I?.Duck(false);
                if (Current == State.Playing || Current == State.Paused || Current == State.Won || LevelIndex != TitleDemoLevel)
                    LoadLevel(TitleDemoLevel, true);
                Current = State.LevelSelect;
                GameUI.I.ShowLevelSelect();
            });
        }

        public void StartLevel(int index)
        {
            // past the free chapter the unlock screen comes first
            if (!Shop.CanPlay(index)) { GameUI.I.ShowUnlock(true); return; }
            GameAudio.I?.Whoosh();
            GameUI.I.Transition(() =>
            {
                Time.timeScale = 1f;
                GameAudio.I?.Duck(false);
                LoadLevel(index, false);
                Current = State.Playing;
                GameUI.I.ShowHud(Level, Board.pawsLeft);
                UpdateBonus();
            });
        }

        public void RestartLevel()
        {
            if (LevelIndex < 0) return;
            StartLevel(LevelIndex);
        }

        public void NextLevel()
        {
            int next = LevelIndex + 1;
            if (IsDaily || next >= LevelData.All.Length) { GoToLevelSelect(); return; }
            StartLevel(next);
        }

        public void Pause()
        {
            if (Current != State.Playing) return;
            CancelDrag();
            StopPetting();
            Current = State.Paused;
            Time.timeScale = 0f;
            GameAudio.I?.Duck(true);
            GameUI.I.ShowPause(true);
        }

        public void Resume()
        {
            if (Current != State.Paused) return;
            Current = State.Playing;
            Time.timeScale = 1f;
            GameAudio.I?.Duck(false);
            GameUI.I.ShowPause(false);
        }

        // ------------------------------------------------------------------ level building
        void LoadLevel(int index, bool demo)
        {
            StopAllCoroutines();
            StopPetting(); _titleCat = null;
            ClearUndo();
            _wallView = false;      // GameController3.cs turns it back on for a wallpaper
            _homeView = false;      // and GameController7.cs for the cat home
            Fx.I?.ClearAll();
            foreach (var c in _cats) if (c != null) Destroy(c.gameObject);
            _cats.Clear();
            _held = null; _dragging = false; _pressedCat = null; _pressedTap = null; _pressedWish = null;

            if (demo) Current = State.Title;   // the solved demo quilt must never count as a win
            LevelIndex = index;
            Level = LevelData.Get(index);
            Board = new Board(Level);
            InitPiles();       // GameController4.cs: kittens that nap on a grown cat's back (chapter 13)
            _hintsUsed = 0;
            _bonusLost = false; _bonusNow = false; _placedOnce.Clear();
            _tut = !demo && index == 0; _tutTurned = false;
            Scene = _sceneOverride ?? Setting.ForIndex(index);      // a wallpaper may be seen at another time of day
            _sceneOverride = null;
            var mood = Palette.MoodFor(Scene);
            Look.ApplyMood(mood, _sun);
            _cam.backgroundColor = mood.bg;
            _quilt.Build(Board, mood, index * 131 + 7, Scene);

            for (int i = 0; i < Level.cats.Length; i++)
            {
                var def = Level.cats[i];
                // the title quilt: your own cat (GameUI13.cs) naps in the first cat's place
                if (demo && index == TitleDemoLevel && i == 0 && !_wallBake && SaveData.HasOwnCat) def = def.AsOwn(SaveData.OwnCoat, SaveData.OwnName);
                var go = new GameObject("Cat_" + def.name);
                go.transform.SetParent(_catRoot, false);
                var cv = go.AddComponent<CatView>();
                cv.Init(def, i);
                cv.Lively = demo;
                int startRot = demo || index == 0 ? Level.cats[i].solRot : HeadUpRot(Level.cats[i], i);
                if (_tut && i == TutCat) startRot = (Level.cats[i].solRot + 3) % 4;   // one tap from right: the first level teaches turning
                cv.Rot = startRot;
                _cats.Add(cv);
            }
            foreach (var cv in _cats) cv.BuildBubbles(_cats.ToArray());
            CatStage.Reset();

            // waiting area on the floor under the rug (beside it on a wide screen, when that makes the board bigger)
            _demoLayout = demo;
            ComputeTrayRect();
            if (demo) _trayRect = new Rect(_quilt.RugRect.xMin, _quilt.RugRect.yMin - Layout.TrayGap - 0.6f, _quilt.RugRect.width, 0.6f);
            _room.Build(Board, _quilt, Scene, mood, _trayRect, _sun);
            _laidOutFor = new Vector2Int(Screen.width, Screen.height);

            if (demo)
            {
                foreach (var cv in _cats) if (!IsTop(cv)) PlaceInstant(cv, cv.Def.solAnchor, cv.Def.solRot);
                foreach (var cv in _cats) if (IsTop(cv)) PlaceTopInstant(cv, cv.Def.solAnchor, cv.Def.solRot, false);
                foreach (var cv in _cats) cv.ShowBubbles(false);
                Evaluate(false);
            }
            else
            {
                LayoutTray(true);
                StartCoroutine(SpawnCats());
                if (IsStudio) StartCoroutine(StudioRestore());     // GameController6.cs: back to their spots after a new scene
            }
            GameAudio.I?.SetScene(Scene, demo);

            _orbit = demo;
            FrameCamera(true, demo);
            if (!demo)
            {
                // a short close-up on the cats as they pop in, then the camera eases back to show the whole board
                _introT = -0.35f;
                _introFrom = new Vector3(_trayRect.center.x, 0f, _trayRect.center.y);
                ApplyCamera(0f);
            }
            else _introT = 1f;
        }

        IEnumerator SpawnCats()
        {
            foreach (var cv in _cats) cv.transform.localScale = Vector3.zero;
            yield return new WaitForSeconds(0.35f);
            foreach (var cv in _cats)
            {
                cv.MoveTo(cv.Position, TrayScale, false);
                cv.Land(0.7f);
                Fx.I?.Puff(cv.Position + Vector3.up * 0.2f, 5, 0.5f);
                GameAudio.I?.Pop();
                yield return new WaitForSeconds(0.07f);
            }
            GameAudio.I?.Greet();
            StartCoroutine(WakeUpStretch());
            // introduce the cats that friend / avoid wishes talk about, so "Biscuit" has a face
            var named = new HashSet<int>();
            for (int i = 0; i < _cats.Count; i++)
            {
                var ws = _cats[i].Def.wishes;
                if (ws == null) continue;
                foreach (var w in ws)
                    if ((w.type == WishType.Friend || w.type == WishType.Avoid) && w.other >= 0 && w.other < _cats.Count)
                    { named.Add(i); named.Add(w.other); }
            }
            foreach (int i in named) _cats[i].ShowName(3.2f);
            StartCoroutine(TutorialStart());
        }

        void PlaceInstant(CatView cv, Vector2Int anchor, int rot)
        {
            cv.Rot = rot;
            var cells = cv.CurrentCells(anchor, rot);
            Board.SetOcc(cells, cv.Index);
            cv.Placed = true;
            cv.Anchor = anchor;
            UpdatePillowFlags(cv);
            cv.SurfaceY = QuiltView.SurfaceY;
            cv.Teleport(_quilt.Cell(anchor), rot, 1f);
        }

        // waiting cats lie with their heads up the screen or to one side, never upside down, and (when there is
        // another way) not already turned the way the answer wants them
        static int HeadUpRot(CatDef d, int i)
        {
            var cells = Shapes.Cells[d.shape];
            int pref = (d.solRot + 1 + i) % 4, fallback = -1;
            for (int k = 0; k < 4; k++)
            {
                int r = (pref + k) % 4;
                Vector2Int head = Shapes.Rot(cells[0], r), next = Shapes.Rot(cells.Length > 1 ? cells[1] : cells[0] + Vector2Int.down, r);
                if ((head - next).y < 0) continue;
                if (r == d.solRot) { if (fallback < 0) fallback = r; continue; }
                return r;
            }
            return fallback >= 0 ? fallback : pref;
        }

        void ComputeTrayRect()
        {
            // Phones: the waiting cats lie in rows under the rug, at full size.
            // Wide screens (tablets, foldables, a landscape window): the rows may run wider than the rug, or the cats
            // go in a column beside it, whichever lets the camera show the board biggest.
            Rect rug = _quilt.RugRect;
            float aspect = Mathf.Max(0.3f, (float)Screen.width / Mathf.Max(1, Screen.height));
            float viewA = aspect * (0.95f / 0.85f);          // the part of the screen FrameCamera fits the content into
            float[] scales = { 1f };          // full size: the cats on the floor match the ones on the quilt and in the hand
            float maxH = Mathf.Max(3.0f, Board.H * 0.62f), baseW = Mathf.Max(rug.width - 0.1f, 5.6f);
            float best = -1f, bestS = scales[scales.Length - 1], bestW = 1f, bestH = 0f, bestMax = baseW;
            bool bestSide = false;
            foreach (var s in scales)
            {
                foreach (float widen in new[] { 1f, 1.2f, 1.4f, 1.6f, 1.8f })
                {
                    _traySide = false; _trayMaxW = baseW * widen; _trayCenterX = rug.center.x; _trayTopZ = rug.yMin - Layout.TrayGap;
                    PackTray(_cats, s, out float h, out float w);
                    if (h > maxH && s > scales[scales.Length - 1]) continue;
                    float fit = Mathf.Min(viewA / Mathf.Max(rug.width, w), 1f / (rug.height + Layout.TrayGap + h)) * (0.9f + 0.1f * s);
                    if (fit > best + 1e-5f) { best = fit; bestSide = false; bestS = s; bestW = w; bestH = h; bestMax = _trayMaxW; }
                }
                if (viewA < 0.95f) continue;
                foreach (float colW in new[] { 3.0f, 4.0f, 5.2f, 6.6f, 8.2f })
                {
                    _traySide = true; _trayMaxW = colW; _trayCenterX = rug.xMax + Layout.TrayGap + colW * 0.5f; _trayTopZ = rug.yMax;
                    PackTray(_cats, s, out float h, out float w);
                    if (h > rug.height + 0.3f) continue;
                    float fit = Mathf.Min(viewA / (rug.width + Layout.TrayGap + w), 1f / Mathf.Max(rug.height, h)) * (0.9f + 0.1f * s);
                    if (fit > best + 1e-5f) { best = fit; bestSide = true; bestS = s; bestW = w; bestH = h; bestMax = colW; }
                }
            }
            TrayScale = bestS; _traySide = bestSide; _trayMaxW = bestMax;
            bestW = Mathf.Max(bestW, 1f);
            if (bestSide) { _trayCenterX = rug.xMax + Layout.TrayGap + bestW * 0.5f; _trayTopZ = rug.center.y + bestH * 0.5f; }
            else { _trayCenterX = rug.center.x; _trayTopZ = rug.yMin - Layout.TrayGap; }
            _trayRect = new Rect(_trayCenterX - bestW * 0.5f, _trayTopZ - bestH, bestW, bestH);
        }

        // the screen changed shape (a foldable opened, a window resized): lay the room out again for it
        void Relayout()
        {
            _laidOutFor = new Vector2Int(Screen.width, Screen.height);
            if (Board == null || _quilt == null || _cats.Count == 0) return;
            ComputeTrayRect();
            if (_demoLayout) _trayRect = new Rect(_quilt.RugRect.xMin, _quilt.RugRect.yMin - Layout.TrayGap - 0.6f, _quilt.RugRect.width, 0.6f);
            _room.Build(Board, _quilt, Scene, Palette.MoodFor(Scene), _trayRect, _sun);
            if (!_demoLayout) LayoutTray(false);
            FrameCamera(false, _demoLayout);
            ApplyCamera(_camYaw);
        }

        // shelf-pack cats (in their current rotation) into centred rows below the bed
        List<Vector3> PackTray(List<CatView> list, float s, out float totalH, out float maxRowW)
        {
            float maxW = _trayMaxW;
            const float gap = 0.3f;
            var rows = new List<List<int>>();
            var rowW = new List<float>();
            var rowH = new List<float>();
            var cur = new List<int>();
            float x = 0f, rh = 0f;
            // tallest cats first, so each row holds cats of about the same height and the rows stay low
            var order = new List<int>();
            for (int i = 0; i < list.Count; i++) order.Add(i);
            order.Sort((p, q) =>
            {
                list[p].Footprint(out var pn, out var px); list[q].Footprint(out var qn, out var qx);
                int c = (qx.y - qn.y).CompareTo(px.y - pn.y);
                return c != 0 ? c : p.CompareTo(q);
            });
            foreach (int i in order)
            {
                list[i].Footprint(out var mn, out var mx);
                float w = (mx.x - mn.x) * s, h = (mx.y - mn.y) * s;
                if (cur.Count > 0 && x + w > maxW)
                {
                    rows.Add(cur); rowW.Add(x - gap); rowH.Add(rh);
                    cur = new List<int>(); x = 0f; rh = 0f;
                }
                cur.Add(i); x += w + gap; rh = Mathf.Max(rh, h);
            }
            if (cur.Count > 0) { rows.Add(cur); rowW.Add(x - gap); rowH.Add(rh); }
            var pos = new Vector3[list.Count];
            float z = _trayTopZ;
            maxRowW = 0f;
            for (int r = 0; r < rows.Count; r++)
            {
                float rx = -rowW[r] * 0.5f;
                maxRowW = Mathf.Max(maxRowW, rowW[r]);
                foreach (int i in rows[r])
                {
                    list[i].Footprint(out var mn, out var mx);
                    float w = (mx.x - mn.x) * s, h = (mx.y - mn.y) * s;
                    float top = z - (rowH[r] - h) * 0.5f;
                    pos[i] = new Vector3(_trayCenterX + rx - mn.x * s, Layout.FloorY, top - mx.y * s);
                    rx += w + gap;
                }
                z -= rowH[r] + gap;
            }
            totalH = _trayTopZ - z;
            return new List<Vector3>(pos);
        }

        void LayoutTray(bool immediate)
        {
            var waiting = new List<CatView>();
            foreach (var c in _cats) if (!c.Placed && !c.Held) waiting.Add(c);
            if (waiting.Count == 0) return;
            var slots = PackTray(waiting, TrayScale, out _, out _);
            for (int i = 0; i < waiting.Count; i++)
            {
                var cv = waiting[i];
                cv.SurfaceY = Layout.FloorY;
                if (immediate) cv.Teleport(slots[i], cv.Rot, TrayScale);
                else cv.MoveTo(slots[i], TrayScale, false);
            }
        }

        // ------------------------------------------------------------------ camera
        void FrameCamera(bool immediate, bool titleLayout)
        {
            Bounds b = _room.FrameBounds;
            _cam.fieldOfView = CameraFov;
            Quaternion rot = Quaternion.Euler(CameraPitch, 0f, 0f);
            Vector3 fwd = rot * Vector3.forward, right = rot * Vector3.right, up = rot * Vector3.up;
            Vector3 center = b.center;
            float aspect = _aspectOverride > 0f ? _aspectOverride : Mathf.Max(0.3f, (float)Screen.width / Mathf.Max(1, Screen.height));
            float tanV = Mathf.Tan(CameraFov * 0.5f * Mathf.Deg2Rad);
            Vector2 vmin = new Vector2(0.025f, titleLayout ? 0.27f : 0.012f), vmax = new Vector2(0.975f, titleLayout ? 0.66f : 0.862f);
            // playing: the whole quilt stays clear of the HUD row above it and of the phone's own bar below, wherever
            // this phone's safe area puts them (GameUI.HudBottomViewport)
            if (!titleLayout && GameUI.I != null)
            {
                vmax.y = Mathf.Min(vmax.y, GameUI.I.HudBottomViewport() - 0.022f);
                vmin.y = Mathf.Max(vmin.y, GameUI.I.SafeBottomViewport() + 0.012f);
                if (vmax.y - vmin.y < 0.45f) vmax.y = vmin.y + 0.45f;      // never squeeze the board to nothing
            }
            // a wallpaper: the quilt a little below the middle, clear of a lock screen's clock and of its buttons
            if (_wallView) { vmin = new Vector2(0.045f, 0.12f); vmax = new Vector2(0.955f, 0.7f); }
            // the cat home: the room between its sign at the top and its buttons at the bottom
            if (_homeView) { vmin = new Vector2(0.02f, 0.13f); vmax = new Vector2(0.98f, 0.87f); }
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++)
                corners[i] = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            float dist = 20f;
            for (int iter = 0; iter < 4; iter++)
            {
                float lo = 3f, hi = 100f;
                for (int k = 0; k < 32; k++)
                {
                    float mid = (lo + hi) * 0.5f;
                    if (Fits(corners, center - fwd * mid, rot, tanV, aspect, vmin, vmax)) hi = mid; else lo = mid;
                }
                dist = hi;
                // recentre the content inside the safe viewport region
                Vector2 cmin = new Vector2(9, 9), cmax = new Vector2(-9, -9);
                foreach (var c in corners)
                {
                    Vector2 vp = Project(c, center - fwd * dist, rot, tanV, aspect);
                    cmin = Vector2.Min(cmin, vp); cmax = Vector2.Max(cmax, vp);
                }
                Vector2 cc = (cmin + cmax) * 0.5f, target = (vmin + vmax) * 0.5f;
                float vh = 2f * dist * tanV, vw = vh * aspect;
                center += right * ((cc.x - target.x) * vw) + up * ((cc.y - target.y) * vh);
            }
            _camCenter = center;
            _camDist = dist;
            if (immediate) ApplyCamera(0f);
        }

        static Vector2 Project(Vector3 p, Vector3 camPos, Quaternion rot, float tanV, float aspect)
        {
            Vector3 l = Quaternion.Inverse(rot) * (p - camPos);
            if (l.z < 0.1f) return new Vector2(-9, -9);
            return new Vector2(0.5f + 0.5f * l.x / (l.z * tanV * aspect), 0.5f + 0.5f * l.y / (l.z * tanV));
        }

        static bool Fits(Vector3[] corners, Vector3 camPos, Quaternion rot, float tanV, float aspect, Vector2 vmin, Vector2 vmax)
        {
            foreach (var c in corners)
            {
                Vector3 l = Quaternion.Inverse(rot) * (c - camPos);
                if (l.z < 0.6f) return false;
                float x = 0.5f + 0.5f * l.x / (l.z * tanV * aspect);
                float y = 0.5f + 0.5f * l.y / (l.z * tanV);
                if (x < vmin.x || x > vmax.x || y < vmin.y || y > vmax.y) return false;
            }
            return true;
        }

        float _introT = 1f;
        Vector3 _introFrom;
        void ApplyCamera(float yaw)
        {
            Vector3 fwd0 = Quaternion.Euler(CameraPitch, 0f, 0f) * Vector3.forward;
            Vector3 center = _camCenter; float dist = _camDist;
            if (_introT < 1f)
            {
                // start closer, looking at the waiting cats, and ease back to the normal view of the whole board
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_introT));
                Vector3 P = _camCenter - fwd0 * _camDist;
                float tN = Mathf.Abs(fwd0.y) > 1e-4f ? -P.y / fwd0.y : _camDist;
                Vector3 Pi = _introFrom - fwd0 * (tN * 0.74f);
                center = Vector3.Lerp(Pi, P, k) + fwd0 * _camDist; dist = _camDist;
            }
            Vector3 p0 = center - fwd0 * dist;
            // orbit around the point where the centre view ray meets the bed plane
            float t = Mathf.Abs(fwd0.y) > 1e-4f ? -p0.y / fwd0.y : _camDist;
            Vector3 focus = p0 + fwd0 * t;
            _cam.transform.position = focus + Quaternion.Euler(0f, yaw, 0f) * (p0 - focus);
            _cam.transform.rotation = Quaternion.Euler(CameraPitch, yaw, 0f);
        }

        // ------------------------------------------------------------------ update / input
        // the yarn ball nearest to a point (for the cat that bats at it)
        public Vector3 NearestYarn(Vector3 from)
        {
            Vector3 best = from; float bd = 1e9f;
            if (Board == null || _quilt == null) return best;
            for (int x = 0; x < Board.W; x++)
                for (int z = 0; z < Board.H; z++)
                {
                    if (Board.kind[x, z] != CellKind.Yarn) continue;
                    Vector3 p = _quilt.transform.TransformPoint(_quilt.Cell(x, z));
                    float d = (p - from).sqrMagnitude;
                    if (d < bd) { bd = d; best = p; }
                }
            return best;
        }

        float _glintTimer = 1f;

        // little glints that keep the scene sparkling: one twinkle on a random cat or its toy every so often
        void Glints()
        {
            if (_cats.Count == 0 || Fx.I == null) return;
            _glintTimer -= Time.deltaTime;
            if (_glintTimer > 0f) return;
            if (Current != State.Playing && Current != State.Title && Current != State.Won) return;
            _glintTimer = Random.Range(0.3f, 0.75f) * (_orbit ? 0.6f : 1f) * (SaveData.Calm ? 2.5f : 1f);
            var cv = _cats[Random.Range(0, _cats.Count)];
            if (cv == null || cv.Held) return;
            var cells = cv.BaseCells;
            var c = cells[Random.Range(0, cells.Length)];
            Vector3 p = cv.transform.TransformPoint(new Vector3(c.x + Random.Range(-0.32f, 0.32f), 0.55f, c.y + Random.Range(-0.32f, 0.32f)));
            Color col = Random.value < 0.6f ? Color.white : Color.Lerp(Color.white, Palette.Sun, 0.7f);
            Fx.I.Twinkle(p, Random.Range(0.12f, 0.24f) * cv.Scale, col, Random.Range(0.5f, 0.9f));
        }

        void Update()
        {
            if (Screen.width != _laidOutFor.x || Screen.height != _laidOutFor.y) Relayout();
            if (_introT < 1f) { _introT = Mathf.Min(1f, _introT + Time.unscaledDeltaTime / 1.7f); if (!_orbit) ApplyCamera(_camYaw); }
            Glints();
            if (_orbit)
            {
                _camYaw = Mathf.Sin(Time.unscaledTime * 0.22f) * 4f;
                ApplyCamera(_camYaw);
            }
            else if (Mathf.Abs(_camYaw) > 0.01f)
            {
                _camYaw = Mathf.Lerp(_camYaw, 0f, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
                ApplyCamera(_camYaw);
            }

            HandleBackButton();
            if (Current == State.Title) { TitleTouch(); return; }
            if (_petCat != null && Current != State.Playing) StopPetting();
            if (Current != State.Playing) { _wasDown = false; return; }

            var pointer = Pointer.current;
            if (pointer == null) return;
            bool down = pointer.press.isPressed;
            Vector2 pos = pointer.position.ReadValue();
            if (down && !_wasDown)
            {
                if (!GameUI.I.PointerOverUI(pos)) OnPress(pos);
            }
            else if (down && _wasDown) OnMove(pos);
            else if (!down && _wasDown) OnRelease(pos);
            _wasDown = down;

            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame && _held != null) RotateHeld();

            // while carrying a cat, a tap with another finger turns it
            var ts = Touchscreen.current;
            if (ts != null && _dragging && _held != null)
            {
                int primaryId = ts.primaryTouch.touchId.ReadValue();
                foreach (var t in ts.touches)
                {
                    if (!t.press.wasPressedThisFrame || t.touchId.ReadValue() == primaryId) continue;
                    RotateHeld();
                    Haptics.Light();
                    UpdateDrag(pos);
                    break;
                }
            }
        }

        void HandleBackButton()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            switch (Current)
            {
                case State.Playing: Pause(); break;
                case State.Paused: Resume(); break;
                case State.LevelSelect: if (!GameUI.I.CloseOpenPanel()) GoToTitle(); break;
                case State.Won: if (!GameUI.I.CloseOpenPanel()) GoToLevelSelect(); break;
                case State.Title:
                    if (_wallView) LeaveWallpaper();
                    else if (_homeView) { if (!GameUI.I.CloseOpenPanel()) LeaveHome(); }
                    else if (!GameUI.I.CloseOpenPanel()) Application.Quit();
                    break;
            }
        }

        void OnPress(Vector2 pos)
        {
            _pressPos = pos;
            _pressTime = Time.unscaledTime;
            _pressedCat = null; _pressedTap = null; _pressedWish = null;
            Physics.SyncTransforms();
            var ray = _cam.ScreenPointToRay(pos);
            var hits = Physics.RaycastAll(ray, 200f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                var wt = h.collider.GetComponent<WishTag>();
                if (wt != null && wt.Cat != null && wt.gameObject.activeInHierarchy) { _pressedWish = wt; return; }
            }
            foreach (var h in hits)
            {
                var cv = h.collider.GetComponentInParent<CatView>();
                if (cv != null) { _pressedCat = cv; cv.SetHover(true); return; }
                var tap = h.collider.GetComponent<TapTag>();
                if (tap != null) { _pressedTap = tap; return; }
            }
        }

        float DragThreshold => Mathf.Max(14f, Screen.height * 0.018f);

        void OnMove(Vector2 pos)
        {
            if (_pressedCat != null && !_dragging)
            {
                float moved = (pos - _pressPos).magnitude;
                if (_petCat == null)
                {
                    if (moved > DragThreshold) BeginDrag(_pressedCat, _pressPos);
                    else if (Time.unscaledTime - _pressTime >= PetDelay) StartPetting(_pressedCat, pos);
                }
                // stroking stays petting; a finger that wanders off the cat picks it up after all
                else if (moved > DragThreshold * 3f && !FingerOn(_petCat, pos)) { StopPetting(); BeginDrag(_pressedCat, _pressPos); }
                else _petCat.PetAt(GroundPoint(pos));
            }
            if (_dragging && _held != null) UpdateDrag(pos);
        }

        void OnRelease(Vector2 pos)
        {
            bool petted = _petCat != null;
            StopPetting();
            bool tap = !petted && (pos - _pressPos).magnitude <= DragThreshold && Time.unscaledTime - _pressTime < 0.45f;
            if (_pressedCat != null && !_dragging) _pressedCat.SetHover(false);
            if (_dragging && _held != null) EndDrag();
            else if (tap)
            {
                if (_pressedWish != null) ShowWish(_pressedWish);
                else if (_pressedCat != null) RotateCat(_pressedCat);
                else if (_pressedTap != null) HandleTap(_pressedTap);
            }
            _pressedCat = null; _pressedTap = null; _pressedWish = null;
            _dragging = false;
        }

        Vector3 GroundPoint(Vector2 screen)
        {
            var ray = _cam.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, Vector3.zero);
            return plane.Raycast(ray, out float d) ? ray.GetPoint(d) : Vector3.zero;
        }

        bool IsTouch => Touchscreen.current != null && Touchscreen.current.press.isPressed;

        void BeginDrag(CatView cv, Vector2 startPos)
        {
            _dragSnap = Snap();       // undo: the board as it was before this cat was picked up
            _dragging = true;
            _held = cv;
            _heldFromRot = cv.Rot;
            if (cv.Placed)
            {
                // a kitten leaves its grown cat's back; a grown cat picked up sends its kitten back to the floor
                if (IsTop(cv)) _baseOf[cv.Index] = -1; else BumpTopOff(cv.Index);
                Board.ClearOcc(cv.Index);
                cv.Placed = false;
                cv.HeadOnPillow = cv.OnPillow = false;
                Evaluate(false);
            }
            Vector3 g = GroundPoint(startPos);
            Vector3 p = cv.Position; p.y = 0f;
            _grabOffset = Vector3.ClampMagnitude((p - g) / Mathf.Max(0.3f, cv.Scale), 1.1f);
            if (GameUI.I.CoachOn(cv)) GameUI.I.HideCoach();      // picked up: the player is on it
            cv.SetGrab(g);
            cv.SetHeld(true);
            cv.SurfaceY = QuiltView.SurfaceY;
            cv.MoveTo(cv.Position, 1f, false);
            GameAudio.I?.Pick(cv.Voice, cv.VoiceId);
            Haptics.Light();
            UpdateDrag(startPos);
            LayoutTray(false);
        }

        void UpdateDrag(Vector2 pos)
        {
            if (IsTop(_held)) { UpdateDragTop(pos); return; }
            Vector3 g = GroundPoint(pos);
            Vector3 bias = new Vector3(0f, 0f, IsTouch ? TouchLift : 0.25f);
            Vector3 target = g + _grabOffset + bias;
            target.y = HoldHeight;
            _held.DragTo(target);
            // preview
            Vector2Int best = _quilt.Nearest(target);
            bool valid = false;
            float bestD = 9f;
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    var a = _quilt.Nearest(target) + new Vector2Int(dx, dz);
                    var cells = _held.CurrentCells(a, _held.Rot);
                    if (!Board.CanPlace(cells, _held.Index, _held.BodyCount)) continue;
                    Vector3 c = _quilt.Cell(a);
                    float d = new Vector2(c.x - target.x, c.z - target.z).magnitude;
                    if (d < bestD && d < 0.8f) { bestD = d; best = a; valid = true; }
                }
            var show = _held.CurrentCells(best, _held.Rot);
            int inside = 0;
            foreach (var c in show) if (Board.In(c) && Board.Exists(c)) inside++;
            bool over = inside > 0;
            // the squares are free but a house rule says no (chapter 12): the drop explains which one
            _previewRule = over && !valid ? RuleOnly(show, _held.Index, _held.BodyCount) : Board.Rule.None;
            if (over)
            {
                _quilt.ShowPreview(show, valid);
                if (valid && (!_previewValid || best != _previewAnchor)) Haptics.Light();
            }
            else _quilt.HidePreview();
            _held.SetInvalid(over && !valid);
            _previewShown = over;
            _previewAnchor = best;
            _previewValid = valid && over;
        }

        void EndDrag()
        {
            var cv = _held;
            _held = null;
            _dragging = false;
            _quilt.HidePreview();
            cv.SetHeld(false);
            if (IsTop(cv)) EndDragTop(cv);
            else if (_previewValid) Place(cv, _previewAnchor, cv.Rot, true);
            else
            {
                ReturnToTray(cv);
                if (_previewShown)
                {
                    // it does not fit there: the cat says no, and a cat it was dropped on huffs at it
                    GameAudio.I?.Deny(); cv.Nope(); cv.SayNo();
                    if (_previewRule != Board.Rule.None) GameUI.I.Toast(GameUI.RuleText(_previewRule));
                    var seen = new HashSet<int>();
                    foreach (var c in cv.CurrentCells(_previewAnchor, cv.Rot))
                    {
                        if (!Board.In(c)) continue;
                        int o = Board.occ[c.x, c.y];
                        if (o >= 0 && o < _cats.Count && o != cv.Index && seen.Add(o)) _cats[o].React(Act.Huff, cv.HeadWorld);
                    }
                }
                TutAfterBounce(cv, _previewShown);
            }
            _previewValid = false;
            PushUndo(_dragSnap); _dragSnap = null;
        }

        void CancelDrag()
        {
            if (_held == null) return;
            var cv = _held;
            _held = null;
            _dragging = false;
            _quilt.HidePreview();
            cv.SetHeld(false);
            ReturnToTray(cv);
            PushUndo(_dragSnap); _dragSnap = null;
        }

        void Place(CatView cv, Vector2Int anchor, int rot, bool fromDrop)
        {
            Board.ClearOcc(cv.Index);
            var cells = cv.CurrentCells(anchor, rot);
            Board.SetOcc(cells, cv.Index);
            if (!_placedOnce.Add(cv.Index)) _bonusLost = true;      // put down a second time: no "first try"
            cv.Placed = true;
            cv.Anchor = anchor;
            if (cv.Rot != rot) cv.SetRotation(rot, false);
            UpdatePillowFlags(cv);
            cv.SurfaceY = QuiltView.SurfaceY;
            cv.MoveTo(_quilt.Cell(anchor), 1f, !fromDrop, 0.6f);
            if (fromDrop) { cv.Land(1f); cv.React(Act.Settle, cv.HeadWorld); }      // turns about, kneads, flops
            Fx.I?.Puff(_quilt.Cell(anchor) + Vector3.up * 0.15f, 7, 0.7f);
            GameAudio.I?.Drop(cv.Voice, cv.VoiceId);
            Haptics.Medium();
            // the cats next door feel it land
            foreach (var other in _cats)
            {
                if (other == cv || !other.Placed) continue;
                if (Board.Touches(cells, other.BoardCells)) other.Flinch(_quilt.Cell(anchor));
            }
            LayoutTray(false);
            Evaluate(true);
            TutAfterPlace(cv);
        }

        void UpdatePillowFlags(CatView cv)
        {
            var cells = cv.CurrentCells(cv.Anchor, cv.Rot);
            cv.HeadOnPillow = Board.pillow[cells[0].x, cells[0].y];
            bool any = false;
            foreach (var c in cells) any |= Board.pillow[c.x, c.y];
            cv.OnPillow = any;
        }

        void ReturnToTray(CatView cv)
        {
            if (cv.Index < _baseOf.Length) _baseOf[cv.Index] = -1;
            BumpTopOff(cv.Index);      // a kitten lying on it hops down too
            Board.ClearOcc(cv.Index);
            cv.Placed = false;
            cv.HeadOnPillow = cv.OnPillow = false;
            cv.SurfaceY = Layout.FloorY;
            var waiting = new List<CatView>();
            foreach (var c in _cats) if (!c.Placed && !c.Held) waiting.Add(c);
            var slots = PackTray(waiting, TrayScale, out _, out _);
            for (int i = 0; i < waiting.Count; i++)
            {
                if (waiting[i] == cv) cv.MoveTo(slots[i], TrayScale, true, 1.0f);
                else waiting[i].MoveTo(slots[i], TrayScale, false);
            }
            GameAudio.I?.Pop();
            Evaluate(false);
        }

        void RotateHeld()
        {
            if (_held == null) return;
            _held.SetRotation((_held.Rot + 1) % 4);
            GameAudio.I?.Rotate();
            TutAfterTurn(_held);
        }

        void RotateCat(CatView cv)
        {
            var before = Snap();
            int nr = (cv.Rot + 1) % 4;
            if (!cv.Placed)
            {
                cv.SetRotation(nr);
                GameAudio.I?.Rotate();
                if (Random.value < 0.2f) GameAudio.I?.PurrBurst(cv.Voice);
                Haptics.Light();
                LayoutTray(false);
                PushUndo(before);
                TutAfterTurn(cv);
                return;
            }
            if (IsTop(cv))
            {
                if (RotateTop(cv, nr)) { PushUndo(before); return; }
                cv.Nope();
                GameAudio.I?.Deny(cv.Voice, cv.VoiceId);
                return;
            }
            Vector2Int[] kicks = { Vector2Int.zero, new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(1, 1), new Vector2Int(-1, -1), new Vector2Int(1, -1), new Vector2Int(-1, 1) };
            foreach (var k in kicks)
            {
                var a = cv.Anchor + k;
                var cells = cv.CurrentCells(a, nr);
                if (!Board.CanPlace(cells, cv.Index, cv.BodyCount)) continue;
                BumpTopOff(cv.Index);   // a kitten on its back hops off as it turns
                Board.ClearOcc(cv.Index);
                Board.SetOcc(cells, cv.Index);
                _bonusLost = true;      // turning a cat that already lies on the quilt is a second go
                cv.SetRotation(nr);
                cv.Anchor = a;
                UpdatePillowFlags(cv);
                cv.MoveTo(_quilt.Cell(a), 1f, false);
                GameAudio.I?.Rotate();
                if (Random.value < 0.2f) GameAudio.I?.PurrBurst(cv.Voice);
                Haptics.Light();
                Evaluate(true);
                PushUndo(before);
                TutAfterTurn(cv);
                return;
            }
            cv.Nope();
            GameAudio.I?.Deny(cv.Voice, cv.VoiceId);
            var why = RuleOnly(cv.CurrentCells(cv.Anchor, nr), cv.Index, cv.BodyCount);
            if (why != Board.Rule.None) GameUI.I.Toast(GameUI.RuleText(why));
        }

        // the squares are free, so if the cat may not lie there it is a house rule (chapter 12) saying no
        Board.Rule RuleOnly(Vector2Int[] cells, int self, int nb)
        {
            foreach (var c in cells)
            {
                if (!Board.Free(c)) return Board.Rule.None;
                int o = Board.occ[c.x, c.y];
                if (o >= 0 && o != self) return Board.Rule.None;
            }
            return Board.RuleBreak(cells, nb);
        }

        void HandleTap(TapTag tag)
        {
            var before = Snap();
            switch (tag.Kind)
            {
                case TapKind.Clutter: Tidy(tag.Cell); break;
                case TapKind.Ghost: Untidy(tag.Cell); break;
                case TapKind.FlapOpen: Unfold(tag.Flap); break;
                case TapKind.FlapClose: Fold(tag.Flap); break;
            }
            PushUndo(before);
        }

        bool SpendPaw()
        {
            if (Board.pawsLeft <= 0)
            {
                GameAudio.I?.Deny();
                GameUI.I.PulsePaws();
                GameUI.I.Toast(Board.pawsTotal > 0 ? "No Helping Paws left. Tap a tidied spot or a fold tab to take one back." : "Nothing to tidy here.");
                return false;
            }
            Board.pawsLeft--;
            GameUI.I.SetPaws(Board.pawsLeft, Board.pawsTotal);
            GameUI.I.PulsePaws();
            return true;
        }

        void RefundPaw()
        {
            Board.pawsLeft = Mathf.Min(Board.pawsTotal, Board.pawsLeft + 1);
            GameUI.I.SetPaws(Board.pawsLeft, Board.pawsTotal);
            GameUI.I.PulsePaws();
        }

        void Tidy(Vector2Int c)
        {
            if (Board.tidied[c.x, c.y]) return;
            if (!SpendPaw()) return;
            Board.tidied[c.x, c.y] = true;
            _quilt.SetClutter(c, true, true);
            Fx.I?.Sparkles(_quilt.Cell(c) + Vector3.up * 0.3f, 10, Palette.Sun);
            GameAudio.I?.Tidy();
            Haptics.Medium();
            Evaluate(false);
        }

        void Untidy(Vector2Int c)
        {
            if (!Board.tidied[c.x, c.y]) return;
            if (Board.occ[c.x, c.y] >= 0) { GameAudio.I?.Deny(); GameUI.I.Toast("A cat is napping there."); return; }
            Board.tidied[c.x, c.y] = false;
            RefundPaw();
            _quilt.SetClutter(c, false, true);
            GameAudio.I?.Pop();
            Evaluate(false);
        }

        void Unfold(int f)
        {
            if (f < 0 || Board.flapOpen[f]) return;
            if (!SpendPaw()) return;
            Board.flapOpen[f] = true;
            _quilt.SetFlap(f, true, true);
            Fx.I?.Puff(_quilt.FlapCenter(f) + Vector3.up * 0.2f, 10, 1.2f);
            GameAudio.I?.Unfold();
            Haptics.Medium();
            Evaluate(true);
        }

        void Fold(int f)
        {
            if (f < 0 || !Board.flapOpen[f]) return;
            if (!Board.FlapEmpty(f)) { GameAudio.I?.Deny(); GameUI.I.Toast("Move the cats off the flap first."); return; }
            Board.flapOpen[f] = false;
            RefundPaw();
            _quilt.SetFlap(f, false, true);
            GameAudio.I?.Unfold();
            Evaluate(true);
        }

        void ShowWish(WishTag wt)
        {
            var cats = new Vector2Int[_cats.Count][];
            for (int i = 0; i < _cats.Count; i++) cats[i] = _cats[i].BoardBodyCells;
            bool met = wt.Cat.Placed && Board.WishMet(wt.Wish, wt.Cat.Index, cats);
            GameUI.I.ShowWishCard(GameUI.WishText(wt.Cat, wt.Wish, _cats), CatView.IconFor(wt.Wish.type), met);
            wt.Cat.ShowName(2.5f);
            // point at the cat this wish is about
            if ((wt.Wish.type == WishType.Friend || wt.Wish.type == WishType.Avoid) && wt.Wish.other >= 0 && wt.Wish.other < _cats.Count)
                _cats[wt.Wish.other].Highlight(wt.Wish.type == WishType.Friend ? Palette.Heart : Palette.Hex("#8C6CFF"), 2.6f);
            GameAudio.I?.Click();
        }

        // ------------------------------------------------------------------ rules
        void Evaluate(bool feedback)
        {
            // wishes look at the cats themselves: a toy takes a square but does not feel the sun or touch anyone
            var cellsOf = new Vector2Int[_cats.Count][];
            for (int i = 0; i < _cats.Count; i++) cellsOf[i] = _cats[i].BoardBodyCells;
            // toys with powers change the quilt for everyone: a night-light makes warm squares, a carried yarn
            // ball is yarn for the other cats
            Board.ClearPowers();
            for (int i = 0; i < _cats.Count; i++)
            {
                var cv = _cats[i];
                if (!cv.Placed || cv.Def.power == ToyPower.None) continue;
                if (cv.Def.power == ToyPower.Light) Board.AddLight(cv.BoardToyCell);
                else Board.AddCarriedYarn(i, cv.BoardToyCell);
            }
            _quilt.SetLit(Board.lit);
            _bonusNow = Level.HasBonusWish
                ? Level.bonusCat < _cats.Count && _cats[Level.bonusCat].Placed && Board.WishMet(Level.bonusWish, Level.bonusCat, cellsOf)
                : !_bonusLost;
            if (Current == State.Playing) UpdateBonus();
            bool allHappy = true;
            for (int i = 0; i < _cats.Count; i++)
            {
                var cv = _cats[i];
                var wishes = cv.Def.wishes ?? new Wish[0];
                var met = new bool[wishes.Length];
                for (int w = 0; w < wishes.Length; w++) met[w] = Board.WishMet(wishes[w], i, cellsOf);
                bool newly = cv.SetWishStates(met, cv.Placed);
                if (newly && feedback && Current == State.Playing)
                {
                    Fx.I?.Hearts(cv.HeadWorld + Vector3.up * 0.3f, 3);
                    if (wishes.Length > 0) { GameAudio.I?.Wish(cv.Voice); Haptics.Light(); }
                    GameAudio.I?.Purr(cv.Voice);
                }
                allHappy &= cv.Placed && cv.AllMet;
            }
            if (Current == State.Playing) GameUI.I.RefreshWishStrip();
            if (allHappy && Current == State.Playing && _cats.Count > 0 && !IsStudio) StartCoroutine(WinSequence());     // the Nap Studio is never won
        }

        IEnumerator WinSequence()
        {
            Current = State.Won;
            // one star for tucking everyone in, one for doing it without hints, one for the bonus goal on top
            int stars = _hintsUsed > 0 ? 1 : (_bonusNow ? 3 : 2);
            // keepsakes (Memories.cs): a level's gift comes the first time it is finished
            int gift = !IsDaily && !SaveData.IsDone(Level.id) ? Memories.GiftAt(LevelIndex) : -1;
            SaveData.MarkDone(Level.id, stars);
            int letter = IsDaily ? -1 : Memories.NewLetterIn(Level);
            if (IsShow) SaveData.MarkShow(ShowWeek(System.DateTime.Now), stars);      // GameController5.cs
            else if (IsDaily) SaveData.MarkDaily(System.DateTime.Now, stars);
            yield return new WaitForSeconds(0.25f);
            GameUI.I.Flash();
            GameAudio.I?.Win(Level.chapter);
            Haptics.Success();
            Fx.I?.Confetti(_quilt.QuiltBounds.center, Mathf.Max(Board.W, Board.H) * 0.5f, 46);
            // the cats settle one after another in a little wave before the result sheet slides in
            for (int i = 0; i < _cats.Count; i++)
            {
                _cats[i].Celebrate(i * 0.12f);
                Fx.I?.Hearts(_cats[i].HeadWorld + Vector3.up * 0.3f, 2);
            }
            // (the flat "blanket" that used to cover each cat was dropped — the confetti, the happy bounce and the
            //  cats dozing off are the cozy payoff now)
            yield return new WaitForSeconds(1.5f + _cats.Count * 0.1f);
            GameUI.I.ShowWin(Level, !IsDaily && LevelIndex + 1 < LevelData.All.Length, _cats.Count, stars, _hintsUsed > 0, BonusText());
            // the gift hops out of the cat that left it
            Vector2 from = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (gift >= 0)
                foreach (var cv in _cats)
                    if (cv != null && cv.Def.coat == Memories.Gifts[gift].giver) { Vector3 sp = _cam.WorldToScreenPoint(cv.HeadWorld); from = new Vector2(sp.x, sp.y); break; }
            GameUI.I.ShowKeepsakes(gift, letter, from);
            if (IsShow) GameUI.I.ShowRosette(stars);      // GameUI14.cs: a rosette for the collection
        }

        // ------------------------------------------------------------------ bonus goal and Daily Quilt
        public string BonusText()
        {
            if (Level == null) return "";
            if (!Level.HasBonusWish) return Loc.T("Put every cat down only once.");
            return GameUI.WishLinePlain(_cats[Level.bonusCat], Level.bonusWish, _cats);
        }

        // 0 = still open, 1 = holding right now, 2 = lost for this try
        void UpdateBonus()
        {
            int state = Level.HasBonusWish ? (_bonusNow ? 1 : 0) : (_bonusLost ? 2 : 0);
            if (_hintsUsed > 0) state = 2;
            GameUI.I.SetBonus(BonusText(), state);
        }

        public static int DailyNumber(System.DateTime day)
        {
            int n = (int)(day.Date - new System.DateTime(2026, 1, 1)).TotalDays;
            int len = Mathf.Max(1, LevelData.Daily.Length);
            return ((n % len) + len) % len;
        }

        public void StartDaily() => StartLevel(DailyBase + DailyNumber(System.DateTime.Now));

        // ------------------------------------------------------------------ first-level coaching
        // Level 1-1 teaches turning a cat: one cat starts a quarter turn off. A note on it says to tap it to turn it once
        // it lies on the blanket; "tap me to turn me" comes back on it whenever it lies on the blanket the wrong way
        // round or bounces off the blanket for that reason. Once it has been turned right, a note points at the bulb.
        // If 1-1 was won before that note showed, it shows once early in 1-2 instead.
        const int TutCat = 1;
        const string TipTurnLater = "Once I'm on the blanket, tap me to turn me!";
        const string TipTurnNow = "Tap me to turn me!";
        const string TipBulb = "Stuck? Tap the bulb and a cat hops into its spot.";
        bool _tut, _tutTurned;

        CatView TutCatView => _tut && TutCat < _cats.Count ? _cats[TutCat] : null;

        IEnumerator TutorialStart()
        {
            if (_tut)
            {
                yield return new WaitForSeconds(2.4f);
                var cv = TutCatView;
                if (Current == State.Playing && cv != null && !_tutTurned && !cv.Placed && !cv.Held && cv.Rot != cv.Def.solRot)
                    GameUI.I.CoachCat(cv, Loc.T(TipTurnLater));
            }
            else if (LevelIndex == 1 && !IsDaily)
            {
                // the second level: first how to pet a cat (until the player has done it), then the bulb
                float waited = 0f;
                if (!SaveData.TipSeen("pet"))
                {
                    yield return new WaitForSeconds(2.6f);
                    waited = 2.6f;
                    var pc = PetCoachCat();
                    if (Current == State.Playing && pc != null && _held == null && _petCat == null && !GameUI.I.CoachShowing)
                    {
                        GameUI.I.CoachCat(pc, Loc.T(TipPet), 6f);
                        yield return new WaitForSeconds(6.4f);
                        waited += 6.4f;
                    }
                }
                if (!SaveData.TipSeen("bulb"))
                {
                    if (waited < 9f) yield return new WaitForSeconds(9f - waited);
                    if (Current == State.Playing) ShowBulbTip();
                }
            }
        }

        void ShowBulbTip()
        {
            if (GameUI.I.CoachShowing) return;
            GameUI.I.CoachButton("Hint", Loc.T(TipBulb), 7f);
            SaveData.MarkTip("bulb");
        }

        void TutAfterPlace(CatView cv)
        {
            if (!_tut || _tutTurned || cv != TutCatView || Current != State.Playing) return;
            if (cv.Rot != cv.Def.solRot) GameUI.I.CoachCat(cv, Loc.T(TipTurnNow));
        }

        void TutAfterBounce(CatView cv, bool refused)
        {
            if (!_tut || _tutTurned || cv != TutCatView || Current != State.Playing || cv.Rot == cv.Def.solRot) return;
            GameUI.I.CoachCat(cv, Loc.T(refused ? TipTurnNow : TipTurnLater));
        }

        void TutAfterTurn(CatView cv)
        {
            if (!_tut || _tutTurned || cv == null || cv != TutCatView || cv.Rot != cv.Def.solRot) return;
            _tutTurned = true;
            GameUI.I.HideCoach();
            StartCoroutine(BulbTipSoon());
        }

        IEnumerator BulbTipSoon()
        {
            yield return new WaitForSeconds(1.1f);
            if (Current == State.Playing) ShowBulbTip();
        }

        // ------------------------------------------------------------------ hints
        public void Hint()
        {
            if (Current != State.Playing) return;
            CancelDrag();
            StopPetting();
            var before = Snap();
            HintStep();
            PushUndo(before);
        }

        void HintStep()
        {
            GameUI.I.HideCoach();
            SaveData.MarkTip("bulb");          // found the bulb on their own
            // the grown cats first, the kittens that nap on them after
            CatView target = null;
            foreach (var cv in _cats)
            {
                if (!IsTop(cv) && !SameCells(cv)) { target = cv; break; }
            }
            if (target == null)
                foreach (var cv in _cats)
                    if (IsTop(cv) && !SameCells(cv)) { target = cv; break; }
            if (target == null) return;
            if (IsTop(target)) { HintTop(target); return; }
            var sol = target.CurrentCells(target.Def.solAnchor, target.Def.solRot);
            // make room: evict cats lying on the solution cells
            foreach (var c in sol)
            {
                int o = Board.In(c) ? Board.occ[c.x, c.y] : -1;
                if (o >= 0 && o != target.Index) ReturnToTray(_cats[o]);
            }
            // clear clutter / unfold flaps the solution needs, freeing paws spent elsewhere when needed
            foreach (var c in sol)
            {
                if (Board.kind[c.x, c.y] == CellKind.Clutter && !Board.tidied[c.x, c.y])
                {
                    if (Board.pawsLeft <= 0) FreeAPaw(sol);
                    Tidy(c);
                }
                if (Board.kind[c.x, c.y] == CellKind.Flap && !Board.flapOpen[Board.flapId[c.x, c.y]])
                {
                    if (Board.pawsLeft <= 0) FreeAPaw(sol);
                    int f = Board.flapId[c.x, c.y];
                    foreach (var fc in Board.flaps[f]) { int o = Board.occ[fc.x, fc.y]; if (o >= 0) ReturnToTray(_cats[o]); }
                    Unfold(f);
                }
            }
            if (!Board.CanPlace(sol, target.Index, target.BodyCount)) { _quilt.ShowHint(sol, 2.5f); return; }
            BumpTopOff(target.Index);      // a kitten on its back hops off before it moves
            if (target.Placed) Board.ClearOcc(target.Index);
            target.SetRotation(target.Def.solRot);
            if (_tut && target == TutCatView) _tutTurned = true;   // the bulb turned it: nothing left to teach
            Place(target, target.Def.solAnchor, target.Def.solRot, false);
            _quilt.ShowHint(sol, 1.6f);
            _hintsUsed++;
            UpdateBonus();
            GameAudio.I?.Hint();
        }

        void FreeAPaw(Vector2Int[] keep)
        {
            var keepSet = new HashSet<Vector2Int>(keep);
            for (int x = 0; x < Board.W; x++)
                for (int z = 0; z < Board.H; z++)
                {
                    var c = new Vector2Int(x, z);
                    if (Board.kind[x, z] == CellKind.Clutter && Board.tidied[x, z] && !keepSet.Contains(c) && !SolutionUses(c))
                    {
                        if (Board.occ[x, z] >= 0) ReturnToTray(_cats[Board.occ[x, z]]);
                        Untidy(c);
                        return;
                    }
                }
            for (int f = 0; f < Board.flaps.Count; f++)
            {
                if (!Board.flapOpen[f]) continue;
                bool used = false;
                foreach (var c in Board.flaps[f]) used |= SolutionUses(c);
                if (used) continue;
                foreach (var c in Board.flaps[f]) { int o = Board.occ[c.x, c.y]; if (o >= 0) ReturnToTray(_cats[o]); }
                Fold(f);
                return;
            }
        }

        bool SolutionUses(Vector2Int cell)
        {
            foreach (var cv in _cats)
                foreach (var c in cv.CurrentCells(cv.Def.solAnchor, cv.Def.solRot))
                    if (c == cell) return true;
            return false;
        }

        bool SameCells(CatView cv)
        {
            if (!cv.Placed) return false;
            var a = cv.CurrentCells(cv.Anchor, cv.Rot);
            var b = cv.CurrentCells(cv.Def.solAnchor, cv.Def.solRot);
            // the cat and its toy are compared separately: a cat lying where its toy should be is not in place
            int n = Mathf.Min(cv.BodyCount, a.Length);
            var set = new HashSet<Vector2Int>();
            for (int i = 0; i < n; i++) set.Add(a[i]);
            for (int i = 0; i < n; i++) if (!set.Contains(b[i])) return false;
            for (int i = n; i < a.Length; i++) if (a[i] != b[i]) return false;
            return a[0] == b[0] || !HasPillowWish(cv);
        }

        static bool HasPillowWish(CatView cv)
        {
            if (cv.Def.wishes == null) return false;
            foreach (var w in cv.Def.wishes) if (w.type == WishType.Pillow) return true;
            return false;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Current == State.Playing) Pause();
        }
    }
}
