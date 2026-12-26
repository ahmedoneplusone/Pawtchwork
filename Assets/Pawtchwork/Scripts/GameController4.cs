using UnityEngine;

namespace Pawtchwork
{
    // Cat piles (chapter 13): sleepy kittens nap on a grown cat's back, never on the blanket. A kitten on top lies over
    // body squares of one grown cat only (not its plush), there is one kitten per back, and a kitten never carries
    // another. Picking up or turning the grown cat sends its kitten hopping back to the floor; the bulb settles the
    // grown cats first and the kittens after.
    public sealed partial class GameController
    {
        public const float TopLift = 0.3f;      // how high a kitten lies on a grown cat's back
        public enum PileNo { None, NotOnCat, TwoCats, Taken }
        int[] _baseOf = new int[0];
        PileNo _pileWhy;
        int _pileBase = -1;

        void InitPiles()
        {
            int n = Level.cats.Length;
            _baseOf = new int[n];
            var top = new bool[n];
            bool any = false;
            for (int i = 0; i < n; i++) { _baseOf[i] = -1; top[i] = Level.cats[i].top; any |= top[i]; }
            Board.TopCat = any ? top : null;
            Board.BaseOf = any ? _baseOf : null;
            _pileBase = -1;
        }

        static bool IsTop(CatView cv) => cv != null && cv.Def != null && cv.Def.top;

        // the kitten lying on this grown cat, or -1
        int TopOn(int baseIdx)
        {
            if (baseIdx < 0) return -1;
            for (int i = 0; i < _baseOf.Length; i++) if (_baseOf[i] == baseIdx) return i;
            return -1;
        }

        // the grown cat whose body (not its plush) lies on this square, or -1
        int BodyAt(Vector2Int c)
        {
            if (Board == null || !Board.In(c)) return -1;
            int o = Board.occ[c.x, c.y];
            if (o < 0 || o >= _cats.Count || IsTop(_cats[o])) return -1;
            var body = _cats[o].BoardBodyCells;
            if (body == null) return -1;
            foreach (var b in body) if (b == c) return o;
            return -1;
        }

        // may this kitten lie here? Every square over the body of one and the same grown cat, who carries no one else
        PileNo CanPlaceTop(Vector2Int[] cells, int self, out int baseIdx)
        {
            baseIdx = -1;
            foreach (var c in cells)
            {
                int b = BodyAt(c);
                if (b < 0) return PileNo.NotOnCat;
                if (baseIdx < 0) baseIdx = b;
                else if (b != baseIdx) return PileNo.TwoCats;
            }
            if (baseIdx < 0) return PileNo.NotOnCat;
            int on = TopOn(baseIdx);
            return on >= 0 && on != self ? PileNo.Taken : PileNo.None;
        }

        string PileText(PileNo why, CatView cv)
        {
            switch (why)
            {
                case PileNo.NotOnCat: return Loc.F("{0} naps on a grown cat's back, not on the blanket.", cv.Def.name);
                case PileNo.TwoCats: return Loc.T("A kitten lies on one cat only.");
                case PileNo.Taken: return Loc.T("One kitten per back!");
                default: return "";
            }
        }

        // while a kitten is carried: the spot it would lie on, the grown cat under it lights up
        void UpdateDragTop(Vector2 pos)
        {
            Vector3 g = GroundPoint(pos);
            Vector3 target = g + _grabOffset + new Vector3(0f, 0f, IsTouch ? TouchLift : 0.25f);
            target.y = HoldHeight + TopLift;
            _held.DragTo(target);
            Vector2Int near = _quilt.Nearest(target), best = near;
            bool valid = false;
            float bestD = 9f;
            int bestBase = -1;
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    var a = near + new Vector2Int(dx, dz);
                    if (CanPlaceTop(_held.CurrentCells(a, _held.Rot), _held.Index, out int b) != PileNo.None) continue;
                    Vector3 c = _quilt.Cell(a);
                    float d = new Vector2(c.x - target.x, c.z - target.z).magnitude;
                    if (d < bestD && d < 0.8f) { bestD = d; best = a; valid = true; bestBase = b; }
                }
            var show = _held.CurrentCells(best, _held.Rot);
            int inside = 0;
            foreach (var c in show) if (Board.Exists(c)) inside++;
            bool over = inside > 0;
            _pileWhy = over && !valid ? CanPlaceTop(show, _held.Index, out _) : PileNo.None;
            if (valid && bestBase >= 0)
            {
                _cats[bestBase].Highlight(Palette.CellPreview, 0.2f);
                if (bestBase != _pileBase || best != _previewAnchor) Haptics.Light();
            }
            _pileBase = valid ? bestBase : -1;
            if (over) _quilt.ShowPreview(show, valid); else _quilt.HidePreview();
            _held.SetInvalid(over && !valid);
            _held.OverMat = over;
            _previewShown = over;
            _previewAnchor = best;
            _previewValid = valid && over;
        }

        void EndDragTop(CatView cv)
        {
            if (_previewValid && CanPlaceTop(cv.CurrentCells(_previewAnchor, cv.Rot), cv.Index, out int b) == PileNo.None)
            {
                PlaceTop(cv, _previewAnchor, cv.Rot, b, true);
                return;
            }
            ReturnToTray(cv);
            if (_previewShown)
            {
                GameAudio.I?.Deny(); cv.Nope(); cv.SayNo();
                if (_pileWhy != PileNo.None) GameUI.I.Toast(PileText(_pileWhy, cv));
            }
        }

        void PlaceTop(CatView cv, Vector2Int anchor, int rot, int baseIdx, bool fromDrop)
        {
            _baseOf[cv.Index] = baseIdx;
            if (!_placedOnce.Add(cv.Index)) _bonusLost = true;      // put down a second time: no "first try"
            cv.Placed = true;
            cv.Anchor = anchor;
            if (cv.Rot != rot) cv.SetRotation(rot, false);
            cv.HeadOnPillow = cv.OnPillow = false;
            cv.SurfaceY = QuiltView.SurfaceY + TopLift;
            cv.MoveTo(_quilt.Cell(anchor) + Vector3.up * TopLift, 1f, !fromDrop, 0.6f);
            if (fromDrop) cv.Land(1f);
            var b = _cats[baseIdx];
            b.Flinch(cv.HeadWorld);         // the grown cat feels the kitten climb on
            Fx.I?.Hearts(b.HeadWorld + Vector3.up * 0.3f, 2);
            GameAudio.I?.Drop(cv.Voice, cv.VoiceId);
            Haptics.Medium();
            LayoutTray(false);
            Evaluate(true);
        }

        // a kitten put straight onto its grown cat (the solved title quilt, a wallpaper, an undo)
        void PlaceTopInstant(CatView cv, Vector2Int anchor, int rot, bool hop)
        {
            var cells = cv.CurrentCells(anchor, rot);
            if (CanPlaceTop(cells, cv.Index, out int b) != PileNo.None) return;
            _baseOf[cv.Index] = b;
            cv.Placed = true;
            cv.Anchor = anchor;
            if (cv.Rot != rot) cv.SetRotation(rot, false);
            cv.SurfaceY = QuiltView.SurfaceY + TopLift;
            if (hop) cv.MoveTo(_quilt.Cell(anchor) + Vector3.up * TopLift, 1f, true, 0.6f);
            else cv.Teleport(_quilt.Cell(anchor) + Vector3.up * TopLift, rot, 1f);
        }

        // the kitten on this grown cat hops back to the floor (its grown cat is picked up, turned or moved)
        void BumpTopOff(int baseIdx)
        {
            int t = TopOn(baseIdx);
            if (t >= 0 && t < _cats.Count) ReturnToTray(_cats[t]);
        }

        // a tap turns a kitten where it lies, if it still fits on the same back (nudged a square if need be)
        bool RotateTop(CatView cv, int nr)
        {
            int baseIdx = _baseOf[cv.Index];
            Vector2Int[] kicks = { Vector2Int.zero, new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            foreach (var k in kicks)
            {
                var a = cv.Anchor + k;
                if (CanPlaceTop(cv.CurrentCells(a, nr), cv.Index, out int b) != PileNo.None || b != baseIdx) continue;
                _bonusLost = true;
                cv.SetRotation(nr);
                cv.Anchor = a;
                cv.MoveTo(_quilt.Cell(a) + Vector3.up * TopLift, 1f, false);
                GameAudio.I?.Rotate();
                Haptics.Light();
                Evaluate(true);
                return true;
            }
            return false;
        }

        // the bulb, for a kitten: the grown cats are settled first, so its grown cat already lies where it belongs
        void HintTop(CatView target)
        {
            var sol = target.CurrentCells(target.Def.solAnchor, target.Def.solRot);
            int baseIdx = BodyAt(sol[0]);
            int on = TopOn(baseIdx);
            if (on >= 0 && on != target.Index) ReturnToTray(_cats[on]);
            if (target.Placed) { _baseOf[target.Index] = -1; target.Placed = false; }
            if (CanPlaceTop(sol, target.Index, out int b) != PileNo.None) { _quilt.ShowHint(sol, 2.5f); return; }
            target.SetRotation(target.Def.solRot);
            PlaceTop(target, target.Def.solAnchor, target.Def.solRot, b, false);
            _quilt.ShowHint(sol, 1.6f);
            _hintsUsed++;
            UpdateBonus();
            GameAudio.I?.Hint();
            OfferSkip();
        }
    }
}
