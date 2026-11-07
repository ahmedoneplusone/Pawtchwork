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
    public sealed class GameController : MonoBehaviour
    {
        public static GameController I;
        public enum State { Title, LevelSelect, Playing, Paused, Won }
        public State Current { get; private set; } = State.Title;
        public LevelDef Level { get; private set; }
        public int LevelIndex { get; private set; } = -1;
        public Board Board { get; private set; }
        public IReadOnlyList<CatView> Cats => _cats;

        // tunables (visible so they can be tweaked live)
        public float TrayScale = 0.68f;
        public float HoldHeight = 0.85f;
        public float TouchLift = 0.9f;
        public float CameraFov = 28f;
        public float CameraPitch = 64f;
        public const int TitleDemoLevel = 9;

        Camera _cam;
        Light _sun;
        QuiltView _quilt;
        RoomView _room;
        Transform _catRoot;
        readonly List<CatView> _cats = new List<CatView>();
        Rect _trayRect;
        float _trayTopZ;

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
        int _heldFromRot;

        // camera
        Vector3 _camCenter;
        float _camDist;
        float _camYaw;
        bool _orbit;

        void Awake()
        {
            I = this;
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
            GameAudio.I?.Whoosh();
            GameUI.I.Transition(() =>
            {
                Time.timeScale = 1f;
                GameAudio.I?.Duck(false);
                LoadLevel(index, false);
                Current = State.Playing;
                GameUI.I.ShowHud(Level, Board.pawsLeft);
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
            if (next >= LevelData.All.Length) { GoToLevelSelect(); return; }
            StartLevel(next);
        }

        public void Pause()
        {
            if (Current != State.Playing) return;
            CancelDrag();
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
            Fx.I?.ClearAll();
            foreach (var c in _cats) if (c != null) Destroy(c.gameObject);
            _cats.Clear();
            _held = null; _dragging = false; _pressedCat = null; _pressedTap = null; _pressedWish = null;

            LevelIndex = index;
            Level = LevelData.All[index];
            Board = new Board(Level);
            var mood = Palette.ChapterMood(Level.chapter);
            Look.ApplyMood(mood, _sun);
            _cam.backgroundColor = Color.Lerp(Palette.Wall, mood.sky, 0.25f);
            _quilt.Build(Board, mood, index * 131 + 7);

            for (int i = 0; i < Level.cats.Length; i++)
            {
                var go = new GameObject("Cat_" + Level.cats[i].name);
                go.transform.SetParent(_catRoot, false);
                var cv = go.AddComponent<CatView>();
                cv.Init(Level.cats[i], i);
                int startRot = demo || index == 0 ? Level.cats[i].solRot : (Level.cats[i].solRot + 1 + i) % 4;
                cv.Rot = startRot;
                _cats.Add(cv);
            }
            foreach (var cv in _cats) cv.BuildBubbles(_cats.ToArray());

            // tray area under the bed
            _trayTopZ = Layout.TrayTopZ(Board.H);
            ComputeTrayRect();
            if (demo) _trayRect = new Rect(-2.4f, _trayTopZ - 1.5f, 4.8f, 1.3f);
            _room.Build(Board.W, Board.H, Level.chapter, mood, _trayRect);

            if (demo)
            {
                foreach (var cv in _cats) PlaceInstant(cv, cv.Def.solAnchor, cv.Def.solRot);
                foreach (var cv in _cats) cv.ShowBubbles(false);
                Evaluate(false);
            }
            else
            {
                LayoutTray(true);
                StartCoroutine(SpawnCats());
            }
            GameAudio.I?.SetChapterAmbience(Level.chapter);

            _orbit = demo;
            FrameCamera(true, demo);
            _room.OrientBeams(_cam);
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
            if (Random.value < 0.8f) GameAudio.I?.Mew();
        }

        void PlaceInstant(CatView cv, Vector2Int anchor, int rot)
        {
            cv.Rot = rot;
            var cells = cv.CurrentCells(anchor, rot);
            Board.SetOcc(cells, cv.Index);
            cv.Placed = true;
            cv.Anchor = anchor;
            UpdatePillowFlags(cv);
            cv.SurfaceY = 0.08f;
            cv.Teleport(_quilt.Cell(anchor), rot, 1f);
        }

        void ComputeTrayRect()
        {
            // biggest waiting-cat scale that keeps the rug compact
            float[] scales = { 0.86f, 0.78f, 0.7f, 0.62f, 0.56f };
            float maxH = Mathf.Max(2.7f, Board.H * 0.62f);
            float h = 0f, w = 0f;
            foreach (var s in scales)
            {
                TrayScale = s;
                PackTray(_cats, s, out h, out w);
                if (h <= maxH) break;
            }
            _trayRect = new Rect(-w * 0.5f, _trayTopZ - h - 0.2f, w, h + 0.2f);
        }

        // shelf-pack cats (in their current rotation) into centred rows below the bed
        List<Vector3> PackTray(List<CatView> list, float s, out float totalH, out float maxRowW)
        {
            float maxW = Mathf.Max(Board.W + 1.6f, 6.4f);
            const float gap = 0.32f;
            var rows = new List<List<int>>();
            var rowW = new List<float>();
            var rowH = new List<float>();
            var cur = new List<int>();
            float x = 0f, rh = 0f;
            for (int i = 0; i < list.Count; i++)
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
            float z = _trayTopZ - 0.3f;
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
                    pos[i] = new Vector3(rx - mn.x * s, Layout.FloorY + 0.03f, top - mx.y * s);
                    rx += w + gap;
                }
                z -= rowH[r] + gap;
            }
            totalH = (_trayTopZ - 0.3f) - z;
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
                cv.SurfaceY = Layout.FloorY + 0.02f;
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
            float aspect = Mathf.Max(0.3f, (float)Screen.width / Mathf.Max(1, Screen.height));
            float tanV = Mathf.Tan(CameraFov * 0.5f * Mathf.Deg2Rad);
            Vector2 vmin = new Vector2(0.03f, titleLayout ? 0.1f : 0.02f), vmax = new Vector2(0.97f, titleLayout ? 0.74f : 0.83f);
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

        void ApplyCamera(float yaw)
        {
            Vector3 fwd0 = Quaternion.Euler(CameraPitch, 0f, 0f) * Vector3.forward;
            Vector3 p0 = _camCenter - fwd0 * _camDist;
            // orbit around the point where the centre view ray meets the bed plane
            float t = Mathf.Abs(fwd0.y) > 1e-4f ? -p0.y / fwd0.y : _camDist;
            Vector3 focus = p0 + fwd0 * t;
            _cam.transform.position = focus + Quaternion.Euler(0f, yaw, 0f) * (p0 - focus);
            _cam.transform.rotation = Quaternion.Euler(CameraPitch, yaw, 0f);
        }

        // ------------------------------------------------------------------ update / input
        void Update()
        {
            if (_orbit)
            {
                _camYaw = Mathf.Sin(Time.unscaledTime * 0.28f) * 12f;
                ApplyCamera(_camYaw);
            }
            else if (Mathf.Abs(_camYaw) > 0.01f)
            {
                _camYaw = Mathf.Lerp(_camYaw, 0f, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
                ApplyCamera(_camYaw);
            }

            HandleBackButton();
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
        }

        void HandleBackButton()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            switch (Current)
            {
                case State.Playing: Pause(); break;
                case State.Paused: Resume(); break;
                case State.LevelSelect: GoToTitle(); break;
                case State.Won: GoToLevelSelect(); break;
                case State.Title: Application.Quit(); break;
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
                if (cv != null) { _pressedCat = cv; return; }
                var tap = h.collider.GetComponent<TapTag>();
                if (tap != null) { _pressedTap = tap; return; }
            }
        }

        float DragThreshold => Mathf.Max(14f, Screen.height * 0.018f);

        void OnMove(Vector2 pos)
        {
            if (_pressedCat != null && !_dragging && (pos - _pressPos).magnitude > DragThreshold)
                BeginDrag(_pressedCat, _pressPos);
            if (_dragging && _held != null) UpdateDrag(pos);
        }

        void OnRelease(Vector2 pos)
        {
            bool tap = (pos - _pressPos).magnitude <= DragThreshold && Time.unscaledTime - _pressTime < 0.45f;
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
            _dragging = true;
            _held = cv;
            _heldFromRot = cv.Rot;
            if (cv.Placed)
            {
                Board.ClearOcc(cv.Index);
                cv.Placed = false;
                cv.HeadOnPillow = cv.OnPillow = false;
                Evaluate(false);
            }
            Vector3 g = GroundPoint(startPos);
            Vector3 p = cv.Position; p.y = 0f;
            _grabOffset = Vector3.ClampMagnitude((p - g) / Mathf.Max(0.3f, cv.Scale), 1.1f);
            cv.SetHeld(true);
            cv.SurfaceY = 0.08f;
            cv.MoveTo(cv.Position, 1f, false);
            GameAudio.I?.Pick();
            Haptics.Light();
            if (Random.value < 0.35f) GameAudio.I?.Mew();
            UpdateDrag(startPos);
            LayoutTray(false);
        }

        void UpdateDrag(Vector2 pos)
        {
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
                    if (!Board.CanPlace(cells, _held.Index)) continue;
                    Vector3 c = _quilt.Cell(a);
                    float d = new Vector2(c.x - target.x, c.z - target.z).magnitude;
                    if (d < bestD && d < 0.8f) { bestD = d; best = a; valid = true; }
                }
            var show = _held.CurrentCells(best, _held.Rot);
            int inside = 0;
            foreach (var c in show) if (Board.In(c) && Board.Exists(c)) inside++;
            bool over = inside > 0;
            if (over)
            {
                _quilt.ShowPreview(show, valid);
                if (valid && (!_previewValid || best != _previewAnchor)) Haptics.Light();
            }
            else _quilt.HidePreview();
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
            if (_previewValid) Place(cv, _previewAnchor, cv.Rot, true);
            else
            {
                ReturnToTray(cv);
                if (_previewShown) { GameAudio.I?.Deny(); cv.Nope(); }
            }
            _previewValid = false;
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
        }

        void Place(CatView cv, Vector2Int anchor, int rot, bool fromDrop)
        {
            Board.ClearOcc(cv.Index);
            var cells = cv.CurrentCells(anchor, rot);
            Board.SetOcc(cells, cv.Index);
            cv.Placed = true;
            cv.Anchor = anchor;
            if (cv.Rot != rot) cv.SetRotation(rot, false);
            UpdatePillowFlags(cv);
            cv.SurfaceY = 0.08f;
            cv.MoveTo(_quilt.Cell(anchor), 1f, !fromDrop, 0.6f);
            if (fromDrop) cv.Land(1f);
            Fx.I?.Puff(_quilt.Cell(anchor) + Vector3.up * 0.15f, 7, 0.7f);
            GameAudio.I?.Drop();
            Haptics.Medium();
            LayoutTray(false);
            Evaluate(true);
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
            Board.ClearOcc(cv.Index);
            cv.Placed = false;
            cv.HeadOnPillow = cv.OnPillow = false;
            cv.SurfaceY = Layout.FloorY + 0.02f;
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
        }

        void RotateCat(CatView cv)
        {
            int nr = (cv.Rot + 1) % 4;
            if (!cv.Placed)
            {
                cv.SetRotation(nr);
                GameAudio.I?.Rotate();
                Haptics.Light();
                LayoutTray(false);
                return;
            }
            Vector2Int[] kicks = { Vector2Int.zero, new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(1, 1), new Vector2Int(-1, -1), new Vector2Int(1, -1), new Vector2Int(-1, 1) };
            foreach (var k in kicks)
            {
                var a = cv.Anchor + k;
                var cells = cv.CurrentCells(a, nr);
                if (!Board.CanPlace(cells, cv.Index)) continue;
                Board.ClearOcc(cv.Index);
                Board.SetOcc(cells, cv.Index);
                cv.SetRotation(nr);
                cv.Anchor = a;
                UpdatePillowFlags(cv);
                cv.MoveTo(_quilt.Cell(a), 1f, false);
                GameAudio.I?.Rotate();
                Haptics.Light();
                Evaluate(true);
                return;
            }
            cv.Nope();
            GameAudio.I?.Deny();
        }

        void HandleTap(TapTag tag)
        {
            switch (tag.Kind)
            {
                case TapKind.Clutter: Tidy(tag.Cell); break;
                case TapKind.Ghost: Untidy(tag.Cell); break;
                case TapKind.FlapOpen: Unfold(tag.Flap); break;
                case TapKind.FlapClose: Fold(tag.Flap); break;
            }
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
            for (int i = 0; i < _cats.Count; i++) cats[i] = _cats[i].BoardCells;
            bool met = wt.Cat.Placed && Board.WishMet(wt.Wish, wt.Cat.Index, cats);
            GameUI.I.ShowWishCard(GameUI.WishText(wt.Cat, wt.Wish, _cats), CatView.IconFor(wt.Wish.type), met);
            GameAudio.I?.Click();
        }

        // ------------------------------------------------------------------ rules
        void Evaluate(bool feedback)
        {
            var cellsOf = new Vector2Int[_cats.Count][];
            for (int i = 0; i < _cats.Count; i++) cellsOf[i] = _cats[i].BoardCells;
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
                    if (wishes.Length > 0) { GameAudio.I?.Wish(); Haptics.Light(); }
                    GameAudio.I?.Purr();
                }
                allHappy &= cv.Placed && cv.AllMet;
            }
            if (allHappy && Current == State.Playing && _cats.Count > 0) StartCoroutine(WinSequence());
        }

        IEnumerator WinSequence()
        {
            Current = State.Won;
            SaveData.MarkDone(Level.id);
            yield return new WaitForSeconds(0.25f);
            GameUI.I.Flash();
            GameAudio.I?.Win();
            Haptics.Success();
            Fx.I?.Confetti(_quilt.QuiltBounds.center, Mathf.Max(Board.W, Board.H) * 0.5f, 46);
            for (int i = 0; i < _cats.Count; i++)
            {
                _cats[i].Celebrate(i * 0.05f);
                Fx.I?.Hearts(_cats[i].HeadWorld + Vector3.up * 0.3f, 2);
            }
            yield return new WaitForSeconds(0.4f);
            GameAudio.I?.Mew();
            yield return new WaitForSeconds(0.9f);
            GameUI.I.ShowWin(Level, LevelIndex + 1 < LevelData.All.Length, _cats.Count);
        }

        // ------------------------------------------------------------------ hints
        public void Hint()
        {
            if (Current != State.Playing) return;
            CancelDrag();
            CatView target = null;
            foreach (var cv in _cats)
            {
                if (!SameCells(cv)) { target = cv; break; }
            }
            if (target == null) return;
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
            if (!Board.CanPlace(sol, target.Index)) { _quilt.ShowHint(sol, 2.5f); return; }
            if (target.Placed) Board.ClearOcc(target.Index);
            target.SetRotation(target.Def.solRot);
            Place(target, target.Def.solAnchor, target.Def.solRot, false);
            _quilt.ShowHint(sol, 1.6f);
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
            var set = new HashSet<Vector2Int>(a);
            foreach (var c in b) if (!set.Contains(c)) return false;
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
