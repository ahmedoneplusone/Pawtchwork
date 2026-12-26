using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Pawtchwork
{
    // One plush cat: assembles the parts for its character (Cast.cs) with its own coat material and owns its
    // motion. This file holds the body: building, the toy it may carry, carrying physics (jelly lag, droop, squash),
    // the drawn outline, name tag and wish bubbles. CatActing.cs holds the acting: face, ears, paws, tail and the
    // little moves each cat makes on its own.
    public sealed partial class CatView : MonoBehaviour
    {
        public int Index;
        public CatDef Def;
        public int Rot;
        public bool Placed;
        public Vector2Int Anchor;
        public bool Held;
        public bool HeadOnPillow;
        public bool OnPillow;
        public Vector2Int[] BaseCells;      // every cell of the piece: the body (head first), then the toy cell
        public int BodyCount;               // how many of those are the cat itself
        public float SurfaceY;
        public bool Lively;                 // title screen: wake up now and then instead of sleeping for good

        CatParts _parts;
        Persona _who;
        Palette.Coat _coat;
        Material _mat, _outline, _fur;
        readonly List<MeshRenderer> _renderers = new List<MeshRenderer>();
        readonly HashSet<MeshRenderer> _furry = new HashSet<MeshRenderer>();
        bool _outlineAttached;
        int _shells;
        float _furLenBase;
        TextMeshPro _nameTag;
        float _tagShow, _tagHold, _highlightT;
        Color _highlightColor = Color.white;
        Transform _squash, _body, _head, _tail, _shadow, _bubbleRoot, _acc, _whiskers, _toy, _tongue3D, _noseBubble;
        static readonly Vector3 BubbleRoot = new Vector3(0.03f, 0.262f, -0.078f);     // one nostril (head space)
        Transform _tailTip;
        Transform[] _paws, _limbs;
        Vector3[] _limbRoot;
        // a paw holding a plush: its limb bends at an elbow (or knee) by the plush's edge, so seen from above the
        // forearm lies over the plush and the upper arm stays under it; the paw stays on the plush (only the pat
        // moves it, see CatActing)
        Transform[] _fore;
        Vector3[] _elbow;
        bool[] _holds;
        // a hugging arm (Hug) has three bits: the upper arm (out of sight), the forearm's bend up over the plush's
        // near edge, and the forearm lying on top to the paw; a ball of fur rounds off the bend at the wrist
        Transform[] _fore2, _knuckle;
        Vector3[] _wrist;
        bool[] _under;          // a paw out of sight under the plush (the arm under it): it does not move
        bool _toyRigid;         // a toy laid along a path (the held scarf): it does not squash when patted

        // stretch every limb from its shoulder or hip to where its paw is now
        void PoseLimbs()
        {
            if (_limbs == null) return;
            for (int i = 0; i < _limbs.Length; i++)
            {
                Vector3 paw = _paws[i].localPosition;
                if (_fore2 != null && _fore2[i] != null)
                {
                    // an arm draped over a round plush: shoulder -> elbow by the plush's edge -> wrist over its bulge ->
                    // paw on top; the wrist rides the paw's pat
                    Vector3 d = paw - _pawBase[i];
                    Vector3 e = _elbow[i] + d * 0.1f, w = _wrist[i] + d * 0.8f;
                    StretchLimb(_limbs[i], _limbRoot[i], e);
                    StretchLimb(_fore[i], e, w);
                    StretchLimb(_fore2[i], w, paw);
                    _knuckle[i].localPosition = w;
                    _knuckle[i].localScale = Vector3.one * _parts.limbWidth;
                }
                else if (_fore != null && _fore[i] != null)
                {
                    Vector3 e = _elbow[i] + (paw - _pawBase[i]) * 0.5f;     // the elbow follows the paw's small moves
                    StretchLimb(_limbs[i], _limbRoot[i], e);
                    StretchLimb(_fore[i], e, paw);
                }
                else StretchLimb(_limbs[i], _limbRoot[i], paw);
            }
        }

        void StretchLimb(Transform t, Vector3 from, Vector3 to, bool bendDown = false)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 1e-3f) return;
            t.localPosition = from;
            t.localRotation = Quaternion.LookRotation(d / len, bendDown ? Vector3.down : Vector3.up);
            t.localScale = new Vector3(_parts.limbWidth, _parts.limbWidth, len);
        }
        Vector3[] _pawBase; Quaternion[] _pawRotBase;
        Vector3 _headPosBase, _tailPosBase, _toyBase, _headLean;
        Quaternion _headBase, _tailBase, _accBase;
        float _headYawRest;
        int _toyPaw = -1;
        float[] _pawOnToy;      // how far a paw lying on the plush goes down when the plush is squashed (0: not on it)

        Vector3 _pos, _posTarget, _posVel, _velSmooth;
        float _yaw, _yawTarget, _yawVel;
        float _scale = 1f, _scaleTarget = 1f, _scaleVel;
        Vector3 _sq = Vector3.one, _sqVel;
        float _hopT = 1f, _hopHeight;
        Vector3 _hopFrom;
        bool _allMet, _hover, _invalid;
        float _outlineW, _outlineHold, _invalidAmt, _flash, _pickAmt;
        Vector3 _lag, _lagVel, _grabLocal;
        float _droop, _droopVel;
        float _lift = 1f, _liftVel;
        readonly List<Bubble> _bubbles = new List<Bubble>();
        bool[] _puffed;
        static readonly HashSet<int> _introduced = new HashSet<int>();

        static readonly int IdInvalid = Shader.PropertyToID("_Invalid");
        static readonly int IdFlash = Shader.PropertyToID("_Flash");
        static readonly int IdLag = Shader.PropertyToID("_JellyLag");
        static readonly int IdPivot = Shader.PropertyToID("_JellyPivot");
        static readonly int IdJelly = Shader.PropertyToID("_JellyParams");
        static readonly int IdOutlineW = Shader.PropertyToID("_OutlineWidth");

        public Vector3 Position => _pos;
        public bool AllMet => _allMet;
        public float Scale => _scale;
        public Palette.Coat Coat => _coat;
        public Persona Who => _who;

        sealed class Bubble
        {
            public Transform root;
            public GameObject check, cross;
            public Wish wish;
            public MeshRenderer bg;
            public BoxCollider hit;
        }

        public Vector2Int[] CurrentCells(Vector2Int anchor, int rot)
        {
            var res = new Vector2Int[BaseCells.Length];
            for (int i = 0; i < BaseCells.Length; i++) res[i] = anchor + Shapes.Rot(BaseCells[i], rot);
            return res;
        }

        // the whole piece on the board (cat and toy): what takes up space
        public Vector2Int[] BoardCells => Placed ? CurrentCells(Anchor, Rot) : null;

        // only the cat itself: what wishes look at
        public Vector2Int[] BoardBodyCells
        {
            get
            {
                if (!Placed) return null;
                var all = CurrentCells(Anchor, Rot);
                if (BodyCount >= all.Length) return all;
                var body = new Vector2Int[BodyCount];
                System.Array.Copy(all, body, BodyCount);
                return body;
            }
        }

        public bool HasToy => Def != null && Def.HasToy;
        public Vector2Int BoardToyCell => Anchor + Shapes.Rot(Def.toyCell, Rot);

        // footprint of the current rotation, relative to the pivot
        public void Footprint(out Vector2 min, out Vector2 max)
        {
            min = new Vector2(1e3f, 1e3f); max = new Vector2(-1e3f, -1e3f);
            foreach (var c in BaseCells)
            {
                var r = Shapes.Rot(c, Rot);
                min = Vector2.Min(min, new Vector2(r.x - 0.5f, r.y - 0.5f));
                max = Vector2.Max(max, new Vector2(r.x + 0.5f, r.y + 0.5f));
            }
        }

        // who wears a hat: Mochi a bobble hat, Biscuit a straw hat, Bean a beret, Waffle a party hat, Nutmeg a nightcap;
        // on its birthday (Days.cs) a cat with no hat of its own wears a party hat
        // the hat a cat wears: its own; on its birthday, a party hat
        public static int HatFor(int coat) => Days.IsBirthday(coat) ? (int)Hat.Party : OwnLook.HatOfCat + coat;

        public static int NeckFor(int coat) => coat == Cast.ScarfCoat ? OwnLook.NeckScarf : CatModels.Has(coat, CatModels.Piece.Neck) ? OwnLook.NeckOfCat + coat : 0;

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // a long tail curls to its usual side, or away from a plush that lies right beside it
        int TailSideFor(CatDef def)
        {
            int side = _parts.tailSide;
            if (!def.HasToy) return side;
            var body = Shapes.Cells[def.shape];
            var tailCell = body[body.Length - 1];
            if (!Adj(tailCell, def.toyCell)) return side;
            Vector3 tt = _parts.tailRot * Vector3.forward;
            float s = Vector3.Dot(V(def.toyCell - tailCell), Vector3.Cross(Vector3.up, tt));
            return Mathf.Abs(s) > 0.5f ? (s > 0f ? -1 : 1) : side;
        }

        public void Init(CatDef def, int index)
        {
            Def = def;
            Index = index;
            _who = Cast.Of(def.coat);
            BaseCells = def.PieceCells();
            BodyCount = Shapes.Cells[def.shape].Length;
            _coat = Palette.Coats[def.coat % Palette.Coats.Length];
            _parts = CatFactory.Build(def.shape, _who.chonk);
            InitActing();

            int stencil = 1 + (index % 200);
            _mat = Look.NewCatMaterial(_coat, _who, def.coat * 13 + index * 7 + def.shape.Length, stencil);
            _mat.SetVector("_BodyA", _mat.GetVector("_BodyA"));
            CatModels.Dress(_mat, def.coat, !def.own && !def.kitten && Shapes.Cells[def.shape].Length > 1);
            if (def.own && def.look.eyes > 0) CatModels.Eyes(_mat, OwnLook.Eyes[def.look.eyes]);
            if (def.kitten)
            {
                // a baby's coat is paler than its mum's, with a white bib
                foreach (var k in new[] { "_CoatBase", "_CoatMark", "_CoatMark2" }) _mat.SetColor(k, Color.Lerp(_mat.GetColor(k), Color.white, 0.24f));
                _mat.SetColor("_CoatBelly", Color.Lerp(_coat.belly, Color.white, 0.8f));
                var ba = _mat.GetVector("_BodyA"); _mat.SetVector("_BodyA", new Vector4(1f, ba.y, ba.z, ba.w));
            }
            _outline = Look.NewOutlineMaterial(stencil);
            _outline.SetVector("_EarPivot", _mat.GetVector("_EarPivot"));
            _shells = Look.FurShells;
            if (_shells > 0) { _fur = Look.NewFurMaterial(_mat, _who.fluff); _furLenBase = _fur.GetFloat("_FurLength"); }

            // a kitten (chapter 11) is the same curled-up one-square cat, a size smaller in its square
            // a hair above the ground: the round tummy dips below its own floor level, and the floor used to hide the
            // ink line along its lower edge
            Transform rig = NewChild("Lift", transform);
            rig.localPosition = new Vector3(0f, 0.08f, 0f);
            if (def.kitten) { rig = NewChild("Kitten", rig); rig.localScale = Vector3.one * 0.84f; }
            _squash = NewChild("Squash", rig);
            _body = MeshChild("Body", _squash, _parts.body, true);
            _furry.Add(_body.GetComponent<MeshRenderer>());

            var shape = _who.Head;
            _head = NewChild("Head", _squash);
            _head.localPosition = _headPosBase = _parts.headPos;
            _head.localRotation = _headBase = _parts.headRot;
            _head.localScale = Vector3.one * _parts.headScale;
            _furry.Add(MeshChild("HeadMesh", _head, CatModels.Get(def.coat, CatModels.Piece.Head) ?? CatFactory.Head(shape), true).GetComponent<MeshRenderer>());
            _whiskers = MeshChild("Whiskers", _head, CatModels.Get(def.coat, CatModels.Piece.Whiskers) ?? CatFactory.Whiskers(shape, _who.whiskers * (def.kitten ? 0.62f : 1f), _coat.darkFur), false);
            var faceBits = CatModels.Get(def.coat, CatModels.Piece.Face);
            if (faceBits != null) MeshChild("FaceBits", _head, faceBits, true);
            MeshChild("Nose", _head, CatFactory.Nose, false);
            _noseBubble = MeshChild("NoseBubble", _head, CatFactory.NoseBubble, false);
            _noseBubble.gameObject.SetActive(false);
            if (_who.tongue >= 0.9f)
            {
                // the goofy one: a real tongue hanging out, off to one side
                _tongue3D = MeshChild("Tongue", _head, CatFactory.Tongue, false);
                _tongue3D.localPosition = new Vector3(0.05f * Mathf.Clamp(_who.tongueSide, -1f, 1f), 0f, 0f);
            }

            _tail = NewChild("TailPivot", _squash);
            _tail.localPosition = _tailPosBase = _parts.tailPos;
            _tail.localRotation = _tailBase = _parts.tailRot;
            _tail.localScale = Vector3.one * _parts.tailScale;
            if (_parts.longTail)
            {
                // a long tail with its own cell: base + a tip that wiggles on its own
                _furry.Add(MeshChild("TailBase", _tail, CatFactory.LongTailBase(_who.tailFat), true).GetComponent<MeshRenderer>());
                _tailTip = NewChild("TailTip", _tail);
                _tailTip.localPosition = new Vector3(0f, 0f, 0.44f);
                _furry.Add(MeshChild("TailTipMesh", _tailTip, CatFactory.LongTailTip(TailSideFor(def), _who.tailFat), true).GetComponent<MeshRenderer>());
            }
            else if (_parts.wrapTail) _furry.Add(MeshChild("TailMesh", _tail, CatFactory.WrapTail(_parts.tailSide, _who.tailFat), true).GetComponent<MeshRenderer>());
            else _furry.Add(MeshChild("TailMesh", _tail, CatFactory.Tail(_who.tailFat), true).GetComponent<MeshRenderer>());

            _paws = new Transform[_parts.pawPos.Length];
            _pawBase = (Vector3[])_parts.pawPos.Clone();
            _pawRotBase = (Quaternion[])_parts.pawRot.Clone();
            _pawOnToy = new float[_pawBase.Length];
            for (int i = 0; i < _paws.Length; i++)
                _paws[i] = MeshChild(_parts.pawHind[i] ? "PawHind" : "PawFront", _squash, _parts.pawHind[i] ? CatFactory.PawHind : CatFactory.PawFront, true);
            // arms and legs: each paw is joined to the body by a furry limb from its shoulder or hip, a little out
            // to the side of the body and low down, so the cat has real limbs and not loose mitts
            _limbs = new Transform[_paws.Length];
            _limbRoot = new Vector3[_paws.Length];
            _fore = new Transform[_paws.Length];
            _fore2 = new Transform[_paws.Length];
            _knuckle = new Transform[_paws.Length];
            _elbow = new Vector3[_paws.Length];
            _wrist = new Vector3[_paws.Length];
            _under = new bool[_paws.Length];
            _holds = new bool[_paws.Length];
            for (int i = 0; i < _paws.Length; i++)
            {
                int pair = (i ^ 1) < _paws.Length ? (i ^ 1) : i;
                Vector3 outward = Flat(_parts.pawPos[i] - _parts.pawPos[pair]);
                outward = outward.sqrMagnitude > 1e-4f ? outward.normalized : Vector3.right;
                Vector3 back = -Flat(_parts.pawRot[i] * Vector3.forward).normalized;
                // the shoulder or hip sits at the side of the body, a little behind the paw, so the limb folds up
                // onto the body from the side and never comes out through the tummy
                Vector3 root = _parts.pawPos[i] + outward * 0.06f + back * 0.12f;
                root.y = 0.23f;
                _limbRoot[i] = root;
                _limbs[i] = MeshChild("Limb", _squash, CatFactory.Limb, true);
                _furry.Add(_limbs[i].GetComponent<MeshRenderer>());
            }

            // what it wears: every cat its own hat and its own thing round the neck; your cat what you picked
            int hat = def.own ? def.look.hat : HatFor(def.coat);
            if (hat != 0 && !def.kitten)
            {
                int from = hat - OwnLook.HatOfCat;
                var ht = MeshChild("Hat", _head, from >= 0 ? CatModels.Get(from, CatModels.Piece.Hat) : CatFactory.HatMesh((Hat)hat), true);
                if (from >= 0 && from != def.coat)
                {
                    // a hat borrowed from another cat is let out or taken in for this head
                    var mine = CatModels.Heads[def.coat]; var its = CatModels.Heads[from];
                    ht.localScale = new Vector3(mine.wide / its.wide, 1f, mine.high / its.high);
                }
            }
            int neck = def.own ? def.look.neck : def.kitten ? 0 : NeckFor(def.coat);
            var neckMesh = OwnLook.NeckMesh(neck);
            if (neckMesh != null)
            {
                _acc = MeshChild("Accessory", _squash, neckMesh, true);
                _acc.localPosition = _parts.chestPos;
                _acc.localRotation = _accBase = _parts.chestRot;
                _acc.localScale = Vector3.one * _parts.accScale;
            }

            if (neck == OwnLook.NeckScarf) BuildScarf();
            if (def.HasToy) BuildToy();
            else if (_parts.widePlush) BuildWidePlush();
            // a cat holding a plush does not wear its little fish charm: next to the plush it looks like a second toy
            if (_acc != null && neck == OwnLook.NeckFish && (def.HasToy || _parts.widePlush)) _acc.gameObject.SetActive(false);
            for (int i = 0; i < _paws.Length; i++) { _paws[i].localPosition = _pawBase[i]; _paws[i].localRotation = _pawRotBase[i]; _paws[i].localScale = Vector3.one * _parts.pawScale; }
            PoseLimbs();

            // touch targets: one box per cell (the toy's cell too: grab the toy and the cat comes along)
            var hit = NewChild("Hit", transform);
            foreach (var c in BaseCells)
            {
                var bc = hit.gameObject.AddComponent<BoxCollider>();
                bc.center = new Vector3(c.x, 0.3f, c.y);
                bc.size = new Vector3(1.0f, 0.8f, 1.0f);
            }

            // soft contact shadow
            var mb = new MeshBuilder();
            // under the cat's own squares only (and the bits between them), so it never darkens a neighbour
            foreach (var c in BaseCells)
                mb.FlatQuad(new Vector3(c.x, 0f, c.y), new Vector2(0.96f, 0.96f), Palette.WithAlpha(Palette.Shadow, 0.26f), new Vector4(0, 0, 1, 1), Vector3.up);
            for (int i = 0; i < BaseCells.Length; i++)
                for (int j = i + 1; j < BaseCells.Length; j++)
                {
                    var dd = BaseCells[i] - BaseCells[j];
                    if (Mathf.Abs(dd.x) + Mathf.Abs(dd.y) != 1) continue;
                    mb.FlatQuad(new Vector3((BaseCells[i].x + BaseCells[j].x) * 0.5f, 0f, (BaseCells[i].y + BaseCells[j].y) * 0.5f), new Vector2(0.96f, 0.96f),
                        Palette.WithAlpha(Palette.Shadow, 0.2f), new Vector4(0, 0, 1, 1), Vector3.up);
                }
            _shadow = NewChild("ContactShadow", transform);
            _shadow.gameObject.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Shadow");
            var smr = _shadow.gameObject.AddComponent<MeshRenderer>();
            smr.sharedMaterial = Look.ContactShadow;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smr.receiveShadows = false;

            _bubbleRoot = NewChild("Bubbles", transform);
            _grabLocal = _parts.center;

            // name label (shown when touched, highlighted, or at the start of a level)
            var tagGo = new GameObject("NameTag");
            tagGo.transform.SetParent(transform, false);
            _nameTag = tagGo.AddComponent<TextMeshPro>();
            _nameTag.font = UiKit.Display;
            _nameTag.fontSharedMaterial = UiKit.NameTagMaterial;
            _nameTag.text = TagText(false);
            _nameTag.fontSize = 3.4f;
            _nameTag.alignment = TextAlignmentOptions.Center;
            _nameTag.textWrappingMode = TextWrappingModes.NoWrap;
            _nameTag.color = Color.white;
            _nameTag.rectTransform.sizeDelta = new Vector2(6f, 1.6f);
            tagGo.SetActive(false);

            ApplyMaterials();
        }

        string TagText(bool withLine)
        {
            string s = Def.name;
            if (Def.HasToy) s += " + " + Cast.ToyName(Def.toy);
            // a kitten is introduced by its mum (it wears her coat, not her personality); your own cat is simply yours
            string line = Def.kitten ? Loc.F("{0}'s kitten", _who.name) : Loc.T(Def.own ? "Your cat" : _who.line);
            // the 3D letters cannot draw every script: a language they lack keeps the name alone
            if (Loc.Current != null && Loc.Current.shaped) line = null;
            else if (line != null && _nameTag != null && !_nameTag.font.HasCharacters(line)) line = null;
            if (withLine && !string.IsNullOrEmpty(line)) s += "\n<size=58%>" + line + "</size>";
            return s;
        }

        // ------------------------------------------------------------------ the toy
        // The cat holds its plush close: the plush lies in its own square, snug against the cat, and the cat hugs it.
        // It is drawn with the cat's material and fur, so it wobbles, outlines and stripes with the cat. (It still
        // is not the cat: wishes only look at the body cells.)
        Vector3 _toyScale = Vector3.one;
        Vector3 _toyMid;                                    // the middle of the plush (cat space): the head turns to it
        Transform _toyFaceT;                                // the plush's sewn face
        readonly List<Mesh> _ownMeshes = new List<Mesh>();  // meshes built for this cat alone (a scarf laid along a path)

        static bool RoundPlush(ToyKind k) =>
            k == ToyKind.NightLight || k == ToyKind.Cushion || k == ToyKind.Blanket || k == ToyKind.Doughnut || k == ToyKind.Rock || k == ToyKind.YarnBall;

        static bool Adj(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) == 1;
        static Vector3 V(Vector2Int c) => new Vector3(c.x, 0f, c.y);
        static int Dot2(Vector2Int a, Vector2Int b) => a.x * b.x + a.y * b.y;

        // Where the plush lies decides how it is held:
        //  - beside the chest (every single plush in the levels) or beside the head: hugged (Hug), the way you hug a
        //    pillow: both forearms over it, paws on top, the upper arms out of sight under it;
        //  - above the head: a pillow; by the hips or the tail: tucked against the cat's side.
        // Two-square plushes (the scarf, the big fish): BuildLongToy. A T-shaped cat holds its long fish across its
        // chest (BuildWidePlush).
        void BuildToy()
        {
            Vector3 tc = V(Def.toyCell);
            Vector3 F = _headBase * Vector3.forward;
            var body = Shapes.Cells[Def.shape];
            bool round = RoundPlush(Def.toy);

            _toy = MeshChild("Toy", _squash, ToyFactory.Mesh(Def.toy), true);
            _furry.Add(_toy.GetComponent<MeshRenderer>());      // plush is fuzzy, like the cat
            var toyFace = ToyFactory.FaceMesh(Def.toy);
            if (toyFace != null) _toyFaceT = MeshChild("ToyFace", _toy, toyFace, false);

            Vector2Int fwdCell = body.Length > 1 ? body[0] - body[1] : new Vector2Int(0, 1);
            bool pillow = false;
            if (Def.hasToy2) pillow = BuildLongToy(body, fwdCell, F);
            else
            {
                int near = -1;
                for (int i = 0; i < body.Length; i++) if (Adj(body[i], Def.toyCell)) { near = i; break; }
                int far = near;
                for (int i = body.Length - 1; i >= 0; i--) if (Adj(body[i], Def.toyCell)) { far = i; break; }
                bool byHead = near == 0 && body.Length > 1;
                bool byChest = body.Length > 1 && Adj(body[1], Def.toyCell) && Dot2(Def.toyCell - body[1], fwdCell) == 0;
                bool above = byHead && !byChest && Def.toyCell - body[0] == fwdCell;
                if (above)
                {
                    // above the head: the plush lies across under the head as a pillow
                    pillow = true;
                    Vector3 outDir = Flat(tc - V(body[0])).normalized;
                    _toy.localPosition = tc - outDir * 0.32f;
                    _toy.localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, outDir), Vector3.up);
                    _toyScale = round ? Vector3.one * 1.25f : new Vector3(1.05f, 1f, 1.35f);
                    _toyMid = _toy.localPosition;
                }
                else if (byChest)
                {
                    // hugged the way cats really hug a plush: pulled onto the chest under the chin, lying across it and
                    // out over its own square, both front paws on it (the arms keep their own length)
                    if (Def.toy == ToyKind.Scarf)
                        WearScarf(V(body[1]), F, _headBase * Vector3.right, Vector3.Dot(tc - V(body[1]), _headBase * Vector3.right) >= 0f ? 1 : -1);
                    else LayOnChest(V(body[1]), Flat(tc - V(body[1])).normalized, F, round, ShortBody());
                }
                else if (byHead)
                {
                    // beside the head: snug against the cat's cheek
                    Vector3 cell = V(body[0]);
                    LayPlush(cell, Flat(tc - cell).normalized, F * -0.12f, round, 0.42f);
                }
                else
                {
                    // a kitten's plush, or one by the hips or the tail: tucked against the cat's side
                    Vector3 cell = V(body[Mathf.Max(0, far)]);
                    Vector3 side = Flat(tc - cell).normalized;
                    LayPlush(cell, side, Vector3.zero, round, body.Length == 1 ? 0.36f : 0.32f);
                }
            }
            _toy.localScale = _toyScale;
            _toyBase = _toy.localPosition;
            ContrastToy();
            if (_toyPaw >= 0) TuckUnderPlush();

            // the head: resting on a pillow, or leaning towards a plush hugged close by
            Vector3 toHead = Flat(_toyMid - Flat(_headPosBase));
            if (pillow) _headLean = F * 0.08f + Vector3.up * 0.13f;
            else if (toHead.magnitude < 1.1f && toHead.sqrMagnitude > 1e-4f)
            {
                Vector3 R = _headBase * Vector3.right;
                float sd = Vector3.Dot(toHead.normalized, R);
                _headYawRest = Mathf.Abs(sd) > 0.3f ? Mathf.Sign(sd) * 14f : 0f;
                _headLean = toHead.normalized * 0.04f;
            }
        }

        // A plush two squares long (the scarf, the big fish) is held straight across the chest, one end over each side
        // square: the piece is a "+" (a T for a two-square cat). It is never bent. (Every level has it that way; a
        // pair of squares anywhere else is laid straight along its squares, on the quilt.)
        bool BuildLongToy(Vector2Int[] body, Vector2Int fwd, Vector3 F)
        {
            Vector2Int ch = body.Length > 1 ? body[1] : body[0];
            Vector2Int d1 = Def.toyCell - ch, d2 = Def.toy2Cell - ch;
            Vector3 R = _headBase * Vector3.right;
            if (body.Length > 1 && d1 == -d2 && Mathf.Abs(d1.x) + Mathf.Abs(d1.y) == 1 && Dot2(d1, fwd) == 0)
            {
                if (Def.toy == ToyKind.Scarf) WearScarf(V(ch), F, R, 0);
                else FishAcross(V(ch), F, R, (Def.coat % 2 == 0) ? R : -R);
                return false;
            }
            Vector3 A = V(Def.toyCell), B = V(Def.toy2Cell);
            Vector3 dir = (B - A).normalized;
            if (Def.toy == ToyKind.Scarf)
                LayScarf(new List<Vector3> { A - dir * 0.42f + Vector3.up * 0.13f, B + dir * 0.42f + Vector3.up * 0.13f });
            else
            {
                var b = _toy.GetComponent<MeshFilter>().sharedMesh.bounds;
                _toyScale = new Vector3(0.82f, 0.9f, 1.85f / Mathf.Max(0.3f, b.size.z));
                var rot = Quaternion.LookRotation(dir, Vector3.up);
                _toy.localRotation = rot;
                _toy.localPosition = (A + B) * 0.5f - rot * Vector3.Scale(new Vector3(b.center.x, b.min.y, b.center.z), _toyScale) + Vector3.up * 0.02f;
            }
            _toyMid = (A + B) * 0.5f;
            return false;
        }

        // Noodle's scarf is worn, not held: wrapped round his neck (a band over the front of the neck, like Pudding's) with
        // its knitted ends lying out over its squares: one end into each side square (the "+"), or both ends, from a knot
        // on that side, into the one square beside the chest. Nothing holds it, so his paws stay folded on his chest.
        // sides: 0 = both sides, +1 / -1 = only the side towards +R / -R.
        void WearScarf(Vector3 c, Vector3 F, Vector3 R, int sides)
        {
            Color a = Palette.Hex("#3DB8A8"), b = Palette.Hex("#FFF3DA"), pink = Palette.Hex("#FF8FA3");
            Vector3 up = Vector3.up;
            var mb = new MeshBuilder();
            Vector3 N = _parts.chestPos + F * 0.04f;
            var band = new List<Vector3>();
            for (int i = 0; i <= 18; i++)
            {
                float ang = Mathf.Lerp(-84f, 84f, i / 18f) * Mathf.Deg2Rad;
                band.Add(N + R * (Mathf.Sin(ang) * 0.36f) + up * (Mathf.Cos(ang) * 0.3f - 0.27f) + F * (0.03f - Mathf.Cos(ang) * 0.04f));
            }
            mb.Tube(band, 0.085f, 0.085f, a, 14, true, t => (Mathf.FloorToInt(t * 11f) % 2 == 0) ? a : b);
            var ends = new List<List<Vector3>>();
            if (sides == 0)
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector3 sd = R * k;
                    ends.Add(new List<Vector3> {
                        N + sd * 0.34f - up * 0.16f - F * 0.02f,
                        c + sd * 0.62f + F * 0.3f + up * 0.12f,
                        c + sd * 1.3f - F * 0.05f + up * 0.1f });
                }
            }
            else
            {
                Vector3 sd = R * sides;
                Vector3 knot = N + sd * 0.27f + up * 0.03f - F * 0.05f;
                mb.Ellipsoid(knot, new Vector3(0.1f, 0.09f, 0.095f), a, 14, 10);
                ends.Add(new List<Vector3> { knot + sd * 0.04f, c + sd * 0.62f + F * 0.42f + up * 0.12f, c + sd * 1.3f + F * 0.2f + up * 0.1f });
                ends.Add(new List<Vector3> { knot - F * 0.04f, c + sd * 0.6f + F * 0.16f + up * 0.12f, c + sd * 1.28f - F * 0.22f + up * 0.1f });
            }
            foreach (var e in ends)
            {
                var pts = Resample(e, 0.05f);
                float len = 0f;
                for (int i = 1; i < pts.Count; i++) len += (pts[i] - pts[i - 1]).magnitude;
                float pairs = Mathf.Max(3f, Mathf.Round(len / 0.26f));
                mb.Tube(pts, 0.1f, 0.1f, a, 12, true, t => t > 0.94f ? pink : (Mathf.Repeat(t * pairs, 1f) < 0.5f ? a : b));
                Vector3 tip = pts[pts.Count - 1];
                Vector3 d = Flat(tip - pts[pts.Count - 2]).normalized;
                Vector3 across = Vector3.Cross(up, d);
                for (int k = -1; k <= 1; k++)
                    mb.Tube(new List<Vector3> { tip + across * (k * 0.05f) + d * 0.08f - up * 0.02f, tip + across * (k * 0.07f) + d * 0.17f - up * 0.04f }, 0.022f, 0.018f, pink, 6, true);
            }
            var m = mb.ToMesh("WornScarf");
            CatFactory.SetPart(m, CatFactory.PartPlain);
            _ownMeshes.Add(m);
            _toy.GetComponent<MeshFilter>().sharedMesh = m;
            _toy.localPosition = Vector3.zero;
            _toy.localRotation = Quaternion.identity;
            _toyScale = Vector3.one;
            _toyRigid = true;
            _toyMid = Flat(_headPosBase);           // worn: the head does not turn to it
        }

        // How a cat holds a plush that lies across its body: the plush lies just below its shoulders (its edge towards the
        // head at HoldEdge from the middle of the chest square), so both arms come down over it from the top of the chest,
        // under the chin, and both paws rest on its top. No part of an arm goes under or into the plush.
        const float HoldEdge = 0.34f;

        // the big fish held straight across the chest (the T-cat's way too): stiff and level, lying on the cat's body (its
        // top just clear of the fur), its two ends over the side squares
        void FishAcross(Vector3 c, Vector3 F, Vector3 R, Vector3 dir)
        {
            var mesh = _toy.GetComponent<MeshFilter>().sharedMesh;
            var b = mesh.bounds;
            _toyScale = new Vector3(0.82f, 0.9f, 1.5f);            // nearly three squares long
            float halfW = 0.5f * b.size.x * _toyScale.x;
            float across = HoldEdge - halfW;                        // its middle line
            var rot = Quaternion.LookRotation(dir, Vector3.up);
            float rest = 0f;
            var bv = _parts.body.vertices;
            for (int i = 0; i < bv.Length; i++)
                if (Mathf.Abs(Vector3.Dot(bv[i] - c, F) - across) < halfW * 0.7f) rest = Mathf.Max(rest, bv[i].y);
            if (rest <= 0f) rest = 0.5f;
            float height = (b.max.y - b.min.y) * _toyScale.y;
            float bottom = Mathf.Max(0.12f, rest + 0.06f - height);
            _toy.localRotation = rot;
            _toy.localPosition = c + F * across - dir * (b.center.z * _toyScale.z) + Vector3.up * (bottom - b.min.y * _toyScale.y);
            _toy.localScale = _toyScale;
            _toyMid = c + F * across;
            PawsFromTop(c, F, HoldEdge - 0.17f, height * 0.4f);
        }

        // a quick height map: the highest point in each little square (0.08 across) of a grid over the cat
        const float BinSize = 0.08f;
        static long BinKey(float x, float z) => ((long)Mathf.FloorToInt(x / BinSize) << 32) | (uint)Mathf.FloorToInt(z / BinSize);
        static void Bin(Dictionary<long, float> m, Vector3 p)
        {
            long k = BinKey(p.x, p.z);
            if (!m.TryGetValue(k, out float y) || p.y > y) m[k] = p.y;
        }
        static Vector3 BinCentre(long k) => new Vector3(((int)(k >> 32) + 0.5f) * BinSize, 0f, ((int)(k & 0xffffffffL) + 0.5f) * BinSize);

        // how many squares the cat's body itself takes (a long tail's square is not body): two means its chest square
        // is its tummy and hips too
        bool ShortBody() => Shapes.Cells[Def.shape].Length - (_parts.longTail ? 1 : 0) <= 2;

        // how high the cat's chest (and its fur) reaches round its middle
        float ChestTop(Vector3 c, Vector3 F)
        {
            float top = 0f;
            var bv = _parts.body.vertices;
            for (int i = 0; i < bv.Length; i++)
                if (Flat(bv[i] - c).magnitude < 0.3f) top = Mathf.Max(top, bv[i].y);
            return top > 0f ? top : 0.45f;
        }

        // A plush hugged at the chest: lying straight across the cat's body just below its shoulders, from the far side of
        // its tummy out over its own square ("-I" / "I-"), its thicker end on the cat. It sinks into the soft body (its
        // top only just clears the fur), so the arms that come down onto it from the chest keep their own length. A round
        // plush stays round.
        void LayOnChest(Vector3 c, Vector3 side, Vector3 F, bool round, bool shortBody)
        {
            var mesh = _toy.GetComponent<MeshFilter>().sharedMesh;
            var b = mesh.bounds;
            const float thick = 0.32f;                              // squeezed a little in the hug
            Vector3 up = Vector3.up;
            float s0 = -0.24f, s1, halfW;
            if (round)
            {
                // a round plush sits a little closer in, so both paws rest on its top (a dome's rim is no place to hold)
                float d = shortBody ? 0.8f : 0.86f;
                float k = d / Mathf.Max(0.3f, Mathf.Max(b.size.x, b.size.z));
                _toyScale = new Vector3(k, Mathf.Min(k, thick / Mathf.Max(0.1f, b.max.y)), k);
                s0 = -0.28f; s1 = s0 + d; halfW = 0.5f * d;
            }
            else
            {
                s1 = 1.32f;
                float wide = shortBody ? 0.7f : 0.76f;
                float sx = wide / Mathf.Max(0.3f, b.size.x), sz = (s1 - s0) / Mathf.Max(0.3f, b.size.z);
                _toyScale = new Vector3(sx, Mathf.Min(Mathf.Min(sx, sz), thick / Mathf.Max(0.1f, b.max.y)), sz);
                halfW = 0.5f * wide;
            }
            float fC = HoldEdge - halfW;
            Vector3 pN = c + side * s0 + F * fC, pF = c + side * s1 + F * fC;
            float len = s1 - s0;
            float tk = b.max.y * _toyScale.y;
            bool flip = FrontThicker(mesh);                          // the model's front is its thicker end: that end on the cat
            var rotY = Quaternion.LookRotation(flip ? -side : side, up);
            Vector3 midF = (pN + pF) * 0.5f;
            Vector3 pos0 = midF - rotY * Vector3.Scale(new Vector3(b.center.x, b.min.y, b.center.z), _toyScale);
            // how high it must lie so its top just clears the cat and its fur wherever it is thick (its thin rim may
            // press into the soft body): its near end lifted, its far end on the quilt
            var toyMap = new Dictionary<long, float>();
            foreach (var v in mesh.vertices) Bin(toyMap, pos0 + rotY * Vector3.Scale(v, _toyScale));
            var bodyMap = new Dictionary<long, float>();
            foreach (var v in _parts.body.vertices) Bin(bodyMap, v);
            float liftF = 0.02f, liftN = liftF;
            foreach (var kv in toyMap)
            {
                if (kv.Value < tk * 0.5f || !bodyMap.TryGetValue(kv.Key, out float bodyY)) continue;
                float t = Mathf.Clamp01(Vector3.Dot(Flat(BinCentre(kv.Key)) - Flat(pN), side) / len);
                if (t > 0.9f) continue;
                liftN = Mathf.Max(liftN, (bodyY + 0.05f - kv.Value - liftF * t) / (1f - t));
            }
            float pitch = Mathf.Atan2(liftN - liftF, len) * Mathf.Rad2Deg;
            var rot = rotY * Quaternion.Euler(flip ? -pitch : pitch, 0f, 0f);
            Vector3 mid = midF + up * ((liftN + liftF) * 0.5f);
            _toy.localRotation = rot;
            _toy.localPosition = mid - rot * Vector3.Scale(new Vector3(b.center.x, b.min.y, b.center.z), _toyScale);
            _toyMid = Flat(mid);
            PawsFromTop(c, F, HoldEdge - 0.17f, tk * (round ? 0.6f : 0.4f));
        }

        // is a plush model thicker at its front (+z) end than at its back end
        static bool FrontThicker(Mesh m)
        {
            var b = m.bounds;
            float front = 0f, back = 0f;
            foreach (var v in m.vertices)
            {
                float t = (v.z - b.min.z) / Mathf.Max(1e-4f, b.size.z);
                if (t > 0.6f) front = Mathf.Max(front, v.y);
                else if (t < 0.4f) back = Mathf.Max(back, v.y);
            }
            return front > back + 0.005f;
        }

        // a smooth curve (Catmull-Rom) through the points, as points evenly spaced along it
        static List<Vector3> Resample(List<Vector3> pts, float step)
        {
            var dense = Smooth(pts, Mathf.Max(8, pts.Count * 24));
            var res = new List<Vector3> { dense[0] };
            float acc = 0f;
            for (int i = 1; i < dense.Count; i++)
            {
                Vector3 a = dense[i - 1], b = dense[i];
                float seg = (b - a).magnitude;
                while (seg > 1e-6f && acc + seg >= step)
                {
                    a = Vector3.Lerp(a, b, (step - acc) / seg);
                    res.Add(a);
                    seg = (b - a).magnitude;
                    acc = 0f;
                }
                acc += seg;
            }
            if ((res[res.Count - 1] - dense[dense.Count - 1]).magnitude > step * 0.3f) res.Add(dense[dense.Count - 1]);
            return res;
        }

        // a path made smooth (Catmull-Rom), n points
        static List<Vector3> Smooth(List<Vector3> p, int n)
        {
            var res = new List<Vector3>();
            int segs = p.Count - 1;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n * segs;
                int k = Mathf.Min(segs - 1, Mathf.FloorToInt(u));
                float t = u - k;
                Vector3 p0 = p[Mathf.Max(0, k - 1)], p1 = p[k], p2 = p[k + 1], p3 = p[Mathf.Min(p.Count - 1, k + 2)];
                float t2 = t * t, t3 = t2 * t;
                res.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3));
            }
            return res;
        }

        // a big plush lying across its own square, from just outside the cat's side (inner, in squares from the
        // middle of the cat) to the square's far edge: it fills the square but never pokes into the cat
        void LayPlush(Vector3 cell, Vector3 side, Vector3 shift, bool round, float inner, float lean = 0f)
        {
            var b = _toy.GetComponent<MeshFilter>().sharedMesh.bounds;
            float len = 1.47f - inner;
            float reach;
            if (round)
            {
                float d = Mathf.Min(1.1f, len);
                float s = Mathf.Clamp(d / Mathf.Max(0.3f, Mathf.Max(b.size.x, b.size.z)), 0.8f, 1.6f);
                _toyScale = new Vector3(s, s * 1.02f, s);
                reach = 0.5f * Mathf.Max(b.size.x, b.size.z) * s;
            }
            else
            {
                float sz = Mathf.Clamp(len / Mathf.Max(0.3f, b.size.z), 0.8f, 1.8f);
                float sx = Mathf.Clamp(0.92f / Mathf.Max(0.3f, b.size.x), 0.8f, 1.35f);
                _toyScale = new Vector3(sx, 0.44f * (sx + sz), sz);
                reach = 0.5f * b.size.z * sz;
            }
            var rot = Quaternion.LookRotation(side, Vector3.up);
            Vector3 centre = cell + side * (inner + reach) + shift;
            Vector3 off = rot * Vector3.Scale(new Vector3(b.center.x, 0f, b.center.z), _toyScale);
            _toy.localRotation = rot;
            _toy.localPosition = centre - off + Vector3.up * 0.1f;
            _toyMid = centre;
            if (lean > 0f)
            {
                // leaning on the cat: turned about the line along the cat so the end by the cat rises `lean` and the
                // far end stays down
                Vector3 along = Vector3.Cross(Vector3.up, side);
                float ang = Mathf.Atan2(lean, 2f * Mathf.Max(0.2f, reach)) * Mathf.Rad2Deg;
                _toy.localRotation = Quaternion.AngleAxis(ang, along) * rot;
                _toy.localPosition += Vector3.up * (lean * 0.5f);
            }
        }

        // how high the cat's body (with a little fur) reaches in the strip beside it where a hugged plush's near end
        // lies (from `inner` to 0.2 further out, along the cat's chest square)
        float BodyTopBeside(Vector3 cell, Vector3 side, float inner)
        {
            Vector3 along = Vector3.Cross(Vector3.up, side);
            var bv = _parts.body.vertices;
            float top = 0f;
            for (int i = 0; i < bv.Length; i++)
            {
                Vector3 d = bv[i] - cell;
                float s = Vector3.Dot(d, side);
                if (s >= inner - 0.02f && s <= inner + 0.2f && Mathf.Abs(Vector3.Dot(d, along)) < 0.5f) top = Mathf.Max(top, bv[i].y);
            }
            return top;
        }

        // the scarf, knitted along a path in the cat's own space (it is soft, so it lies the way it is put): teal and
        // cream stripes, pink ends with a little fringe
        void LayScarf(List<Vector3> pts)
        {
            // a smooth curve through the points, with a ring every 0.05 all along it: even stripes, round corners
            pts = Resample(pts, 0.05f);
            Color a = Palette.Hex("#3DB8A8"), b = Palette.Hex("#FFF3DA"), c = Palette.Hex("#FF8FA3");
            float len = 0f;
            for (int i = 1; i < pts.Count; i++) len += (pts[i] - pts[i - 1]).magnitude;
            float pairs = Mathf.Max(4f, Mathf.Round(len / 0.26f));
            var mb = new MeshBuilder();
            mb.Tube(pts, 0.13f, 0.13f, a, 12, true, t => t < 0.035f || t > 0.965f ? c : (Mathf.Repeat(t * pairs, 1f) < 0.5f ? a : b));
            for (int e = 0; e < 2; e++)
            {
                Vector3 end = e == 0 ? pts[0] : pts[pts.Count - 1];
                Vector3 d = Flat(end - (e == 0 ? pts[1] : pts[pts.Count - 2])).normalized;
                Vector3 across = Vector3.Cross(Vector3.up, d);
                for (int k = -1; k <= 1; k++)
                    mb.Tube(new List<Vector3> { end + across * (k * 0.06f) + d * 0.1f - Vector3.up * 0.02f, end + across * (k * 0.08f) + d * 0.2f - Vector3.up * 0.05f }, 0.025f, 0.02f, c, 6, true);
            }
            var m = mb.ToMesh("Scarf");
            CatFactory.SetPart(m, CatFactory.PartPlain);
            _ownMeshes.Add(m);
            _toy.GetComponent<MeshFilter>().sharedMesh = m;
            _toy.localPosition = Vector3.zero;
            _toy.localRotation = Quaternion.identity;
            _toyScale = Vector3.one;
            _toyRigid = true;
        }

        // The top of a mesh laid somewhere (in the cat's space): how high it reaches over a point, or over a small
        // round patch. A paw put on it at that height rests on its surface and never sinks in.
        sealed class Surface
        {
            readonly Vector3[] _w;
            readonly int[] _t;
            public Surface(Mesh m, Vector3 pos, Quaternion rot, Vector3 scale)
            {
                var v = m.vertices;
                _t = m.triangles;
                _w = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++) _w[i] = pos + rot * Vector3.Scale(v[i], scale);
            }
            public float At(Vector3 q)
            {
                float best = float.NegativeInfinity;
                for (int i = 0; i + 2 < _t.Length; i += 3)
                {
                    Vector3 a = _w[_t[i]], b = _w[_t[i + 1]], c = _w[_t[i + 2]];
                    if (q.x < Mathf.Min(a.x, Mathf.Min(b.x, c.x)) || q.x > Mathf.Max(a.x, Mathf.Max(b.x, c.x))) continue;
                    if (q.z < Mathf.Min(a.z, Mathf.Min(b.z, c.z)) || q.z > Mathf.Max(a.z, Mathf.Max(b.z, c.z))) continue;
                    float det = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(det) < 1e-9f) continue;
                    float l1 = ((b.z - c.z) * (q.x - c.x) + (c.x - b.x) * (q.z - c.z)) / det;
                    float l2 = ((c.z - a.z) * (q.x - c.x) + (a.x - c.x) * (q.z - c.z)) / det;
                    float l3 = 1f - l1 - l2;
                    if (l1 < 0f || l2 < 0f || l3 < 0f) continue;
                    best = Mathf.Max(best, l1 * a.y + l2 * b.y + l3 * c.y);
                }
                return best;
            }
            // its top and its underside right over / under a point
            public void Span(Vector3 q, out float hi, out float lo)
            {
                hi = float.NegativeInfinity; lo = float.PositiveInfinity;
                for (int i = 0; i + 2 < _t.Length; i += 3)
                {
                    Vector3 a = _w[_t[i]], b = _w[_t[i + 1]], c = _w[_t[i + 2]];
                    if (q.x < Mathf.Min(a.x, Mathf.Min(b.x, c.x)) || q.x > Mathf.Max(a.x, Mathf.Max(b.x, c.x))) continue;
                    if (q.z < Mathf.Min(a.z, Mathf.Min(b.z, c.z)) || q.z > Mathf.Max(a.z, Mathf.Max(b.z, c.z))) continue;
                    float det = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(det) < 1e-9f) continue;
                    float l1 = ((b.z - c.z) * (q.x - c.x) + (c.x - b.x) * (q.z - c.z)) / det;
                    float l2 = ((c.z - a.z) * (q.x - c.x) + (a.x - c.x) * (q.z - c.z)) / det;
                    float l3 = 1f - l1 - l2;
                    if (l1 < 0f || l2 < 0f || l3 < 0f) continue;
                    float y = l1 * a.y + l2 * b.y + l3 * c.y;
                    hi = Mathf.Max(hi, y); lo = Mathf.Min(lo, y);
                }
            }
            public float Over(Vector3 p, float r)
            {
                float best = At(p);
                for (int s = 1; s < 9; s++) best = Mathf.Max(best, At(p + Quaternion.Euler(0f, s * 45f, 0f) * Vector3.forward * r));
                return best;
            }
        }

        Surface ToySurface() => new Surface(_toy.GetComponent<MeshFilter>().sharedMesh, _toy.localPosition, _toy.localRotation, _toyScale);

        Transform FurryChild(string n, Mesh m)
        {
            var t = MeshChild(n, _squash, m, true);
            _furry.Add(t.GetComponent<MeshRenderer>());
            return t;
        }

        // both front paws on top of the plush lying across the body below the shoulders: each on its own side of the cat's
        // middle, a little below the plush's edge towards the head (on its body, never its thin rim), the arm coming down
        // over it from the top of the chest (ArmFromTop)
        void PawsFromTop(Vector3 c, Vector3 F, float fPaw, float minThick)
        {
            var toy = ToySurface();
            float pawH = 0.09f * _parts.pawScale;                   // half a paw's height (CatFactory.PawMesh)
            Vector3 R = _headBase * Vector3.right;
            Vector3 first = Vector3.zero;
            bool hasFirst = false;
            int k = 0;
            for (int i = 0; i < _pawBase.Length && k < 2; i++)
            {
                if (_parts.pawHind[i]) continue;
                k++;
                float sd = Vector3.Dot(_parts.pawPos[i] - c, R) >= 0f ? 1f : -1f;      // the side of the cat this arm is on
                Vector3 want = c + R * (sd * 0.15f) + F * fPaw;
                if (!SpotOn(toy, want, minThick, 0.36f, out Vector3 p) && !SpotOn(toy, want, minThick * 0.6f, 0.36f, out p)) continue;
                // never on top of the other paw: further out on its own side when they would touch
                if (hasFirst && Flat(p - first).magnitude < 0.17f &&
                    SpotOn(toy, want + R * (sd * 0.12f), minThick, 0.2f, out Vector3 p2) && Flat(p2 - first).magnitude > Flat(p - first).magnitude) p = p2;
                first = p; hasFirst = true;
                p.y += pawH * 0.6f;
                _pawBase[i] = p;
                _pawRotBase[i] = Quaternion.LookRotation(-F + Vector3.up * 0.3f + R * (sd * 0.08f), Vector3.up);
                _pawOnToy[i] = _toyRigid ? 0f : 0.24f * Mathf.Max(0f, p.y - _toy.localPosition.y);
                ArmFromTop(i, toy);
                if (_toyPaw < 0) _toyPaw = i;
            }
        }

        // the spot on the plush nearest to `want` where it is thick enough to rest a paw on (at most 0.24 away):
        // its top there (y)
        static bool SpotOn(Surface toy, Vector3 want, float minThick, float reach, out Vector3 spot)
        {
            spot = want;
            for (float r = 0f; r <= reach + 0.001f; r += 0.03f)
            {
                int n = r < 0.01f ? 1 : 12;
                float best = float.MaxValue;
                for (int j = 0; j < n; j++)
                {
                    Vector3 q = want + Quaternion.Euler(0f, j * 30f, 0f) * Vector3.forward * r;
                    toy.Span(q, out float hi, out float lo);
                    if (hi <= -1e6f || hi - lo < minThick || r >= best) continue;
                    best = r;
                    spot = new Vector3(q.x, toy.Over(q, 0.04f), q.z);
                }
                if (best < float.MaxValue) return true;
            }
            return false;
        }

        Surface _bodySurf;
        Surface BodySurface() => _bodySurf ?? (_bodySurf = new Surface(_parts.body, Vector3.zero, Quaternion.identity, Vector3.one));

        // An arm holding a plush from the top: its shoulder sits on the top of the chest under the chin (not low at the
        // cat's side, where the plush would cover it), and the arm lies down over the plush to the paw: straight, or bent
        // once (the elbow) where the plush's edge or the chest bulges up, so it is always above the plush and the cat.
        void ArmFromTop(int i, Surface toy)
        {
            Vector3 F = _headBase * Vector3.forward;
            Vector3 rest = _parts.pawPos[i];
            int pair = (i ^ 1) < _parts.pawPos.Length ? (i ^ 1) : i;
            Vector3 outward = Flat(rest - _parts.pawPos[pair]);
            outward = outward.sqrMagnitude > 1e-4f ? outward.normalized : Vector3.right;
            Vector3 r = rest + outward * 0.04f - F * 0.03f;
            float bt = BodySurface().At(r);
            r.y = bt > -1e6f ? bt - 0.06f : 0.36f;
            _limbRoot[i] = r;
            _holds[i] = true;
            Vector3 p = _pawBase[i];
            const int N = 12;
            const float clear = 0.07f;                              // the arm's own thickness over the plush
            var need = new float[N];
            bool dips = false;
            for (int k = 1; k < N; k++)
            {
                float t = k / (float)N;
                Vector3 q = Vector3.Lerp(r, p, t);
                float h = toy.At(q), b = BodySurface().At(q);
                float n = float.NegativeInfinity;
                if (h > -1e6f) n = h + clear;
                if (b > -1e6f && t > 0.2f) n = Mathf.Max(n, b + 0.02f);
                need[k] = n;
                if (n > Mathf.Lerp(r.y, p.y, t)) dips = true;
            }
            if (!dips) return;
            float bestRaise = float.MaxValue, bestY = 0f; int bestK = -1;
            for (int kw = 1; kw < N; kw++)
            {
                float tw = kw / (float)N;
                float wy = Mathf.Max(Mathf.Lerp(r.y, p.y, tw), need[kw]);
                for (int k = 1; k < N; k++)
                {
                    if (k == kw || need[k] <= -1e6f) continue;
                    float t = k / (float)N;
                    if (t < tw) { float u = t / tw; wy = Mathf.Max(wy, r.y + (need[k] - r.y) / u); }
                    else { float v = (t - tw) / (1f - tw); wy = Mathf.Max(wy, (need[k] - p.y * v) / (1f - v)); }
                }
                float raise = wy - Mathf.Lerp(r.y, p.y, tw);
                if (raise < bestRaise) { bestRaise = raise; bestY = wy; bestK = kw; }
            }
            Vector3 e = Vector3.Lerp(r, p, bestK / (float)N);
            e.y = bestY;
            _elbow[i] = e;
            if (_fore[i] == null) _fore[i] = FurryChild("Forearm", CatFactory.Limb);
        }

        // the T-shaped cat: a short cat on its back holding a long plush fish up across its chest. The fish is puffed
        // up and stiff, so it stays straight: it rests on top of the chest and tummy, and its two ends stick out in
        // the air over both side squares (filling them from edge to edge, never touching the quilt). Both front paws
        // lie on top of it, one each side of the chest; the back feet and tail peep out below it.
        void BuildWidePlush()
        {
            Vector3 F = _headBase * Vector3.forward, R = _headBase * Vector3.right;
            var body = Shapes.Cells[Def.shape];
            _toy = MeshChild("Toy", _squash, ToyFactory.Mesh(ToyKind.BigFish), true);
            _furry.Add(_toy.GetComponent<MeshRenderer>());
            var face = ToyFactory.FaceMesh(ToyKind.BigFish);
            if (face != null) _toyFaceT = MeshChild("ToyFace", _toy, face, false);
            FishAcross(V(body[1]), F, R, (Def.coat % 2 == 0) ? R : -R);
            _toyBase = _toy.localPosition;
            ContrastToy();
            TuckUnderPlush();
        }

        // A plush held across the body may lie over the hind feet and a tail curled on the tummy: they never show through
        // it (a tail on the plush would look like it holds it). The feet slide out from under it towards the tail, so they
        // peek out below it (never out of their own square), and the tail tucks down under it.
        void TuckUnderPlush()
        {
            if (_toy == null) return;
            var toy = ToySurface();
            Vector3 F = _headBase * Vector3.forward;
            float pawH = 0.09f * _parts.pawScale;                   // half a paw's height (CatFactory.PawMesh)
            for (int i = 0; i < _pawBase.Length; i++)
            {
                if (!_parts.pawHind[i]) continue;
                Vector3 p = _pawBase[i];
                Vector3 cell = new Vector3(Mathf.Round(p.x), 0f, Mathf.Round(p.z));
                for (int step = 0; step < 10; step++)
                {
                    float h = toy.Over(p, 0.09f);
                    if (h <= -1e6f || h < p.y - pawH) break;
                    Vector3 q = p - F * 0.04f;
                    if (Vector3.Dot(Flat(q - cell), -F) > 0.46f) break;   // stays in its own square
                    p = q;
                }
                _pawBase[i] = p;
            }
            if (_tail == null || _parts.longTail) return;
            var mf = _tail.GetComponentInChildren<MeshFilter>();
            if (mf == null) return;
            var tb = mf.sharedMesh.bounds;
            Vector3 mid = _tailPosBase + _tailBase * (tb.center * _parts.tailScale);
            float reach = 0.5f * Mathf.Max(tb.size.x, tb.size.z) * _parts.tailScale;
            float top = _tailPosBase.y + tb.max.y * _parts.tailScale;
            float near = toy.Over(mid, reach);
            if (near <= -1e6f) return;                              // the plush is nowhere near the tail
            float at = toy.At(mid);
            float lid = at > -1e6f ? at : near;                     // the plush's top over the tail
            if (top < lid - 0.03f) return;
            _tailPosBase.y = Mathf.Max(0f, _tailPosBase.y - (top - lid + 0.05f));
            _tail.localPosition = _tailPosBase;
        }

        // ------------------------------------------------------------------ the plush's colour
        // A plush never wears its cat's colours: when its main colour is close to the cat's coat (the fur, the tummy
        // it lies on, the markings), it is dyed a soft colour that stands out from that cat (a blue teddy, a pink
        // bunny, a sky-blue star). Its little bits (a bow, cheeks, inner ears, fins) keep their own colours, and its
        // sewn face is a mesh of its own.
        static readonly Color[] Dyes =
        {
            Palette.Hex("#5FB4F5"), Palette.Hex("#54CFA0"), Palette.Hex("#A98BF0"),     // sky, mint, lilac
            Palette.Hex("#FF7FAE"), Palette.Hex("#FFC93D"), Palette.Hex("#FF7A5C"),     // pink, yellow, coral
        };

        static int[] DyeOrder(ToyKind k)
        {
            switch (k)
            {
                case ToyKind.Bunny: return new[] { 3, 0, 2, 1, 4, 5 };
                case ToyKind.Blanket: return new[] { 0, 3, 2, 1, 4, 5 };
                case ToyKind.Rock: return new[] { 0, 1, 3, 2, 4, 5 };
                default: return new[] { 0, 1, 2, 3, 4, 5 };
            }
        }

        void ContrastToy()
        {
            if (_toy == null) return;
            var mf = _toy.GetComponent<MeshFilter>();
            var m = mf.sharedMesh;
            var lin = m.colors;                                     // the meshes keep their colours in linear space
            if (lin == null || lin.Length == 0) return;
            var verts = m.vertices; var norms = m.normals; var tris = m.triangles;
            var cols = new Color[lin.Length];
            for (int i = 0; i < lin.Length; i++) cols[i] = lin[i].gamma;
            // its main colour: the one that covers most of its top, as seen from above (a tail or a bow does not count
            // for much, however many corners it has)
            var w = new float[verts.Length];
            bool hasN = norms != null && norms.Length == verts.Length;
            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                float ar = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]).magnitude * 0.5f;
                float upw = hasN ? Mathf.Max(0.05f, (norms[a] + norms[b] + norms[c]).normalized.y) : 1f;
                float add = ar * upw / 3f;
                w[a] += add; w[b] += add; w[c] += add;
            }
            var cover = new Dictionary<int, float>();
            float best = -1f;
            Color main = cols[0];
            for (int i = 0; i < cols.Length; i++)
            {
                Color32 c32 = cols[i];
                int key = (c32.r << 16) | (c32.g << 8) | c32.b;
                cover.TryGetValue(key, out float sum);
                cover[key] = sum += w[i];
                if (sum > best) { best = sum; main = cols[i]; }
            }
            Color[] coat = { _coat.baseC, _coat.belly, _coat.mark, _coat.mark2 };
            // it already stands out when any colour covering a good part of it (a quarter or more: the scarf's teal
            // stripes, the fish's turquoise) is far from the cat's
            float total = 0f;
            foreach (var kv in cover) total += kv.Value;
            foreach (var kv in cover)
            {
                if (kv.Value < total * 0.25f) continue;
                var c = new Color(((kv.Key >> 16) & 255) / 255f, ((kv.Key >> 8) & 255) / 255f, (kv.Key & 255) / 255f);
                if (MinDeltaE(c, coat) >= 40f) return;
            }
            Color dye = Dyes[0];
            foreach (int k in DyeOrder(Def != null && Def.HasToy ? Def.toy : ToyKind.BigFish))
            {
                dye = Dyes[k];
                if (MinDeltaE(Dye(main, main, dye), coat) >= 40f) break;
            }
            var outCols = new Color[lin.Length];
            for (int i = 0; i < lin.Length; i++) outCols[i] = DeltaE(cols[i], main) < 30f ? Dye(cols[i], main, dye).linear : lin[i];
            var nm = Object.Instantiate(m);
            nm.name = m.name + "_dyed";
            nm.colors = outCols;
            _ownMeshes.Add(nm);
            mf.sharedMesh = nm;
        }

        // a colour of the plush's main colour family, dyed: the dye's hue (keeping the little hue differences
        // within the family), at least a soft saturation, the same lightness
        static Color Dye(Color c, Color main, Color dye)
        {
            Color.RGBToHSV(c, out float hc, out float sc, out float vc);
            Color.RGBToHSV(main, out float hm, out float sm, out float vm);
            Color.RGBToHSV(dye, out float hd, out float sd, out float vd);
            float st = Mathf.Clamp(sm, 0.45f, 0.6f);
            float h = Mathf.Repeat(hd + (sm > 0.15f ? hc - hm : 0f), 1f);
            var r = Color.HSVToRGB(h, Mathf.Clamp01(sc + st - sm), vc);
            r.a = c.a;
            return r;
        }

        static float MinDeltaE(Color c, Color[] set)
        {
            float m = float.MaxValue;
            foreach (var x in set) m = Mathf.Min(m, DeltaE(c, x));
            return m;
        }

        // how different two colours look to the eye (CIE76: the distance in Lab)
        static float DeltaE(Color a, Color b) => (Lab(a) - Lab(b)).magnitude;

        static Vector3 Lab(Color c)
        {
            float Lin(float u) => u <= 0.04045f ? u / 12.92f : Mathf.Pow((u + 0.055f) / 1.055f, 2.4f);
            float F(float t) => t > 0.008856f ? Mathf.Pow(t, 1f / 3f) : 7.787f * t + 16f / 116f;
            float r = Lin(c.r), g = Lin(c.g), b = Lin(c.b);
            float x = F((0.4124f * r + 0.3576f * g + 0.1805f * b) / 0.95047f);
            float y = F(0.2126f * r + 0.7152f * g + 0.0722f * b);
            float z = F((0.0193f * r + 0.1192f * g + 0.9505f * b) / 1.08883f);
            return new Vector3(116f * y - 16f, 500f * (x - y), 200f * (y - z));
        }

        // base + fur shells + the drawn outline
        void ApplyMaterials()
        {
            var plain = _outlineAttached ? new[] { _mat, _outline } : new[] { _mat };
            Material[] furry = plain;
            if (_shells > 0)
            {
                furry = new Material[1 + _shells + (_outlineAttached ? 1 : 0)];
                furry[0] = _mat;
                for (int k = 0; k < _shells; k++) furry[1 + k] = _fur;
                if (_outlineAttached) furry[furry.Length - 1] = _outline;
            }
            var mpb = new MaterialPropertyBlock();
            foreach (var r in _renderers)
            {
                // whiskers are hairs: an ink line round each one turned them into black bars
                if (_whiskers != null && r.transform == _whiskers) { r.sharedMaterials = new[] { _mat }; continue; }
                bool f = _shells > 0 && _furry.Contains(r);
                r.sharedMaterials = f ? furry : plain;
                if (!f) continue;
                for (int k = 0; k < _shells; k++)
                {
                    mpb.Clear();
                    mpb.SetFloat("_Shell", (k + 1f) / _shells);
                    r.SetPropertyBlock(mpb, 1 + k);
                }
            }
        }

        // show the name tag for a while
        public void ShowName(float seconds) { _tagHold = Mathf.Max(_tagHold, seconds); _tagCat = this; }
        public void HideName() { _tagHold = 0f; _hover = false; if (_tagCat == this) _tagCat = null; }

        // only one cat wears its name at a time, so names never lie over each other; and not while the cat is carried
        // over the mat, where it would hide the squares
        static CatView _tagCat;
        public bool OverMat;

        // back to the floor in little hops, one for every couple of squares
        int _hops = 1;
        public void HopTo(Vector3 pos, float scale)
        {
            float d = Vector3.Distance(pos, _pos);
            MoveTo(pos, scale, true, 0.75f);
            _hops = Mathf.Clamp(Mathf.RoundToInt(d / 2.1f), 1, 4);
        }

        // a little floating "z" while the cat snores in its sleep
        public void SleepyZ() { if (!Held) Fx.I?.Zzz(HeadWorld + Vector3.up * 0.35f); }

        // pulse a coloured outline + name (used when another cat's wish points at this one)
        public void Highlight(Color c, float seconds)
        {
            _highlightColor = c;
            _highlightT = seconds;
            _tagHold = Mathf.Max(_tagHold, seconds); _tagCat = this;
        }

        public void StopHighlight() { _highlightT = 0f; }

        static Transform NewChild(string n, Transform parent)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        Transform MeshChild(string n, Transform parent, Mesh mesh, bool shadows)
        {
            var t = NewChild(n, parent);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = t.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            _renderers.Add(mr);
            return t;
        }

        void AttachOutline(bool on)
        {
            if (_outlineAttached == on) return;
            _outlineAttached = on;
            ApplyMaterials();
        }

        void OnDestroy()
        {
            if (_scarfMesh != null) foreach (var m in _scarfMesh) if (m != null) Destroy(m);
            foreach (var m in _ownMeshes) if (m != null) Destroy(m);
            if (_mat != null) Destroy(_mat);
            if (_outline != null) Destroy(_outline);
            if (_fur != null) Destroy(_fur);
        }

        // ------------------------------------------------------------------ wishes
        public void BuildBubbles(CatView[] all)
        {
            foreach (Transform c in _bubbleRoot) Destroy(c.gameObject);
            _bubbles.Clear();
            if (Def.wishes == null) return;
            foreach (var w in Def.wishes)
            {
                var b = new Bubble { wish = w };
                b.root = NewChild("Wish_" + w.type, _bubbleRoot);
                var mb = new MeshBuilder();
                AddBillboardQuad(mb, Vector3.zero, 0.6f, TexGen.Icon.Bubble, Color.white, 0f);
                AddBillboardQuad(mb, Vector3.zero, 0.4f, IconFor(w.type), Color.white, -0.01f);
                var go = b.root.gameObject;
                if ((w.type == WishType.Friend || w.type == WishType.Avoid) && w.other >= 0 && w.other < all.Length)
                {
                    int oc = all[w.other].Def.coat; bool mine = all[w.other].Def.own;
                    var face = NewChild("Face", b.root);
                    var fm = new MeshBuilder();
                    fm.FlatQuad(new Vector3(-0.2f, -0.19f, -0.06f), new Vector2(0.36f, 0.36f), Color.white, new Vector4(0, 0, 1, 1), Vector3.back);
                    face.gameObject.AddComponent<MeshFilter>().sharedMesh = fm.ToMesh("Face");
                    var fr = face.gameObject.AddComponent<MeshRenderer>();
                    fr.sharedMaterial = Look.Sprite(mine ? "faceOwn" + all[w.other].Def.look.Key : "face" + (oc % Palette.Coats.Length), TexGen.FaceOf(all[w.other].Def), false, 3210, true);
                    fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Bubble");
                b.bg = go.AddComponent<MeshRenderer>();
                b.bg.sharedMaterial = Look.IconOnTop;
                b.bg.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                b.check = BadgeChild(b.root, TexGen.Icon.Check);
                b.cross = BadgeChild(b.root, TexGen.Icon.Cross);
                b.check.SetActive(false); b.cross.SetActive(false);
                b.hit = go.AddComponent<BoxCollider>();
                b.hit.size = new Vector3(0.6f, 0.6f, 0.1f);
                go.AddComponent<WishTag>().Set(this, w);
                _bubbles.Add(b);
            }
            _puffed = new bool[_bubbles.Count];
        }

        GameObject BadgeChild(Transform parent, TexGen.Icon icon)
        {
            var t = NewChild("Badge", parent);
            var mb = new MeshBuilder();
            AddBillboardQuad(mb, new Vector3(0.2f, 0.2f, 0f), 0.24f, icon, Color.white, -0.05f);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Badge");
            var mr = t.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Look.IconOnTop;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t.gameObject;
        }

        static void AddBillboardQuad(MeshBuilder mb, Vector3 c, float size, TexGen.Icon icon, Color col, float z)
        {
            var r = TexGen.IconRect(icon);
            float h = size * 0.5f;
            int a = mb.Vert(c + new Vector3(-h, -h, z), Vector3.back, col, new Vector2(r.x, r.y));
            int b = mb.Vert(c + new Vector3(h, -h, z), Vector3.back, col, new Vector2(r.z, r.y));
            int d = mb.Vert(c + new Vector3(h, h, z), Vector3.back, col, new Vector2(r.z, r.w));
            int e = mb.Vert(c + new Vector3(-h, h, z), Vector3.back, col, new Vector2(r.x, r.w));
            mb.Tri(a, d, b); mb.Tri(a, e, d);
        }

        public static TexGen.Icon IconFor(WishType t)
        {
            switch (t)
            {
                case WishType.Sun: return TexGen.Icon.Sun;
                case WishType.Shade: return TexGen.Icon.Cloud;
                case WishType.Pillow: return TexGen.Icon.Pillow;
                case WishType.Friend: return TexGen.Icon.Heart;
                case WishType.Avoid: return TexGen.Icon.Broken;
                case WishType.Yarn: return TexGen.Icon.Yarn;
                case WishType.Box: return TexGen.Icon.Box;
                case WishType.Warm: return TexGen.Icon.Flame;
                case WishType.Cool: return TexGen.Icon.Fan;
                default: return TexGen.Icon.Snug;
            }
        }

        // returns true if this update newly satisfied the cat
        public bool SetWishStates(bool[] met, bool placed)
        {
            bool all = placed;
            var cats = GameController.I != null ? GameController.I.Cats : null;
            for (int i = 0; i < _bubbles.Count; i++)
            {
                bool m = placed && met[i];
                var w = _bubbles[i].wish;
                bool was = _bubbles[i].check.activeSelf;
                _bubbles[i].check.SetActive(m);
                _bubbles[i].cross.SetActive(placed && !met[i]);
                all &= met[i];
                CatView other = cats != null && w.other >= 0 && w.other < cats.Count ? cats[w.other] : null;
                if (m && !was)
                {
                    // act out a wish that just came true
                    if (w.type == WishType.Friend && other != null) { React(Act.Nuzzle, other.HeadWorld); other.React(Act.Nuzzle, HeadWorld); Fx.I?.Hearts((HeadWorld + other.HeadWorld) * 0.5f + Vector3.up * 0.4f, 4); }
                    else if (w.type == WishType.Sun) React(Act.Bask, HeadWorld);
                    else if (w.type == WishType.Yarn && GameController.I != null) React(Act.BatYarn, GameController.I.NearestYarn(HeadWorld));
                }
                if (_puffed != null && i < _puffed.Length)
                {
                    // a rival right next door: puff up at it (once, until they are apart again)
                    if (placed && !m && w.type == WishType.Avoid && other != null && other.Placed && !_puffed[i]) { _puffed[i] = true; React(Act.Puff, other.HeadWorld); }
                    if (m || !placed) _puffed[i] = false;
                }
            }
            bool newly = all && !_allMet;
            _allMet = all;
            if (newly) { _happyT = 2.6f; _purrT = 1.1f; }
            return newly;
        }

        public void ShowBubbles(bool show) { _bubbleRoot.gameObject.SetActive(show); }

        // ------------------------------------------------------------------ motion API
        public void Teleport(Vector3 pos, int rot, float scale)
        {
            _pos = _posTarget = pos; _posVel = Vector3.zero; _velSmooth = Vector3.zero;
            Rot = rot; _yaw = _yawTarget = rot * 90f; _yawVel = 0f;
            _scale = _scaleTarget = scale; _scaleVel = 0f;
            _lag = _lagVel = Vector3.zero;
            Apply();
        }

        public void MoveTo(Vector3 pos, float scale, bool hop, float hopHeight = 0.9f)
        {
            _posTarget = pos;
            _scaleTarget = scale;
            if (hop)
            {
                _hopFrom = _pos;
                _hopT = 0f;
                _hops = 1;
                _hopHeight = hopHeight;
            }
        }

        public void SetRotation(int rot, bool spin = true)
        {
            int diff = ((rot - Rot) % 4 + 4) % 4;
            Rot = rot;
            _yawTarget += diff * 90f;
            if (spin)
            {
                CountSpin();
                _sqVel += new Vector3(-1.6f, 3.6f, -1.6f);
                _lagVel += new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * 1.6f;
            }
        }

        public void SetHeld(bool held)
        {
            Held = held;
            OverMat = false;
            if (held)
            {
                _tagCat = this;
                _sqVel += new Vector3(-3.2f, 6.5f, -3.2f);
                _hopT = 1f;
                _hover = true;
                StopAct();
                // the first time a cat is picked up it introduces itself
                int introKey = Def.kitten ? 100 + System.Array.IndexOf(LevelData.KittenNames, Def.name) : Def.own ? SaveData.OwnPets : Def.coat;
                if (_introduced.Add(introKey)) { _nameTag.text = TagText(true); _tagHold = Mathf.Max(_tagHold, 2.6f); }
                else _nameTag.text = TagText(false);
            }
            else
            {
                _hover = false;
                _invalid = false;
                _outlineHold = 0.45f;
                _grabLocal = _parts.center;
            }
            GameAudio.I?.HoldPurr(held, Voice, VoiceId);
        }

        // every cat has its own voice: a stable pitch from its coat, and little cats sound higher
        public float Voice
        {
            get
            {
                int coat = Def != null ? Def.coat : 0;
                int cells = BodyCount > 0 ? BodyCount : 4;
                return 1f + ((coat * 37 + 11) % 9 - 4) * 0.028f + (4 - cells) * 0.05f;
            }
        }

        // which cat is speaking, for GameAudio: a stable id so each cat keeps to its own handful of recordings
        // (the own cat sits apart so it doesn't borrow a cast cat's set). Kittens share their mum's coat and voice.
        public int VoiceId => Def != null ? (Def.own ? 100 : Def.coat) : 0;

        // where the finger grabbed the cat (world point on the ground plane)
        public void SetGrab(Vector3 worldPoint)
        {
            Vector3 local = transform.InverseTransformPoint(new Vector3(worldPoint.x, transform.position.y, worldPoint.z));
            local.y = 0.3f;
            _grabLocal = local;
        }

        public void SetHover(bool on) { _hover = on; if (on) _tagCat = this; if (on) _sqVel += new Vector3(1.2f, -1.6f, 1.2f); }
        public void SetInvalid(bool on) { _invalid = on; }

        public void DragTo(Vector3 pos) { _posTarget = pos; }

        public void Land(float strength = 1f)
        {
            _sq = new Vector3(1f + 0.17f * strength, 1f - 0.32f * strength, 1f + 0.17f * strength);
            _sqVel = Vector3.zero;
            Vector2 j = Random.insideUnitCircle * 1.4f * strength;
            _lagVel += new Vector3(j.x, 0f, j.y);
        }

        public void Nope()
        {
            _sqVel += new Vector3(2.2f, -2.2f, 2.2f);
            _lagVel += new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized * 3f;
        }

        public void Celebrate(float delay)
        {
            _purrT = 1.6f + delay;
            _sqVel += new Vector3(-2f, 5f, -2f) * 0.7f;
            _happyT = 0.5f + delay;
            _flash = 0.25f;
        }

        public Transform HeadT => _head;
        public Transform NeckT => _scarfWrap != null ? _scarfWrap : _acc;
        public Vector3 HeadWorld => _head != null ? _head.position : transform.position;

        // ------------------------------------------------------------------ update
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            float t = Time.time;

            // position
            Vector3 prev = _pos;
            if (Held)
            {
                float k = 1f - Mathf.Exp(-20f * dt);
                _pos = Vector3.Lerp(_pos, _posTarget, k);
            }
            else if (_hopT < 1f)
            {
                _hopT = Mathf.Min(1f, _hopT + dt / (_hops > 1 ? 0.2f * _hops : 0.36f));
                float e = _hops > 1 ? _hopT : 1f - (1f - _hopT) * (1f - _hopT);
                Vector3 p = Vector3.Lerp(_hopFrom, _posTarget, e);
                p.y += Mathf.Abs(Mathf.Sin(_hopT * Mathf.PI * _hops)) * _hopHeight * (_hops > 1 ? 1f - 0.35f * _hopT : 1f);
                _pos = p;
                if (_hopT >= 1f) Land(0.8f);
            }
            else
            {
                float w = 17f;
                Vector3 a = (_posTarget - _pos) * (w * w) - _posVel * (2f * w);
                _posVel += a * dt;
                _pos += _posVel * dt;
            }
            Vector3 frameVel = (_pos - prev) / Mathf.Max(dt, 1e-4f);
            if (Held || _hopT < 1f) _posVel = frameVel;
            _velSmooth = Vector3.Lerp(_velSmooth, frameVel, 1f - Mathf.Exp(-14f * dt));

            // yaw spring (slight overshoot)
            {
                float k = 260f, d = 22f;
                _yawVel += ((_yawTarget - _yaw) * k - _yawVel * d) * dt;
                _yaw += _yawVel * dt;
            }
            // scale
            {
                float k = 200f, d = 24f;
                _scaleVel += ((_scaleTarget - _scale) * k - _scaleVel * d) * dt;
                _scale += _scaleVel * dt;
            }
            // lifted: a quick pop to a slightly bigger size while carried
            {
                float liftTarget = Held ? 1.07f : (_hover ? 1.02f : 1f);
                _liftVel += ((liftTarget - _lift) * 300f - _liftVel * 18f) * dt;
                _lift += _liftVel * dt;
            }
            // squash spring (bouncy)
            {
                Vector3 target = Held ? new Vector3(0.97f, 1.06f, 0.97f) : Vector3.one;
                float k = 320f, d = 12f;
                _sqVel += ((target - _sq) * k - _sqVel * d) * dt;
                _sq += _sqVel * dt;
            }
            // jelly: far parts trail behind the grab point and wobble when the motion stops
            {
                Vector3 v = _velSmooth; v.y = 0f;
                Vector3 target = Held ? Vector3.ClampMagnitude(-v * 0.075f, 0.45f) : Vector3.zero;
                float k = 150f, d = 12f;
                _lagVel += ((target - _lag) * k - _lagVel * d) * dt;
                _lag += _lagVel * dt;
                float droopTarget = Held ? 0.2f * CarryDroop : 0f;
                _droopVel += ((droopTarget - _droop) * 120f - _droopVel * 10f) * dt;
                _droop += _droopVel * dt;
            }

            // acting: breathing, face, ears, paws, tail and the cat's own little moves (CatActing.cs)
            Animate(dt, t);

            // outline + invalid stripes
            if (_outlineHold > 0f) _outlineHold -= dt;
            if (_highlightT > 0f) _highlightT -= dt;
            bool highlighted = _highlightT > 0f && !Held && !_hover;
            bool picked = _hover || Held || _outlineHold > 0f;
            // every cat wears a drawn ink outline; it turns white and swells while the cat is touched
            float ink = Look.CatInk(_scale);
            float outlineTarget = picked ? ink + 0.016f : (highlighted ? ink + 0.012f + 0.014f * Mathf.Sin(t * 9f) : ink);
            _pickAmt = Mathf.MoveTowards(_pickAmt, picked ? 1f : 0f, dt * 7f);
            _outline.SetColor("_OutlineColor", highlighted ? _highlightColor : Color.Lerp(Look.InkColor, Color.white, _pickAmt));
            _outlineW = Mathf.MoveTowards(_outlineW, outlineTarget, dt * 0.5f);
            AttachOutline(true);
            _invalidAmt = Mathf.MoveTowards(_invalidAmt, _invalid && Held ? 1f : 0f, dt * 7f);
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 1.6f);

            Apply(_shiver);

            // shader parameters
            _mat.SetFloat(IdInvalid, _invalidAmt);
            _mat.SetFloat(IdFlash, _flash * 0.5f);
            // an acting wiggle pivots at the head so the rump swings; a carried cat pivots where it is held
            Vector3 pivot = Vector3.Lerp(transform.TransformPoint(_grabLocal), HeadWorld, Held ? 0f : _cLagHead);
            Vector4 lag = new Vector4(_lag.x + _cLag.x, 0f, _lag.z + _cLag.z, 0f);
            Vector4 jp = new Vector4(Mathf.Max(1.1f, _parts.radius * 1.15f) * _scale, _droop * _scale, 0.25f, 0f);
            _mat.SetVector(IdLag, lag);
            _mat.SetVector(IdPivot, pivot);
            _mat.SetVector(IdJelly, jp);
            _outline.SetVector(IdLag, lag);
            _outline.SetVector(IdPivot, pivot);
            _outline.SetVector(IdJelly, jp);
            _outline.SetFloat(IdOutlineW, _outlineW);
            if (_fur != null)
            {
                _fur.SetVector(IdLag, lag);
                _fur.SetVector(IdPivot, pivot);
                _fur.SetVector(IdJelly, jp);
                _fur.SetFloat(IdInvalid, _invalidAmt);
                _fur.SetFloat(IdFlash, _flash * 0.5f);
            }

            // name tag: pops in under the head while touched / highlighted
            if (_tagHold > 0f) _tagHold -= dt;
            bool showTag = _tagCat == this && !(Held && OverMat) && (_hover || Held || _tagHold > 0f);
            _tagShow = Mathf.MoveTowards(_tagShow, showTag ? 1f : 0f, dt * (showTag ? 6f : 4f));
            var cam = Camera.main;
            if (_nameTag != null)
            {
                bool vis = _tagShow > 0.01f;
                if (_nameTag.gameObject.activeSelf != vis) _nameTag.gameObject.SetActive(vis);
                if (vis && cam != null)
                {
                    float pop = _tagShow < 1f ? Ease.OutBack(_tagShow) : 1f;
                    // a pill just below the face (the wish bubbles live above it), kept fully on screen
                    float fit = 1f;
                    Vector3 p = HeadWorld + Vector3.up * 1.1f - cam.transform.up * (0.98f * _scale);
                    Vector3 sp = cam.WorldToScreenPoint(p);
                    if (sp.z > 0.1f)
                    {
                        // the name's real width in the world, taken from its letters; shrunk when wider than the screen
                        float worldW = Mathf.Max(1.2f, _nameTag.GetPreferredValues(_nameTag.text).x) * 1.08f;
                        float pxPerUnit = Mathf.Abs(cam.WorldToScreenPoint(p + cam.transform.right).x - sp.x);
                        fit = Mathf.Min(1f, Screen.width * 0.92f / Mathf.Max(1f, worldW * pxPerUnit));
                        float hw = worldW * 0.5f * fit * pxPerUnit + Screen.width * 0.025f;
                        float hh = 0.3f * pxPerUnit + Screen.height * 0.01f;
                        sp.x = Mathf.Clamp(sp.x, hw, Mathf.Max(hw, Screen.width - hw));
                        sp.y = Mathf.Clamp(sp.y, hh, Mathf.Max(hh, Screen.height - hh));
                        p = cam.ScreenToWorldPoint(sp);
                    }
                    // drawn halfway to the camera, at half the size: it looks the same, and nothing on the floor (a
                    // neighbour's back, a table) can cut a letter off
                    _nameTag.transform.position = Vector3.Lerp(cam.transform.position, p, 0.5f);
                    _nameTag.renderer.sortingOrder = 3000;
                    _nameTag.transform.rotation = cam.transform.rotation;
                    float parent = Mathf.Max(0.05f, transform.lossyScale.x);
                    _nameTag.transform.localScale = Vector3.one * Mathf.Max(0.01f, pop * fit * 0.5f) / parent;
                }
            }

            // keep wish bubbles beside the head, facing the camera
            if (cam != null && _bubbles.Count > 0)
            {
                Vector3 up = cam.transform.up;
                Vector3 right = cam.transform.right;
                Vector3 basePos = HeadWorld + Vector3.up * 0.75f + up * (0.42f * _scale + 0.2f);
                float bob = Mathf.Sin(t * 2.2f + Index) * 0.03f;
                for (int i = 0; i < _bubbles.Count; i++)
                {
                    float off = (i - (_bubbles.Count - 1) * 0.5f) * 0.62f;
                    var br = _bubbles[i].root;
                    br.position = basePos + right * off + up * bob;
                    br.rotation = cam.transform.rotation;
                    br.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, _scale) / Mathf.Max(0.2f, _scale);
                }
            }
        }

        void Apply(Vector3 extra = default)
        {
            transform.position = _pos + extra + Vector3.up * (OnPillow && Placed && !Held ? 0.05f : 0f);
            transform.rotation = Quaternion.Euler(0f, _yaw + _cRootYaw, 0f);
            transform.localScale = Vector3.one * Mathf.Max(0.05f, _scale * _lift);
            if (_squash != null)
            {
                Vector3 s = _sq + _cSquash;
                _squash.localScale = new Vector3(Mathf.Max(0.3f, s.x), Mathf.Max(0.3f, s.y), Mathf.Max(0.3f, s.z));
            }
            if (_shadow != null)
            {
                _shadow.position = new Vector3(transform.position.x, SurfaceY + 0.012f, transform.position.z);
                float lift = Mathf.Clamp01((_pos.y - SurfaceY) / 1.2f);
                _shadow.localScale = Vector3.one * Mathf.Lerp(1f, 0.82f, lift);
            }
        }
    }
}
