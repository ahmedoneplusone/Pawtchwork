using System.Collections;
using UnityEngine;

namespace Pawtchwork
{
    // Wallpapers (the Cat Album's Wallpapers page, GameUI10.cs): the last level of every chapter, solved, its cats fast
    // asleep and dreaming, full screen with the quilt a little below the middle (clear of a lock screen's clock). The
    // time of day can be changed (the beach is only ever seen in the morning or at night). Save renders the camera
    // alone, at the phone's own resolution, and hands the picture to the share sheet (Save Image / Pictures). The cats
    // can still be petted. The previews on the page are baked in the editor (BakeWallpapers).
    public sealed partial class GameController
    {
        public static int WallCount => LevelData.ChapterNames.Length;      // one for every chapter
        bool _wallView, _wallBake;
        Setting? _sceneOverride;
        float _aspectOverride;
        int _wallIndex;

        public bool WallView => _wallView;

        // chapter k + 1's last level
        public static int WallLevel(int k) => Mathf.Clamp(k * 10 + 9, 0, LevelData.All.Length - 1);

        public void ViewWallpaper(int k)
        {
            int index = WallLevel(k);
            GameAudio.I?.Whoosh();
            GameUI.I.Transition(() =>
            {
                Time.timeScale = 1f;
                OpenWallpaper(index, Setting.ForIndex(index));
                GameUI.I.ShowWallBar(true);
            });
        }

        void OpenWallpaper(int index, Setting scene)
        {
            _sceneOverride = scene;
            LoadLevel(index, true);
            Current = State.Title;
            _wallView = true;
            _wallIndex = index;
            foreach (var cv in _cats) cv.NapNow();
            FrameCamera(true, true);
        }

        // morning, afternoon, sunset, night, morning... (the beach: morning and night)
        public void NextWallTime()
        {
            if (!_wallView) return;
            var s = Scene;
            var t = s.time;
            do t = t == DayTime.Morning ? DayTime.Afternoon : t == DayTime.Afternoon ? DayTime.Sunset : t == DayTime.Sunset ? DayTime.Night : DayTime.Morning;
            while (s.place == Pawtchwork.Place.Beach && t != DayTime.Morning && t != DayTime.Night);
            var next = new Setting(s.place, t);
            int index = _wallIndex;
            GameAudio.I?.Whoosh();
            GameUI.I.Transition(() => { OpenWallpaper(index, next); GameUI.I.ShowWallBar(true); });
        }

        public void LeaveWallpaper()
        {
            if (!_wallView) return;
            GameAudio.I?.Whoosh();
            GameUI.I.Transition(() =>
            {
                LoadLevel(TitleDemoLevel, true);
                Current = State.Title;
                GameUI.I.ShowTitle();
                GameUI.I.ShowWallpapers(true, false);
            });
        }

        public void SaveWallpaper()
        {
            if (!_wallView) return;
            StartCoroutine(WallShot());
        }

        IEnumerator WallShot()
        {
            foreach (var cv in _cats) cv.PopDream();
            yield return new WaitForEndOfFrame();
            int w = Screen.width, h = Screen.height;
            float k = Mathf.Min(1f, 2800f / Mathf.Max(1, Mathf.Max(w, h)));
            w = Mathf.Max(64, Mathf.RoundToInt(w * k));
            h = Mathf.Max(64, Mathf.RoundToInt(h * k));
            var tex = RenderView(w, h);
            Share.Send(tex, Loc.T(Share.Text), "wallpaper");
            Destroy(tex);
            Haptics.Light();
            GameAudio.I?.Pop();
            GameUI.I.WallSaved();
        }

        // your own cat was just made or changed (GameUI13.cs): the title quilt takes it in at once, with a puff
        public void ShowOwnCatOnTitle()
        {
            if (Current != State.Title || _wallView || LevelIndex != TitleDemoLevel) return;
            LoadLevel(TitleDemoLevel, true);
            Current = State.Title;
            if (_cats.Count == 0) return;
            var cv = _cats[0];
            Fx.I?.Puff(cv.HeadWorld + Vector3.up * 0.2f, 8, 0.7f);
            Fx.I?.Hearts(cv.HeadWorld + Vector3.up * 0.3f, 3);
            cv.SayHello();
        }

        // the camera alone (none of the buttons) into a picture of this size
        Texture2D RenderView(int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var keep = _cam.targetTexture;
            _cam.targetTexture = rt;
            _cam.Render();
            _cam.targetTexture = keep;
            _cam.ResetAspect();
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

#if UNITY_EDITOR
        // the previews on the Wallpapers page: every wallpaper as its level is (at night), framed for a phone, into
        // Resources/Walls/wall_N.png. In play mode: GameUI.I.StartCoroutine(GameController.I.BakeWallpapers()) - on
        // another object, as loading a level stops the controller's own coroutines
        public const int WallPreviewW = 400, WallPreviewH = 675;
        public IEnumerator BakeWallpapers()
        {
            string dir = System.IO.Path.Combine(Application.dataPath, "Pawtchwork/Resources/Walls");
            System.IO.Directory.CreateDirectory(dir);
            _aspectOverride = (float)WallPreviewW / WallPreviewH;
            _wallBake = true;          // the previews show the game's own cats (not the player's own cat)
            for (int k = 0; k < WallCount; k++)
            {
                int index = WallLevel(k);
                OpenWallpaper(index, Setting.ForIndex(index));
                for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime) yield return null;
                foreach (var cv in _cats) cv.PopDream();
                yield return new WaitForEndOfFrame();
                FrameCamera(true, true);
                var tex = RenderView(WallPreviewW * 2, WallPreviewH * 2);
                var small = Downsample(tex);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "wall_" + k + ".png"), small.EncodeToPNG());
                Destroy(tex);
                Destroy(small);
            }
            _aspectOverride = 0f;
            _wallBake = false;
            LoadLevel(TitleDemoLevel, true);
            Current = State.Title;
            GameUI.I.ShowTitle();
            UnityEditor.AssetDatabase.Refresh();
            Debug.Log("[Walls] baked " + WallCount + " previews into " + dir);
        }

        // rendered at twice the size and halved, so the preview is smooth
        static Texture2D Downsample(Texture2D big)
        {
            int w = big.width / 2, h = big.height / 2;
            var src = big.GetPixels();
            var dst = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y * 2) * big.width + x * 2;
                    dst[y * w + x] = (src[i] + src[i + 1] + src[i + big.width] + src[i + big.width + 1]) * 0.25f;
                }
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.SetPixels(dst);
            t.Apply();
            return t;
        }
#endif
    }
}
