using UnityEngine;

namespace Pawtchwork
{
    // Petting: press and hold a cat (GameController starts it once the finger has stayed still for a moment).
    // The cat looks up at you and gives you a slow blink, a cat's way of saying "I trust you", then shuts its eyes
    // in bliss and leans into your finger: the head rubs against it, the ears go soft, the body melts a little, the
    // front paws knead, the purr swells, hearts float up and the phone purrs along. Stroking (moving the finger on
    // it) brings the hearts faster. Let go and it blinks at you once more before carrying on.
    public sealed partial class CatView
    {
        bool _petting, _petBliss;
        float _petK, _petTime, _petHeartT, _petBuzzT, _petStroke;
        Vector3 _petPoint;

        public bool Petting => _petting;

        // hearts that start just above the head on the screen and drift up it, so they never sit on the happy face
        void PetHearts(int n)
        {
            if (Fx.I == null) return;
            for (int i = 0; i < n; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.5f, 0.8f), Random.Range(0.55f, 0.85f));
                Fx.I.Emit(HeadWorld + new Vector3(Random.Range(-0.12f, 0.12f), 0.4f, 0.24f), v, Random.Range(1f, 1.3f), 0.18f, 0.32f,
                    Palette.Heart, Palette.WithAlpha(Palette.Heart, 0f), TexGen.Icon.Heart, false, -0.3f, 1.2f, 0f, 2.2f);
            }
        }

        public void SetPetting(bool on, Vector3 fingerWorld)
        {
            _petPoint = fingerWorld;
            if (on == _petting) return;
            _petting = on;
            if (on)
            {
                _petTime = 0f; _petHeartT = 0.9f; _petBuzzT = 0.45f; _petStroke = 0f; _petBliss = false;
                if (_act != Act.Dizzy) StopAct();
                _sqVel += new Vector3(1.2f, -2f, 1.2f);          // a little squish under the hand
                _awakeT = Mathf.Max(_awakeT, 1.5f);             // a sleeper half wakes for it
                GameAudio.I?.HoldPurr(true, Voice, VoiceId, 0.95f);
            }
            else
            {
                GameAudio.I?.HoldPurr(false);
                _purrT = Mathf.Max(_purrT, 1.3f);
                if (_petTime > 1f && !Held)
                {
                    // and one more slow blink before carrying on
                    StartAct(Act.SlowBlink);
                    _awakeT = Mathf.Max(_awakeT, 2.4f);
                    if (Random.value < 0.4f) GameAudio.I?.Trill(Voice, VoiceId);
                }
            }
        }

        // the finger moved on the cat: stroking
        public void PetAt(Vector3 fingerWorld)
        {
            if (!_petting) return;
            _petStroke += Flat(fingerWorld - _petPoint).magnitude;
            _petPoint = fingerWorld;
        }

        // a quick tap on a title-screen cat: it looks up, chirps and blinks at you
        public void SayHello()
        {
            if (Held || _petting) return;
            if (Def != null && Def.own) ShowName(2.2f);         // your own cat: its name, too
            StartAct(Random.value < 0.55f ? Act.SlowBlink : Act.HeadTilt);
            _awakeT = Mathf.Max(_awakeT, 3f);
            _sqVel += new Vector3(-1.2f, 2.6f, -1.2f);
            PetHearts(1);
            GameAudio.I?.Trill(Voice, VoiceId);
            Haptics.Light();
        }

        // laid over the state pose every frame (CatActing)
        void PetPose(float t, float dt)
        {
            _petK = Mathf.MoveTowards(_petK, _petting ? 1f : 0f, dt * (_petting ? 3f : 2f));
            if (_petting)
            {
                _petTime += dt;
                _awakeT = Mathf.Max(_awakeT, 1.5f);
                _purrT = Mathf.Max(_purrT, 0.2f);
            }
            if (_petK <= 0.001f) return;
            float k = Mathf.SmoothStep(0f, 1f, _petK);
            Vector3 F = Fwd;

            // lean into the finger: the head pushes up and towards it, rubbing a cheek from side to side
            Vector3 to = Quaternion.Inverse(transform.rotation) * Flat(_petPoint - HeadWorld);
            Vector3 dir = to.sqrMagnitude > 1e-4f ? to.normalized : F;
            float rub = Mathf.Sin(_petTime * 2.4f);
            _cHeadPos += dir * (0.03f * k) + Vector3.up * (0.035f * k);
            _cHeadScale += 0.045f * k;
            _cHeadEuler.y += rub * 10f * k;
            _cHeadEuler.z += rub * 4f * k;
            _cHeadEuler.x -= 5f * k;
            Ears(-0.1f * k, 0.3f * k);                              // soft ears
            _cSquash += new Vector3(0.02f, -0.045f, 0.02f) * k;     // melts a little
            _cTailAmp += 0.5f * k; _cTailFreq -= 0.4f * k;         // slow, happy sweeps
            _cWhisk += 0.06f * k;

            // kneading: "making biscuits" with the front paws
            float kn = k * Seg(_petTime, 1.2f, 1.8f);
            if (_paws.Length > 1 && kn > 0f)
            {
                float a = Mathf.Sin(t * 6.5f);
                _cPaw[0] += (F * 0.045f + Vector3.up * 0.03f) * (Mathf.Max(0f, a) * kn); _cPawS[0] += 0.12f * Mathf.Max(0f, a) * kn;
                _cPaw[1] += (F * 0.045f + Vector3.up * 0.03f) * (Mathf.Max(0f, -a) * kn); _cPawS[1] += 0.12f * Mathf.Max(0f, -a) * kn;
            }

            if (!_petting) return;

            // the face: looks up at you, a slow blink, then eyes shut in bliss
            _cNoBlink = true;
            float pt = _petTime, lid;
            if (pt < 0.3f) lid = 0.15f;
            else if (pt < 0.62f) lid = Mathf.Lerp(0.15f, 1f, Mathf.SmoothStep(0f, 1f, (pt - 0.3f) / 0.32f));
            else if (pt < 0.8f) lid = 1f;
            else if (pt < 1.15f) lid = Mathf.Lerp(1f, 0.42f, Mathf.SmoothStep(0f, 1f, (pt - 0.8f) / 0.35f));
            else if (pt < 1.5f) lid = Mathf.Lerp(0.42f, 1f, Mathf.SmoothStep(0f, 1f, (pt - 1.15f) / 0.35f));
            else lid = -1f;
            if (lid >= 0f)
            {
                _cModeL = _cModeR = 0;
                _cLidOpen = 1f;
                _cLidL = Mathf.Max(_cLidL, lid); _cLidR = Mathf.Max(_cLidR, lid);
                LookAt(Vector2.zero, 1f);
                _cDilate += 0.6f; _cSparkle += 0.8f;
            }
            else
            {
                _cModeL = _cModeR = 1;               // ^ ^
                if (!_petBliss)
                {
                    // a real pet (it got as far as eyes shut in bliss): counted in the Cat Album
                    _petBliss = true;
                    PetHearts(2);
                    _sqVel += new Vector3(0.8f, -1.2f, 0.8f);
                    if (Def != null && !Def.kitten) SaveData.AddPet(Def.own ? SaveData.OwnPets : Def.coat);   // kittens are not in the album
                }
            }

            // hearts, faster while stroking
            _petHeartT -= dt * (1f + Mathf.Clamp01(_petStroke * 2f) * 1.5f);
            _petStroke = Mathf.Max(0f, _petStroke - dt * 0.6f);
            if (_petHeartT <= 0f)
            {
                _petHeartT = Random.Range(0.55f, 0.85f);
                PetHearts(1);
            }
            // and the phone purrs along: a soft tick on every purr beat
            _petBuzzT -= dt;
            if (_petBuzzT <= 0f) { _petBuzzT = 0.12f; Haptics.Purr(); }
        }
    }
}
