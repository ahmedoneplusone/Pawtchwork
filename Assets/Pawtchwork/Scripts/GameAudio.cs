using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace Pawtchwork
{
    // The soundscape.
    //  * Music: original a-cappella tracks (voices only, no instruments) in Resources/Audio/Music (menu, morning,
    //    afternoon, night, clear) streamed and crossfaded by screen and time of day, plus a sung clear jingle.
    //  * Cats: real recordings in Resources/Audio/Cat, pitched to each cat's voice and panned to where it lies. They
    //    snore while they nap, purr when picked up, settled or made happy, often say "mrr?" when scooped up, trill
    //    when tucked in or when a wish comes true, and now and then mew or trill to themselves while you play.
    //  * Board and UI sounds: bubbles, plush thumps and sparkles in Resources/Audio/Sfx. No singing anywhere: the
    //    paw-stars of a win are a cat's mew, a step higher for each star; a hint is a curious "mrr?" and starting a
    //    level a happy trill.
    //  * Ambience per setting (birds, garden breeze, waves, crickets, fire, a water basin, an owl) is synthesized.
    // Volumes run through one static gain layer (Music / Sfx) instead of an AudioMixer.
    // The mix (measured with DevTools/audio): the music and the place are a quiet bed, a tap or a cushion sits just
    // over it, a cat's voice over that, and only a win is louder. Recordings of one kind are evened out (AudioTrim),
    // one cat speaks at a time, a sound that joins others already playing is softer, and the bed dips under a voice
    // or a purr.
    public sealed class GameAudio : MonoBehaviour
    {
        public static GameAudio I;
        const int AmbSR = 32000;
        const float MusicLevel = 0.22f;     // a bed under the sounds: the tunes are just soft meows and hums
        const float AmbLevel = 0.17f;
        float _ambLevel = AmbLevel;

        AudioSource _musicA, _musicB, _jingle, _ambience, _holdPurr, _happyPurr;
        AudioSource[] _pool;
        int _next;
        string _trackA, _trackB;
        float _fadeA, _fadeB, _targetA, _targetB, _fadeSpeed = 0.5f;
        float _duck = 1f, _duckTarget = 1f;
        // when a cat speaks up (a mew, a "nuh-uh", a trill, a grumble at a refused square) the music dips under it
        float _voiceAt = -10f, _voiceDuck = 1f;
        void Spoke() { _lastVocal = _voiceAt = Time.unscaledTime; }
        bool _aIsMain = true;
        Coroutine _winCo;

        string _ambKey;
        readonly Dictionary<string, AudioClip> _ambCache = new Dictionary<string, AudioClip>();
        readonly List<string> _ambOrder = new List<string>();

        Bank _snore, _purr, _pick, _plush, _pop, _land, _thump, _rotate, _whoosh, _deny, _tidy, _sparkle, _unfold, _click, _toggleOn, _toggleOff, _mew, _nope, _trill;
        // the fabric UI's own little sounds (Tools/UiSounds): kalimba taps on a soft cushion press, swishes, chimes
        Bank _uiTap, _uiBack, _uiGo, _uiOpen, _uiClose, _uiBlip, _uiStamp, _uiBonk;
        AudioClip _clearJingle;

        float _holdTarget, _happyTarget, _happyUntil;
        float _snoreTimer = 2.5f, _lastVocal, _chatterTimer = 5f;
        AudioClip _starMew;

        // the sliders' values, squared so the middle of a slider sounds like half as loud
        public static float MusicGain { get { float v = SaveData.MusicVol; return v * v; } }
        public static float SfxGain { get { float v = SaveData.SfxVol; return v * v; } }

        // a shuffle bag: random, but never the same clip twice in a row
        sealed class Bank
        {
            readonly AudioClip[] _clips;
            readonly List<int> _bag = new List<int>();
            int _last = -1;
            public Bank(AudioClip[] clips) { _clips = clips ?? new AudioClip[0]; }
            public bool Empty => _clips.Length == 0;
            public AudioClip Next()
            {
                if (_clips.Length == 0) return null;
                if (_clips.Length == 1) return _clips[0];
                if (_bag.Count == 0)
                {
                    for (int i = 0; i < _clips.Length; i++) _bag.Add(i);
                    for (int i = _bag.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (_bag[i], _bag[j]) = (_bag[j], _bag[i]); }
                    if (_bag[_bag.Count - 1] == _last) { int j = Random.Range(0, _bag.Count - 1); (_bag[j], _bag[_bag.Count - 1]) = (_bag[_bag.Count - 1], _bag[j]); }
                }
                int k = _bag[_bag.Count - 1];
                _bag.RemoveAt(_bag.Count - 1);
                _last = k;
                return _clips[k];
            }
            public AudioClip Pick(int index) => _clips.Length == 0 ? null : _clips[Mathf.Abs(index) % _clips.Length];

            // The handful of recordings one cat uses. Which ones comes from the cat's own id, so Mochi always
            // sounds like Mochi while the cast between them still uses every recording in the folder: that is what
            // stops a bank of twenty sounding like the same two or three cats over and over.
            readonly Dictionary<int, List<int>> _bags = new Dictionary<int, List<int>>();

            public AudioClip NextFor(int id, int take = 5)
            {
                if (_clips.Length == 0) return null;
                if (id < 0 || _clips.Length <= take) return Next();
                if (!_bags.TryGetValue(id, out var bag)) { bag = new List<int>(); _bags[id] = bag; }
                if (bag.Count == 0)
                {
                    // step round the folder from this cat's own starting point: the same clips for it every time
                    int step = 1 + (id * 7 + 3) % Mathf.Max(1, _clips.Length - 1);
                    int at = (id * 31 + 17) % _clips.Length;
                    for (int i = 0; i < _clips.Length && bag.Count < take; i++)
                    {
                        if (!bag.Contains(at)) bag.Add(at);
                        at = (at + step) % _clips.Length;
                    }
                    for (int i = bag.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (bag[i], bag[j]) = (bag[j], bag[i]); }
                }
                int k = bag[bag.Count - 1];
                bag.RemoveAt(bag.Count - 1);
                return _clips[k];
            }
        }

        void Awake()
        {
            I = this;
            _musicA = NewSource(true);
            _musicB = NewSource(true);
            _jingle = NewSource(false);
            _ambience = NewSource(true);
            _holdPurr = NewSource(true);
            _happyPurr = NewSource(true);
            _pool = new AudioSource[16];
            for (int i = 0; i < _pool.Length; i++) _pool[i] = NewSource(false);
            LoadBanks();
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = loop ? 0f : 1f;
            return s;
        }

        static Bank Load(string folder, string prefix)
        {
            var all = Resources.LoadAll<AudioClip>("Audio/" + folder);
            var list = new List<AudioClip>();
            foreach (var c in all) if (c != null && c.name.StartsWith(prefix)) list.Add(c);
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return new Bank(list.ToArray());
        }

        void LoadBanks()
        {
            _snore = Load("Cat", "snore_"); _purr = Load("Cat", "purr_");
            _mew = Load("Cat", "mew_"); _nope = Load("Cat", "nope_"); _trill = Load("Cat", "trill_");
            _pick = Load("Sfx", "pick_"); _plush = Load("Sfx", "plush_"); _pop = Load("Sfx", "pop_"); _land = Load("Sfx", "land_");
            _thump = Load("Sfx", "thump_"); _rotate = Load("Sfx", "rotate_"); _whoosh = Load("Sfx", "whoosh_"); _deny = Load("Sfx", "deny_");
            _tidy = Load("Sfx", "tidy_"); _sparkle = Load("Sfx", "sparkle_"); _unfold = Load("Sfx", "unfold_");
            _click = Load("Sfx", "click_");
            _uiTap = Load("Sfx", "ui_tap_"); _uiBack = Load("Sfx", "ui_back_"); _uiGo = Load("Sfx", "ui_go_");
            _uiOpen = Load("Sfx", "ui_open_"); _uiClose = Load("Sfx", "ui_close_"); _uiBlip = Load("Sfx", "ui_blip_");
            _uiStamp = Load("Sfx", "ui_stamp_"); _uiBonk = Load("Sfx", "ui_bonk_");
            _toggleOn = Load("Sfx", "toggle_on"); _toggleOff = Load("Sfx", "toggle_off");
            _clearJingle = Resources.Load<AudioClip>("Audio/Jingle/clear_01");
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _duck = Mathf.MoveTowards(_duck, _duckTarget, dt * 1.5f);
            _fadeA = Mathf.MoveTowards(_fadeA, _targetA, dt * _fadeSpeed);
            _fadeB = Mathf.MoveTowards(_fadeB, _targetB, dt * _fadeSpeed);
            float vTarget = Time.unscaledTime - _voiceAt < 1.1f ? 0.5f : _holdTarget > 0.5f || _happyTarget > 0f ? 0.6f : 1f;
            _voiceDuck = Mathf.MoveTowards(_voiceDuck, vTarget, dt * (vTarget < _voiceDuck ? 6f : 0.9f));
            float mg = MusicLevel * _duck * _voiceDuck * MusicGain;
            _musicA.volume = _fadeA * mg;
            _musicB.volume = _fadeB * mg;
            if (_musicA.isPlaying && _fadeA <= 0f && _targetA <= 0f) _musicA.Stop();
            if (_musicB.isPlaying && _fadeB <= 0f && _targetB <= 0f) _musicB.Stop();
            _ambience.volume = Mathf.MoveTowards(_ambience.volume, _ambLevel * MusicGain * Mathf.Lerp(0.6f, 1f, _duck) * Mathf.Lerp(0.5f, 1f, _voiceDuck), dt * 0.6f);

            // held cat: a soft purr that swells in while you carry it
            _holdPurr.volume = Mathf.MoveTowards(_holdPurr.volume, _holdTarget * SfxGain, dt * (_holdTarget > 0.5f ? 2f : _holdTarget > 0f ? 0.4f : 1.4f));
            if (_holdPurr.isPlaying && _holdPurr.volume <= 0.001f && _holdTarget <= 0f) _holdPurr.Stop();

            // happy purr after wishes come true, fades out on its own
            if (_happyTarget > 0f && Time.unscaledTime > _happyUntil) _happyTarget = 0f;
            _happyPurr.volume = Mathf.MoveTowards(_happyPurr.volume, _happyTarget * SfxGain, dt * (_happyTarget > 0f ? 1.6f : 0.4f));
            if (_happyPurr.isPlaying && _happyPurr.volume <= 0.001f && _happyTarget <= 0f) _happyPurr.Stop();

            // napping cats snore softly, one at a time
            var gc = GameController.I;
            if (gc == null || (gc.HeldCat == null && gc.PetCat == null)) _holdTarget = 0f;      // carried or petted
            if (gc != null && gc.Cats.Count > 0 && (gc.Current == GameController.State.Playing || gc.Current == GameController.State.Title || gc.Current == GameController.State.Won))
            {
                _snoreTimer -= dt;
                if (_snoreTimer <= 0f)
                {
                    bool calm = gc.Current != GameController.State.Playing;
                    _snoreTimer = calm ? Random.Range(4f, 7f) : Random.Range(9f, 15f);
                    var cv = gc.Cats[Random.Range(0, gc.Cats.Count)];
                    if (cv != null && !cv.Held && Time.unscaledTime - _lastVocal > 1.6f) Snore(cv, calm ? 0.24f : 0.2f);
                }
            }

            // awake cats speak up now and then while you play: a soft mew or a chirpy trill from one of them
            if (gc != null && gc.Cats.Count > 0 && gc.Current == GameController.State.Playing)
            {
                _chatterTimer -= dt;
                if (_chatterTimer <= 0f)
                {
                    _chatterTimer = Random.Range(12f, 20f);
                    var cv = gc.Cats[Random.Range(0, gc.Cats.Count)];
                    if (cv != null && !cv.Held && Time.unscaledTime - _lastVocal > 2.5f) Chatter(cv);
                }
            }
        }

        // one cat says something to nobody in particular: a little mew or a trill, quietly, from where it lies
        void Chatter(CatView cv)
        {
            bool trill = !_trill.Empty && Random.value < 0.45f;
            var bank = trill ? _trill : _mew;
            if (bank.Empty) return;
            _lastVocal = Time.unscaledTime;
            Play(bank.NextFor(cv.VoiceId), trill ? 0.2f : 0.2f, 0f, Cute(cv.Voice) * Random.Range(0.97f, 1.05f), 0f, PanOf(cv));
        }

        // ------------------------------------------------------------------ playback helpers
        // a sound that joins others already playing is softer, so a busy moment is not a louder one
        float Crowd()
        {
            int n = _holdPurr.isPlaying || _happyPurr.isPlaying || _jingle.isPlaying ? 1 : 0;
            foreach (var p in _pool) if (p.isPlaying) n++;
            return n == 0 ? 1f : n == 1 ? 0.85f : n == 2 ? 0.7f : 0.55f;
        }

        // one cat at a time: false while another has only just opened its mouth
        bool MaySpeak(float gap = 0.45f)
        {
            if (Time.unscaledTime - _voiceAt < gap) return false;
            Spoke();
            return true;
        }

        AudioSource Play(AudioClip c, float vol = 1f, float pitchVar = 0.05f, float pitch = 1f, float delay = 0f, float pan = 0f)
        {
            if (c == null || SfxGain <= 0f) return null;
            var s = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            s.Stop();
            s.pitch = pitch * (1f + Random.Range(-pitchVar, pitchVar));
            s.volume = vol * AudioTrim.Of(c.name) * Crowd() * SfxGain;
            s.panStereo = pan;
            s.clip = c;
            s.time = 0f;
            if (delay > 0f) s.PlayDelayed(delay); else s.Play();
            return s;
        }

        // a slice of a longer recording, faded in and out (purr bursts, sleepy snorts)
        void PlaySlice(AudioClip c, float vol, float pitch, float duration, float pan, float delay = 0f)
        {
            if (c == null || SfxGain <= 0f) return;
            var s = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            s.Stop();
            s.clip = c;
            s.pitch = pitch;
            s.panStereo = pan;
            s.volume = 0f;
            float maxStart = Mathf.Max(0f, c.length - duration * pitch - 0.05f);
            s.time = Random.Range(0f, maxStart);
            StartCoroutine(SliceRoutine(s, vol * AudioTrim.Of(c.name) * Crowd() * SfxGain, duration, delay));
        }

        IEnumerator SliceRoutine(AudioSource s, float vol, float duration, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            s.Play();
            float t = 0f, fadeIn = Mathf.Min(0.12f, duration * 0.3f), fadeOut = Mathf.Min(0.35f, duration * 0.45f);
            while (t < duration && s.isPlaying)
            {
                t += Time.unscaledDeltaTime;
                float g = Mathf.Min(1f, t / fadeIn) * Mathf.Clamp01((duration - t) / fadeOut);
                s.volume = vol * g;
                yield return null;
            }
            s.Stop();
        }

        static float PanOf(CatView cv)
        {
            var cam = Camera.main;
            if (cv == null || cam == null) return 0f;
            Vector3 vp = cam.WorldToViewportPoint(cv.transform.position);
            return Mathf.Clamp((vp.x - 0.5f) * 1.2f, -0.6f, 0.6f);
        }

        static float SnorePitch(float voice) => Mathf.Lerp(1f, voice, 0.7f) * Random.Range(0.96f, 1.04f);

        // Every cat's mews stay high and cute, but far enough apart that you can tell one cat from another: a small
        // cat is a good bit squeakier than a big one. (It used to squeeze every cat into 1.00-1.16, which made them
        // all sound like the same cat whatever recording was playing.)
        static float Cute(float voice) => Mathf.Lerp(0.93f, 1.24f, Mathf.InverseLerp(0.78f, 1.28f, voice));

        void Snore(CatView cv, float vol)
        {
            if (_snore.Empty) return;
            _lastVocal = Time.unscaledTime;
            // every cat has a snore of its own: always the same recording, at its own pitch
            float pitch = SnorePitch(cv.Voice) * cv.Who.snore, pan = PanOf(cv);
            var clip = _snore.Pick(cv.Def.coat * 5 + 2);
            Play(clip, vol, 0f, pitch, 0f, pan);
            if (Random.value < 0.4f) Play(clip, vol * 0.8f, 0f, pitch * 0.97f, Random.Range(1.35f, 1.8f), pan);
            if (Random.value < 0.25f && GameController.I != null && GameController.I.Current != GameController.State.Playing)
                cv.SleepyZ();
        }

        // ------------------------------------------------------------------ cat voices
        // id: which cat is speaking (CatView.VoiceId). It keeps each cat to its own few recordings; -1 means
        // "any cat", for the menus.
        public void Pick() => Pick(1f);
        public void Pick(float voice, int id = -1)
        {
            Play(_pick.Next(), 0.24f, 0.06f, 1.02f);
            Play(_plush.Next(), 0.16f, 0.05f, 1.15f);
            // often the cat says "mrr?" as it is scooped up
            if (!_mew.Empty && Random.value < 0.4f && Time.unscaledTime - _lastVocal > 1.2f)
            {
                _lastVocal = Time.unscaledTime;
                Play(_mew.NextFor(id), 0.24f, 0f, Cute(voice) * Random.Range(1f, 1.08f), 0.05f);
            }
        }

        public void Drop() => Drop(1f);
        public void Drop(float voice, int id = -1)
        {
            Play(_plush.Next(), 0.42f, 0.06f);
            Play(_land.Next(), 0.22f, 0.08f, 1.1f);
            Play(_pop.Next(), 0.1f, 0.1f, 1.3f);
            // tucked in: a contented trill, or a short purr
            float r = Random.value;
            if (r < 0.28f && !_trill.Empty && Time.unscaledTime - _lastVocal > 1.2f)
            {
                _lastVocal = Time.unscaledTime;
                Play(_trill.NextFor(id, 4), 0.24f, 0f, Cute(voice) * Random.Range(0.98f, 1.05f), 0.12f);
            }
            else if (r < 0.6f) PurrBurst(voice, id, 1.2f, 0.3f, 0.1f);
        }

        // every cat has a purr of its own: always the same recording, a touch deeper or lighter (its voice tells cats
        // apart, see CatView.Voice), so you know who is purring
        // (recordings 4 and 8 are almost only bass, which a phone's speaker can't play: no cat has those)
        static readonly int[] PurrClips = { 0, 1, 2, 4, 5, 6, 8 };
        AudioClip PurrOf(int id) => _purr.Pick(PurrClips[Mathf.Abs(id) % PurrClips.Length]);
        static float PurrPitch(float voice) => Mathf.Clamp(1f + (voice - 1f) * 1.3f, 0.82f, 1.2f);

        // a short contented purr (a placed cat being turned, a cat settling in)
        public void PurrBurst(float voice, int id, float duration = 0.8f, float vol = 0.3f, float delay = 0f)
        {
            if (_purr.Empty) return;
            _lastVocal = Time.unscaledTime;
            PlaySlice(PurrOf(id), vol, PurrPitch(voice), duration, 0f, delay);
        }

        public void Deny() => Play(_deny.Next(), 0.26f, 0.03f);
        // refused: the bump, and often a little complaining mew from the cat
        public void Deny(float voice, int id = -1)
        {
            Play(_deny.Next(), 0.26f, 0.03f);
            if (Random.value < 0.6f) Nope(voice, id);
        }

        // a short mew from a cat being waggled about: one of this cat's own recordings, at its own pitch give or take
        public void Mew(float voice, int id = -1)
        {
            if (_mew.Empty || !MaySpeak()) return;
            Play(_mew.NextFor(id), 0.33f, 0f, Cute(voice) * Random.Range(0.97f, 1.06f));
        }

        // "nuh-uh": a little complaining mew that falls at the end
        public void Nope(float voice, int id = -1)
        {
            if (_nope.Empty || !MaySpeak()) return;
            Play(_nope.NextFor(id, 4), 0.3f, 0f, Cute(voice) * Random.Range(0.98f, 1.04f), 0.05f);
        }

        // a happy trill from a cat that sees the friend it is waiting for
        public void Trill(float voice, int id = -1)
        {
            if (_trill.Empty || !MaySpeak()) return;
            Play(_trill.NextFor(id, 4), 0.32f, 0f, Cute(voice) * Random.Range(0.98f, 1.06f));
        }

        // cats arriving on a new quilt: a sleepy purr from the gang
        public void Greet()
        {
            PurrBurst(Random.Range(0.92f, 1.1f), Random.Range(0, 7), 1.6f, 0.34f, 0.1f);
        }

        public void Purr(float voice, int id = 0)
        {
            var c = PurrOf(id);
            if (c == null || SfxGain <= 0f) return;
            if (!_happyPurr.isPlaying || _happyPurr.volume < 0.05f)
            {
                _happyPurr.clip = c;
                _happyPurr.pitch = PurrPitch(voice);
                _happyPurr.time = Random.Range(0f, c.length * 0.8f);
                _happyPurr.volume = 0f;
                _happyPurr.Play();
            }
            _happyTarget = 0.42f;
            _happyUntil = Time.unscaledTime + 2.6f;
            _lastVocal = Time.unscaledTime;
        }

        // the purr of a cat in the hand (carried: soft; petted: louder)
        public void HoldPurr(bool on, float voice = 1f, int id = 0, float vol = 0.24f)
        {
            if (on)
            {
                if (_purr.Empty) return;
                if (!_holdPurr.isPlaying)
                {
                    var c = PurrOf(id);
                    _holdPurr.clip = c;
                    _holdPurr.time = Random.Range(0f, c.length * 0.8f);
                    _holdPurr.volume = 0f;
                    _holdPurr.Play();
                }
                _holdPurr.pitch = PurrPitch(voice);
                _holdTarget = vol;
            }
            else _holdTarget = 0f;
        }

        // ------------------------------------------------------------------ board and UI sounds
        public void Rotate() { Play(_rotate.Next(), 0.18f, 0.06f); Play(_whoosh.Next(), 0.05f, 0.08f, 1.3f); }
        public void Tidy() { Play(_tidy.Next(), 0.24f, 0.03f); Play(_sparkle.Next(), 0.1f, 0.05f, 1f, 0.06f); }
        public void Unfold() { Play(_unfold.Next(), 0.42f, 0.03f); Play(_plush.Next(), 0.28f, 0.08f, 0.85f, 0.12f); }
        public void Wish() => Wish(1f);
        // a cat's wish comes true: a happy trill from that cat, and a sparkle (no singing)
        public void Wish(float voice)
        {
            if (!_trill.Empty && MaySpeak()) { Play(_trill.NextFor(Mathf.RoundToInt(voice * 1000f), 4), 0.3f, 0f, Cute(voice) * Random.Range(0.98f, 1.06f)); }
            Play(_sparkle.Next(), 0.1f, 0.05f, 1.2f, 0.12f);
        }
        // a button press: a little kalimba note on a soft cushion "pomf" (the notes share one happy chord)
        public void Click() { if (_uiTap.Empty) Play(_click.Next(), 0.26f, 0.05f); else Play(_uiTap.Next(), 0.32f, 0.02f); }
        // going back or closing: the pair of notes falls
        public void Back() { if (_uiBack.Empty) Click(); else Play(_uiBack.Next(), 0.32f, 0.02f); }
        // the big "go" buttons (Play, Next level, Resume): a bright rising little tune
        public void Go() { if (_uiGo.Empty) Click(); else Play(_uiGo.Next(), 0.26f, 0.01f); }
        // a panel opens with a swish and two rising notes; it closes with the notes falling
        public void Open() => Play(_uiOpen.Next(), 0.27f, 0.02f);
        public void Close() => Play(_uiClose.Next(), 0.25f, 0.02f);
        // the cat's speech bubble "talks" in tiny high blips as its words appear
        public void Blip() { if (Time.unscaledTime - _lastBlip < 0.05f) return; _lastBlip = Time.unscaledTime; Play(_uiBlip.Next(), 0.12f, 0.03f); }
        float _lastBlip;
        // something that cannot be tapped yet (a locked level): a soft wooden bonk
        public void Bonk() { if (_uiBonk.Empty) Deny(); else Play(_uiBonk.Next(), 0.4f, 0.03f); }
        // a level tile on the map: a kalimba note that climbs along the row, so tapping across the quilt plays a tune
        public void Note(int step)
        {
            if (_uiTap.Empty) { Click(); return; }
            int[] scale = { 0, 2, 4, 7, 9, 12, 14, 16 };
            Play(_uiTap.Pick(0), 0.32f, 0f, Mathf.Pow(2f, (scale[Mathf.Abs(step) % scale.Length] - 7) / 12f));
        }
        public void Pop() => Play(_pop.Next(), 0.2f, 0.12f, 1.05f);
        // a hint: a curious little "mrr?" from a cat, and a sparkle
        public void Hint()
        {
            if (!_mew.Empty && MaySpeak()) { Play(_mew.Next(), 0.28f, 0f, Random.Range(1.08f, 1.16f)); }
            Play(_sparkle.Next(), 0.1f, 0.05f, 1f, 0.15f);
        }
        public void Whoosh() => Play(_whoosh.Next(), 0.13f, 0.06f);
        public void Toggle(bool on) => Play(on ? _toggleOn.Next() : _toggleOff.Next(), 0.28f, 0f);
        // a level starts (from the title or the daily quilt): a happy trill from a cat, and a sparkle
        public void StartGame()
        {
            if (!_trill.Empty) Play(_trill.Next(), 0.3f, 0f, Random.Range(1f, 1.08f));
            Play(_sparkle.Next(), 0.1f, 0.04f, 1.1f, 0.2f);
        }
        // a paw-star pops onto the result card: the same little mew each time, a step higher for every star, and a
        // sparkle (no singing)
        public void Star(int index)
        {
            if (index == 0 || _starMew == null) _starMew = _trill.Empty ? _mew.Next() : _trill.Next();
            if (_starMew != null) Play(_starMew, 0.28f, 0f, 1f + 0.12f * index, 0.04f);
            // the paw is stamped onto the card: a cushion thump with a ringing chime, higher for every paw
            if (!_uiStamp.Empty) Play(_uiStamp.Pick(index), 0.34f, 0f);
            else Play(_pop.Next(), 0.18f, 0.04f, 1.15f + 0.12f * index);
            Play(_sparkle.Next(), 0.09f, 0.06f, 1f + index * 0.1f, 0.05f);
        }

        public void Win() => Win(1);
        public void Win(int chapter)
        {
            if (_winCo != null) StopCoroutine(_winCo);
            _winCo = StartCoroutine(WinRoutine());
            Play(_sparkle.Next(), 0.12f, 0.05f, 1.1f, 0.1f);
            Purr(1f);
            _happyTarget = 0.35f;
            _happyUntil = Time.unscaledTime + 3.4f;
            _snoreTimer = 4.5f;
        }

        IEnumerator WinRoutine()
        {
            FadeOutMusic(3f);
            if (_clearJingle != null && SfxGain > 0f)
            {
                _jingle.clip = _clearJingle;
                _jingle.volume = 0.36f * Mathf.Max(SfxGain, MusicGain);
                _jingle.Play();
                yield return new WaitForSecondsRealtime(Mathf.Max(0.5f, _clearJingle.length - 0.6f));
            }
            else yield return new WaitForSecondsRealtime(1f);
            // after the meow fanfare: no song, just the place's own sounds until the next level
            _winCo = null;
        }

        public void Duck(bool on) { _duckTarget = on ? 0.45f : 1f; }

        // ------------------------------------------------------------------ music
        public void MenuMusic() => PlayTrack("menu", 0.5f);

        void FadeOutMusic(float speed)
        {
            _fadeSpeed = speed;
            _targetA = 0f; _targetB = 0f;
            _trackA = _aIsMain ? null : _trackA;
            _trackB = _aIsMain ? _trackB : null;
            if (_aIsMain) _trackA = null; else _trackB = null;
        }

        void PlayTrack(string name, float speed, float level = 1f)
        {
            if (_winCo != null && name != "clear") { StopCoroutine(_winCo); _winCo = null; _jingle.Stop(); }
            string current = _aIsMain ? _trackA : _trackB;
            _fadeSpeed = speed;
            if (current == name)
            {
                if (_aIsMain) _targetA = level; else _targetB = level;
                return;
            }
            var clip = Resources.Load<AudioClip>("Audio/Music/" + name);
            if (clip == null) return;
            // fade the current track out, bring the new one in on the other source
            _aIsMain = !_aIsMain;
            var src = _aIsMain ? _musicA : _musicB;
            src.Stop();
            src.clip = clip;
            src.time = 0f;
            src.volume = 0f;
            src.Play();
            if (_aIsMain) { _trackA = name; _fadeA = 0f; _targetA = level; _targetB = 0f; }
            else { _trackB = name; _fadeB = 0f; _targetB = level; _targetA = 0f; }
        }

        // A time of day may have a second tune ("morning_2", "night_2"). Which one plays is decided by the level, so a
        // level always has the same tune and neighbouring levels take turns.
        static string Variant(string name)
        {
            var gc = GameController.I;
            string id = gc != null && gc.Level != null ? gc.Level.id : "";
            int sum = 0;
            foreach (char c in id) sum += c;
            if (sum % 2 == 1 && Resources.Load<AudioClip>("Audio/Music/" + name + "_2") != null) return name + "_2";
            return name;
        }

        // ------------------------------------------------------------------ settings: music + ambience
        public void SetScene(Setting s, bool demo)
        {
            if (demo) MenuMusic();
            else PlayTrack(Variant(s.time == DayTime.Morning ? "morning" : (s.time == DayTime.Night ? "night" : "afternoon")), 0.45f);
            var spec = AmbSpec.For(s);
            // the beach is meant to be heard: waves and gulls sit higher
            _ambLevel = s.place == Place.Beach ? 0.28f : (s.Outdoor ? 0.2f : AmbLevel);
            if (spec.Key == _ambKey) return;
            _ambKey = spec.Key;
            StartCoroutine(BuildAmbience(spec));
        }

        struct AmbSpec
        {
            public int birds, fire; public bool crickets, waves, wind, water, owl, indoor, gulls, bees, chimes;
            public string Key => $"{birds}{fire}{(crickets ? 1 : 0)}{(waves ? 1 : 0)}{(wind ? 1 : 0)}{(water ? 1 : 0)}{(owl ? 1 : 0)}{(indoor ? 1 : 0)}{(gulls ? 1 : 0)}{(bees ? 1 : 0)}{(chimes ? 1 : 0)}";

            public static AmbSpec For(Setting s)
            {
                var a = new AmbSpec { indoor = !s.Outdoor };
                switch (s.place)
                {
                    case Place.Beach: a.waves = true; a.wind = true; a.gulls = s.time != DayTime.Night; break;
                    case Place.Picnic: a.birds = 2; a.wind = true; a.bees = s.time != DayTime.Night; break;
                    case Place.Campfire: a.fire = 2; a.crickets = true; a.owl = true; break;
                    case Place.Cabin: a.fire = 1; a.wind = true; break;
                    case Place.Cafe: a.indoor = true; break;
                    case Place.Balcony: a.wind = true; a.chimes = true; break;
                    case Place.Tatami: a.water = true; a.wind = true; a.chimes = true; break;
                }
                if (s.place != Place.Beach && s.place != Place.Campfire && s.place != Place.Cabin)
                {
                    if (s.time == DayTime.Night) { a.crickets = true; a.birds = 0; }
                    else if (a.birds == 0) a.birds = s.time == DayTime.Morning ? 1 : 0;
                    if (s.time == DayTime.Afternoon && a.indoor && !a.water) a.wind = true;
                }
                return a;
            }
        }

        IEnumerator BuildAmbience(AmbSpec spec)
        {
            string key = spec.Key;
            if (!_ambCache.TryGetValue(key, out var clip) || clip == null)
            {
                float[] data = null;
                var th = new Thread(() => { data = SynthAmbience(spec); }) { IsBackground = true };
                th.Start();
                while (th.IsAlive) yield return null;
                if (data == null) yield break;
                clip = AudioClip.Create("Ambience" + key, data.Length / 2, 2, AmbSR, false);
                clip.SetData(data, 0);
                _ambCache[key] = clip;
                _ambOrder.Add(key);
                while (_ambOrder.Count > 3)
                {
                    string old = _ambOrder[0];
                    _ambOrder.RemoveAt(0);
                    if (old != key && _ambCache.TryGetValue(old, out var oc) && oc != null && _ambience.clip != oc) Destroy(oc);
                    _ambCache.Remove(old);
                }
            }
            if (_ambKey != key) yield break;
            // quick dip, then swap
            while (_ambience.isPlaying && _ambience.volume > 0.02f)
            {
                _ambience.volume = Mathf.MoveTowards(_ambience.volume, 0f, Time.unscaledDeltaTime * 0.8f);
                yield return null;
            }
            _ambience.clip = clip;
            _ambience.volume = 0f;
            _ambience.Play();
        }

        // ------------------------------------------------------------------ synthesis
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

        static void Normalize(float[] d, float peak)
        {
            float m = 1e-6f;
            foreach (var v in d) m = Mathf.Max(m, Mathf.Abs(v));
            float g = peak / m;
            for (int i = 0; i < d.Length; i++) d[i] *= g;
        }

        const float TAU = Mathf.PI * 2f;

        static float[] SynthAmbience(AmbSpec spec)
        {
            var rnd = new System.Random(spec.Key.GetHashCode());
            float len = spec.waves ? 20f : 16f;
            int n = (int)(len * AmbSR), xf = (int)(1.2f * AmbSR);
            var L = new float[n + xf];
            var R = new float[n + xf];
            float N() => (float)(rnd.NextDouble() * 2 - 1);

            // room tone / open air
            float brownL = 0f, brownR = 0f;
            var roomL = new Biquad(); roomL.LowPass(spec.indoor ? 380f : 600f, 0.7f, AmbSR);
            var roomR = new Biquad(); roomR.LowPass(spec.indoor ? 380f : 600f, 0.7f, AmbSR);
            float tone = spec.indoor ? 0.25f : 0.18f;
            for (int s = 0; s < L.Length; s++)
            {
                brownL = Mathf.Clamp(brownL + N() * 0.04f, -1f, 1f) * 0.998f;
                brownR = Mathf.Clamp(brownR + N() * 0.04f, -1f, 1f) * 0.998f;
                L[s] = roomL.Run(brownL) * tone;
                R[s] = roomR.Run(brownR) * tone;
            }

            if (spec.wind)
            {
                // leaves and breeze: band-passed noise in slow, overlapping swells
                var bpL = new Biquad(); bpL.BandPass(2600f, 0.6f, AmbSR);
                var bpR = new Biquad(); bpR.BandPass(3100f, 0.6f, AmbSR);
                float ph1 = (float)rnd.NextDouble() * 6f, ph2 = (float)rnd.NextDouble() * 6f;
                float amp = spec.indoor ? 0.035f : 0.06f;
                for (int s = 0; s < L.Length; s++)
                {
                    float t = s / (float)AmbSR;
                    float env = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 0.45f + ph1) * Mathf.Sin(t * 0.21f + ph2), 2f);
                    L[s] += bpL.Run(N()) * env * amp;
                    R[s] += bpR.Run(N()) * env * amp;
                }
            }

            if (spec.waves)
            {
                float t = 0.3f;
                var lpL = new Biquad(); var lpR = new Biquad();
                var hpw = new Biquad(); hpw.HighPass(1100f, 0.7f, AmbSR);
                var lpw = new Biquad(); lpw.LowPass(5200f, 0.7f, AmbSR);
                while (t < len + 1.2f)
                {
                    float period = 5.5f + (float)rnd.NextDouble() * 2.5f;
                    float amp = 0.7f + (float)rnd.NextDouble() * 0.3f;
                    float pan = (float)(rnd.NextDouble() * 0.6 - 0.3);
                    int s0 = (int)(t * AmbSR), s1 = Mathf.Min(L.Length, s0 + (int)(period * 1.3f * AmbSR));
                    for (int s = s0; s < s1; s++)
                    {
                        float u = (s - s0) / (float)AmbSR / period;
                        float swell = u < 0.35f ? Mathf.SmoothStep(0f, 1f, u / 0.35f) : Mathf.Exp(-(u - 0.35f) * 3.2f);
                        float cutoff = 180f + 2200f * swell * swell;
                        lpL.LowPass(cutoff, 0.6f, AmbSR); lpR.LowPass(cutoff * 1.05f, 0.6f, AmbSR);
                        float w = N();
                        float body = lpL.Run(w) * swell;
                        float bodyR = lpR.Run(N()) * swell;
                        float washEnv = u < 0.32f ? 0f : (u < 0.4f ? (u - 0.32f) / 0.08f : Mathf.Exp(-(u - 0.4f) * 5f));
                        float wash = lpw.Run(hpw.Run(w)) * washEnv * 0.16f;
                        L[s] += (body + wash) * amp * (0.5f - pan) * 0.9f;
                        R[s] += (bodyR + wash) * amp * (0.5f + pan) * 0.9f;
                    }
                    t += period * (0.75f + (float)rnd.NextDouble() * 0.2f);
                }
            }

            if (spec.fire > 0)
            {
                var roar = new Biquad(); roar.LowPass(spec.fire == 2 ? 260f : 220f, 0.7f, AmbSR);
                var hp = new Biquad(); hp.BandPass(2800f, 0.9f, AmbSR);
                float crack = 0f, crackPan = 0f, crackDecay = 0.985f;
                double small = spec.fire == 2 ? 0.00028 : 0.0002, big = spec.fire == 2 ? 0.00002 : 0.000014;
                for (int s = 0; s < L.Length; s++)
                {
                    float w = N();
                    float flicker = 0.75f + 0.25f * Mathf.Sin(s * 0.0007f) * Mathf.Sin(s * 0.00023f + 1f);
                    float r0 = roar.Run(w) * 0.6f * flicker;
                    if (rnd.NextDouble() < small) { crack = 0.3f + (float)rnd.NextDouble() * 0.5f; crackPan = (float)(rnd.NextDouble() * 0.8 - 0.4); crackDecay = 0.975f + (float)rnd.NextDouble() * 0.015f; }
                    if (rnd.NextDouble() < big) { crack = 1.2f; crackPan = (float)(rnd.NextDouble() * 0.6 - 0.3); crackDecay = 0.992f; }
                    float c = hp.Run(w) * crack * 1.6f;
                    crack *= crackDecay;
                    L[s] += r0 + c * (0.5f - crackPan);
                    R[s] += r0 + c * (0.5f + crackPan);
                }
            }

            if (spec.gulls)
            {
                // seagulls calling as they glide over the beach: a few laughing "kyow" calls, some near, some far
                var bp = new Biquad();
                for (float t = 0.8f + (float)rnd.NextDouble() * 1.5f; t < len - 1.6f; t += 3.2f + (float)rnd.NextDouble() * 4.5f)
                {
                    int calls = 2 + rnd.Next(3);
                    float pan = (float)rnd.NextDouble(), near = 0.4f + (float)rnd.NextDouble() * 0.6f;
                    float f0 = 1150f + (float)rnd.NextDouble() * 550f;
                    bp.BandPass(2100f + (float)rnd.NextDouble() * 500f, 1.0f, AmbSR);
                    for (int c = 0; c < calls; c++)
                    {
                        float ct = t + c * (0.27f + (float)rnd.NextDouble() * 0.09f);
                        float cdur = c == 0 ? 0.38f : 0.25f + (float)rnd.NextDouble() * 0.06f;
                        int s0 = (int)(ct * AmbSR), s1 = Mathf.Min(L.Length, s0 + (int)(cdur * AmbSR));
                        float ph = 0f;
                        for (int s = s0; s < s1; s++)
                        {
                            float u = (s - s0) / (float)Mathf.Max(1, s1 - s0);
                            float f = f0 * (1f + 0.38f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.7f))) * (1f - 0.28f * u);
                            ph += TAU * f / AmbSR;
                            float rasp = 1f + 0.4f * Mathf.Sin(TAU * 75f * (s - s0) / AmbSR) + 0.15f * N();
                            float v = (Mathf.Sin(ph) + 0.6f * Mathf.Sin(2f * ph) + 0.4f * Mathf.Sin(3f * ph) + 0.22f * Mathf.Sin(4f * ph)) * rasp;
                            float env = Mathf.Min(1f, u * 16f) * Mathf.Pow(1f - u, 1.4f);
                            v = bp.Run(v) * env * 0.5f * near;
                            L[s] += v * (1f - pan); R[s] += v * pan;
                        }
                    }
                }
            }

            if (spec.bees)
            {
                // now and then a bee buzzes past the picnic blanket
                for (float t = 2f + (float)rnd.NextDouble() * 3f; t < len - 3f; t += 6f + (float)rnd.NextDouble() * 6f)
                {
                    float dur = 1.8f + (float)rnd.NextDouble() * 1.4f, f0 = 210f + (float)rnd.NextDouble() * 40f, ph = 0f;
                    bool lr = rnd.NextDouble() < 0.5;
                    int s0 = (int)(t * AmbSR), s1 = Mathf.Min(L.Length, s0 + (int)(dur * AmbSR));
                    var lp = new Biquad(); lp.LowPass(2400f, 0.7f, AmbSR);
                    for (int s = s0; s < s1; s++)
                    {
                        float u = (s - s0) / (float)Mathf.Max(1, s1 - s0), lt = (s - s0) / (float)AmbSR;
                        float f = f0 * (1f + 0.03f * Mathf.Sin(TAU * 6f * lt)) * (1f + 0.06f * (u - 0.5f));
                        ph += TAU * f / AmbSR;
                        float saw = 2f * (ph / TAU - Mathf.Floor(ph / TAU + 0.5f));
                        float v = lp.Run(saw) * Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * u) * 0.05f;
                        float pan = lr ? u : 1f - u;
                        L[s] += v * (1f - pan); R[s] += v * pan;
                    }
                }
            }

            if (spec.chimes)
            {
                // a glass wind chime by the open shoji: a light ting in the breeze
                for (float t = 1.5f + (float)rnd.NextDouble() * 2f; t < len - 2f; t += 4f + (float)rnd.NextDouble() * 5f)
                {
                    int hits = 1 + rnd.Next(3);
                    float pan = 0.3f + (float)rnd.NextDouble() * 0.4f;
                    for (int h = 0; h < hits; h++)
                    {
                        float ht = t + h * (0.18f + (float)rnd.NextDouble() * 0.25f);
                        float f0 = 2300f + (float)rnd.NextDouble() * 900f, amp = 0.035f * (0.6f + (float)rnd.NextDouble() * 0.4f);
                        int s0 = (int)(ht * AmbSR), s1 = Mathf.Min(L.Length, s0 + (int)(1.8f * AmbSR));
                        for (int s = s0; s < s1; s++)
                        {
                            float lt = (s - s0) / (float)AmbSR;
                            float v = (Mathf.Sin(TAU * f0 * lt) * Mathf.Exp(-lt * 2.2f) + 0.5f * Mathf.Sin(TAU * f0 * 2.76f * lt) * Mathf.Exp(-lt * 4.5f)
                                     + 0.25f * Mathf.Sin(TAU * f0 * 5.4f * lt) * Mathf.Exp(-lt * 9f)) * amp * Mathf.Min(1f, lt * 400f);
                            L[s] += v * (1f - pan); R[s] += v * pan;
                        }
                    }
                }
            }

            if (spec.crickets)
            {
                float vol = spec.indoor ? 0.016f : 0.026f;
                for (float t = 0.5f; t < len; t += 0.8f + (float)rnd.NextDouble() * 0.6f)
                {
                    float f = 4300f + (float)rnd.NextDouble() * 300f;
                    float pan = (float)rnd.NextDouble();
                    int s0 = (int)(t * AmbSR);
                    for (int chirp = 0; chirp < 3; chirp++)
                    {
                        int c0 = s0 + (int)(chirp * 0.06f * AmbSR), c1 = Mathf.Min(L.Length, c0 + (int)(0.035f * AmbSR));
                        for (int s = c0; s < c1; s++)
                        {
                            float lt = (s - c0) / (float)AmbSR;
                            float v = Mathf.Sin(TAU * f * lt) * Mathf.Sin(Mathf.PI * lt / 0.035f) * vol;
                            L[s] += v * (1f - pan); R[s] += v * pan;
                        }
                    }
                }
            }

            if (spec.owl)
            {
                // far-off owl: "hoo ... hoo-hoo"
                for (float t = 3f; t < len - 2f; t += 6f + (float)rnd.NextDouble() * 4f)
                {
                    float pan = (float)(rnd.NextDouble() * 0.8 - 0.4);
                    float[] starts = { 0f, 0.75f, 1.05f };
                    float[] durs = { 0.42f, 0.22f, 0.4f };
                    for (int k = 0; k < 3; k++)
                    {
                        int c0 = (int)((t + starts[k]) * AmbSR), c1 = Mathf.Min(L.Length, c0 + (int)(durs[k] * AmbSR));
                        float ph = 0f;
                        for (int s = c0; s < c1; s++)
                        {
                            float lt = (s - c0) / (float)AmbSR, u = lt / durs[k];
                            float f = 390f * (1f - 0.06f * u);
                            ph += TAU * f / AmbSR;
                            float env = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.7f));
                            float v = (Mathf.Sin(ph) + 0.15f * Mathf.Sin(ph * 2f)) * env * 0.03f;
                            L[s] += v * (0.5f - pan); R[s] += v * (0.5f + pan);
                        }
                    }
                }
            }

            if (spec.water)
            {
                // a little garden water basin: a soft trickle wash and tiny bubbles (natural sound, no bells)
                var wbL = new Biquad(); wbL.BandPass(700f, 0.45f, AmbSR);
                var wbR = new Biquad(); wbR.BandPass(820f, 0.45f, AmbSR);
                for (int s = 0; s < L.Length; s++)
                {
                    float t = s / (float)AmbSR;
                    float swell = 0.7f + 0.3f * Mathf.Sin(t * 0.9f) * Mathf.Sin(t * 0.37f + 2f);
                    L[s] += wbL.Run(N()) * 0.02f * swell;
                    R[s] += wbR.Run(N()) * 0.02f * swell;
                }
                for (float t = 0.2f; t < len; t += 0.03f + (float)rnd.NextDouble() * 0.12f)
                {
                    float f0 = 500f + (float)rnd.NextDouble() * 1300f;
                    float dur = 0.025f + (float)rnd.NextDouble() * 0.03f;
                    float amp = 0.004f + (float)rnd.NextDouble() * 0.01f;
                    float pan = 0.3f + (float)rnd.NextDouble() * 0.4f;
                    int c0 = (int)(t * AmbSR), c1 = Mathf.Min(L.Length, c0 + (int)(dur * AmbSR));
                    float ph = 0f;
                    for (int s = c0; s < c1; s++)
                    {
                        float lt = (s - c0) / (float)AmbSR;
                        ph += TAU * f0 * (1f + 1.2f * lt / dur) / AmbSR;
                        float v = Mathf.Sin(ph) * Mathf.Sin(Mathf.PI * lt / dur) * amp;
                        L[s] += v * (1f - pan); R[s] += v * pan;
                    }
                }
            }

            if (spec.birds > 0)
            {
                // distant bird calls (FM chirps), panned around
                float gapMin = spec.birds == 2 ? 0.9f : 1.6f, gapRange = spec.birds == 2 ? 1.8f : 2.8f;
                for (float t = 0.8f; t < len - 1f; t += gapMin + (float)rnd.NextDouble() * gapRange)
                {
                    float pan = (float)(rnd.NextDouble() * 1.2 - 0.6);
                    int notesN = 2 + rnd.Next(3);
                    float f0 = 2400f + (float)rnd.NextDouble() * 1400f;
                    for (int k = 0; k < notesN; k++)
                    {
                        float dur = 0.07f + (float)rnd.NextDouble() * 0.08f;
                        int c0 = (int)((t + k * (dur + 0.05f)) * AmbSR), c1 = Mathf.Min(L.Length, c0 + (int)(dur * AmbSR));
                        float ph = 0f;
                        float up = rnd.NextDouble() < 0.5 ? 1f : -1f;
                        for (int s = c0; s < c1; s++)
                        {
                            float lt = (s - c0) / (float)AmbSR;
                            float f = f0 * (1f + up * 0.25f * lt / dur);
                            ph += TAU * f / AmbSR;
                            float v = Mathf.Sin(ph + 0.8f * Mathf.Sin(ph * 2f)) * Mathf.Sin(Mathf.PI * lt / dur) * 0.035f;
                            L[s] += v * (0.5f - pan); R[s] += v * (0.5f + pan);
                        }
                    }
                }
            }

            var outBuf = new float[n * 2];
            for (int s = 0; s < n; s++) { outBuf[s * 2] = L[s]; outBuf[s * 2 + 1] = R[s]; }
            for (int s = 0; s < xf; s++)
            {
                float g = (float)s / xf;
                outBuf[s * 2] = L[n + s] * (1f - g) + L[s] * g;
                outBuf[s * 2 + 1] = R[n + s] * (1f - g) + R[s] * g;
            }
            float peak = spec.waves || spec.fire > 0 ? 0.6f : (spec.birds > 0 || spec.water ? 0.36f : 0.3f);
            Normalize(outBuf, peak);
            return outBuf;
        }
    }
}
