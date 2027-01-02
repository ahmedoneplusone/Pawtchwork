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
    static bool _keepBoard;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        Directory.CreateDirectory(Dir);
        PlayerPrefs.DeleteAll();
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
        if (!_keepBoard) SaveData.Board = "";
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
        foreach (var n in new[] { "Menu", "Hint", "Undo", "Redo", "Photo", "Scene", "Paws", "TitleCard" }) { var t = hud.Find(n); if (On(t)) keep.Add((n, Box((RectTransform)t))); }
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

    // ---------------------------------------------------------------- a tour for a design review: no checks, just pictures
    const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
    static object Call(object o, string name, params object[] a)
    {
        foreach (var mi in o.GetType().GetMethods(Any)) if (mi.Name == name && mi.GetParameters().Length == a.Length) return mi.Invoke(o, a);
        Say("no method " + name); return null;
    }

    IEnumerator Open(string shot, string method, params object[] rest)
    {
        var a = new List<object> { true }; a.AddRange(rest);
        Call(U, method, a.ToArray()); yield return W(1.4f); yield return Shot(shot);
        Call(U, method, a.Count == 1 ? new object[] { false } : new object[] { false, false }); yield return W(0.6f);
    }

    IEnumerator WaitWin(float most)
    {
        for (int i = 0; i < 40 && G.Current == GameController.State.Playing; i++) { G.Hint(); yield return W(0.5f); }
        yield return W(most);
    }

    IEnumerator Sizes()
    {
        // how big a square is on a phone, level by level (iPhone 15 shape at a quarter size)
        yield return Size(590, 1278);
        for (int i = 0; i < LevelData.All.Length; i++)
        {
            yield return Level(i); yield return W(1.6f);
            var m = MatBox();
            float cell = Mathf.Abs(G.Cam.WorldToScreenPoint(new Vector3(1f, 0f, G.MatBounds.center.z)).x - G.Cam.WorldToScreenPoint(new Vector3(0f, 0f, G.MatBounds.center.z)).x);
            Say("size " + G.Level.id + " cats " + G.Cats.Count + " rows " + G.Level.rows.Length + " cols " + G.Level.rows[0].Length + " cellPt " + (cell * 393f / 590f).ToString("0.0") + " matW " + (m.width / Screen.width).ToString("0.00") + " matTop " + (1f - m.yMax / Screen.height).ToString("0.00") + " matBottom " + (1f - m.yMin / Screen.height).ToString("0.00"));
        }
    }

    // a try-out of an idea (prepare.sh patches the copy on the GitHub machine, never the game)
    IEnumerator Concept()
    {
        yield return Size(1080, 2340);
        foreach (int i in new[] { 38, 11, 99, 48 }) { yield return Level(i); yield return W(10f); yield return Shot("c_" + G.Level.id); }
        yield return Sizes();
        Say("DONE errors " + _errors + " overlaps " + _overlaps);
        Application.Quit(0);
    }

    IEnumerator Tour()
    {
        yield return Size(1080, 2340);
        // some progress, so the screens are not empty: five chapters done, some naps and pets, an own cat
        for (int i = 0; i < 47; i++) SaveData.MarkDone(LevelData.All[i].id, i % 5 == 3 ? 2 : i % 7 == 5 ? 1 : 3);
        for (int c = 0; c < 15; c++) for (int p = 0; p < (c * 7) % 40; p++) SaveData.AddPet(c);
        SaveData.OwnCoat = 10; SaveData.OwnName = "Luna"; SaveData.OwnBorn = "20261101"; SaveData.OwnAsked = true;
        G.GoToTitle(); yield return W(6f); yield return Shot("t00_title");
        G.GoToLevelSelect(); yield return W(9f); yield return Shot("t01_map");
        G.GoToTitle(); yield return W(4f);
        yield return Open("t02_settings", "ShowSettings");
        yield return Open("t03_album", "ShowAlbum");
        yield return Open("t04_wallpapers", "ShowWallpapers", true);
        yield return Open("t05_memory", "ShowMemories");
        yield return Open("t06_daily", "ShowDaily");
        yield return Open("t07_show", "ShowCatShow");
        yield return Open("t08_studio", "ShowStudio");
        Call(U, "ShowLetter", 0); yield return W(1.4f); yield return Shot("t10_letter"); U.CloseOpenPanel(); yield return W(0.8f);

        // every place at its different hours
        var seen = new HashSet<string>();
        for (int i = 0; i < LevelData.All.Length; i++)
        {
            var sc = Setting.ForIndex(i);
            string key = sc.place + "_" + sc.time;
            if (!seen.Add(key)) continue;
            yield return Level(i); yield return W(9.5f); yield return Shot("p_" + key + "_" + G.Level.id);
        }

        // carrying a cat, over a good spot and over a bad one
        yield return Level(23); yield return W(9f);
        var cat = G.Cats[1];
        Vector2 at = G.Cam.WorldToScreenPoint(cat.Position);
        Call(G, "BeginDrag", cat, at); yield return W(0.6f);
        cat.SetRotation(cat.Def.solRot);
        var mat = MatBox();
        for (int k = 0; k < 2; k++)
        {
            Vector2 to = k == 0 ? new Vector2(mat.center.x, mat.center.y - mat.height * 0.12f) : new Vector2(mat.xMax - mat.width * 0.1f, mat.yMin + mat.height * 0.1f);
            for (int s2 = 0; s2 < 20; s2++) { Call(G, "UpdateDrag", Vector2.Lerp(at, to, (s2 + 1) / 20f)); yield return null; }
            for (int s2 = 0; s2 < 25; s2++) { Call(G, "UpdateDrag", to); yield return null; }
            yield return Shot("d" + k + "_drag"); at = to;
        }
        Call(G, "CancelDrag"); yield return W(1f);
        G.Pause(); yield return W(1.5f); yield return Shot("d2_pause"); G.Resume(); yield return W(0.6f);

        // half solved, then won, with time for everything to come to rest
        int n = 0;
        foreach (int i in new[] { 11, 27, 38, 124 })
        {
            yield return Level(i); yield return W(2f);
            for (int h = 0; h < 6; h++) { G.Hint(); yield return W(1.3f); }
            yield return W(6f); yield return Shot("w" + n + "_half_" + G.Level.id);
            yield return WaitWin(1.2f); yield return Shot("w" + n + "_win1_" + G.Level.id);
            yield return W(14f); yield return Shot("w" + n + "_win2_" + G.Level.id);
            n++;
        }
        G.GoHome(); yield return W(10f); yield return Shot("h0_home");
        yield return Open("h1_decor", "ShowDecor"); G.LeaveHome(); yield return W(3f);

        yield return Sizes();
        Say("DONE errors " + _errors + " overlaps " + _overlaps);
        Application.Quit(0);
    }

    // ---------------------------------------------------------------- a list of steps from a file, for trying things out:
    // size w h | lv 4-9 | daily n | wait s | shot name | ui Method args | g Method args | hint n | place cat | drag cat x z | rot cat r | drop | check name | lang de | prog levels
    static object Arg(string a) => a == "true" ? true : a == "false" ? (object)false : int.TryParse(a, out int i) ? i : float.TryParse(a, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : a;
    IEnumerator Script(string file)
    {
        yield return W(3f);
        U.ShowOwnCat(false);
        foreach (var raw in File.ReadAllLines(file))
        {
            var p = raw.Trim().Split(' ');
            if (p[0].Length == 0 || p[0][0] == '#') continue;
            var rest = new List<object>(); for (int i = 1; i < p.Length; i++) rest.Add(Arg(p[i]));
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            switch (p[0])
            {
                case "size": yield return Size(int.Parse(p[1]), int.Parse(p[2])); break;
                case "wait": yield return W(float.Parse(p[1], ci)); break;
                case "speed": Time.timeScale = float.Parse(p[1], ci); break;
                case "shot": yield return Shot(p[1]); break;
                case "lv": yield return Level(int.TryParse(p[1], out int raw0) ? raw0 : System.Array.FindIndex(LevelData.All, l => l.id == p[1])); break;
                case "ui": case "g":
                {
                    object o = p[0] == "ui" ? (object)U : G; string m = p[1]; rest.RemoveAt(0);
                    object r = null;
                    try { r = Call(o, m, rest.ToArray()); } catch (System.Exception e) { _errors++; Say("FAILED " + raw + ": " + (e.InnerException ?? e)); }
                    if (r != null && !(r is IEnumerator)) Say(raw + " -> " + r);
                    break;
                }
                case "hint": for (int i = 0; i < int.Parse(p[1]); i++) { G.Hint(); yield return W(0.25f); G.Hint(); yield return W(0.9f); } break;
                case "win": for (int i = 0; i < 60 && G.Current == GameController.State.Playing; i++) { G.Hint(); yield return W(0.15f); } break;
                case "check": Check(p[1]); break;
                case "lang": Loc.Choose(p[1]); yield return W(0.5f); break;
                case "prog":
                    for (int i = 0; i < int.Parse(p[1]); i++) SaveData.MarkDone(LevelData.All[i].id, i % 5 == 3 ? 2 : i % 7 == 5 ? 1 : 3);
                    for (int c = 0; c < 15; c++) for (int k = 0; k < (c * 7) % 40; k++) SaveData.AddPet(c);
                    break;
                case "keep": _keepBoard = p[1] == "1"; break;
                case "chapter":     // chapter n near: the map's picture of chapter n, from the level on the screen
                    File.WriteAllBytes(Dir + "/ch_" + p[1] + ".png", G.Snap(2f, 1200, 600, float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture)).EncodeToPNG());
                    break;
                case "rec":         // rec name: what the player hears from now on, until "rec stop"
                    if (p[1] != "stop") { AudioListener.volume = 1f; Ear.Name = p[1]; Ear.Data.Clear(); if (_ear == null) _ear = Object.FindFirstObjectByType<AudioListener>().gameObject.AddComponent<Ear>(); Ear.On = true; }
                    else { Ear.On = false; yield return null; var f = Ear.Data.ToArray(); var bytes = new byte[f.Length * 4]; System.Buffer.BlockCopy(f, 0, bytes, 0, bytes.Length); File.WriteAllBytes(Dir + "/" + Ear.Name + ".f32", bytes); Say("rec " + Ear.Name + " " + f.Length / 2 + " at " + AudioSettings.outputSampleRate); }
                    break;
                case "dots":
                {
                    string d = "dots";
                    foreach (var n in new[] { "_albumDot", "_memDot", "_homeDot", "_decorDot", "_showDot" }) { var g = (GameObject)typeof(GameUI).GetField(n, Any).GetValue(U); d += " " + n + " " + (g != null && g.activeSelf ? "ON" : "off"); }
                    Say(d + " | " + raw); break;
                }
                case "pet": yield return Pet(int.Parse(p[1])); break;
                case "walls":       // walls from to: the previews of the Wallpapers page (size 800 1350 first)
                    for (int k = int.Parse(p[1]); k <= int.Parse(p[2]); k++)
                    {
                        int wl = GameController.WallLevel(k);
                        Call(G, "OpenWallpaper", new object[] { wl, Setting.ForIndex(wl) });
                        yield return W(3f);
                        foreach (var cv in G.Cats) cv.PopDream();
                        yield return new WaitForEndOfFrame();
                        Call(G, "FrameCamera", new object[] { true, true });
                        var wt = (Texture2D)Call(G, "RenderView", 800, 1350);
                        File.WriteAllBytes(Dir + "/wall_" + k + ".png", wt.EncodeToPNG());
                    }
                    break;
                case "state":
                {
                    int on = 0; foreach (var cv in G.Cats) if (cv.Placed) on++;
                    Say("state " + G.Current + " level " + (G.Level != null ? G.Level.id : "-") + " cats on mat " + on + "/" + G.Cats.Count);
                    break;
                }
                case "tap":         // tap cat times: quick taps on a cat
                {
                    var cv = G.Cats[int.Parse(p[1])];
                    for (int i = 0; i < int.Parse(p[2]); i++) Call(G, "TapCat", new object[] { cv });
                    break;
                }
                case "set": typeof(SaveData).GetProperty(p[1]).SetValue(null, Arg(p[2])); break;
                case "dump":        // the camera and every cat, for drawing concepts over a real picture
                {
                    var cm = Camera.main; var cp = cm.transform.position; var cf = cm.transform.forward; var cu = cm.transform.up;
                    Say(string.Format(ci, "DUMP cam {0} {1} {2} {3} {4} {5} {6} {7} {8} fov {9}", cp.x, cp.y, cp.z, cf.x, cf.y, cf.z, cu.x, cu.y, cu.z, cm.fieldOfView));
                    foreach (var cv in G.Cats)
                    {
                        var cells = new List<string>(); foreach (var c in cv.BaseCells) cells.Add(c.x + "," + c.y);
                        var tp = cv.transform.position;
                        Say(string.Format(ci, "DUMP cat {0} {1} {2} pos {3} {4} {5} yaw {6} scale {7} placed {8} body {9} cells {10}", cv.Def.name.Replace(" ", "_"), cv.Def.coat, cv.Def.shape, tp.x, tp.y, tp.z, cv.transform.eulerAngles.y, cv.transform.lossyScale.x, cv.Placed ? 1 : 0, cv.BodyCount, string.Join(";", cells)));
                    }
                    break;
                }
                case "hide":        // hide cats: only their wish bubbles stay; hide bubbles: those too
                    foreach (var cv in G.Cats)
                    {
                        if (p[1] == "bubbles") { cv.ShowBubbles(false); continue; }
                        foreach (var r in cv.GetComponentsInChildren<Renderer>(true)) if (!r.name.StartsWith("Wish") && (r.transform.parent == null || !r.transform.parent.name.StartsWith("Wish"))) r.enabled = false;
                    }
                    break;
                case "lowest":      // how low each part of each cat reaches (the floor is at -0.06)
                    foreach (var cv in GameController.I.Cats)
                    {
                        string line = cv.Def.name + " y " + cv.transform.position.y.ToString("F3") + " s " + cv.transform.lossyScale.x.ToString("F2");
                        foreach (var mf in cv.GetComponentsInChildren<MeshFilter>())
                        {
                            float lo = 99f; var verts = mf.sharedMesh.vertices; var mx = mf.transform.localToWorldMatrix;
                            foreach (var q in verts) lo = Mathf.Min(lo, mx.MultiplyPoint3x4(q).y);
                            line += " " + mf.name + " " + lo.ToString("F3");
                        }
                        Say(line);
                    }
                    break;
                case "pix":         // pix x y: everything under this pixel (from the top left)
                {
                    var cam = Camera.main;
                    var ray = cam.ScreenPointToRay(new Vector3(float.Parse(p[1]), Screen.height - float.Parse(p[2]), 0f));
                    foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                        if (r.enabled && r.bounds.IntersectRay(ray, out float dist))
                            Say("  " + r.name + " of " + (r.transform.parent != null ? r.transform.parent.name : "-") + " at " + dist.ToString("F2") + " queue " + (r.sharedMaterial != null ? r.sharedMaterial.renderQueue + " " + r.sharedMaterial.name : "") + " order " + r.sortingOrder);
                    break;
                }
                case "faces":       // the album portraits, into /tmp/shots/face_N.png
                    for (int c = 0; c < 15; c++)
                    {
                        Texture2D pic = null;
                        yield return Portrait.Make(new CatDef { name = Cast.All[c].name, coat = c, shape = "L3" }, 512, t => pic = t);
                        if (pic != null) File.WriteAllBytes(Dir + "/face_" + c + ".png", pic.EncodeToPNG()); else Say("no portrait " + c);
                    }
                    break;
                case "gear":        // pictures of the hats and collars for the own-cat page
                {
                    var plain = Look.VertexLit;
                    foreach (int h in OwnLook.HatPage)
                    {
                        if (h == 0) continue;
                        Texture2D pic = null;
                        yield return Portrait.Thing(CatModels.Get(h - OwnLook.HatOfCat, CatModels.Piece.Hat), plain, 256, t => pic = t);
                        File.WriteAllBytes(Dir + "/hat_" + h + ".png", pic.EncodeToPNG());
                    }
                    foreach (int k in OwnLook.NeckPage)
                    {
                        if (k == 0 || k == OwnLook.NeckScarf) continue;
                        Texture2D pic = null;
                        yield return Portrait.Thing(OwnLook.NeckMesh(k), plain, 256, t => pic = t);
                        File.WriteAllBytes(Dir + "/neck_" + k + ".png", pic.EncodeToPNG());
                    }
                    Texture2D sc = null;
                    yield return Portrait.Thing(CatView.ScarfWrapMesh(), plain, 256, t => sc = t);
                    File.WriteAllBytes(Dir + "/neck_" + OwnLook.NeckScarf + ".png", sc.EncodeToPNG());
                    break;
                }
                case "own": SaveData.OwnCoat = int.Parse(p[1]); SaveData.OwnName = "Luna"; SaveData.OwnBorn = "20261101"; SaveData.OwnAsked = true; break;
                case "pick": { var c = G.Cats[int.Parse(p[1])]; _hand = G.Cam.WorldToScreenPoint(c.Position); Call(G, "BeginDrag", c, _hand); yield return W(0.4f); if (p.Length > 2) c.SetRotation(int.Parse(p[2])); break; }
                case "carry":
                {
                    Vector2 to = G.Cam.WorldToScreenPoint(new Vector3(float.Parse(p[1], ci), 0f, float.Parse(p[2], ci)));
                    for (int i = 0; i < 20; i++) { Call(G, "UpdateDrag", Vector2.Lerp(_hand, to, (i + 1) / 20f)); yield return null; }
                    for (int i = 0; i < 20; i++) { Call(G, "UpdateDrag", to); yield return null; }
                    _hand = to; break;
                }
                case "say": Say(raw.Substring(4) + " | " + G.Current + " " + G.Level?.id + " placed " + CountPlaced() + " board " + SaveData.Board); break;
                default: Say("unknown step " + raw); break;
            }
        }
        Say("DONE errors " + _errors + " overlaps " + _overlaps);
        Application.Quit(0);
    }
    // a held cat has to purr for as long as it is petted, and stop when let go
    IEnumerator Pet(int cat)
    {
        var src = (AudioSource)typeof(GameAudio).GetField("_holdPurr", Any).GetValue(GameAudio.I);
        var cv = G.Cats[cat];
        Call(G, "StartPetting", cv, (Vector2)G.Cam.WorldToScreenPoint(cv.HeadWorld));
        yield return W(1.5f); float mid = src.volume;
        yield return W(2f); float late = src.volume;
        string clip = src.clip != null ? src.clip.name : "none";
        Call(G, "StopPetting"); yield return W(1.5f);
        Say("purr " + cv.Def.name + " " + clip + " volume " + mid.ToString("0.00") + " " + late.ToString("0.00") + " after " + src.volume.ToString("0.00"));
        if (mid < 0.5f || late < 0.5f || src.volume > 0.05f) { _errors++; Say("ERROR the purr of a petted cat"); }
    }

    static Ear _ear;
    sealed class Ear : MonoBehaviour
    {
        public static bool On; public static string Name; public static readonly List<float> Data = new List<float>();
        void OnAudioFilterRead(float[] d, int channels) { if (On) lock (Data) Data.AddRange(d); }
    }

    // ---------------------------------------------------------------- the ad after a finished level, with a pretend one
    sealed class FakeAd : Ads.IProvider
    {
        public bool ready = true, opens = true, breaks; public float lasts = 1f;
        public int shows, tooEarly;
        public bool Ready => ready;
        public void Tick() { }
        public void Show(System.Action opened, System.Action closed)
        {
            shows++;
            if (G.Current != GameController.State.Won || CardUp || Time.realtimeSinceStartup - _wonAt < 2.5f) tooEarly++;
            if (breaks) throw new System.Exception("a pretend ad that breaks");
            if (opens) _me.StartCoroutine(Run(opened, closed));      // else: an ad that never comes up
        }
        IEnumerator Run(System.Action opened, System.Action closed)
        {
            yield return W(0.2f); opened();
            yield return W(lasts); closed();
        }
    }
    static PlayCheck _me;
    static float _wonAt;
    static bool CardUp => ((RectTransform)typeof(GameUI).GetField("_win", Any).GetValue(U)).gameObject.activeSelf;
    static void Expect(bool ok, string what) { if (ok) { Say("ads: " + what); return; } _errors++; Say("ERROR ads: NOT TRUE: " + what); }

    // plays a level to its win card; how many ads it brought
    IEnumerator Finish(FakeAd ad, int level, string what, int want)
    {
        int before = ad != null ? ad.shows : 0;
        yield return Level(level);
        if (ad != null && ad.shows != before) Expect(false, what + ": no ad at the start of the level");
        for (int h = 0; h < 60 && G.Current == GameController.State.Playing; h++) { G.Hint(); G.Hint(); yield return W(0.15f); }
        float end = Time.realtimeSinceStartup + 6f;
        while (G.Current == GameController.State.Playing && Time.realtimeSinceStartup < end) yield return null;
        _wonAt = Time.realtimeSinceStartup;
        while (!CardUp && Time.realtimeSinceStartup - _wonAt < 20f) yield return null;
        int got = ad != null ? ad.shows - before : 0;
        Expect(G.Current == GameController.State.Won && CardUp && got == want && (ad == null || ad.tooEarly == 0),
            what + ": " + got + " ad(s), win card after " + (Time.realtimeSinceStartup - _wonAt).ToString("0.0") + " s" + (ad != null && ad.tooEarly > 0 ? ", TOO EARLY" : ""));
    }

    IEnumerator Back(UnityEngine.InputSystem.Keyboard kb)
    {
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape)); yield return null; yield return null;
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState()); yield return W(1.5f);
    }

    IEnumerator AdsCheck()
    {
        _me = this;
        SaveData.ResetProgress(); SaveData.OwnAsked = true;
        Expect(Ads.Provider == null, "none outside a phone");
        yield return Finish(null, 0, "no ads set up, 1-1", 0);

        var ad = new FakeAd(); Ads.Provider = ad;
        yield return Finish(ad, 0, "1-1, the first level", 1);
        int n = ad.shows;
        G.NextLevel(); yield return W(3f);
        Expect(ad.shows == n && G.Level.id == "1-2" && G.Current == GameController.State.Playing, "Next level goes straight on to 1-2");
        G.RestartLevel(); yield return W(3f); Expect(ad.shows == n && G.Current == GameController.State.Playing, "none on Start over");
        yield return Level(11);
        for (int h = 0; h < 12 && !G.CanSkip; h++) { G.Hint(); yield return W(0.5f); }
        G.SkipLevel(); yield return W(3f); Expect(ad.shows == n && G.LevelIndex == 12 && G.Current == GameController.State.Playing, "none on Skip for now");
        yield return Finish(ad, 1, "1-2", 1);
        n = ad.shows; G.RestartLevel(); yield return W(3f); Expect(ad.shows == n && G.Current == GameController.State.Playing, "none on Again");
        yield return Finish(ad, GameController.DailyBase, "a Daily Level", 1);
        yield return Finish(ad, 2000, "a Cat Show", 1);

        // the back button waits while an ad is up, and works again on the win card
        // (the cloud's window never has the focus)
        UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
        var kb = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
        ad.lasts = 4f; n = ad.shows;
        yield return Level(2);
        for (int h = 0; h < 60 && G.Current == GameController.State.Playing; h++) { G.Hint(); G.Hint(); yield return W(0.15f); }
        _wonAt = Time.realtimeSinceStartup;
        while (ad.shows == n && Time.realtimeSinceStartup - _wonAt < 15f) yield return null;
        yield return W(0.5f); yield return Back(kb);
        bool stayed = G.Current == GameController.State.Won && !CardUp;
        while (!CardUp && Time.realtimeSinceStartup - _wonAt < 30f) yield return null;
        yield return W(1f); yield return Back(kb);
        bool works = G.Current == GameController.State.LevelSelect;
        if (works) Expect(stayed, "the back button waits for the ad, then opens the map"); else Say("ads: the back button could not be pressed here");
        ad.lasts = 1f;

        // whatever goes wrong with an ad, the win card comes
        ad.ready = false; yield return Finish(ad, 3, "none waiting", 0);
        ad.ready = true; ad.breaks = true; yield return Finish(ad, 4, "an ad that breaks", 1);
        ad.breaks = false; ad.opens = false; yield return Finish(ad, 5, "an ad that never comes up", 1);
        ad.opens = true;

        // no lock after the first chapter
        for (int i = 0; i < 9; i++) SaveData.MarkDone(LevelData.All[i].id);
        yield return Finish(ad, 9, "1-10, the end of the first chapter", 1);
        G.NextLevel(); yield return W(3f);
        Expect(G.Level.id == "2-1" && G.Current == GameController.State.Playing && SaveData.IsUnlocked(10), "chapter 2 starts right after 1-10");
        yield return Finish(ad, LevelData.All.Length - 1, LevelData.All[LevelData.All.Length - 1].id + ", the last level", 1);

        Expect(AdTiming.RetryAfter(1) == 15f && AdTiming.RetryAfter(3) == 60f && AdTiming.RetryAfter(20) == 600f, "asks again after 15 s, 60 s, at most 10 minutes");
        var now = new System.DateTime(2027, 1, 2, 12, 0, 0);
        Expect(AdTiming.Fresh(now.AddMinutes(-54), now) && !AdTiming.Fresh(now.AddMinutes(-56), now) && !AdTiming.Fresh(now.AddMinutes(5), now), "an ad is good for 55 minutes");
        Ads.Provider = null;
        SaveData.ResetProgress();
    }

    static Vector2 _hand;
    static int CountPlaced() { int n = 0; if (G.Cats != null) foreach (var c in G.Cats) if (c.Placed) n++; return n; }

    // ---------------------------------------------------------------- the run
    IEnumerator Start()
    {
        AudioListener.volume = 0f;
        var argv = System.Environment.GetCommandLineArgs();
        int sc0 = System.Array.IndexOf(argv, "-script");
        if (sc0 >= 0) { yield return Script(argv[sc0 + 1]); yield break; }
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

        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ads") >= 0)
        {
            yield return Size(540, 960); yield return AdsCheck();
            Say("DONE errors " + _errors + " overlaps " + _overlaps);
            Application.Quit(0);
            yield break;
        }
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tour") >= 0) { yield return Tour(); yield break; }
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-concept") >= 0) { yield return Concept(); yield break; }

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
                U.Toast("No Helping Hands left. Tap a tidied spot or a fold tab to take one back."); yield return W(0.5f);
                Check(G.Level.id + " toast"); yield return Shot("1" + k + "_toast_" + G.Level.id);
            }
            k++;
        }
        // a win, from a level with several cats
        yield return Level(11);
        for (int i = 0; i < 40 && G.Current == GameController.State.Playing; i++) { G.Hint(); yield return W(0.25f); }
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

        // the ads, and no lock after chapter 1
        yield return Size(540, 960); yield return AdsCheck(); yield return Size(1080, 1920);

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
            for (int h = 0; h < 48 && G.Current == GameController.State.Playing; h++) { G.Hint(); G.Hint(); yield return W(0.12f); }
            float end = Time.realtimeSinceStartup + 4f;
            while (G.Current == GameController.State.Playing && Time.realtimeSinceStartup < end) yield return null;
            if (G.Current == GameController.State.Won) won++; else Say("NOT WON " + id + " state " + G.Current);
            if (all % 10 == 0) Say("levels so far " + won + " of " + all + ", last " + id);
        }
        Say("levels won " + won + " of " + all);

        yield return Level(12); yield return W(2f); yield return Pet(0);

        // long and right-to-left languages
        foreach (var lang in new[] { "de", "fr", "es", "ru", "tr", "ar", "hi", "ja" })
        {
            Loc.Choose(lang);
            foreach (int i in new[] { 11, 111, 120 })
            {
                yield return Level(i);
                U.ShowTip(Loc.T(G.Level.tip ?? "")); yield return W(1.5f); Check(lang + " " + G.Level.id + " tip");
                G.PeekCat(0); yield return W(0.4f); Check(lang + " " + G.Level.id + " wish");
            }
            if (lang == "de") yield return Shot("50_german");
        }
        Say("DONE errors " + _errors + " overlaps " + _overlaps);
        Application.Quit(0);
    }
}
