using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pawtchwork
{
    // Petting and undo.
    //  - Press and hold a cat (still, for a moment) to pet it (CatPetting.cs). A quick tap still turns it and moving the
    //    finger still picks it up; a finger that wanders off the cat it is petting picks it up too. The title screen's
    //    cats can be petted as well, and a tap there says hello.
    //  - Undo takes back the last move, one at a time: a cat put down, picked up or turned, a spot tidied, a flap opened
    //    or closed, a hint. Each step keeps how the board looked just before it.
    public sealed partial class GameController
    {
        const float PetDelay = 0.4f;
        const string TipPet = "Press and hold me to pet me!";
        CatView _petCat, _titleCat;
        Vector2 _titlePress;
        float _titlePressT;

        // ------------------------------------------------------------------ petting
        void StartPetting(CatView cv, Vector2 screen)
        {
            if (cv == null || cv.Held) return;
            _petCat = cv;
            cv.SetHover(false);
            cv.SetPetting(true, GroundPoint(screen));
            if (GameUI.I.CoachOn(cv) && !_tut) GameUI.I.HideCoach();       // the "pet me" note has done its job (the first level's turning notes stay)
            SaveData.MarkTip("pet");
            Haptics.Light();
        }

        void StopPetting()
        {
            if (_petCat == null) return;
            var cv = _petCat;
            _petCat = null;
            if (cv != null) cv.SetPetting(false, cv.HeadWorld);
        }

        CatView CatUnder(Vector2 screen)
        {
            Physics.SyncTransforms();
            var hits = Physics.RaycastAll(_cam.ScreenPointToRay(screen), 200f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                var cv = h.collider.GetComponentInParent<CatView>();
                if (cv != null) return cv;
            }
            return null;
        }

        bool FingerOn(CatView cv, Vector2 screen)
        {
            foreach (var h in Physics.RaycastAll(_cam.ScreenPointToRay(screen), 200f))
                if (h.collider.GetComponentInParent<CatView>() == cv) return true;
            return false;
        }

        // the cat the "pet me" note sits on: one still waiting on the floor, nearest the middle of the screen
        CatView PetCoachCat()
        {
            CatView best = null;
            float bd = float.MaxValue;
            var mid = new Vector2(Screen.width * 0.5f, Screen.height * 0.4f);
            foreach (var c in _cats)
            {
                if (c == null || c.Placed || c.Held) continue;
                Vector3 sp = _cam.WorldToScreenPoint(c.Position);
                float d = (new Vector2(sp.x, sp.y) - mid).sqrMagnitude;
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }

        // the title screen: hold a cat to pet it, tap it to say hello
        void TitleTouch()
        {
            var pointer = Pointer.current;
            if (pointer == null) { _wasDown = false; return; }
            bool down = pointer.press.isPressed;
            Vector2 pos = pointer.position.ReadValue();
            if (down && !_wasDown)
            {
                _titleCat = null;
                if (!GameUI.I.PointerOverUI(pos)) { _titleCat = CatUnder(pos); _titlePress = pos; _titlePressT = Time.unscaledTime; }
            }
            else if (down && _wasDown && _titleCat != null)
            {
                if (_petCat == null)
                {
                    if ((pos - _titlePress).magnitude > DragThreshold * 2f) _titleCat = null;
                    else if (Time.unscaledTime - _titlePressT >= PetDelay) StartPetting(_titleCat, pos);
                }
                else _petCat.PetAt(GroundPoint(pos));
            }
            else if (!down && _wasDown)
            {
                bool petted = _petCat != null;
                StopPetting();
                if (!petted && _titleCat != null && Time.unscaledTime - _titlePressT < 0.45f) _titleCat.SayHello();
                _titleCat = null;
            }
            _wasDown = down;
        }

        // a new quilt: somebody yawns, somebody stretches, as if they had just been woken up for it
        IEnumerator WakeUpStretch()
        {
            if (_cats.Count == 0) yield break;
            yield return new WaitForSeconds(0.5f);
            int a = Random.Range(0, _cats.Count);
            if (Current == State.Playing && !_cats[a].Held && !_cats[a].Petting) _cats[a].React(Act.Yawn, _cats[a].HeadWorld);
            if (_cats.Count < 2) yield break;
            yield return new WaitForSeconds(0.8f);
            int b = (a + 1 + Random.Range(0, _cats.Count - 1)) % _cats.Count;
            if (Current == State.Playing && !_cats[b].Held && !_cats[b].Petting) _cats[b].React(Act.Stretch, _cats[b].HeadWorld);
        }

        // (the win-time tuck-in blanket was removed; see GameController.WinSequence)

        // the cat strip (GameUI8): a tap on a face points the cat out and says what it still wants
        public void PeekCat(int i)
        {
            if (Current != State.Playing || i < 0 || i >= _cats.Count) return;
            var cv = _cats[i];
            cv.ShowName(2.5f);
            cv.Highlight(Palette.Heart, 1.6f);
            GameAudio.I?.Click();
            var ws = cv.Def.wishes;
            if (ws == null || ws.Length == 0) return;
            var cells = new Vector2Int[_cats.Count][];
            for (int k = 0; k < _cats.Count; k++) cells[k] = _cats[k].BoardBodyCells;
            int pick = 0;
            for (int w = 0; w < ws.Length; w++) if (!(cv.Placed && Board.WishMet(ws[w], cv.Index, cells))) { pick = w; break; }
            bool met = cv.Placed && Board.WishMet(ws[pick], cv.Index, cells);
            GameUI.I.ShowWishCard(GameUI.WishText(cv, ws[pick], _cats), CatView.IconFor(ws[pick].type), met);
        }

        // ------------------------------------------------------------------ share card (Share.cs)
        public void ShareQuilt()
        {
            if (Current != State.Won) return;
            StartCoroutine(ShareRoutine());
        }

        IEnumerator ShareRoutine()
        {
            yield return new WaitForEndOfFrame();
            var card = Share.MakeCard(_cam, _quilt.QuiltBounds);
            Share.Send(card, Loc.T(Share.Text));
            Destroy(card);
            Haptics.Light();
        }

        // ------------------------------------------------------------------ undo
        sealed class BoardSnap
        {
            public bool[] placed;
            public Vector2Int[] anchor;
            public int[] rot;
            public bool[,] tidied;
            public bool[] flaps;
            public int paws;
            public int[] baseOf;        // cat piles: the grown cat each kitten lies on
        }

        readonly List<BoardSnap> _undo = new List<BoardSnap>();
        BoardSnap _dragSnap;
        const int UndoDepth = 100;

        public bool CanUndo => _undo.Count > 0;

        BoardSnap Snap()
        {
            if (Board == null) return null;
            int n = _cats.Count;
            var s = new BoardSnap
            {
                placed = new bool[n], anchor = new Vector2Int[n], rot = new int[n],
                tidied = (bool[,])Board.tidied.Clone(), flaps = (bool[])Board.flapOpen.Clone(), paws = Board.pawsLeft,
                baseOf = (int[])_baseOf.Clone(),
            };
            for (int i = 0; i < n; i++) { s.placed[i] = _cats[i].Placed; s.anchor[i] = _cats[i].Anchor; s.rot[i] = _cats[i].Rot; }
            return s;
        }

        bool SameAsNow(BoardSnap s)
        {
            if (s.placed.Length != _cats.Count || s.paws != Board.pawsLeft) return false;
            for (int i = 0; i < _cats.Count; i++)
            {
                var c = _cats[i];
                if (c.Placed != s.placed[i] || c.Rot != s.rot[i] || (c.Placed && c.Anchor != s.anchor[i])) return false;
                if (s.baseOf != null && i < s.baseOf.Length && i < _baseOf.Length && s.baseOf[i] != _baseOf[i]) return false;
            }
            for (int f = 0; f < s.flaps.Length; f++) if (s.flaps[f] != Board.flapOpen[f]) return false;
            for (int x = 0; x < Board.W; x++)
                for (int z = 0; z < Board.H; z++)
                    if (s.tidied[x, z] != Board.tidied[x, z]) return false;
            return true;
        }

        void PushUndo(BoardSnap before)
        {
            if (before == null || Board == null || SameAsNow(before)) return;
            _undo.Add(before);
            if (_undo.Count > UndoDepth) _undo.RemoveAt(0);
            GameUI.I?.SetUndo(true);
        }

        void ClearUndo()
        {
            _undo.Clear();
            _dragSnap = null;
            GameUI.I?.SetUndo(false);
        }

        public void Undo()
        {
            if (Current != State.Playing) return;
            CancelDrag();
            StopPetting();
            if (_undo.Count == 0) { GameAudio.I?.Bonk(); return; }
            var s = _undo[_undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);
            Restore(s);
            GameAudio.I?.Whoosh();
            Haptics.Light();
            GameUI.I.SetUndo(_undo.Count > 0);
        }

        void Restore(BoardSnap s)
        {
            // lift every cat that is not where it was (and turn it back)
            for (int i = 0; i < _cats.Count && i < s.placed.Length; i++)
            {
                var cv = _cats[i];
                bool same = cv.Placed == s.placed[i] && cv.Rot == s.rot[i] && (!cv.Placed || cv.Anchor == s.anchor[i])
                    && (s.baseOf == null || i >= s.baseOf.Length || i >= _baseOf.Length || s.baseOf[i] == _baseOf[i]);
                if (same) continue;
                if (cv.Placed) { Board.ClearOcc(cv.Index); cv.Placed = false; cv.HeadOnPillow = cv.OnPillow = false; cv.SurfaceY = Layout.FloorY; }
                if (i < _baseOf.Length) _baseOf[i] = -1;
                if (cv.Rot != s.rot[i]) cv.SetRotation(s.rot[i]);
            }
            // the quilt: flaps and tidied spots as they were, and the Helping Paws with them
            for (int f = 0; f < s.flaps.Length; f++)
                if (Board.flapOpen[f] != s.flaps[f]) { Board.flapOpen[f] = s.flaps[f]; _quilt.SetFlap(f, s.flaps[f], true); }
            for (int x = 0; x < Board.W; x++)
                for (int z = 0; z < Board.H; z++)
                    if (Board.tidied[x, z] != s.tidied[x, z]) { Board.tidied[x, z] = s.tidied[x, z]; _quilt.SetClutter(new Vector2Int(x, z), s.tidied[x, z], true); }
            Board.pawsLeft = s.paws;
            GameUI.I.SetPaws(Board.pawsLeft, Board.pawsTotal);
            // put the cats back down where they lay (the grown cats first, then the kittens on their backs); everyone
            // else goes back to the floor
            for (int i = 0; i < _cats.Count && i < s.placed.Length; i++)
            {
                var cv = _cats[i];
                if (!s.placed[i] || cv.Placed || IsTop(cv)) continue;
                Board.SetOcc(cv.CurrentCells(s.anchor[i], s.rot[i]), cv.Index);
                cv.Placed = true;
                cv.Anchor = s.anchor[i];
                UpdatePillowFlags(cv);
                cv.SurfaceY = QuiltView.SurfaceY;
                cv.MoveTo(_quilt.Cell(s.anchor[i]), 1f, true, 0.6f);
            }
            for (int i = 0; i < _cats.Count && i < s.placed.Length; i++)
            {
                var cv = _cats[i];
                if (s.placed[i] && !cv.Placed && IsTop(cv)) PlaceTopInstant(cv, s.anchor[i], s.rot[i], true);
            }
            LayoutTray(false);
            Evaluate(false);
        }
    }
}
