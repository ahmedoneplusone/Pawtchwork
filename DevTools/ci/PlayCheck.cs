using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Pawtchwork;
using UnityEngine;
using UnityEngine.UI;

// Only ever copied into Assets on the GitHub machine (Assets/CiOnly). Plays the game by itself, takes screenshots, solves
// every level and measures whether anything the game says covers a button, a cat face or the mat.
public sealed class PlayCheck : MonoBehaviour
{
    const string Dir = "/tmp/shots";
    static readonly StringBuilder Log = new StringBuilder();
    static readonly HashSet<string> Seen = new HashSet<string>();
    static int _errors, _overlaps;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        Directory.CreateDirectory(Dir);
        PlayerPrefs.DeleteAll();
        SaveData.FullGame = true;
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Log || t == LogType.Warning) return;
            _errors++;
            if (Seen.Add(m)) Say("ERROR " + m + "\n" + st);
        };
        var go = new GameObject("PlayCheck");
        DontDestroyOnLoad(go);
        go.AddComponent<PlayCheck>();
    }

    static void Say(string s) { Log.AppendLine(s); File.WriteAllText(Dir + "/report.txt", Log.ToString()); }
    static GameController G => GameController.I;
    static GameUI U => GameUI.I;
    static object W(float s) => new WaitForSecondsRealtime(s);

    IEnumerator Size(int w, int h) { Screen.SetResolution(w, h, FullScreenMode.Windowed); yield return W(0.6f); }

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        var t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Dir + "/" + name + ".png", t.EncodeToPNG());
        Destroy(t);
    }

    IEnumerator Level(int i)
    {
        G.StartLevel(i);
        float end = Time.realtimeSinceStartup + 12f;
        yield return null;
        while (Time.realtimeSinceStartup < end && !(G.LevelIndex == i && G.Current == GameController.State.Playing)) yield return null;
        if (G.LevelIndex != i || G.Current != GameController.State.Playing) Say("NOT STARTED " + i + " state " + G.Current);
        yield return W(1.0f);
    }

    // ---------------------------------------------------------------- measuring
    static Rect Box(RectTransform rt)
    {
        var c = new Vector3[4]; rt.GetWorldCorners(c);
        float x0 = 1e6f, y0 = 1e6f, x1 = -1e6f, y1 = -1e6f;
        foreach (var p in c) { x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); }
        return Rect.MinMaxRect(x0, y0, x1, y1);
    }

    static bool On(Transform t)
    {
        if (t == null || !t.gameObject.activeInHierarchy) return false;
        var g = t.GetComponent<CanvasGroup>();
        return g == null || g.alpha > 0.01f;
    }

    static Rect MatBox()
    {
        var b = G.MatBounds; var cam = G.Cam;
        float x0 = 1e6f, y0 = 1e6f, x1 = -1e6f, y1 = -1e6f;
        for (int i = 0; i < 4; i++)
        {
            var p = cam.WorldToScreenPoint(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, 0f, (i & 2) == 0 ? b.min.z : b.max.z));
            x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
        }
        return Rect.MinMaxRect(x0, y0, x1, y1);
    }

    static Transform Hud() { foreach (var t in FindObjectsByType<RectTransform>()) if (t.name == "Hud") return t; return null; }

    void Check(string where)
    {
        var hud = Hud();
        if (hud == null) { Say("no hud: " + where); return; }
        var talk = new List<(string, Rect)>();
        foreach (var n in new[] { "Tip", "WishCard" }) { var t = hud.Find(n); if (On(t)) talk.Add((n, Box((RectTransform)t))); }
        var toast = hud.parent.Find("Toast"); if (On(toast)) talk.Add(("Toast", Box((RectTransform)toast)));
        var note = hud.Find("Coach/Note"); if (On(note)) talk.Add(("Note", Box((RectTransform)note)));
        var keep = new List<(string, Rect)>();
        foreach (var n in new[] { "Menu", "Hint", "Undo", "Photo", "Scene", "Paws", "TitleCard" }) { var t = hud.Find(n); if (On(t)) keep.Add((n, Box((RectTransform)t))); }
        var strip = hud.Find("CatStrip");
        if (strip != null) foreach (Transform c in strip) if (On(c)) keep.Add((c.name, Box((RectTransform)c)));
        var mat = MatBox();
        foreach (var a in talk)
        {
            foreach (var b in keep) Hit(where, a, b);
            if (a.Item1 != "Note") Hit(where, a, ("Mat", mat));
            if (a.Item2.xMin < 0 || a.Item2.yMin < 0 || a.Item2.xMax > Screen.width || a.Item2.yMax > Screen.height) { _overlaps++; Say("OFF SCREEN " + where + " " + a.Item1); }
        }
        foreach (var b in keep) Hit(where, ("Mat", mat), b);
        for (int i = 0; i < keep.Count; i++) for (int j = i + 1; j < keep.Count; j++) Hit(where, keep[i], keep[j]);
        if (mat.xMin < 0 || mat.yMin < 0 || mat.xMax > Screen.width) { _overlaps++; Say("MAT OFF SCREEN " + where + " " + mat); }
    }

    static void Hit(string where, (string, Rect) a, (string, Rect) b)
    {
        float w = Mathf.Min(a.Item2.xMax, b.Item2.xMax) - Mathf.Max(a.Item2.xMin, b.Item2.xMin), h = Mathf.Min(a.Item2.yMax, b.Item2.yMax) - Mathf.Max(a.Item2.yMin, b.Item2.yMin);
        if (w <= 1f || h <= 1f) return;
        _overlaps++;
        Say("OVERLAP " + where + ": " + a.Item1 + " x " + b.Item1 + " " + w.ToString("0") + "x" + h.ToString("0"));
    }

    // ---------------------------------------------------------------- the run
    IEnumerator Start()
    {
        AudioListener.volume = 0f;
        yield return Size(1080, 1920);
        yield return W(4f);
        Say("gpu " + SystemInfo.graphicsDeviceName + " | screen " + Screen.width + "x" + Screen.height);
        U.ShowOwnCat(false);
        yield return W(1f);
        yield return Shot("00_title");

        bool quick = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-quick") >= 0;

        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-few") >= 0)
        {
            // just the map and the left-handed bulb note, waited for as long as they need
            float t0 = Time.realtimeSinceStartup;
            G.GoToLevelSelect();
            var fade = (CanvasGroup)typeof(GameUI).GetField("_fade", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(U);
            yield return W(1f);
            while (fade.alpha > 0.01f && Time.realtimeSinceStartup - t0 < 120f) yield return null;
            Say("map open after " + (Time.realtimeSinceStartup - t0).ToString("0.0") + " s, state " + G.Current + ", curtain " + fade.alpha);
            yield return W(2f); yield return Shot("60_map");
            SaveData.LeftHanded = true; U.SendMessage("ApplyHanded");
            yield return Level(11); yield return W(4f);
            U.CoachButton("Hint", Loc.T("Stuck? Tap the bulb and a cat hops into its spot."), 60f); yield return W(2f);
            Say("left-handed note showing " + U.CoachShowing); Check("left-handed bulb note"); yield return Shot("61_left_handed_note");
            Say("DONE errors " + _errors + " overlaps " + _overlaps);
            Application.Quit(0);
            yield break;
        }

        // the first level's notes
        yield return Level(0);
        yield return W(2.6f);
        Check("1-1 turn note"); yield return Shot("01_level_1-1_note");
        U.CoachButton("Hint", Loc.T("Stuck? Tap the bulb and a cat hops into its spot."), 7f);
        yield return W(0.7f);
        Check("bulb note"); yield return Shot("02_bulb_note");

        // tips, wish cards and short notes in different places
        int k = 0;
        foreach (int i in new[] { 1, 11, 20, 45, 111, 113, 120 })
        {
            yield return Level(i);
            yield return W(3.2f);
            Check(G.Level.id + " tip"); yield return Shot("1" + k + "_tip_" + G.Level.id);
            if (k < 3)
            {
                G.PeekCat(0); yield return W(0.6f);
                Check(G.Level.id + " wish"); yield return Shot("1" + k + "_wish_" + G.Level.id);
                U.Toast("No Helping Paws left. Tap a tidied spot or a fold tab to take one back."); yield return W(0.5f);
                Check(G.Level.id + " toast"); yield return Shot("1" + k + "_toast_" + G.Level.id);
            }
            k++;
        }
        // a win, from a level with several cats
        yield return Level(11);
        for (int i = 0; i < 14 && G.Current == GameController.State.Playing; i++) { G.Hint(); yield return W(0.25f); }
        yield return W(1.6f); yield return Shot("20_win_cats");
        yield return W(3.5f); yield return Shot("21_win_card");

        // left-handed, larger text, a tall phone, a tablet
        SaveData.LeftHanded = true; U.SendMessage("ApplyHanded");
        yield return Level(11); yield return W(3f); Check("left-handed tip"); foreach (var n in new[] { "Menu", "Hint", "Undo" }) { var b = Box((RectTransform)Hud().Find(n)); Say("left-handed " + n + " " + b); if (b.xMin < 0 || b.xMax > Screen.width) { _overlaps++; Say("BUTTON OFF SCREEN " + n); } } yield return Shot("30_left_handed");
        U.CoachButton("Hint", Loc.T("Stuck? Tap the bulb and a cat hops into its spot."), 7f); yield return W(0.7f);
        Check("left-handed bulb note"); yield return Shot("31_left_handed_note");
        SaveData.LeftHanded = false; U.SendMessage("ApplyHanded");
        SaveData.BigText = true; U.SendMessage("ApplyTextScale", true);
        yield return Level(120); yield return W(3f); Check("larger text"); yield return Shot("32_larger_text");
        SaveData.BigText = false; U.SendMessage("ApplyTextScale", true);
        yield return Size(1080, 2337);
        yield return Level(11); yield return W(3f); Check("tall phone"); yield return Shot("33_tall_phone");
        yield return Size(1536, 2048);
        yield return Level(11); yield return W(3f); Check("tablet"); yield return Shot("34_tablet");
        yield return Size(1080, 1920);

        // the other rooms
        G.GoToLevelSelect(); yield return W(8f); yield return Shot("40_map");
        G.GoToTitle(); yield return W(2.5f); U.ShowSettings(true); yield return W(1f); yield return Shot("41_settings"); U.ShowSettings(false); yield return W(0.6f);
        U.ShowAlbum(true); yield return W(1.2f); yield return Shot("42_album"); U.ShowAlbum(false); yield return W(0.6f);
        U.ShowDaily(true); yield return W(1.2f); yield return Shot("43_daily"); U.ShowDaily(false); yield return W(0.6f);
        U.ShowCatShow(true); yield return W(1.2f); yield return Shot("44_cat_show"); U.ShowCatShow(false); yield return W(0.6f);
        U.ShowMemories(true); yield return W(1.2f); yield return Shot("45_memory_box"); U.ShowMemories(false); yield return W(0.6f);
        SaveData.SetStudioCats(new List<int> { 0, 1, 2, 3 });
        G.StartStudio(); yield return W(3f); U.ShowTip(Loc.T("Cardboard boxes! A cat in a box must fit all the way inside it. If it fits, it sits.")); yield return W(1.5f);
        Check("studio"); yield return Shot("46_studio");
        G.LeaveStudio(); yield return W(2.5f);
        G.GoHome(); yield return W(10f); yield return Shot("47_cat_home"); G.LeaveHome(); yield return W(2.5f);

        // the recordings
        Say("mews " + Resources.LoadAll<AudioClip>("Audio/Cat").Length + " cat clips load");

        // every level, small and quick: its tip and a wish card measured, then solved with the bulb
        yield return Size(540, 960);
        int won = 0, all = 0;
        var list = new List<int>();
        if (quick) { list.AddRange(new[] { 49, 97, 107, 117, 127 }); }
        else {
        for (int i = 0; i < LevelData.All.Length; i++) list.Add(i);
        for (int i = 0; i < LevelData.Show.Length; i++) list.Add(2000 + i);
        for (int i = 0; i < LevelData.Daily.Length; i += 6) list.Add(1000 + i);
        }
        foreach (int i in list)
        {
            all++;
            yield return Level(i);
            string id = G.Level.id;
            if (!string.IsNullOrEmpty(G.Level.tip)) U.ShowTip(Loc.T(G.Level.tip));
            yield return W(quick ? 3f : 1.5f); Check(id + " tip");      // the camera has settled
            for (int c = 0; c < G.Cats.Count; c++) { G.PeekCat(c); yield return null; yield return null; Check(id + " wish " + c); }
            for (int h = 0; h < 16 && G.Current == GameController.State.Playing; h++) { G.Hint(); yield return W(0.12f); }
            float end = Time.realtimeSinceStartup + 4f;
            while (G.Current == GameController.State.Playing && Time.realtimeSinceStartup < end) yield return null;
            if (G.Current == GameController.State.Won) won++; else Say("NOT WON " + id + " state " + G.Current);
        }
        Say("levels won " + won + " of " + all);

        // long and right-to-left languages
        foreach (var lang in new[] { "de", "fr", "es", "ru", "tr", "ar", "hi", "ja" })
        {
            Loc.Choose(lang);
            foreach (int i in new[] { 11, 111, 120 })
            {
                yield return Level(i);
                U.ShowTip(Loc.T(G.Level.tip ?? "")); yield return W(0.5f); Check(lang + " " + G.Level.id + " tip");
                G.PeekCat(0); yield return W(0.4f); Check(lang + " " + G.Level.id + " wish");
            }
            if (lang == "de") yield return Shot("50_german");
        }
        Say("DONE errors " + _errors + " overlaps " + _overlaps);
        Application.Quit(0);
    }
}
