using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
#if PAW_PLAY_GAMES
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

namespace Pawtchwork
{
    // Cloud saves: progress goes to the player's own cloud and comes back on their other devices or after a reinstall.
    //  - iPhone/iPad: iCloud key-value storage (Assets/Plugins/iOS/PawICloud.mm; the entitlement is added to the Xcode
    //    project by PawICloudBuild). It syncs only in builds signed by an Apple developer team whose App ID has iCloud
    //    switched on; in unsigned or sideloaded builds the store stays empty and nothing happens.
    //  - Android: Google Play Games saved games, once the Play Games plugin is imported, the game is set up in Play
    //    Console and the PAW_PLAY_GAMES scripting define is on. Until then Android's own Auto Backup (on by default)
    //    still restores progress from the player's Google account after a reinstall or on a new phone.
    // Progress is one small text blob (SaveData.ExportProgress) merged so it only grows (SaveData.MergeProgress), so
    // the order in which devices sync never loses a finished level.
    public sealed class CloudSave : MonoBehaviour
    {
        public static CloudSave I;
        const string Slot = "progress";

        interface IBackend
        {
            string Name { get; }
            void Init(GameObject listener, Action<bool> ready);
            void Read(Action<string> done);
            void Write(string blob);
        }

        IBackend _backend;
        bool _ready, _dirty, _busy;
        float _pushAt;

        public static string Status => I == null || I._backend == null ? "off" : (I._ready ? I._backend.Name : I._backend.Name + " (not signed in)");

        public static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("PawCloud");      // UnitySendMessage target for the iCloud plugin
            DontDestroyOnLoad(go);
            I = go.AddComponent<CloudSave>();
        }

        void Awake()
        {
#if UNITY_IOS && !UNITY_EDITOR
            _backend = new ICloudBackend();
#elif UNITY_ANDROID && !UNITY_EDITOR && PAW_PLAY_GAMES
            _backend = new PlayGamesBackend();
#endif
        }

        void Start()
        {
            SaveData.Changed += OnLocalChange;
            if (_backend == null) return;
            _backend.Init(gameObject, ok => { _ready = ok; if (ok) Sync(); });
        }

        void OnDestroy() { SaveData.Changed -= OnLocalChange; }

        void OnLocalChange()
        {
            _dirty = true;
            _pushAt = Time.unscaledTime + 2f;      // a few changes in a row go up together
        }

        void Update()
        {
            if (_dirty && _ready && !_busy && Time.unscaledTime >= _pushAt) Sync();
        }

        void OnApplicationPause(bool paused)
        {
            if (!_ready) return;
            Sync();       // going to the background: send what's new; coming back: pick up other devices' progress
        }

        // read the cloud copy, fold it into this device's progress, and write back whatever the cloud is missing
        void Sync()
        {
            if (_backend == null || !_ready || _busy) return;
            _busy = true;
            _dirty = false;
            _backend.Read(remote =>
            {
                _busy = false;
                try
                {
                    if (SaveData.MergeProgress(remote) && GameUI.I != null) GameUI.I.OnProgressMerged();
                    string mine = SaveData.ExportProgress();
                    if (mine != remote) _backend.Write(mine);
                }
                catch (Exception e) { Debug.LogWarning("[CloudSave] " + e.Message); }
            });
        }

        // the iCloud plugin calls this when another device changed the store
        void OnICloudChanged(string reason) { if (_ready) Sync(); }

#if UNITY_IOS && !UNITY_EDITOR
        sealed class ICloudBackend : IBackend
        {
            [DllImport("__Internal")] static extern bool PawICloud_Available();
            [DllImport("__Internal")] static extern void PawICloud_Start(string listener);
            [DllImport("__Internal")] static extern string PawICloud_Get(string key);
            [DllImport("__Internal")] static extern void PawICloud_Set(string key, string value);

            public string Name => "iCloud";

            public void Init(GameObject listener, Action<bool> ready)
            {
                bool ok = PawICloud_Available();       // signed in to iCloud (and the app may use it)
                if (ok) PawICloud_Start(listener.name);
                ready(ok);
            }

            public void Read(Action<string> done) => done(PawICloud_Get(Slot));
            public void Write(string blob) => PawICloud_Set(Slot, blob);
        }
#endif

#if PAW_PLAY_GAMES
        // Google Play Games saved games. Saves carry a "played time" that grows with progress, so when two devices
        // conflict Play Games keeps the further one, and the merge above folds in anything the other one had.
        sealed class PlayGamesBackend : IBackend
        {
            public string Name => "Google Play Games";

            public void Init(GameObject listener, Action<bool> ready)
            {
                PlayGamesPlatform.Activate();
                PlayGamesPlatform.Instance.Authenticate(status => ready(status == SignInStatus.Success));
            }

            void Open(Action<ISavedGameMetadata> then)
            {
                PlayGamesPlatform.Instance.SavedGame.OpenWithAutomaticConflictResolution(Slot, DataSource.ReadCacheOrNetwork,
                    ConflictResolutionStrategy.UseLongestPlaytime, (status, meta) => then(status == SavedGameRequestStatus.Success ? meta : null));
            }

            public void Read(Action<string> done)
            {
                Open(meta =>
                {
                    if (meta == null) { done(null); return; }
                    PlayGamesPlatform.Instance.SavedGame.ReadBinaryData(meta, (status, data) =>
                        done(status == SavedGameRequestStatus.Success && data != null && data.Length > 0 ? Encoding.UTF8.GetString(data) : null));
                });
            }

            public void Write(string blob)
            {
                Open(meta =>
                {
                    if (meta == null) return;
                    var update = new SavedGameMetadataUpdate.Builder()
                        .WithUpdatedDescription("Nyatto progress")
                        .WithUpdatedPlayedTime(TimeSpan.FromMinutes(SaveData.TotalStars() * 10 + SaveData.DoneCount()))
                        .Build();
                    PlayGamesPlatform.Instance.SavedGame.CommitUpdate(meta, update, Encoding.UTF8.GetBytes(blob), (status, m) => { });
                });
            }
        }
#endif
    }
}
