using System.Collections;
using System.Threading;
using UnityEngine;

namespace Pawtchwork
{
    // Every sound is synthesized at startup (no audio assets): blips, squishy landings, mews, purrs,
    // chimes, a lo-fi kalimba loop and per-chapter ambience (room tone, rain, fireplace).
    // Headless audio floor: volumes run through one static gain layer (Music / Sfx) instead of an AudioMixer.
    public sealed class GameAudio : MonoBehaviour
    {
        public static GameAudio I;
        const int SR = 44100;
        const int MusicSR = 22050;

        AudioSource _music, _ambience;
        AudioSource[] _pool;
        int _next;
        AudioClip _pick, _drop, _rotate, _deny, _tidy, _unfold, _wish, _win, _click, _purr, _pop, _hint, _whoosh;
        AudioClip[] _mews;
        AudioClip _musicClip;
        readonly AudioClip[] _amb = new AudioClip[4];
        float _musicTarget = 0.55f;
        int _ambChapter = -1;

        public static float MusicGain => SaveData.Music ? 1f : 0f;
        public static float SfxGain => SaveData.Sfx ? 1f : 0f;

        void Awake()
        {
            I = this;
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true; _music.playOnAwake = false; _music.spatialBlend = 0f; _music.volume = 0f;
            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.loop = true; _ambience.playOnAwake = false; _ambience.spatialBlend = 0f; _ambience.volume = 0f;
            _pool = new AudioSource[10];
            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i] = gameObject.AddComponent<AudioSource>();
                _pool[i].playOnAwake = false;
                _pool[i].spatialBlend = 0f;
            }
            BuildSfx();
            StartCoroutine(BuildMusic());
        }

        void Update()
        {
            float target = _musicTarget * MusicGain;
            _music.volume = Mathf.MoveTowards(_music.volume, target, Time.unscaledDeltaTime * 0.4f);
            _ambience.volume = Mathf.MoveTowards(_ambience.volume, 0.35f * MusicGain, Time.unscaledDeltaTime * 0.5f);
        }

        public void Duck(bool on) { _musicTarget = on ? 0.25f : 0.55f; }

        void Play(AudioClip c, float vol = 1f, float pitchVar = 0.08f, float pitch = 1f)
        {
            if (c == null || SfxGain <= 0f) return;
            var s = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            s.pitch = pitch * (1f + Random.Range(-pitchVar, pitchVar));
            s.volume = vol * SfxGain;
            s.clip = c;
            s.Play();
        }

        public void Pick() => Play(_pick, 0.55f);
        public void Drop() => Play(_drop, 0.8f);
        public void Rotate() => Play(_rotate, 0.45f);
        public void Deny() => Play(_deny, 0.5f, 0.02f);
        public void Tidy() => Play(_tidy, 0.6f, 0.03f);
        public void Unfold() => Play(_unfold, 0.65f, 0.03f);
        public void Wish() => Play(_wish, 0.42f, 0.05f);
        public void Win() => Play(_win, 0.7f, 0f);
        public void Click() => Play(_click, 0.5f, 0.06f);
        public void Pop() => Play(_pop, 0.45f, 0.15f);
        public void Hint() => Play(_hint, 0.5f, 0.02f);
        public void Whoosh() => Play(_whoosh, 0.4f, 0.05f);
        public void Purr() => Play(_purr, 0.55f, 0.1f);
        public void Mew() { if (_mews != null) Play(_mews[Random.Range(0, _mews.Length)], 0.5f, 0.12f); }

        public void SetChapterAmbience(int chapter)
        {
            if (chapter == _ambChapter) return;
            _ambChapter = chapter;
            StartCoroutine(BuildAmbience(chapter));
        }

        // ------------------------------------------------------------------ synthesis helpers
        struct Biquad
        {
            float b0, b1, b2, a1, a2, x1, x2, y1, y2;
            public void BandPass(float f, float q, int sr)
            {
                float w = 2f * Mathf.PI * f / sr, al = Mathf.Sin(w) / (2f * q), a0 = 1f + al;
                b0 = al / a0; b1 = 0f; b2 = -al / a0; a1 = -2f * Mathf.Cos(w) / a0; a2 = (1f - al) / a0;
            }
            public void LowPass(float f, float q, int sr)
            {
                float w = 2f * Mathf.PI * f / sr, al = Mathf.Sin(w) / (2f * q), c = Mathf.Cos(w), a0 = 1f + al;
                b0 = (1f - c) * 0.5f / a0; b1 = (1f - c) / a0; b2 = (1f - c) * 0.5f / a0; a1 = -2f * c / a0; a2 = (1f - al) / a0;
            }
            public void HighPass(float f, float q, int sr)
            {
                float w = 2f * Mathf.PI * f / sr, al = Mathf.Sin(w) / (2f * q), c = Mathf.Cos(w), a0 = 1f + al;
                b0 = (1f + c) * 0.5f / a0; b1 = -(1f + c) / a0; b2 = (1f + c) * 0.5f / a0; a1 = -2f * c / a0; a2 = (1f - al) / a0;
            }
            public float Run(float x)
            {
                float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }

        static float[] Buf(float sec, int sr = SR) => new float[Mathf.Max(1, (int)(sec * sr))];

        static void Fade(float[] d, float sec = 0.005f, int sr = SR)
        {
            int n = Mathf.Min(d.Length / 2, (int)(sec * sr));
            for (int i = 0; i < n; i++)
            {
                float g = (float)i / n;
                d[i] *= g;
                d[d.Length - 1 - i] *= g;
            }
        }

        static void Normalize(float[] d, float peak)
        {
            float m = 1e-6f;
            foreach (var v in d) m = Mathf.Max(m, Mathf.Abs(v));
            float g = peak / m;
            for (int i = 0; i < d.Length; i++) d[i] *= g;
        }

        static AudioClip Make(string name, float[] d, float peak = 0.85f, int sr = SR, bool fade = true)
        {
            Normalize(d, peak);
            if (fade) Fade(d, 0.005f, sr);
            var c = AudioClip.Create(name, d.Length, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        static float Env(float t, float attack, float decayTau) => (t < attack ? t / attack : Mathf.Exp(-(t - attack) / decayTau));

        static float SweepPhase(ref float phase, float freq, int sr = SR)
        {
            phase += 2f * Mathf.PI * freq / sr;
            if (phase > 2f * Mathf.PI) phase -= 2f * Mathf.PI;
            return phase;
        }

        static System.Random _rng = new System.Random(42);
        static float Noise() => (float)(_rng.NextDouble() * 2.0 - 1.0);

        void BuildSfx()
        {
            // pickup blip: sine 660 -> 990 Hz over 90 ms
            {
                var d = Buf(0.16f); float ph = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / SR;
                    float f = 660f * Mathf.Pow(1.5f, Mathf.Clamp01(t / 0.09f));
                    SweepPhase(ref ph, f);
                    d[i] = (Mathf.Sin(ph) + 0.18f * Mathf.Sin(ph * 2f)) * Env(t, 0.004f, 0.05f);
                }
                _pick = Make("pick", d, 0.8f);
            }
            // squishy landing: low sine drop + soft noise puff
            {
                var d = Buf(0.26f); float ph = 0f; var lp = new Biquad(); lp.LowPass(900f, 0.7f, SR);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / SR;
                    float f = 210f * Mathf.Pow(95f / 210f, Mathf.Clamp01(t / 0.14f));
                    SweepPhase(ref ph, f);
                    d[i] = Mathf.Sin(ph) * Env(t, 0.003f, 0.07f) + lp.Run(Noise()) * Env(t, 0.002f, 0.03f) * 0.9f;
                }
                _drop = Make("drop", d, 0.9f);
            }
            // rotate: band-passed noise sweep + tick
            {
                var d = Buf(0.14f); var bp = new Biquad(); float ph = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / SR;
                    bp.BandPass(Mathf.Lerp(900f, 2600f, t / 0.14f), 2f, SR);
                    SweepPhase(ref ph, 1800f);
                    d[i] = bp.Run(Noise()) * Mathf.Sin(Mathf.PI * t / 0.14f) * 1.6f + (t < 0.012f ? Mathf.Sin(ph) * (1f - t / 0.012f) * 0.4f : 0f);
                }
                _rotate = Make("rotate", d, 0.7f);
            }
            // deny "uh-uh"
            {
                var d = Buf(0.22f); float ph = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / SR;
                    float f = t < 0.1f ? 300f : 236f;
                    float lt = t < 0.1f ? t : t - 0.12f;
                    SweepPhase(ref ph, f);
                    float env = (t > 0.085f && t < 0.12f) ? 0f : Mathf.Sin(Mathf.PI * Mathf.Clamp01(lt / 0.085f));
                    d[i] = (Mathf.Sin(ph) + 0.25f * Mathf.Sin(ph * 3f)) * env;
                }
                _deny = Make("deny", d, 0.6f);
            }
            // tidy: poof + three-note chime
            {
                var d = Buf(0.6f); var bp = new Biquad(); bp.BandPass(1300f, 0.9f, SR);
                float[] notes = { 1047f, 1319f, 1568f };
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / SR;
                    float v = bp.Run(Noise()) * Env(t, 0.004f, 0.06f) * 0.8f;
                    for (int k = 0; k < 3; k++)
                    {
                        float lt = t - k * 0.06f;
                        if (lt < 0) continue;
                        float w = 2f * Mathf.PI * notes[k] * lt;
                        v += (Mathf.Sin(w) + 0.3f * Mathf.Sin(w * 2.76f)) * Env(lt, 0.003f, 0.16f) * 0.45f;
                    }
                    d[i] = v;
                }
                _tidy = Make("tidy", d, 0.75f);
            }
            // unfold: rising whoosh then soft thump
            {
                var d = Buf(0.6f); var bp = new Biquad(); float ph = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / SR;
                    bp.BandPass(Mathf.Lerp(300f, 1400f, Mathf.Clamp01(t / 0.38f)), 1.2f, SR);
                    float whoosh = bp.Run(Noise()) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.4f)) * 1.4f;
                    float lt = t - 0.38f;
                    float thump = 0f;
                    if (lt > 0) { SweepPhase(ref ph, 120f * Mathf.Pow(0.58f, Mathf.Clamp01(lt / 0.12f))); thump = Mathf.Sin(ph) * Env(lt, 0.003f, 0.06f); }
                    d[i] = whoosh + thump;
                }
                _unfold = Make("unfold", d, 0.8f);
            }
            // wish satisfied: bell ding
            {
                var d = Buf(0.8f);
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / SR;
                    float w = 2f * Mathf.PI * 1568f * t;
                    d[i] = (Mathf.Sin(w) + 0.35f * Mathf.Sin(w * 2.5f) + 0.15f * Mathf.Sin(w * 3.1f)) * Env(t, 0.002f, 0.22f)
                           + Mathf.Sin(2f * Mathf.PI * 784f * t) * Env(t, 0.01f, 0.3f) * 0.4f;
                }
                _wish = Make("wish", d, 0.7f);
            }
            // milestone sting: kalimba arpeggio C E G C' + warm chord
            {
                var d = Buf(1.8f);
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / SR;
                    float v = 0f;
                    for (int k = 0; k < notes.Length; k++)
                    {
                        float lt = t - k * 0.11f;
                        if (lt < 0) continue;
                        float w = 2f * Mathf.PI * notes[k] * lt;
                        v += (Mathf.Sin(w) + 0.2f * Mathf.Sin(w * 2f) + 0.08f * Mathf.Sin(w * 5.4f) * Mathf.Exp(-lt * 30f)) * Env(lt, 0.003f, 0.45f) * 0.5f;
                    }
                    float pad = 0f;
                    if (t > 0.3f)
                    {
                        float pt = t - 0.3f;
                        float env = Mathf.Min(1f, pt / 0.25f) * Mathf.Exp(-pt / 0.7f);
                        pad = (Mathf.Sin(2f * Mathf.PI * 261.63f * t) + Mathf.Sin(2f * Mathf.PI * 329.63f * t) + Mathf.Sin(2f * Mathf.PI * 392f * t)) * env * 0.18f;
                    }
                    d[i] = v + pad;
                }
                _win = Make("win", d, 0.8f);
            }
            // ui click: 20 ms filtered noise
            {
                var d = Buf(0.03f); var bp = new Biquad(); bp.BandPass(3000f, 1.2f, SR);
                for (int i = 0; i < d.Length; i++) { float t = (float)i / SR; d[i] = bp.Run(Noise()) * Env(t, 0.001f, 0.006f) + Mathf.Sin(2f * Mathf.PI * 2000f * t) * Env(t, 0.001f, 0.004f) * 0.3f; }
                _click = Make("click", d, 0.6f);
            }
            // pop (cat appears)
            {
                var d = Buf(0.08f); float ph = 0f;
                for (int i = 0; i < d.Length; i++) { float t = (float)i / SR; SweepPhase(ref ph, Mathf.Lerp(320f, 760f, t / 0.06f)); d[i] = Mathf.Sin(ph) * Env(t, 0.002f, 0.025f); }
                _pop = Make("pop", d, 0.7f);
            }
            // hint sparkle: quick pentatonic run
            {
                var d = Buf(0.9f); float[] n = { 1175f, 1319f, 1568f, 1760f, 2093f };
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / SR; float v = 0f;
                    for (int k = 0; k < n.Length; k++) { float lt = t - k * 0.07f; if (lt < 0) continue; v += Mathf.Sin(2f * Mathf.PI * n[k] * lt) * Env(lt, 0.002f, 0.18f) * 0.35f; }
                    d[i] = v;
                }
                _hint = Make("hint", d, 0.6f);
            }
            // whoosh (UI transitions)
            {
                var d = Buf(0.3f); var bp = new Biquad();
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / SR;
                    bp.BandPass(Mathf.Lerp(600f, 1800f, t / 0.3f), 0.8f, SR);
                    d[i] = bp.Run(Noise()) * Mathf.Sin(Mathf.PI * t / 0.3f);
                }
                _whoosh = Make("whoosh", d, 0.5f);
            }
            // purr: low noise pulsed at ~24 Hz, two breaths
            {
                var d = Buf(1.7f); var lp = new Biquad(); lp.LowPass(260f, 0.8f, SR);
                float brown = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / SR;
                    brown = Mathf.Clamp(brown + Noise() * 0.08f, -1f, 1f) * 0.995f;
                    float pulse = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 24f * t), 3f);
                    float breath = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Repeat(t / 0.85f, 1f)), 2f) * (Mathf.Repeat(t / 0.85f, 2f) < 1f ? 1f : 0.75f);
                    d[i] = (lp.Run(brown) * 2.2f + Mathf.Sin(2f * Mathf.PI * 48f * t) * 0.25f) * pulse * breath;
                }
                _purr = Make("purr", d, 0.8f);
            }
            // mews: additive saw source through moving formants
            _mews = new AudioClip[3];
            for (int m = 0; m < 3; m++)
            {
                float len = m == 2 ? 0.22f : 0.4f;
                float pitch = 1f + (m - 1) * 0.12f;
                var d = Buf(len);
                var f1 = new Biquad(); var f2 = new Biquad();
                float ph = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / SR, u = t / len;
                    float f0;
                    if (m == 2) f0 = Mathf.Lerp(480f, 800f, u) * pitch;                       // "mrrp" chirp
                    else f0 = (u < 0.35f ? Mathf.Lerp(520f, 770f, u / 0.35f) : Mathf.Lerp(770f, 540f, (u - 0.35f) / 0.65f)) * pitch;
                    f0 *= 1f + 0.015f * Mathf.Sin(2f * Mathf.PI * 6f * t);
                    SweepPhase(ref ph, f0);
                    float src = 0f;
                    for (int h = 1; h <= 9; h++) src += Mathf.Sin(ph * h) / h;
                    float a1 = u < 0.4f ? Mathf.Lerp(700f, 1150f, u / 0.4f) : Mathf.Lerp(1150f, 800f, (u - 0.4f) / 0.6f);
                    float a2 = u < 0.4f ? Mathf.Lerp(1800f, 2500f, u / 0.4f) : Mathf.Lerp(2500f, 1700f, (u - 0.4f) / 0.6f);
                    f1.BandPass(a1, 5f, SR); f2.BandPass(a2, 6f, SR);
                    float v = f1.Run(src) + 0.6f * f2.Run(src);
                    float env = Mathf.Min(1f, t / 0.03f) * Mathf.Min(1f, (len - t) / 0.08f);
                    if (m == 2) env *= 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 32f * t);
                    d[i] = v * env;
                }
                _mews[m] = Make("mew" + m, d, 0.7f);
            }
        }

        // ------------------------------------------------------------------ music (threaded)
        IEnumerator BuildMusic()
        {
            float[] data = null;
            var th = new Thread(() => { data = SynthMusic(); }) { IsBackground = true };
            th.Start();
            while (th.IsAlive) yield return null;
            if (data == null) yield break;
            _musicClip = AudioClip.Create("PawtchworkLoop", data.Length, 1, MusicSR, false);
            _musicClip.SetData(data, 0);
            _music.clip = _musicClip;
            _music.Play();
        }

        static float Midi(int n) => 440f * Mathf.Pow(2f, (n - 69) / 12f);

        static float[] SynthMusic()
        {
            var rnd = new System.Random(7);
            const float bpm = 82f;
            float beat = 60f / bpm;
            int bars = 16;
            float loopLen = bars * 4 * beat;
            float tail = 3f;
            int n = (int)(loopLen * MusicSR), nt = (int)((loopLen + tail) * MusicSR);
            var buf = new float[nt];
            // F major: Fmaj7, Dm7, Bbmaj7, Csus4/C
            int[][] chords =
            {
                new[] { 53, 57, 60, 64 }, new[] { 50, 53, 57, 60 }, new[] { 46, 50, 53, 57 }, new[] { 48, 53, 55, 60 },
                new[] { 53, 57, 60, 64 }, new[] { 50, 53, 57, 60 }, new[] { 46, 50, 53, 57 }, new[] { 48, 52, 55, 58 },
            };
            int[] penta = { 65, 67, 69, 72, 74, 77, 79, 81 };

            // pad + bass
            for (int bar = 0; bar < bars; bar++)
            {
                var ch = chords[bar % chords.Length];
                float t0 = bar * 4 * beat;
                int s0 = (int)(t0 * MusicSR), s1 = (int)((t0 + 4 * beat + 0.8f) * MusicSR);
                for (int s = s0; s < s1 && s < nt; s++)
                {
                    float lt = (s - s0) / (float)MusicSR;
                    float env = Mathf.Min(1f, lt / 0.8f) * Mathf.Clamp01((4 * beat + 0.8f - lt) / 0.8f);
                    float v = 0f;
                    for (int k = 0; k < ch.Length; k++)
                    {
                        float f = Midi(ch[k]);
                        v += Mathf.Sin(2f * Mathf.PI * f * lt) + Mathf.Sin(2f * Mathf.PI * f * 1.003f * lt + 1.3f);
                    }
                    buf[s] += v * env * 0.022f;
                }
                // bass on beats 1 and 3
                for (int b = 0; b < 4; b += 2)
                {
                    float f = Midi(ch[0] - 12);
                    int bs = (int)((t0 + b * beat) * MusicSR);
                    int be = Mathf.Min(nt, bs + (int)(1.6f * MusicSR));
                    for (int s = bs; s < be; s++)
                    {
                        float lt = (s - bs) / (float)MusicSR;
                        buf[s] += (Mathf.Sin(2f * Mathf.PI * f * lt) + 0.25f * Mathf.Sin(4f * Mathf.PI * f * lt)) * Env(lt, 0.02f, 0.5f) * 0.16f;
                    }
                }
            }
            // kalimba melody: a 2-bar motif with variations
            var motif = new int[16];
            for (int i = 0; i < 16; i++) motif[i] = rnd.NextDouble() < 0.55 ? rnd.Next(penta.Length) : -1;
            motif[0] = 2;
            for (int bar = 0; bar < bars; bar++)
            {
                if (bar % 8 == 7) continue; // breathing room
                for (int step = 0; step < 8; step++)
                {
                    int idx = motif[(bar % 2) * 8 + step];
                    if (bar >= 4 && rnd.NextDouble() < 0.25) idx = rnd.NextDouble() < 0.5 ? -1 : rnd.Next(penta.Length);
                    if (idx < 0) continue;
                    float f = Midi(penta[idx]);
                    float t0 = (bar * 4 + step * 0.5f) * beat + (float)(rnd.NextDouble() * 0.012);
                    int s0 = (int)(t0 * MusicSR), s1 = Mathf.Min(nt, s0 + (int)(1.4f * MusicSR));
                    float vel = 0.75f + (float)rnd.NextDouble() * 0.25f;
                    for (int s = s0; s < s1; s++)
                    {
                        float lt = (s - s0) / (float)MusicSR;
                        float w = 2f * Mathf.PI * f * lt;
                        float v = Mathf.Sin(w) + 0.22f * Mathf.Sin(2f * w) + 0.1f * Mathf.Sin(5.4f * w) * Mathf.Exp(-lt * 25f);
                        buf[s] += v * Env(lt, 0.004f, 0.42f) * 0.085f * vel;
                    }
                }
            }
            // dreamy echo
            int delay = (int)(beat * 0.75f * MusicSR);
            for (int s = delay; s < nt; s++) buf[s] += buf[s - delay] * 0.28f;
            // soft lo-fi warmth: gentle low-pass + tape hiss
            var lp = new Biquad(); lp.LowPass(5200f, 0.6f, MusicSR);
            for (int s = 0; s < nt; s++) buf[s] = lp.Run(buf[s]) + (float)(rnd.NextDouble() * 2 - 1) * 0.003f;
            // wrap the tail into the head for a seamless loop
            var outBuf = new float[n];
            for (int s = 0; s < n; s++) outBuf[s] = buf[s];
            for (int s = n; s < nt; s++) outBuf[s - n] += buf[s];
            Normalize(outBuf, 0.7f);
            return outBuf;
        }

        // ------------------------------------------------------------------ ambience
        IEnumerator BuildAmbience(int chapter)
        {
            if (_amb[chapter] == null)
            {
                float[] data = null;
                var th = new Thread(() => { data = SynthAmbience(chapter); }) { IsBackground = true };
                th.Start();
                while (th.IsAlive) yield return null;
                if (data == null) yield break;
                var c = AudioClip.Create("Ambience" + chapter, data.Length, 1, MusicSR, false);
                c.SetData(data, 0);
                _amb[chapter] = c;
            }
            if (_ambChapter != chapter) yield break;
            _ambience.clip = _amb[chapter];
            _ambience.volume = 0f;
            _ambience.Play();
        }

        static float[] SynthAmbience(int chapter)
        {
            var rnd = new System.Random(100 + chapter);
            float len = 8f;
            int n = (int)(len * MusicSR), xf = (int)(0.5f * MusicSR);
            var buf = new float[n + xf];
            float brown = 0f;
            var lp = new Biquad(); lp.LowPass(chapter == 3 ? 300f : 420f, 0.7f, MusicSR);
            var bp = new Biquad(); bp.BandPass(2600f, 0.6f, MusicSR);
            var hp = new Biquad(); hp.HighPass(1800f, 0.7f, MusicSR);
            float drip = 0f, dripF = 3000f, crackle = 0f;
            for (int s = 0; s < buf.Length; s++)
            {
                float w = (float)(rnd.NextDouble() * 2 - 1);
                brown = Mathf.Clamp(brown + w * 0.04f, -1f, 1f) * 0.998f;
                float v = lp.Run(brown) * 0.5f; // room tone
                if (chapter == 2)
                {
                    v += bp.Run(w) * 0.22f + lp.Run(w) * 0.05f;
                    if (rnd.NextDouble() < 0.0006) { drip = 0.5f + (float)rnd.NextDouble() * 0.4f; dripF = 2200f + (float)rnd.NextDouble() * 2400f; }
                    v += Mathf.Sin(2f * Mathf.PI * dripF * s / MusicSR) * drip * 0.12f;
                    drip *= 0.993f;
                }
                else if (chapter == 3)
                {
                    if (rnd.NextDouble() < 0.0012) crackle = 0.4f + (float)rnd.NextDouble() * 0.6f;
                    v += hp.Run(w) * crackle * 0.5f;
                    crackle *= 0.96f;
                    v += lp.Run(brown) * 0.3f;
                }
                buf[s] = v;
            }
            var outBuf = new float[n];
            for (int s = 0; s < n; s++) outBuf[s] = buf[s];
            for (int s = 0; s < xf; s++)
            {
                float g = (float)s / xf;
                outBuf[s] = buf[n + s] * (1f - g) + buf[s] * g;
            }
            Normalize(outBuf, chapter == 1 ? 0.25f : 0.5f);
            return outBuf;
        }
    }
}
