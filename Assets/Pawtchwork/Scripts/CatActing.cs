using UnityEngine;

namespace Pawtchwork
{
    // The acting half of a cat. Every frame it starts from a neutral pose, lays on the state the cat is in
    // (waiting, carried, happy, asleep: each in this character's own style), then whatever move it is making,
    // and writes the result to the head, ears, paws, tail, toy and the face rig in the shader.
    public sealed partial class CatView
    {
        // ---- timers and state
        float _breath, _blinkTimer, _blinkT = -1f, _purrT, _zTimer, _grumbleTimer, _happyT, _lookTimer;
        Vector2 _look, _lookTarget, _lookL, _lookR, _wanderL, _wanderR;
        float _tailPhase, _flickTimer, _flickT = -1f;
        Vector3 _shiver;
        Act _act = Act.None;
        float _actT, _actDur, _actDir = 1f, _actTimer;
        Vector2 _actV;
        Vector3 _actTarget;
        bool _actFx;
        float _awakeT, _napTimer, _sleepEvent, _sleepEventT = -1f, _glanceT;
        bool _livelyInit;
        float _dil;

        // ---- pose channels, rebuilt every frame
        Vector3 _cHeadEuler, _cHeadPos, _cSquash, _cLag;
        float _cHeadScale, _cEarL, _cEarR, _cFlatL, _cFlatR;
        Vector2 _cLookL, _cLookR;
        float _cLookWL, _cLookWR, _cRestK;
        float _cLidL, _cLidR, _cLidOpen, _cLower, _cWiden, _cDilate, _cBrowRaise, _cBrowSlope, _cBrowMin, _cSparkle;
        int _cModeL, _cModeR;
        float _cMouth, _cTongue, _cTongueX;
        bool _cDrool, _cNoBlink;
        Vector3[] _cPaw; float[] _cPawS;
        float _cTailAmp, _cTailFreq, _cTailYaw, _cLagHead, _cRootYaw, _cBreath, _cFur, _cWhisk, _cToy, _cAccYaw;
        float _cBubble;     // size of a sleepy nose bubble (0: none)

        static readonly int IdLook = Shader.PropertyToID("_Look");
        static readonly int IdEyeB = Shader.PropertyToID("_EyeB");
        static readonly int IdEyeMode = Shader.PropertyToID("_EyeMode");
        static readonly int IdLids = Shader.PropertyToID("_Lids");
        static readonly int IdBrow = Shader.PropertyToID("_BrowA");
        static readonly int IdMouthA = Shader.PropertyToID("_MouthA");
        static readonly int IdMouthB = Shader.PropertyToID("_MouthB");
        static readonly int IdEarPose = Shader.PropertyToID("_EarPose");
        static readonly int IdFurLen = Shader.PropertyToID("_FurLength");

        void InitActing()
        {
            _breath = Random.value * 10f;
            _blinkTimer = Random.Range(1.2f, 4f);
            _lookTimer = Random.Range(0.5f, 2f);
            _grumbleTimer = Random.Range(3f, 6f);
            _flickTimer = Random.Range(2f, 6f);
            _actTimer = Random.Range(1.5f, 6f);
            _napTimer = Random.Range(2f, 12f);
            _awakeT = Random.value < 0.45f ? Random.Range(3f, 9f) : 0f;
            _sleepEvent = Random.Range(3f, 7f);
            _cPaw = new Vector3[_parts.pawPos.Length];
            _cPawS = new float[_parts.pawPos.Length];
        }

        // how limp this cat hangs when carried
        float CarryDroop
        {
            get
            {
                switch (_who.carry)
                {
                    case CarryStyle.Limp: return 1.6f;
                    case CarryStyle.Sag: return 2f;
                    case CarryStyle.Drape: return 2.2f;
                    case CarryStyle.Rigid: return 0.4f;
                    default: return 1f;
                }
            }
        }

        // ------------------------------------------------------------------ small helpers
        Vector3 Fwd => _headBase * Vector3.forward;          // towards the top of the head, in the cat's own space
        Vector3 Side => _headBase * Vector3.right;
        bool HasHind => !_parts.single && _paws.Length >= 4;
        int TailSign
        {
            get
            {
                float s = Vector3.Dot(Flat(_tailPosBase - _headPosBase), Side);
                return Mathf.Abs(s) < 0.2f ? (_parts.tailSide >= 0 ? 1 : -1) : (s > 0f ? 1 : -1);
            }
        }

        static float Env(float u) => Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
        static float Seg(float u, float a, float b) => Mathf.Clamp01((u - a) / (b - a));
        // eases in over the first `a` of the move and out over the last `b`
        static float Hold(float u, float a, float b) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / a)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / b));

        Vector3 EyeSpot(int s) => _headPosBase + _headBase * (new Vector3(s * _who.eyeGap * _who.faceScale, 0.24f, _who.eyeY) * _parts.headScale);
        Vector3 MouthSpot => _headPosBase + _headBase * (new Vector3(0f, 0.24f, -0.11f) * _parts.headScale);
        Vector3 NoseSpot => _headPosBase + _headBase * (new Vector3(0f, 0.29f, -0.07f) * _parts.headScale);

        // direction to a world point on the face plane (x to the cat's right, y up the face)
        Vector2 FaceDir(Vector3 world)
        {
            Vector3 d = _head.InverseTransformDirection(world - _head.position);
            var v = new Vector2(d.x, d.z);
            return v.sqrMagnitude > 1e-4f ? v.normalized : Vector2.zero;
        }

        void LookAt(Vector2 v, float w) { _cLookL = _cLookR = v; _cLookWL = Mathf.Max(_cLookWL, w); _cLookWR = Mathf.Max(_cLookWR, w); }
        void Lids(float amount) { _cLidL += amount; _cLidR += amount; }
        void Ears(float swing, float flat) { _cEarL += swing; _cEarR -= swing; _cFlatL += flat; _cFlatR += flat; }

        // ------------------------------------------------------------------ moves
        static float Duration(Act a)
        {
            switch (a)
            {
                case Act.TailChase: return 2.8f;
                case Act.PupilPop: return 2.4f;
                case Act.Groom: return 3f;
                case Act.Huff: return 1.5f;
                case Act.Startle: return 1.4f;
                case Act.BowFix: return 2.4f;
                case Act.Chatter: return 2f;
                case Act.Yawn: return 3.4f;
                case Act.Pounce: return 2.6f;
                case Act.Knead: return 3.4f;
                case Act.HeadSnap: return 1.3f;
                case Act.LipLick: return 2f;
                case Act.Stare: return 3.2f;
                case Act.Stretch: return 3.6f;
                case Act.EarFlick: return 0.7f;
                case Act.NodOff: return 3f;
                case Act.RollTry: return 2.4f;
                case Act.Wonder: return 2.6f;
                case Act.HideEyes: return 2f;
                case Act.ToyPlay: return 2.2f;
                case Act.Jiggle: case Act.Tremble: return 1.3f;
                case Act.ToeWiggle: case Act.Sniff: case Act.TailLash: return 1.5f;
                case Act.Grin: case Act.Bask: return 2f;
                case Act.No: return 1.15f;
                case Act.PawWave: case Act.Sneeze: return 2.2f;
                case Act.BellyDrum: case Act.AirBike: return 2.4f;
                case Act.EarWiggle: return 1.8f;
                case Act.Blep: return 3f;
                case Act.Hiccup: return 2.6f;
                case Act.FlyWatch: return 3.4f;
                case Act.BackScratch: return 2.4f;
                case Act.SleepBubble: return 4.4f;
                case Act.AirSwat: case Act.BellyRub: return 2.6f;
                case Act.Stargaze: return 3.2f;
                case Act.Boop: return 2.3f;
                case Act.Wink: return 1.9f;
                case Act.Dizzy: return 2.4f;
                case Act.ScarfTuck: return 3f;
                case Act.Settle: return 1.05f;
                default: return 1.8f;
            }
        }

        static bool IsBig(Act a) => (a >= Act.TailChase && a <= Act.Stretch) || a == Act.ScarfTuck;

        void StartAct(Act a)
        {
            _act = a;
            _actT = 0f;
            _actDur = Duration(a);
            _actDir = Random.value < 0.5f ? -1f : 1f;
            _actV = new Vector2(_actDir * 0.9f, 0.75f);
            _actFx = false;
        }

        void StopAct() { _act = Act.None; }

        // a move set off by what just happened on the board (a friend arrived, a rival is next door...)
        public void React(Act a, Vector3 towards)
        {
            if (Held) return;
            StartAct(a);
            _actTarget = towards;
            _awakeT = Mathf.Max(_awakeT, _actDur + 0.4f);
        }

        // every cat's own second party piece, by coat (no two cats share one): Mochi waves, Biscuit watches a fly,
        // Pepper wiggles her ears, Sesame has hiccups, Bean sticks his tongue out, Miso sneezes, Juniper drums on her
        // tummy, Plum pedals, Waffle wriggles on his back, Tofu dozes off with a nose bubble, Toffee swats at nothing,
        // Nutmeg rubs a round tummy, Muffin gazes at the stars, Noodle boops its own nose, Pudding winks
        static readonly Act[] ExtraIdle =
        {
            Act.PawWave, Act.FlyWatch, Act.EarWiggle, Act.Hiccup, Act.Blep, Act.Sneeze, Act.BellyDrum, Act.AirBike,
            Act.BackScratch, Act.SleepBubble, Act.AirSwat, Act.BellyRub, Act.Stargaze, Act.Boop, Act.Wink,
        };

        void PickAct(bool unhappy)
        {
            _actTimer = Random.Range(2.2f, 5f);
            float r = Random.value;
            Act a;
            if ((HasToy || _parts.widePlush) && r < 0.22f) a = Act.ToyPlay;
            else if (!unhappy && r < 0.5f && _who.signature != Act.None) a = _who.signature;
            else if (!unhappy && r < 0.76f) a = ExtraIdle[Def.coat % ExtraIdle.Length];
            else a = _who.acts[Random.Range(0, _who.acts.Length)];
            // the big moves take turns across the board; if it is not this cat's turn it does something small
            if (IsBig(a) && (Perf.Lite || !CatStage.Claim(this, a, Duration(a)))) a = Random.value < 0.5f ? Act.EarFlick : Act.SlowBlink;
            StartAct(a);
        }

        void RunAct(float u, float tt)
        {
            Vector3 F = Fwd, S = Side;
            Vector3 Sw = transform.rotation * S;
            float k = Hold(u, 0.18f, 0.24f);
            switch (_act)
            {
                // ---------------- signature moves
                case Act.ScarfTuck:
                    // snuggles down into her scarf, eyes shut, with a happy little shiver
                    _scarfPuff = k;
                    _cHeadPos += -F * (0.05f * k) - Vector3.up * (0.05f * k); _cHeadEuler.x += 12f * k; _cHeadScale -= 0.03f * k;
                    if (k > 0.3f) { _cModeL = 1; _cModeR = 1; }
                    Ears(0f, 0.3f * k);
                    _cLag += Sw * (Mathf.Sin(tt * 38f) * 0.006f * k);
                    _purrT = Mathf.Max(_purrT, 0.2f);
                    break;
                case Act.TailChase:
                {
                    float sd = TailSign;
                    _cHeadEuler.y += 30f * sd * k + Mathf.Sin(tt * 14f) * 3f * k;
                    LookAt(new Vector2(0.95f * sd, -0.4f), k);
                    _cTailAmp += 2.4f * k; _cTailFreq += 1.8f * k;
                    _cMouth = Mathf.Max(_cMouth, 0.3f * k); _cWiden += 0.12f * k; _cDilate += 0.5f * k; _cLidOpen = k;
                    _cLag += Sw * (Mathf.Sin(tt * 11f) * 0.05f * k); _cLagHead = k;
                    if (u > 0.85f) _cTongue = Mathf.Max(_cTongue, 0.85f);
                    break;
                }
                case Act.PupilPop:
                    _cDilate += 1.2f * k; _cWiden += 0.16f * k; _cLidOpen = k; _cNoBlink = true;
                    Ears(-0.16f * k, 0f);
                    _cBreath *= 1f - 0.8f * k;
                    break;
                case Act.Groom:
                    if (_paws.Length > 0)
                    {
                        _cPaw[0] += (MouthSpot + Vector3.up * 0.04f - _pawBase[0]) * k;
                        _cHeadEuler.x += Mathf.Sin(tt * 7f) * 4f * k;
                        _cHeadEuler.y -= 8f * k;
                        _cTongue = Mathf.Max(_cTongue, 0.75f * k); _cTongueX = Mathf.Sin(tt * 7f) * 0.6f;
                        Lids(0.6f * k); _cLower += 0.2f * k;
                    }
                    break;
                case Act.Huff:
                {
                    float inh = Seg(u, 0f, 0.42f), exh = Seg(u, 0.42f, 0.62f);
                    _cHeadScale += 0.075f * inh * (1f - exh);
                    _cSquash += new Vector3(0.04f, -0.07f, 0.04f) * Env(exh);
                    _cBrowSlope += 0.15f * k; Lids(0.15f * k); Ears(0.2f * k, 0.3f * k);
                    if (!_actFx && u > 0.45f) { _actFx = true; Fx.I?.Puff(HeadWorld + Vector3.up * 0.3f - transform.rotation * F * 0.25f, 3, 0.22f); }
                    break;
                }
                case Act.Startle:
                {
                    float d = 1f - Seg(u, 0.08f, 1f);
                    if (!_actFx) { _actFx = true; _sqVel += new Vector3(-2.6f, 5.5f, -2.6f); }
                    _cWiden += 0.3f * d; _cDilate -= 0.7f * d; _cLidOpen = d; _cNoBlink = true;
                    Ears(0f, 0.8f * d); _cBrowRaise += 0.02f * d; _cMouth = Mathf.Max(_cMouth, 0.35f * d);
                    _cLag += new Vector3(Mathf.Sin(tt * 47f), 0f, Mathf.Cos(tt * 41f)) * (0.018f * d);
                    if (_paws.Length > 1) { _cPaw[0] -= S * (0.06f * d); _cPaw[1] += S * (0.06f * d); }
                    break;
                }
                case Act.BowFix:
                    if (_paws.Length > 1)
                    {
                        _cPaw[1] += (_parts.chestPos + Vector3.up * 0.07f - _pawBase[1]) * k;
                        _cAccYaw = Mathf.Sin(tt * 9f) * 14f * k;
                        LookAt(new Vector2(0f, -0.9f), k);
                        _cHeadEuler.x += 6f * k;
                        if (u > 0.8f) _cHeadPos += F * (0.02f * Env(Seg(u, 0.8f, 1f)));
                    }
                    break;
                case Act.Chatter:
                    _cMouth = Mathf.Max(_cMouth, (0.12f + 0.14f * (0.5f + 0.5f * Mathf.Sin(tt * 70f))) * k);
                    _cHeadEuler.y += Mathf.Sin(tt * 5f) * 10f * k;
                    _cEarL += Mathf.Sin(tt * 9f) * 0.22f * k; _cEarR += Mathf.Cos(tt * 9f) * 0.22f * k;
                    _cWiden += 0.06f * k;
                    break;
                case Act.Yawn:
                {
                    float o = Hold(u, 0.3f, 0.3f);
                    _cMouth = Mathf.Max(_cMouth, o);
                    Lids(0.95f * o); _cNoBlink = true;
                    _cHeadPos += F * (0.035f * o); _cHeadScale += 0.04f * o;
                    _cSquash += new Vector3(-0.01f, 0.07f, -0.01f) * o;
                    Ears(0.15f * o, 0.5f * o);
                    if (u > 0.75f) _cSquash.y -= 0.05f * Env(Seg(u, 0.75f, 1f));
                    break;
                }
                case Act.Pounce:
                {
                    float a = Seg(u, 0f, 0.6f), b = Hold(Seg(u, 0.6f, 1f), 0.2f, 0.6f);
                    _cLag += Sw * (Mathf.Sin(tt * 13f) * 0.07f * a * (1f - b)); _cLagHead = 1f;
                    _cDilate += 0.9f * a * (1f - b); _cLidOpen = a; _cNoBlink = true;
                    _cTailAmp += 2f * a; _cTailFreq += 1.6f * a;
                    Ears(0f, 0.3f * a * (1f - b));
                    _cHeadPos += F * (-0.03f * a * (1f - b) + 0.1f * b);
                    if (_paws.Length > 1) { _cPaw[0] += (F * 0.12f + Vector3.up * 0.02f) * b; _cPaw[1] += (F * 0.12f + Vector3.up * 0.02f) * b; }
                    _cSquash += new Vector3(0.02f, -0.04f, 0.02f) * b;
                    _cMouth = Mathf.Max(_cMouth, 0.3f * b);
                    if (!_actFx && u > 0.6f) { _actFx = true; _sqVel += new Vector3(1.5f, -2f, 1.5f); }
                    break;
                }
                case Act.Settle:
                {
                    // put down on the quilt: the body swings one way and back (turning about on the spot), a few
                    // kneads with the front paws, then the flop
                    float sw = Mathf.Sin(Mathf.Clamp01(u / 0.55f) * Mathf.PI * 2f) * (1f - Seg(u, 0.4f, 0.6f));
                    _cRootYaw += sw * 18f;
                    float kn = Seg(u, 0.3f, 0.42f) * (1f - Seg(u, 0.72f, 0.86f));
                    if (_paws.Length > 1 && kn > 0f)
                    {
                        float a = Mathf.Sin(tt * 12f);
                        _cPaw[0] += (F * 0.045f + Vector3.up * 0.03f) * (Mathf.Max(0f, a) * kn); _cPawS[0] += 0.12f * Mathf.Max(0f, a) * kn;
                        _cPaw[1] += (F * 0.045f + Vector3.up * 0.03f) * (Mathf.Max(0f, -a) * kn); _cPawS[1] += 0.12f * Mathf.Max(0f, -a) * kn;
                    }
                    float flop = Seg(u, 0.82f, 0.95f) * (1f - Seg(u, 0.95f, 1f));
                    _cSquash += new Vector3(0.03f, -0.07f, 0.03f) * flop;
                    Lids(0.45f * kn + 0.6f * flop);
                    _purrT = Mathf.Max(_purrT, 0.1f * kn);
                    break;
                }
                case Act.Knead:
                {
                    float a = Mathf.Sin(tt * 9f);
                    if (_paws.Length > 1)
                    {
                        _cPaw[0] += (F * 0.05f + Vector3.up * 0.035f) * (Mathf.Max(0f, a) * k); _cPawS[0] += 0.14f * Mathf.Max(0f, a) * k;
                        _cPaw[1] += (F * 0.05f + Vector3.up * 0.035f) * (Mathf.Max(0f, -a) * k); _cPawS[1] += 0.14f * Mathf.Max(0f, -a) * k;
                    }
                    Lids(0.55f * k); _cLower += 0.25f * k;
                    _cHeadEuler.x += a * 1.5f * k; _cSquash.y += 0.012f * a * k;
                    _purrT = Mathf.Max(_purrT, 0.2f);
                    break;
                }
                case Act.HeadSnap:
                {
                    float s = u < 0.08f ? u / 0.08f : (u < 0.62f ? 1f : 1f - Seg(u, 0.62f, 0.74f));
                    s = 1f - (1f - s) * (1f - s);
                    _cHeadEuler.y += 38f * _actDir * s;
                    LookAt(new Vector2(_actDir * 0.9f, 0.1f), s);
                    _cWiden += 0.2f * s; _cLidOpen = s; _cNoBlink = true; Ears(-0.1f * s, 0f);
                    if (!_actFx) { _actFx = true; _sqVel += new Vector3(-0.8f, 1.6f, -0.8f); }
                    break;
                }
                case Act.LipLick:
                    _cTongue = Mathf.Max(_cTongue, 0.85f * k); _cTongueX = Mathf.Sin(u * Mathf.PI * 3f);
                    _cLower += 0.4f * k; _cHeadEuler.x += Mathf.Sin(tt * 8f) * 2.5f * k;
                    _cDrool = u > 0.55f && u < 0.95f;
                    break;
                case Act.Stare:
                {
                    float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.12f));
                    _cLookL = _cLookR = _actV;
                    _cLookWL = Mathf.Max(_cLookWL, w * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.78f - u) / 0.1f)));     // one eye lets go first
                    _cLookWR = Mathf.Max(_cLookWR, w * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / 0.1f)));
                    float h = Hold(u, 0.12f, 0.3f);
                    _cHeadEuler.y += _actV.x * 12f * h; _cWiden += 0.12f * h; _cLidOpen = h; _cNoBlink = true;
                    break;
                }
                case Act.Stretch:
                {
                    float s = Hold(u, 0.25f, 0.3f);
                    for (int i = 0; i < _paws.Length; i++)
                    {
                        Vector3 d = Flat(_pawRotBase[i] * Vector3.forward);
                        if (d.sqrMagnitude > 1e-4f) _cPaw[i] += d.normalized * (0.09f * s);
                        if (_parts.pawHind[i] && u > 0.7f) _cPawS[i] += Mathf.Sin(tt * 20f + i) * 0.1f;
                    }
                    _cSquash += new Vector3(0.045f, -0.09f, 0.045f) * s;
                    _cHeadPos += F * (0.04f * s);
                    _cMouth = Mathf.Max(_cMouth, 0.4f * Env(Seg(u, 0.15f, 0.7f)));
                    Lids(0.8f * s); Ears(0f, 0.4f * s); _cNoBlink = true;
                    break;
                }

                // ---------------- everyday moves
                case Act.EarFlick:
                {
                    float f = Mathf.Sin(u * Mathf.PI * 4f) * (1f - u);
                    if (_actDir < 0f) _cEarL += 0.55f * f; else _cEarR -= 0.55f * f;
                    break;
                }
                case Act.HeadTilt:
                    _cHeadEuler.y += 15f * _actDir * k; _cEarL += 0.1f * _actDir * k; _cEarR += 0.1f * _actDir * k;
                    break;
                case Act.Peek:
                {
                    float sx = Mathf.Sin(u * Mathf.PI * 2f);
                    LookAt(new Vector2(sx * 0.95f, 0f), Hold(u, 0.1f, 0.1f));
                    _cHeadEuler.y += sx * 8f; _cLidOpen = 0.5f * k;
                    break;
                }
                case Act.NodOff:
                    if (u < 0.78f)
                    {
                        float a = Seg(u, 0f, 0.78f);
                        Lids(a); _cNoBlink = true;
                        _cHeadPos -= F * (0.035f * a); _cHeadScale -= 0.02f * a; _cHeadEuler.x += 8f * a;
                    }
                    else
                    {
                        float b = 1f - Seg(u, 0.78f, 1f);
                        if (!_actFx) { _actFx = true; _sqVel += new Vector3(-1.2f, 2.6f, -1.2f); }
                        _cWiden += 0.22f * b; _cLidOpen = b; _cNoBlink = true;
                    }
                    break;
                case Act.Tremble:
                    _cLag += new Vector3(Mathf.Sin(tt * 52f), 0f, Mathf.Cos(tt * 47f)) * (0.014f * k);
                    Ears(0f, 0.6f * k); _cBrowRaise += 0.015f * k; _cLidOpen = 0.5f * k; _cDilate -= 0.4f * k;
                    break;
                case Act.RollTry:
                    _cRootYaw += Mathf.Sin(u * Mathf.PI * 3f) * 7f * (1f - u * 0.5f);
                    _cSquash += new Vector3(0.02f, -0.03f, 0.02f) * Env(u);
                    break;
                case Act.TailLash:
                    _cTailAmp += 2.6f * k; _cTailFreq += 1.5f * k;
                    break;
                case Act.Sigh:
                {
                    float s = Hold(u, 0.35f, 0.5f);
                    _cSquash += new Vector3(0.015f, -0.07f, 0.015f) * s; Lids(0.3f * s);
                    break;
                }
                case Act.ToeWiggle:
                    for (int i = 0; i < _paws.Length; i++)
                        if (_parts.pawHind[i]) { float w = Mathf.Sin(tt * 22f + i * 1.7f) * k; _cPawS[i] += 0.14f * w; _cPaw[i] += Vector3.up * (0.012f * w); }
                    break;
                case Act.Sniff:
                    _cHeadPos += F * (0.02f * Mathf.Abs(Mathf.Sin(tt * 16f)) * k);
                    _cWhisk += 0.1f * Mathf.Sin(tt * 30f) * k;
                    LookAt(new Vector2(0f, 0.7f), k);
                    break;
                case Act.Bobble:
                    _cHeadEuler.y += Mathf.Sin(tt * 13f) * 10f * (1f - u);
                    _cHeadEuler.z += Mathf.Cos(tt * 13f) * 4f * (1f - u);
                    break;
                case Act.SlowBlink:
                    _cNoBlink = true;
                    if (_who.asyncBlink)
                    {
                        _cLidL += Hold(Mathf.Clamp01(u * 1.3f), 0.35f, 0.35f);
                        _cLidR += Hold(Mathf.Clamp01((u - 0.23f) * 1.3f), 0.35f, 0.35f);
                    }
                    else Lids(Hold(u, 0.35f, 0.35f));
                    break;
                case Act.TailBite:
                {
                    float sd = TailSign;
                    _cHeadEuler.y += 28f * sd * k; LookAt(new Vector2(0.9f * sd, -0.3f), k);
                    _cMouth = Mathf.Max(_cMouth, (0.5f + 0.5f * Mathf.Sin(tt * 24f)) * 0.6f * k);
                    _cTailAmp += 2f * k; _cTailFreq += 2f * k;
                    break;
                }
                case Act.Grin:
                    _cLower += 0.55f * k; _cBrowSlope += 0.2f * k; LookAt(new Vector2(0.8f * _actDir, -0.1f), k); Ears(0.12f * k, 0f);
                    break;
                case Act.Wonder:
                {
                    float a = tt * 2.2f;
                    _cWiden += 0.2f * k; _cSparkle += 1.2f * k; _cLidOpen = k;
                    LookAt(new Vector2(Mathf.Cos(a) * 0.8f, Mathf.Sin(a) * 0.6f), k);
                    _cHeadEuler.y += Mathf.Cos(a) * 7f * k; _cMouth = Mathf.Max(_cMouth, 0.18f * k);
                    break;
                }
                case Act.SideEye:
                    LookAt(new Vector2(0.95f * _actDir, 0.05f), k); Lids(0.25f * k);
                    _cHeadEuler.y -= 6f * _actDir * k; _cHeadPos += F * (0.015f * k);
                    break;
                case Act.TailThump:
                    _cTailYaw += Mathf.Sin(tt * 5.5f) * 26f * k;
                    _cSquash.y -= 0.012f * Mathf.Abs(Mathf.Sin(tt * 5.5f)) * k;
                    break;
                case Act.Jiggle:
                    _cSquash += new Vector3(-0.03f, 0.06f, -0.03f) * (Mathf.Sin(tt * 20f) * (1f - u));
                    break;
                case Act.HideEyes:
                    if (_paws.Length > 1)
                    {
                        _cPaw[0] += (EyeSpot(-1) + Vector3.up * 0.05f - _pawBase[0]) * k;
                        _cPaw[1] += (EyeSpot(1) + Vector3.up * 0.05f - _pawBase[1]) * k;
                        Lids(0.9f * k); Ears(0f, 0.4f * k); _cNoBlink = true;
                    }
                    break;
                case Act.Uncross:
                    _cRestK = 1f - Hold(u, 0.25f, 0.08f); _cLidOpen = 0.6f * k;
                    break;
                case Act.ToyPlay:
                {
                    float pat = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f)) * k;
                    _cToy = pat; _cLower += 0.3f * k;
                    if (_toyPaw >= 0) _cPaw[_toyPaw] += Vector3.up * (0.05f * (1f - pat));
                    // paws lying on the plush go down with it as it squashes, so they stay on it
                    for (int i = 0; i < _cPaw.Length && _pawOnToy != null; i++) _cPaw[i] -= Vector3.up * (_pawOnToy[i] * pat);
                    if (_headYawRest != 0f) _cHeadEuler.y += Mathf.Sign(_headYawRest) * 6f * k;
                    break;
                }

                // ---------------- reactions
                case Act.Nuzzle:
                {
                    Vector3 d = Flat(transform.InverseTransformPoint(_actTarget) - _headPosBase);
                    if (d.sqrMagnitude > 1e-4f)
                    {
                        d.Normalize();
                        _cHeadPos += d * (0.075f * k);
                        _cHeadEuler.y += Mathf.Sign(Vector3.Dot(d, S)) * 10f * k;
                    }
                    if (k > 0.3f) { _cModeL = 1; _cModeR = 1; }
                    if (!_actFx) { _actFx = true; Fx.I?.Hearts(HeadWorld + Vector3.up * 0.5f, 2); }
                    break;
                }
                case Act.Puff:
                    _cFur += 0.7f * k; Ears(0.25f * k, 0.7f * k);
                    LookAt(FaceDir(_actTarget), k); Lids(0.3f * k);
                    _cBrowSlope += 0.35f * k; _cBrowMin = 0.8f * k;
                    _cTailAmp += 2.4f * k; _cTailFreq += 1.2f * k;
                    _cSquash += new Vector3(0.04f, 0.02f, 0.04f) * k;
                    if (!_actFx) { _actFx = true; Fx.I?.Grumble(HeadWorld + Vector3.up * 0.5f); }
                    break;
                case Act.BatYarn:
                {
                    Vector3 d = Flat(transform.InverseTransformPoint(_actTarget) - _parts.chestPos);
                    if (d.sqrMagnitude > 1e-4f && _paws.Length > 1)
                    {
                        d.Normalize();
                        int near = Vector3.Dot(d, S) > 0f ? 1 : 0;
                        float sw = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f)) * k;
                        _cPaw[near] += d * (0.14f * sw) + Vector3.up * (0.04f * sw);
                    }
                    LookAt(FaceDir(_actTarget), k); _cDilate += 0.6f * k; _cLidOpen = k;
                    break;
                }
                case Act.Bask:
                    _cSquash += new Vector3(0.03f, -0.05f, 0.03f) * k; _cHeadPos += F * (0.02f * k);
                    for (int i = 0; i < _paws.Length; i++)
                    {
                        Vector3 d = Flat(_pawRotBase[i] * Vector3.forward);
                        if (d.sqrMagnitude > 1e-4f) _cPaw[i] += d.normalized * (0.04f * k);
                    }
                    if (k > 0.3f) { _cModeL = 1; _cModeR = 1; }
                    break;
                case Act.PawWave:
                {
                    // waves a paw at you, smiling
                    int p = _actDir > 0f ? 1 : 0;
                    if (p < _cPaw.Length)
                    {
                        _cPaw[p] += Vector3.up * (0.24f * k) + S * ((p == 0 ? -1f : 1f) * (0.05f + Mathf.Sin(tt * 12f) * 0.08f) * k);
                        _cPawS[p] += 0.18f * k;
                    }
                    if (k > 0.3f) { _cModeL = 1; _cModeR = 1; }
                    _cHeadEuler.z += (p == 0 ? 7f : -7f) * k;
                    break;
                }
                case Act.BellyDrum:
                    // pats its tummy with both front paws, one after the other
                    for (int i = 0; i < Mathf.Min(2, _cPaw.Length); i++)
                        _cPaw[i] += (-S * ((i == 0 ? -1f : 1f) * 0.08f) - F * 0.3f) * k
                                    + Vector3.up * ((0.14f + Mathf.Max(0f, Mathf.Sin(tt * 16f + i * Mathf.PI)) * 0.1f) * k);
                    _cSquash += new Vector3(0.02f, Mathf.Sin(tt * 16f) * 0.02f, 0.02f) * k;
                    _cMouth = Mathf.Max(_cMouth, 0.4f * k); LookAt(new Vector2(0f, -0.8f), k);
                    break;
                case Act.AirBike:
                    // pedals in the air with its back legs
                    if (HasHind)
                        for (int i = 2; i < 4; i++)
                        {
                            float ph = tt * 11f + (i == 2 ? 0f : Mathf.PI);
                            _cPaw[i] += (Vector3.up * (0.16f + Mathf.Sin(ph) * 0.09f) + F * (Mathf.Cos(ph) * 0.09f)) * k;
                        }
                    _cTongue = Mathf.Max(_cTongue, 0.6f * k); _cWiden += 0.08f * k; _cTailAmp += 1.5f * k;
                    break;
                case Act.Sneeze:
                {
                    // a long wind-up, then the sneeze
                    float wind = Seg(u, 0f, 0.6f), rest = 1f - Seg(u, 0.72f, 1f);
                    if (u < 0.6f)
                    {
                        _cHeadEuler.x -= 14f * wind; Lids(0.5f * wind); _cMouth = Mathf.Max(_cMouth, 0.5f * wind);
                        Ears(0f, 0.4f * wind); _cHeadPos += F * (0.03f * wind);
                    }
                    else
                    {
                        _cHeadEuler.x += 20f * rest; Lids(0.9f * rest); Ears(-0.3f * rest, 0f);
                        _cSquash += new Vector3(0.05f, -0.07f, 0.05f) * rest;
                        if (!_actFx)
                        {
                            _actFx = true;
                            Fx.I?.Puff(HeadWorld + Vector3.up * 0.25f, 5, 0.3f);
                            _sqVel += new Vector3(2f, -2.4f, 2f);
                        }
                    }
                    break;
                }
                case Act.EarWiggle:
                    // ears going like windscreen wipers, eyes rolled up to watch them
                    _cEarL += Mathf.Sin(tt * 18f) * 0.3f * k; _cEarR += Mathf.Sin(tt * 18f + 1.6f) * 0.3f * k;
                    LookAt(new Vector2(0f, 0.9f), k); _cLidOpen = k;
                    break;
                case Act.Blep:
                    // tongue out, cross-eyed at its own tongue
                    _cTongue = Mathf.Max(_cTongue, k); _cTongueX = Mathf.Sin(tt * 2.5f) * 0.5f;
                    _cLookL = new Vector2(0.75f, -0.6f); _cLookR = new Vector2(-0.75f, -0.6f); _cLookWL = _cLookWR = k;
                    _cHeadEuler.z += Mathf.Sin(tt * 2.5f) * 4f * k;
                    break;
                case Act.Hiccup:
                {
                    // hic! a little jump every beat, eyes popping
                    float beat = Mathf.Repeat(tt, 0.62f) / 0.62f, j = Mathf.Exp(-beat * 9f);
                    _cSquash += new Vector3(-0.05f, 0.1f, -0.05f) * (j * k); _cHeadPos += Vector3.up * (0.05f * j * k);
                    _cWiden += 0.2f * j * k; _cMouth = Mathf.Max(_cMouth, 0.5f * j * k); Ears(-0.2f * j * k, 0f);
                    break;
                }
                case Act.FlyWatch:
                {
                    // follows a fly only it can see, then snaps at it
                    var fly = new Vector2(Mathf.Sin(tt * 2.6f), Mathf.Sin(tt * 5.2f) * 0.6f);
                    LookAt(fly, k); _cHeadEuler.y += fly.x * 12f * k; _cHeadEuler.x -= fly.y * 6f * k;
                    _cDilate += 0.5f * k; _cLidOpen = k;
                    if (u > 0.82f) { _cMouth = Mathf.Max(_cMouth, 0.8f); _cHeadEuler.x += 10f; }
                    break;
                }
                case Act.BackScratch:
                {
                    // wriggles from side to side on its back, scratching it on the quilt, paws up, eyes shut in bliss
                    float w = Mathf.Sin(tt * 9f);
                    _cRootYaw += w * 6f * k;
                    _cLag += Sw * (w * 0.035f * k); _cLagHead = k;
                    for (int i = 0; i < Mathf.Min(2, _cPaw.Length); i++) { _cPaw[i] += (Vector3.up * 0.16f + S * (w * 0.03f)) * k; _cPawS[i] += 0.08f * k; }
                    if (HasHind) for (int i = 2; i < Mathf.Min(4, _cPaw.Length); i++) _cPaw[i] += Vector3.up * (0.08f * k);
                    if (k > 0.3f) { _cModeL = 1; _cModeR = 1; }
                    _cMouth = Mathf.Max(_cMouth, 0.2f * k); _cTailAmp += 1.4f * k;
                    break;
                }
                case Act.SleepBubble:
                {
                    // dozes off; a bubble swells at its nose with every breath... pop! awake with a start
                    float doze = Seg(u, 0f, 0.14f) * (1f - Seg(u, 0.8f, 0.84f));
                    Lids(0.95f * doze); _cHeadEuler.x += 8f * doze; Ears(-0.15f * doze, 0f); _cNoBlink = doze > 0.5f;
                    if (u < 0.8f) _cBubble = (0.12f + 0.42f * Seg(u, 0.14f, 0.8f)) * (1f + 0.08f * Mathf.Sin(tt * 4.2f)) * Seg(u, 0.1f, 0.18f);
                    else
                    {
                        if (!_actFx)
                        {
                            _actFx = true;
                            if (_head != null) Fx.I?.Puff(_head.TransformPoint(BubbleRoot), 4, 0.2f);
                            _sqVel += new Vector3(-1.4f, 2.6f, -1.4f);
                        }
                        float wake = 1f - Seg(u, 0.86f, 1f);
                        _cWiden += 0.45f * wake; _cLidOpen = 1f; Ears(0.25f * wake, 0f); _cMouth = Mathf.Max(_cMouth, 0.3f * wake);
                    }
                    break;
                }
                case Act.AirSwat:
                {
                    // bats at a dangling toy only it can see: eyes up, one paw swatting in quick bursts
                    int p = _actDir > 0f ? 1 : 0;
                    float burst = Mathf.Repeat(tt, 1.1f) < 0.62f ? 1f : 0.12f;
                    float sw = Mathf.Max(0f, Mathf.Sin(tt * 15f)) * burst;
                    if (p < _cPaw.Length)
                    {
                        _cPaw[p] += (Vector3.up * (0.2f + 0.12f * sw) + F * (0.1f * sw) + S * ((p == 0 ? -1f : 1f) * 0.05f)) * k;
                        _cPawS[p] += 0.12f * k;
                    }
                    LookAt(new Vector2(Mathf.Sin(tt * 3.1f) * 0.35f, 0.8f), k); _cDilate += 0.6f * k; _cLidOpen = k;
                    _cTailAmp += 1.2f * k; _cTailFreq += 0.8f * k; Ears(0.12f * k, 0f);
                    break;
                }
                case Act.BellyRub:
                    // rubs its round tummy with both paws, round and round, very pleased with itself
                    for (int i = 0; i < Mathf.Min(2, _cPaw.Length); i++)
                    {
                        float ph = tt * 6f + i * Mathf.PI;
                        _cPaw[i] += (-F * 0.28f + S * ((i == 0 ? -1f : 1f) * 0.06f + Mathf.Cos(ph) * 0.07f) + F * (Mathf.Sin(ph) * 0.07f) + Vector3.up * 0.1f) * k;
                    }
                    if (k > 0.3f) { _cModeL = 1; _cModeR = 1; }
                    _cMouth = Mathf.Max(_cMouth, 0.22f * k); _cSquash += Vector3.one * (0.015f * Mathf.Sin(tt * 6f) * k);
                    break;
                case Act.Stargaze:
                    // paws together under its chin, gazing up dreamily with sparkling eyes, swaying a little
                    for (int i = 0; i < Mathf.Min(2, _cPaw.Length); i++)
                        _cPaw[i] += (_parts.chestPos + F * 0.1f + S * ((i == 0 ? -1f : 1f) * 0.06f) + Vector3.up * 0.05f - _pawBase[i]) * (0.75f * k);
                    LookAt(new Vector2(Mathf.Sin(tt * 0.8f) * 0.3f, 0.85f), k); _cSparkle += 1.2f * k; _cDilate += 0.4f * k; _cLidOpen = k;
                    _cHeadEuler.z += Mathf.Sin(tt * 1.6f) * 5f * k;
                    break;
                case Act.Boop:
                {
                    // boops its own nose with a paw, goes cross-eyed, then a tiny sneeze
                    int p = _actDir > 0f ? 1 : 0;
                    float reach = Seg(u, 0.08f, 0.38f) * (1f - Seg(u, 0.62f, 0.88f));
                    if (p < _cPaw.Length) { _cPaw[p] += (NoseSpot + Vector3.up * 0.06f - _pawBase[p]) * (0.9f * reach); _cPawS[p] += 0.08f * reach; }
                    _cLookL = new Vector2(0.75f, -0.7f); _cLookR = new Vector2(-0.75f, -0.7f);
                    _cLookWL = Mathf.Max(_cLookWL, reach); _cLookWR = Mathf.Max(_cLookWR, reach);
                    _cWiden += 0.15f * reach;
                    if (u > 0.66f && !_actFx) { _actFx = true; Fx.I?.Puff(HeadWorld + Vector3.up * 0.25f, 2, 0.18f); _sqVel += new Vector3(1f, -1.3f, 1f); }
                    if (u > 0.66f) { float s2 = 1f - Seg(u, 0.7f, 0.95f); Lids(0.8f * s2); _cHeadEuler.x += 12f * s2; }
                    break;
                }
                case Act.Wink:
                {
                    // a slow, smug wink at you, with a little tilt of the head and a smile
                    float w = Seg(u, 0.18f, 0.42f) * (1f - Seg(u, 0.62f, 0.86f));
                    if (_actDir > 0f) _cLidL += w; else _cLidR += w;
                    _cHeadEuler.z += _actDir * 9f * k; _cMouth = Mathf.Max(_cMouth, 0.22f * k); _cBrowSlope -= 0.25f * w;
                    LookAt(new Vector2(0f, -0.25f), k); _cSparkle += 0.6f * w; _cNoBlink = true;
                    break;
                }
                case Act.No:
                    // "nuh-uh": eyes screwed shut, ears back, a quick shake of the head
                    _cHeadEuler.y += Mathf.Sin(tt * 21f) * 26f * k;
                    Lids(0.8f * k); _cBrowMin = Mathf.Max(_cBrowMin, k); _cBrowSlope += 0.5f * k;
                    Ears(0f, 0.85f * k);
                    _cTailAmp += 1.6f * k; _cTailFreq += 1.2f * k;
                    _cLag += Sw * (Mathf.Sin(tt * 21f) * 0.03f * k); _cLagHead = k;
                    break;
                case Act.Dizzy:
                    // spun too many times: the eyes go round and round, each its own way, and the head wobbles
                    _cLookL = new Vector2(Mathf.Cos(tt * 9f), Mathf.Sin(tt * 9f)); _cLookR = new Vector2(Mathf.Cos(-tt * 9f + 1.6f), Mathf.Sin(-tt * 9f + 1.6f));
                    _cLookWL = _cLookWR = k; _cNoBlink = true; _cWiden += 0.1f * k; _cLidOpen = k;
                    _cHeadEuler.z += Mathf.Sin(tt * 5f) * 11f * k; _cHeadEuler.y += Mathf.Cos(tt * 4.2f) * 9f * k;
                    _cTongue = Mathf.Max(_cTongue, 0.7f * k); _cTongueX = Mathf.Sin(tt * 5f);
                    Ears(Mathf.Sin(tt * 5f) * 0.12f * k, 0f);
                    break;
            }
        }

        // ------------------------------------------------------------------ answering the player
        float _shakeT, _mewCool, _mouthT, _watchK, _loveK, _hateK, _sunSquint, _heartTimer, _spinT;
        int _shakeN, _shakeTotal, _spinN;
        Vector3 _shakeDir;
        bool _loveSaid;

        // put down where it cannot go: shake the head and say no
        public void SayNo()
        {
            StartAct(Act.No);
            _awakeT = Mathf.Max(_awakeT, 2f);
            GameAudio.I?.Nope(Voice, VoiceId);
        }

        // a cat landed right next door: a little jump, and a look
        public void Flinch(Vector3 from)
        {
            if (Held) return;
            Vector3 away = Flat(_pos - from).normalized;
            _sqVel += new Vector3(-1.1f, 2.4f, -1.1f);
            _lagVel += away * 1.4f;
            _awakeT = Mathf.Max(_awakeT, 1.2f);
        }

        // tapped round and round: after the fourth quick turn the cat is dizzy
        void CountSpin()
        {
            _spinN = Time.time - _spinT < 1.1f ? _spinN + 1 : 1;
            _spinT = Time.time;
            if (_spinN >= 4) { _spinN = 0; StartAct(Act.Dizzy); _awakeT = Mathf.Max(_awakeT, 3f); GameAudio.I?.Mew(Voice * 0.94f, VoiceId); }
        }

        // carried: being waggled about makes the cat mew (a different mew every time)
        void CarriedReactions(float dt)
        {
            Vector3 v = Flat(_velSmooth);
            if (v.magnitude > 2.2f)
            {
                Vector3 d = v.normalized;
                if (_shakeDir == Vector3.zero) _shakeDir = d;
                else if (Vector3.Dot(d, _shakeDir) < -0.35f) { _shakeDir = d; _shakeN++; _shakeT = 0.55f; }
            }
            if (_shakeT > 0f) { _shakeT -= dt; if (_shakeT <= 0f) { _shakeN = 0; _shakeDir = Vector3.zero; } }
            if (_mewCool > 0f) _mewCool -= dt;
            if (_shakeN >= 3 && _mewCool <= 0f)
            {
                _shakeN = 1; _mewCool = 0.6f; _mouthT = 0.42f; _shakeTotal++;
                GameAudio.I?.Mew(Voice, VoiceId);
                _sqVel += new Vector3(1.4f, -1.8f, 1.4f);
            }
            if (_mouthT > 0f)
            {
                _mouthT -= dt;
                _cMouth = Mathf.Max(_cMouth, 0.9f); _cWiden += 0.14f; _cDilate += 0.4f; Ears(0f, 0.3f);
            }
        }

        // on the quilt, watching the cat in the player's hand: heart eyes for the friend it is waiting for,
        // a glare for the cat it cannot stand, and the head turns to follow
        void WatchReactions(float dt, bool asleep)
        {
            var held = GameController.I != null ? GameController.I.HeldCat : null;
            bool love = false, hate = false;
            if (held != null && held != this && Placed && !asleep && Def.wishes != null)
                foreach (var w in Def.wishes)
                {
                    if (w.other != held.Index) continue;
                    if (w.type == WishType.Friend) love = true;
                    else if (w.type == WishType.Avoid) hate = true;
                }
            float e = 1f - Mathf.Exp(-8f * dt);
            _watchK = Mathf.Lerp(_watchK, held != null && held != this && !asleep && !Held ? 1f : 0f, e);
            _loveK = Mathf.Lerp(_loveK, love ? 1f : 0f, e);
            _hateK = Mathf.Lerp(_hateK, hate ? 1f : 0f, e);
            if (_watchK > 0.02f && _act == Act.None) _cHeadEuler.y += Mathf.Clamp(_look.x, -1f, 1f) * 13f * _watchK;
            if (_loveK > 0.4f)
            {
                _cModeL = _cModeR = 3; _cNoBlink = true;
                Ears(-0.14f * _loveK, 0f);
                _cTailAmp += 1.8f * _loveK; _cTailFreq += 1.4f * _loveK;
                _cHeadEuler.z += Mathf.Sin(Time.time * 4f) * 5f * _loveK;
                _heartTimer -= dt;
                if (_heartTimer <= 0f) { _heartTimer = Random.Range(0.7f, 1.2f); Fx.I?.Hearts(HeadWorld + Vector3.up * 0.3f, 1); }
                if (!_loveSaid) { _loveSaid = true; GameAudio.I?.Trill(Voice, VoiceId); _sqVel += new Vector3(-1.2f, 2.6f, -1.2f); }
            }
            else if (_loveK < 0.05f) _loveSaid = false;
            if (_hateK > 0.3f)
            {
                Lids(0.34f * _hateK); _cBrowMin = Mathf.Max(_cBrowMin, _hateK); _cBrowSlope += 0.55f * _hateK;
                Ears(0f, 0.7f * _hateK);
                _cTailAmp += 1.2f * _hateK; _cTailFreq += 2f * _hateK;
            }
        }

        // ------------------------------------------------------------------ being carried, each cat in its own way
        void CarryPose(float t)
        {
            Vector3 F = Fwd, S = Side;
            _cLidOpen = 1f;
            switch (_who.carry)
            {
                case CarryStyle.Thrilled:
                    _cMouth = 0.6f; _cTongue = 1f; _cTongueX = Mathf.Sin(t * 6f); _cWiden += 0.1f; _cSparkle += 0.6f;
                    _cHeadEuler.y += Mathf.Sin(t * 13f) * 6f;
                    if (HasHind) { _cPaw[2] += F * (-0.07f * Mathf.Sin(t * 18f)); _cPaw[3] += F * (0.07f * Mathf.Sin(t * 18f)); }
                    break;
                case CarryStyle.Rigid:
                    _cWiden += 0.25f; _cDilate -= 0.5f; _cNoBlink = true; Ears(-0.5f, 0f);
                    if (_paws.Length > 1) { _cPaw[0] -= S * 0.07f; _cPaw[1] += S * 0.07f; }
                    break;
                case CarryStyle.Offended:
                    _cLidOpen = 0f; Lids(0.2f); LookAt(new Vector2(0.95f, 0.2f), 1f); _cHeadEuler.y += 14f; _cTailAmp += 0.6f;
                    break;
                case CarryStyle.Limp:
                    _cLidOpen = 0f; LookAt(Vector2.zero, 1f); _cRestK = 0f; _cHeadEuler.y += Mathf.Sin(t * 1.6f) * 3f;
                    break;
                case CarryStyle.Scream:
                    _cMouth = 1f; _cWiden += 0.3f; _cDilate -= 0.7f; _cBrowRaise += 0.02f; Ears(0f, 0.8f); _cNoBlink = true;
                    _cLag += new Vector3(Mathf.Sin(t * 47f), 0f, Mathf.Cos(t * 41f)) * 0.012f;
                    if (_paws.Length > 1) { _cPaw[0] -= S * 0.07f; _cPaw[1] += S * 0.07f; }
                    break;
                case CarryStyle.HatTip:
                    _cLidOpen = 0f;
                    if (_paws.Length > 1) _cPaw[1] += EyeSpot(1) + F * 0.16f + Vector3.up * 0.04f - _pawBase[1];
                    _cHeadEuler.x += Mathf.Sin(t * 2f) * 3f;
                    break;
                case CarryStyle.Chatter:
                    _cMouth = 0.1f + 0.25f * (0.5f + 0.5f * Mathf.Sin(t * 80f));
                    _cHeadEuler.y += Mathf.Sin(t * 5f) * 9f; _cEarL += Mathf.Sin(t * 9f) * 0.22f; _cEarR += Mathf.Cos(t * 9f) * 0.22f;
                    break;
                case CarryStyle.Sag:
                    _cLidOpen = 0f; Lids(0.15f); _cSquash += new Vector3(-0.03f, 0.05f, -0.03f) * Mathf.Sin(t * 9f) * Mathf.Clamp01(_velSmooth.magnitude * 0.3f);
                    break;
                case CarryStyle.Wriggle:
                    _cMouth = 0.4f; Ears(0.2f, 0.3f);
                    _cLag += (transform.rotation * S) * (Mathf.Sin(t * 12f) * 0.06f);
                    if (HasHind) { _cPaw[2] += (F * 0.06f + Vector3.up * 0.03f) * Mathf.Sin(t * 16f); _cPaw[3] -= (F * 0.06f + Vector3.up * 0.03f) * Mathf.Sin(t * 16f); }
                    _cHeadEuler.y += Mathf.Sin(t * 12f) * 5f;
                    break;
                case CarryStyle.Sparkle:
                    _cWiden += 0.2f; _cSparkle += 1.5f; _cMouth = 0.28f;
                    if (HasHind) { _cPaw[2] += F * (0.04f * Mathf.Sin(t * 4f)); _cPaw[3] += F * (0.04f * Mathf.Sin(t * 4f + 1f)); }
                    break;
                case CarryStyle.Snap:
                    _cMouth = Mathf.Max(0f, Mathf.Sin(t * 30f)) * 0.8f; _cBrowSlope += 0.25f; _cBrowMin = 0.7f;
                    _cHeadEuler.y += Mathf.Sin(t * 17f) * 8f;
                    break;
                case CarryStyle.Hopeful:
                    LookAt(new Vector2(0f, 0.85f), 1f); _cWiden += 0.1f; _cDrool = true;
                    float lick = Mathf.Repeat(t, 1.3f);
                    if (lick < 0.5f) { _cTongue = Mathf.Sin(lick / 0.5f * Mathf.PI) * 0.85f; _cTongueX = Mathf.Cos(lick / 0.5f * Mathf.PI); }
                    break;
                case CarryStyle.Elsewhere:
                    _cLidOpen = 0.3f; _cRestK = 1.25f; _cHeadEuler.y += Mathf.Sin(t * 1.1f) * 4f;
                    break;
                case CarryStyle.Drape:
                    _cLidOpen = 0f; Lids(0.2f);
                    _cLag += (transform.rotation * S) * (Mathf.Sin(t * 2.2f) * 0.05f);
                    break;
                default:
                    _cWiden += 0.1f; _cDilate -= 0.3f; _cMouth = 0.75f; _cHeadEuler.y += Mathf.Sin(t * 13f) * 6f;
                    break;
            }
        }

        // ------------------------------------------------------------------ asleep, each cat in its own way
        void SleepPose(float t, float dt)
        {
            Vector3 F = Fwd, S = Side;
            _cModeL = 2; _cModeR = 2; _cNoBlink = true;
            // now and then something happens in a dream
            _sleepEvent -= dt;
            if (_sleepEvent <= 0f) { _sleepEvent = Random.Range(4f, 8f); _sleepEventT = 0f; }
            float ev = 0f;
            if (_sleepEventT >= 0f)
            {
                _sleepEventT += dt;
                ev = Env(_sleepEventT / 1.1f);
                if (_sleepEventT > 1.1f) _sleepEventT = -1f;
            }
            switch (_who.sleep)
            {
                case SleepStyle.TongueOut:
                    _cTongue = 0.7f;
                    if (HasHind) { _cPaw[2] += F * (0.05f * Mathf.Sin(t * 26f) * ev); _cPaw[3] -= F * (0.05f * Mathf.Sin(t * 26f) * ev); }
                    break;
                case SleepStyle.Tight:
                    Ears(0f, 0.3f);
                    if (_paws.Length > 1) { _cPaw[0] += S * 0.035f; _cPaw[1] -= S * 0.035f; }
                    break;
                case SleepStyle.PawChin:
                    if (_paws.Length > 0) _cPaw[0] += (MouthSpot - F * 0.12f + Vector3.up * 0.02f - _pawBase[0]) * 0.85f;
                    break;
                case SleepStyle.Frown:
                    if (_actDir < 0f) _cEarL += 0.4f * ev; else _cEarR -= 0.4f * ev;
                    break;
                case SleepStyle.Twitchy:
                    if (ev > 0.05f) { _cModeR = 0; _cLidR += 0.45f; _cLookR = new Vector2(Mathf.Sin(t * 5f) * 0.7f, 0f); _cLookWR = 1f; }
                    _cLag += new Vector3(Mathf.Sin(t * 50f), 0f, Mathf.Cos(t * 44f)) * (0.008f * ev);
                    break;
                case SleepStyle.Straight:
                    _cTailAmp = -1f;
                    break;
                case SleepStyle.Mumble:
                    _cMouth = Mathf.Max(_cMouth, (0.09f + 0.09f * Mathf.Sin(t * 13f)) * ev);
                    break;
                case SleepStyle.BigBelly:
                    _cBreath *= 2.2f;
                    break;
                case SleepStyle.DreamRun:
                    for (int i = 0; i < _paws.Length; i++) _cPaw[i] += F * (0.045f * Mathf.Sin(t * 24f + i * 1.6f) * ev);
                    _cTailAmp += 2f * ev;
                    break;
                case SleepStyle.PawNose:
                    if (_paws.Length > 1) _cPaw[1] += (MouthSpot + F * 0.04f + Vector3.up * 0.05f - _pawBase[1]) * 0.9f;
                    break;
                case SleepStyle.OneEye:
                    _cModeR = 0; _cLidR += 0.5f; _cLookR = new Vector2(Mathf.Sin(t * 0.7f) * 0.8f, 0.1f); _cLookWR = 1f;
                    break;
                case SleepStyle.Drool:
                    _cMouth = Mathf.Max(_cMouth, 0.3f); _cDrool = true;
                    break;
                case SleepStyle.HalfOpen:
                    _cModeL = 0; _cModeR = 0; Lids(0.5f); _cRestK = 1.2f;
                    break;
                case SleepStyle.Sprawl:
                    for (int i = 0; i < _paws.Length; i++)
                    {
                        Vector3 d = Flat(_pawRotBase[i] * Vector3.forward);
                        if (d.sqrMagnitude > 1e-4f) _cPaw[i] += d.normalized * 0.06f;
                    }
                    _cSquash += new Vector3(0.035f, -0.06f, 0.035f);
                    break;
            }
        }

        // ------------------------------------------------------------------ every frame
        // ---- the dancer: always grooving a little to a beat of his own (about 105 a minute); asleep he dances on in
        // his dreams, slower and smaller. Head bobs and tilts, the body sways, front paws pump in turn, feet tap.
        float _danceT;
        void Dance(float dt, bool asleep, bool content)
        {
            float spd = asleep ? 0.5f : 1f, amp = (asleep ? 0.65f : 1f) * (SaveData.Calm ? 0.5f : 1f);   // Calm cats: a smaller groove
            if (_act != Act.None) amp *= 0.45f;          // a move of his own takes over, the groove carries on under it
            _danceT += dt * spd * Mathf.PI * 1.75f;        // one side-to-side sway every two beats
            float sway = Mathf.Sin(_danceT), bounce = Mathf.Abs(Mathf.Sin(_danceT)), beat = Mathf.Sin(_danceT * 2f);
            Vector3 F = Fwd, S = Side;
            _cHeadEuler.z += sway * 10f * amp;
            _cHeadEuler.y += Mathf.Sin(_danceT + 0.6f) * 7f * amp;
            _cHeadEuler.x -= bounce * 4f * amp;
            _cHeadPos += S * (sway * 0.03f * amp) + Vector3.up * (bounce * 0.02f * amp);
            _cSquash += new Vector3(0.018f, -0.03f, 0.018f) * (bounce * amp);
            _cLag += transform.rotation * S * (sway * 0.04f * amp);
            if (_paws.Length > 1)
            {
                _cPaw[0] += (Vector3.up * 0.09f + F * 0.03f) * (Mathf.Max(0f, sway) * amp);
                _cPaw[1] += (Vector3.up * 0.09f + F * 0.03f) * (Mathf.Max(0f, -sway) * amp);
            }
            if (_paws.Length >= 4)
            {
                _cPaw[2] += Vector3.up * (0.05f * Mathf.Max(0f, beat) * amp);
                _cPaw[3] += Vector3.up * (0.05f * Mathf.Max(0f, -beat) * amp);
            }
            _cTailYaw += Mathf.Sin(_danceT + 1.2f) * 16f * amp;
            _cEarL += beat * 0.12f * amp; _cEarR -= beat * 0.12f * amp;
            if (!asleep && content) { _cModeL = 1; _cModeR = 1; }
        }

        void Animate(float dt, float t)
        {
            // neutral pose
            _cHeadEuler = _cHeadPos = _cSquash = _cLag = Vector3.zero;
            _cHeadScale = _cEarL = _cEarR = _cFlatL = _cFlatR = 0f;
            _cLookWL = _cLookWR = 0f; _cRestK = 1f;
            _cLidL = _cLidR = _cLidOpen = _cLower = _cWiden = _cDilate = _cBrowRaise = _cBrowSlope = _cBrowMin = _cSparkle = 0f;
            _cModeL = _cModeR = 0;
            _cMouth = _cTongue = _cTongueX = 0f; _cDrool = false; _cNoBlink = false;
            for (int i = 0; i < _cPaw.Length; i++) { _cPaw[i] = Vector3.zero; _cPawS[i] = 0f; }
            _cTailAmp = _cTailFreq = _cTailYaw = _cLagHead = _cRootYaw = _cFur = _cWhisk = _cToy = _cAccYaw = 0f;
            _cBreath = 1f;
            _scarfPuff = 0f;
            _cBubble = 0f;

            // which state is the cat in?
            if (_happyT > 0f) _happyT -= dt;
            bool content = Placed && _allMet && !Held;
            if (Lively && content)
            {
                // on the title screen most of the cats are up and about; they doze off in turns and wake again soon
                _happyT = 0f;
                if (!_livelyInit)
                {
                    _livelyInit = true;
                    _awakeT = Random.value < 0.72f ? Random.Range(5f, 14f) : 0f;
                    _napTimer = Random.Range(2f, 6f);
                }
                if (_awakeT > 0f) { _awakeT -= dt; if (_awakeT <= 0f) _napTimer = Random.Range(4f, 8f); }
                else { _napTimer -= dt; if (_napTimer <= 0f) _awakeT = Random.Range(10f, 18f); }
            }
            else if (_awakeT > 0f) _awakeT -= dt;
            bool asleep = content && _happyT <= 0f && _awakeT <= 0f && _hopT >= 1f;
            bool happy = content && _happyT > 0f;
            bool unhappy = !Held && (!Placed || !_allMet);

            // ---- the cat's own moves
            if (Held && _act != Act.Dizzy) StopAct();
            if (_act != Act.None)
            {
                _actT += dt;
                if (_actT >= _actDur) StopAct();
            }
            else if (!Held && !asleep && _hopT >= 1f && !_petting)
            {
                _actTimer -= dt * _who.pace * (SaveData.Calm ? 0.45f : 1f) * (happy ? 0.3f : 1f) * (Lively ? 1.5f : 1f);
                if (_actTimer <= 0f) PickAct(unhappy && Placed);
            }

            // ---- state pose
            if (Held) { CarryPose(t); CarriedReactions(dt); }
            else if (asleep) SleepPose(t, dt);
            else if (happy) { _cModeL = 1; _cModeR = 1; }
            if (_act != Act.None) RunAct(Mathf.Clamp01(_actT / _actDur), _actT);
            WatchReactions(dt, asleep);
            if (_who.dancer && !Held && _hopT >= 1f) Dance(dt, asleep, content);
            PetPose(t, dt);         // being petted (CatPetting.cs)
            DreamUpdate(dt, asleep);    // dream bubbles (CatDreams.cs)

            // ---- breathing
            _breath += dt * Mathf.PI * 2f / (asleep ? 3.4f : 2.5f);
            float s = Mathf.Sin(_breath);
            float by = (asleep ? 0.06f : 0.04f) * _cBreath;
            _body.localScale = new Vector3(1f + 0.012f * s, 1f + by * s, 1f + 0.012f * s);

            // purr shiver
            _shiver = Vector3.zero;
            if (_purrT > 0f)
            {
                _purrT -= dt;
                _shiver = new Vector3(Mathf.Sin(t * 150f), 0f, Mathf.Cos(t * 130f)) * 0.006f;
            }

            // ---- head
            float nod = Mathf.Sin(_breath) * 1.6f + (_purrT > 0f ? Mathf.Sin(t * 9f) * 3f : 0f);
            _head.localPosition = _headPosBase + Vector3.up * (0.012f * s + (HeadOnPillow ? 0.07f : 0f)) + _headLean + _cHeadPos;
            _head.localRotation = _headBase * Quaternion.Euler(nod + _cHeadEuler.x, _headYawRest + _cHeadEuler.y, _cHeadEuler.z);
            _head.localScale = Vector3.one * (_parts.headScale * (1f + _cHeadScale));

            // ---- tail
            {
                bool calm = _allMet && Placed;
                float amp, freq;
                if (_tailTip != null) { amp = Held ? 12f : (calm ? 3f : 5f); freq = Held ? 8f : (calm ? 1.5f : 2.4f); }
                else { amp = Held ? 18f : (calm ? 4f : 7f); freq = Held ? 7f : (calm ? 1.1f : 1.9f); }
                amp *= Mathf.Max(0f, 1f + _cTailAmp);
                freq *= 1f + _cTailFreq;
                _tailPhase += dt * freq;
                float ph = _tailPhase + Index * 1.7f;
                if (_tailTip != null)
                {
                    // the base sways a little, the tip follows a beat later and swings wider, with the odd flick
                    float at = amp * 3.4f;
                    _flickTimer -= dt;
                    if (_flickTimer <= 0f) { _flickT = 0f; _flickTimer = Random.Range(2.5f, 7f); }
                    float flick = 0f;
                    if (_flickT >= 0f)
                    {
                        _flickT += dt;
                        float fu = _flickT / 0.45f;
                        flick = Mathf.Sin(fu * Mathf.PI * 2f) * (1f - fu) * 26f;
                        if (fu >= 1f) _flickT = -1f;
                    }
                    _tail.localRotation = _tailBase * Quaternion.Euler(0f, Mathf.Sin(ph) * amp + _cTailYaw * 0.4f, 0f);
                    _tailTip.localRotation = Quaternion.Euler(Mathf.Sin(ph * 0.5f + 0.7f) * 4f, Mathf.Sin(ph - 1.25f) * at + flick * _parts.tailSide + _cTailYaw, 0f);
                }
                else _tail.localRotation = _tailBase * Quaternion.Euler(0f, (Mathf.Sin(ph) * amp + _cTailYaw) * (_parts.wrapTail ? 0.5f : 1f), 0f);
            }

            // ---- paws, whiskers, accessory, toy, fur
            for (int i = 0; i < _paws.Length; i++)
            {
                // a paw holding a plush stays on it: no dancing, waving or washing moves it off, only a little up and
                // down (the pat, the squash)
                Vector3 off = _cPaw[i];
                if (_holds != null && _holds[i]) off = new Vector3(0f, Mathf.Clamp(off.y, -0.12f, 0.05f), 0f);
                if (_under != null && _under[i]) off = Vector3.zero;          // out of sight under the plush: it stays put
                _paws[i].localPosition = _pawBase[i] + off;
                _paws[i].localScale = Vector3.one * (_parts.pawScale * (1f + _cPawS[i]));
            }
            PoseLimbs();
            if (_whiskers != null) _whiskers.localScale = Vector3.one * (1f + _cWhisk);
            if (_acc != null) _acc.localRotation = _accBase * Quaternion.Euler(0f, _cAccYaw, 0f);
            if (_toy != null) _toy.localScale = _toyRigid ? _toyScale : Vector3.Scale(new Vector3(1f + 0.1f * _cToy, 1f - 0.24f * _cToy, 1f + 0.1f * _cToy), _toyScale);
            if (_noseBubble != null)
            {
                bool on = _cBubble > 0.01f;
                if (_noseBubble.gameObject.activeSelf != on) _noseBubble.gameObject.SetActive(on);
                // it swells out of one nostril: its middle moves out as it grows, so it stays on the nose
                if (on) { _noseBubble.localScale = Vector3.one * _cBubble; _noseBubble.localPosition = BubbleRoot + new Vector3(0.25f, 0.75f, -0.6f) * (0.5f * _cBubble); }
            }
            if (_fur != null) _fur.SetFloat(IdFurLen, _furLenBase * (1f + _cFur));
            UpdateScarf(dt);

            // ---- eyes: blinking
            float blinkL = 0f, blinkR = 0f;
            if (!_cNoBlink && _cModeL == 0)
            {
                _blinkTimer -= dt;
                if (_blinkTimer <= 0f && _blinkT < 0f) { _blinkT = 0f; _blinkTimer = Random.Range(2.2f, 5.5f); }
                if (_blinkT >= 0f)
                {
                    _blinkT += dt;
                    float gap = _who.asyncBlink ? 0.2f : 0f;
                    blinkL = Mathf.Sin(Mathf.Clamp01(_blinkT / 0.16f) * Mathf.PI);
                    blinkR = Mathf.Sin(Mathf.Clamp01((_blinkT - gap) / 0.16f) * Mathf.PI);
                    if (_blinkT > 0.16f + gap) _blinkT = -1f;
                }
            }
            else _blinkT = -1f;

            // ---- eyes: where they look. They follow the cat you are carrying; otherwise they glance around
            var held = GameController.I != null ? GameController.I.HeldCat : null;
            bool watching = false;
            if (held != null && held != this) { _lookTarget = FaceDir(held.Position); watching = true; }
            else if (CatStage.Performer != null && CatStage.Performer != this && Time.time - CatStage.PerformerSince < 1.6f
                     && (CatStage.Performer.Position - _pos).sqrMagnitude < 9f)
            {
                // somebody nearby is making a scene: have a look (and a jumpy cat jumps)
                _lookTarget = FaceDir(CatStage.Performer.HeadWorld); watching = true;
                if (_who.jumpy && CatStage.Sudden && _act == Act.None && !asleep && !Held && Time.time - CatStage.PerformerSince > 0.25f && Time.time - _glanceT > 4f)
                { _glanceT = Time.time; StartAct(Act.Startle); }
            }
            else
            {
                _lookTimer -= dt;
                if (_lookTimer <= 0f)
                {
                    _lookTimer = Random.Range(1.4f, 3.8f);
                    _lookTarget = Random.value < 0.35f ? Vector2.zero : Random.insideUnitCircle;
                    // a wandering eye goes its own way
                    _wanderL = Random.insideUnitCircle * 0.5f; _wanderR = Random.insideUnitCircle * 0.5f;
                }
                if (Held) _lookTarget = Vector2.zero;
            }
            // a slow-witted cat turns its eyes late
            _look = Vector2.Lerp(_look, _lookTarget, 1f - Mathf.Exp(-(_who.wander ? 4f : 12f) * dt));
            Vector2 baseL = _look * 0.8f, baseR = _look * 0.8f;
            if (_who.wander && !watching) { baseL += _wanderL; baseR += _wanderR; }
            Vector2 wantL = Vector2.ClampMagnitude(_who.restL * _cRestK + baseL * (1f - 0.5f * _who.restL.magnitude), 1f);
            Vector2 wantR = Vector2.ClampMagnitude(_who.restR * _cRestK + baseR * (1f - 0.5f * _who.restR.magnitude), 1f);
            wantL = Vector2.Lerp(wantL, _cLookL, _cLookWL);
            wantR = Vector2.Lerp(wantR, _cLookR, _cLookWR);
            float ek = 1f - Mathf.Exp(-16f * dt);
            _lookL = Vector2.Lerp(_lookL, wantL, ek);
            _lookR = Vector2.Lerp(_lookR, wantR, ek);

            // pupils open up in the dark and narrow in the sun (very much so for the cat that fears the dark)
            float light = 0f;
            var gc = GameController.I;
            bool sunOnFace = false;
            if (Placed && gc != null && gc.Board != null)
            {
                var hc = Anchor + Shapes.Rot(BaseCells[0], Rot);
                if (gc.Board.In(hc)) light = gc.Board.sun[hc.x, hc.y] ? 1f : -0.5f;
                if (gc.Scene.Night && light < 0f) light = -1f;
                sunOnFace = light > 0f && !gc.Scene.Night;
            }
            else if (Held && gc != null && gc.Board != null && !gc.Scene.Night)
            {
                // carried through a sunbeam
                Vector3 hw = HeadWorld;
                var hc = new Vector2Int(Mathf.FloorToInt(hw.x + gc.Board.W * 0.5f), Mathf.FloorToInt(hw.z + gc.Board.H * 0.5f));
                sunOnFace = gc.Board.In(hc) && gc.Board.Exists(hc) && gc.Board.sun[hc.x, hc.y];
            }
            // sun in the eyes: the cat squints
            _sunSquint = Mathf.Lerp(_sunSquint, sunOnFace && !asleep ? 1f : 0f, 1f - Mathf.Exp(-6f * dt));
            _dil = Mathf.Lerp(_dil, -0.3f * light * (_who.slit > 0.01f ? 1.6f : 0.6f), 1f - Mathf.Exp(-3f * dt));

            // ---- write the face
            float lidOpen = Mathf.Clamp01(_cLidOpen);
            float lidL = Mathf.Clamp01(_who.lid * (1f - lidOpen) + _cLidL + blinkL + 0.66f * _sunSquint);
            float lidR = Mathf.Clamp01(_who.lid * (1f - lidOpen) + _cLidR + blinkR + 0.66f * _sunSquint);
            _mat.SetVector(IdLook, new Vector4(_lookL.x, _lookL.y, _lookR.x, _lookR.y));
            _mat.SetVector(IdEyeB, new Vector4(_who.eyeLeft, _who.pupil, _who.slit, _who.sparkle + _cSparkle));
            _mat.SetVector(IdEyeMode, new Vector4(_cModeL, _cModeR, 1f + _cWiden, Mathf.Clamp(_dil + _cDilate, -1f, 1.3f)));
            _mat.SetVector(IdLids, new Vector4(lidL, lidR, _who.lidTilt, Mathf.Clamp01(_who.lowerLid + _cLower)));
            _mat.SetVector(IdBrow, new Vector4(Mathf.Max(_who.brow, _cBrowMin), _who.browSlope + _cBrowSlope, _cBrowRaise, _who.lashes ? 1f : 0f));
            _mat.SetVector(IdMouthA, new Vector4((float)_who.mouth, Mathf.Clamp01(_cMouth), Mathf.Clamp01(Mathf.Max(_tongue3D != null ? 0f : _who.tongue, _cTongue)), (float)_who.teeth));
            if (_tongue3D != null)
            {
                // the big tongue stays out (it hides while the mouth is wide open) and wobbles a little
                bool show = _cMouth < 0.1f;
                if (_tongue3D.gameObject.activeSelf != show) _tongue3D.gameObject.SetActive(show);
                _tongue3D.localRotation = Quaternion.Euler(Mathf.Sin(t * 3.1f) * 3f, Mathf.Sin(t * 1.7f) * 6f + _cTongueX * 12f, 0f);
            }
            _mat.SetVector(IdMouthB, new Vector4(Mathf.Clamp(_cTongueX + _who.tongueSide, -1f, 1f), _cDrool ? 1f : 0f, (float)_who.mark, _who.faceScale));
            var ears = new Vector4(_cEarL, _cEarR, Mathf.Clamp01(_cFlatL), Mathf.Clamp01(_cFlatR));
            _mat.SetVector(IdEarPose, ears);
            _outline.SetVector(IdEarPose, ears);
            if (_fur != null) _fur.SetVector(IdEarPose, ears);

            // ---- ambient emotes
            if (asleep)
            {
                _zTimer -= dt;
                if (_zTimer <= 0f) { _zTimer = Random.Range(2.6f, 4.2f); Fx.I?.Zzz(HeadWorld + Vector3.up * 0.4f + Vector3.right * 0.25f + Vector3.forward * 0.2f); }
            }
            if (unhappy && _act == Act.None)
            {
                _grumbleTimer -= dt;
                if (_grumbleTimer <= 0f)
                {
                    _grumbleTimer = Random.Range(3.5f, 7f);
                    _sqVel += new Vector3(0.9f, -1.3f, 0.9f);
                    _lagVel += new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * 0.6f;
                }
            }
        }
    }
}
