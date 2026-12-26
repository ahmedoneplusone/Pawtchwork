using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Pawtchwork
{
    // Comforts of a level:
    //  - the board is kept after every move, so a level left halfway (or an app the phone closed) opens as it was;
    //  - redo, next to undo;
    //  - the bulb helps in two steps: first it glows the squares, a second tap puts the cat there (only that counts as a hint);
    //  - a quick double tap sends a cat on the mat back to the floor;
    //  - after two hints a level can be skipped for now (pause card); it stays open on the map;
    //  - Daily Levels of past days (the calendar).
    public sealed partial class GameController
    {
        // ------------------------------------------------------------------ redo
        readonly List<BoardSnap> _redo = new List<BoardSnap>();
        public bool CanRedo => _redo.Count > 0;

        public void Redo()
        {
            if (Current != State.Playing) return;
            CancelDrag();
            StopPetting();
            if (_redo.Count == 0) { GameAudio.I?.Bonk(); return; }
            var s = _redo[_redo.Count - 1];
            _redo.RemoveAt(_redo.Count - 1);
            _undo.Add(Snap());
            Restore(s);
            GameAudio.I?.Whoosh();
            Haptics.Light();
            GameUI.I.SetUndo(true);
            GameUI.I.SetRedo(_redo.Count > 0);
            KeepBoard();
        }

        // ------------------------------------------------------------------ the kept board
        bool Keeps => !_demoLayout && !IsStudio && !_homeView && !_wallView && Level != null && Board != null;

        void KeepBoard()
        {
            if (!Keeps || Current == State.Won || Current == State.Title) return;
            bool any = _hintsUsed > 0;
            foreach (var c in _cats) any |= c.Placed;
            foreach (bool f in Board.flapOpen) any |= f;
            foreach (bool t in Board.tidied) any |= t;
            if (!any) { if (SaveData.BoardFor(Level.id) != null) SaveData.Board = ""; return; }
            var sb = new StringBuilder(Level.id);
            sb.Append('|').Append(_cats.Count).Append('|').Append(_hintsUsed).Append('|').Append(_bonusLost ? 1 : 0).Append('|');
            sb.Append(string.Join(",", _placedOnce)).Append('|');
            for (int i = 0; i < _cats.Count; i++)
            {
                var c = _cats[i];
                if (i > 0) sb.Append(';');
                sb.Append(c.Placed ? 1 : 0).Append(',').Append(c.Anchor.x).Append(',').Append(c.Anchor.y).Append(',').Append(c.Rot).Append(',').Append(i < _baseOf.Length ? _baseOf[i] : -1);
            }
            sb.Append('|');
            for (int z = 0; z < Board.H; z++) for (int x = 0; x < Board.W; x++) sb.Append(Board.tidied[x, z] ? '1' : '0');
            sb.Append('|');
            foreach (bool f in Board.flapOpen) sb.Append(f ? '1' : '0');
            sb.Append('|').Append(Board.pawsLeft);
            SaveData.Board = sb.ToString();
        }

        // the kept board of the level just loaded, or null when there is none (or the level has changed since)
        BoardSnap ReadBoard(out int hints, out bool lost, out List<int> once)
        {
            hints = 0; lost = false; once = new List<int>();
            string text = SaveData.BoardFor(Level.id);
            if (text == null) return null;
            try
            {
                var p = text.Split('|');
                int n = _cats.Count;
                if (p.Length < 9 || int.Parse(p[1]) != n) return null;
                hints = int.Parse(p[2]); lost = p[3] == "1";
                foreach (var o in p[4].Split(',')) if (int.TryParse(o, out int v)) once.Add(v);
                var s = Snap();
                var cats = p[5].Split(';');
                if (cats.Length != n || p[6].Length != Board.W * Board.H || p[7].Length != s.flaps.Length) return null;
                for (int i = 0; i < n; i++)
                {
                    var f = cats[i].Split(',');
                    s.placed[i] = f[0] == "1";
                    s.anchor[i] = new Vector2Int(int.Parse(f[1]), int.Parse(f[2]));
                    s.rot[i] = ((int.Parse(f[3]) % 4) + 4) % 4;
                    int b = int.Parse(f[4]);
                    if (i < s.baseOf.Length) s.baseOf[i] = b >= 0 && b < n ? b : -1;
                    if (s.placed[i])
                        foreach (var c in _cats[i].CurrentCells(s.anchor[i], s.rot[i])) if (!Board.In(c)) return null;
                }
                for (int z = 0, k = 0; z < Board.H; z++) for (int x = 0; x < Board.W; x++, k++) s.tidied[x, z] = p[6][k] == '1';
                for (int f = 0; f < s.flaps.Length; f++) s.flaps[f] = p[7][f] == '1';
                s.paws = Mathf.Clamp(int.Parse(p[8]), 0, Board.pawsTotal);
                return s;
            }
            catch (System.Exception) { return null; }        // an unreadable copy is simply not used
        }

        // once the cats have hopped in, the ones that were on the mat go back to their spots
        IEnumerator BringBackBoard()
        {
            var s = ReadBoard(out int hints, out bool lost, out var once);
            if (s == null) yield break;
            _hintsUsed = hints; _bonusLost = lost;
            foreach (int o in once) _placedOnce.Add(o);
            yield return null;
            while (!_arrived) yield return null;
            yield return new WaitForSeconds(0.3f);
            if (Current != State.Playing && Current != State.Paused) yield break;
            CancelDrag(); StopPetting();
            Restore(s);
            ClearUndo();
            GameAudio.I?.Whoosh();
            GameUI.I.Toast(Loc.T("Welcome back! Everyone kept their spot."));
        }

        // the level "Play" on the title goes to: the one left halfway, else the next one not finished
        public static int ContinueIndex()
        {
            string id = SaveData.BoardLevel;
            if (id != null)
                for (int i = 0; i < LevelData.All.Length; i++)
                    if (LevelData.All[i].id == id && !SaveData.IsDone(id) && SaveData.IsUnlocked(i)) return i;
            return SaveData.FirstUnfinished();
        }

        // ------------------------------------------------------------------ the bulb: first a glow, then the cat
        CatView _glowCat;
        float _glowUntil;
        const float GlowTime = 9f;

        CatView HintTarget()
        {
            // the cat that was glowed stays the one the bulb talks about
            if (_glowCat != null && Time.time < _glowUntil && _cats.Contains(_glowCat) && !SameCells(_glowCat)) return _glowCat;
            foreach (var cv in _cats) if (!IsTop(cv) && !SameCells(cv)) return cv;
            foreach (var cv in _cats) if (IsTop(cv) && !SameCells(cv)) return cv;
            return null;
        }

        // true when this tap only glowed the squares
        bool GlowFirst(CatView target)
        {
            if (target == _glowCat && Time.time < _glowUntil) { _glowCat = null; target.StopHighlight(); return false; }
            _glowCat = target;
            _glowUntil = Time.time + GlowTime;
            _quilt.ShowHint(target.CurrentCells(target.Def.solAnchor, target.Def.solRot), GlowTime);
            target.Highlight(Palette.UiMustard, GlowTime);
            target.ShowName(3f);
            GameAudio.I?.Hint();
            GameUI.I.Toast(Loc.F("{0} fits on the glowing squares. Tap the bulb again to put it there.", target.Def.name));
            return true;
        }

        // ------------------------------------------------------------------ double tap
        const float DoubleTap = 0.28f;
        CatView _tapCat;
        float _tapAt = -9f;
        BoardSnap _tapSnap;
        int _tapUndo;

        // a tap on a cat: turns it; the second quick tap on one that lay on the mat sends it back to the floor
        void TapCat(CatView cv)
        {
            if (cv == _tapCat && Time.unscaledTime - _tapAt < DoubleTap && _tapSnap != null)
            {
                var before = _tapSnap;
                _tapCat = null; _tapSnap = null;
                while (_undo.Count > _tapUndo) _undo.RemoveAt(_undo.Count - 1);
                Restore(before);
                ReturnToTray(cv);
                Haptics.Light();
                PushUndo(before);
                return;
            }
            _tapCat = cv.Placed ? cv : null;
            _tapSnap = cv.Placed ? Snap() : null;
            _tapUndo = _undo.Count;
            _tapAt = Time.unscaledTime;
            RotateCat(cv);
        }

        // ------------------------------------------------------------------ skipping a level for now
        public const int SkipAfter = 2;
        public bool CanSkip => !IsDaily && LevelIndex >= 0 && LevelIndex + 1 < LevelData.All.Length && _hintsUsed >= SkipAfter && !SaveData.IsDone(Level.id);

        public void SkipLevel()
        {
            if (!CanSkip) return;
            SaveData.SetSkipped(Level.id);
            SaveData.Board = "";
            Time.timeScale = 1f;
            StartLevel(LevelIndex + 1);
        }

        void OfferSkip()
        {
            if (_hintsUsed == SkipAfter && CanSkip) StartCoroutine(OfferSkipSoon());
        }

        IEnumerator OfferSkipSoon()
        {
            yield return new WaitForSeconds(1.4f);
            if (Current == State.Playing && CanSkip) GameUI.I.Toast(Loc.T("Too tricky? You can skip this level from the pause button and come back later."));
        }

        // ------------------------------------------------------------------ Daily Levels of other days
        System.DateTime _dailyDate;
        public System.DateTime DailyDate => _dailyDate.Year < 2026 ? System.DateTime.Now.Date : _dailyDate;
        public void StartDaily() => StartDaily(System.DateTime.Now.Date);
        public void StartDaily(System.DateTime day)
        {
            _dailyDate = day.Date;
            StartLevel(DailyBase + DailyNumber(day));
        }

        // the third-paw goal, for the pause card: what it is and whether it can still be won
        public int BonusState => Level == null ? 0 : _hintsUsed > 0 ? 2 : Level.HasBonusWish ? (_bonusNow ? 1 : 0) : (_bonusLost ? 2 : 0);
        public int HintsUsed => _hintsUsed;
    }
}
