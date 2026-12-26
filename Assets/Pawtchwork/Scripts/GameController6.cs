using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // The Nap Studio: free play with no wishes and no win. Pick a place, a time of day and the cats you have met
    // (GameUI15.cs), lay them on the blanket any way you like and take a photo. The pick is remembered
    // (SaveData.Studio*), and changing the scene from inside the studio keeps every napping cat in its spot.
    public sealed partial class GameController
    {
        public const int StudioBase = 3000;     // the level number of the studio blanket (LevelData.Studio)
        public const int StudioMaxCats = 10;
        public const int StudioOwn = -1;        // the pick that stands for your own cat
        public bool IsStudio => LevelIndex >= StudioBase && LevelIndex < HomeBase;

        public static Pawtchwork.Place StudioPlace => (Pawtchwork.Place)Mathf.Clamp(SaveData.StudioPlace, 0, 6);
        public static DayTime StudioTime => FixTime(StudioPlace, (DayTime)SaveData.StudioTime);

        // the beach is only ever seen in the fresh morning light or at night
        public static DayTime FixTime(Pawtchwork.Place p, DayTime t) => p == Pawtchwork.Place.Beach && t != DayTime.Night ? DayTime.Morning : t;

        readonly Dictionary<int, Vector3Int> _studioSpots = new Dictionary<int, Vector3Int>();     // pick -> (x, z, turn)

        static int StudioKey(CatDef d) => d.own ? StudioOwn : d.coat;

        public void StartStudio()
        {
            // a new scene from inside the studio: remember where everyone naps, they hop back there once it is built
            _studioSpots.Clear();
            if (IsStudio && (Current == State.Playing || Current == State.Paused))
                foreach (var cv in _cats)
                    if (cv.Placed && !IsTop(cv)) _studioSpots[StudioKey(cv.Def)] = new Vector3Int(cv.Anchor.x, cv.Anchor.y, cv.Rot);
            LevelData.Studio = LevelData.MakeStudio(SaveData.StudioCats(), SaveData.HasOwnCat, SaveData.OwnCoat, SaveData.OwnName);
            SaveData.MarkTip("studio");
            StartLevel(StudioBase);
        }

        // out of the studio from the pause menu, back to the title
        public void LeaveStudio()
        {
            Time.timeScale = 1f;
            GameAudio.I?.Duck(false);
            GoToTitle();
        }

        // started by LoadLevel once the cats pop into the tray: the ones that napped somewhere before hop back
        IEnumerator StudioRestore()
        {
            if (_studioSpots.Count == 0) yield break;
            yield return null;
            while (!_arrived) yield return null;
            yield return new WaitForSeconds(0.2f);
            foreach (var cv in _cats)
            {
                if (cv == null || cv.Placed || cv.Held || !_studioSpots.TryGetValue(StudioKey(cv.Def), out var s)) continue;
                var anchor = new Vector2Int(s.x, s.y);
                if (!Board.CanPlace(cv.CurrentCells(anchor, s.z), cv.Index, cv.BodyCount)) continue;
                cv.SetRotation(s.z);
                Place(cv, anchor, s.z, false);
                yield return new WaitForSeconds(0.08f);
            }
            _studioSpots.Clear();
        }

        // the camera button: a picture of the blanket on the share card, with a flash
        public void StudioPhoto()
        {
            if (Current != State.Playing || !IsStudio) return;
            CancelDrag();
            StartCoroutine(StudioPhotoRoutine());
        }

        IEnumerator StudioPhotoRoutine()
        {
            yield return new WaitForEndOfFrame();
            _quilt.ShowFrames(false);
            var card = Share.MakeCard(_cam, _quilt.QuiltBounds);
            _quilt.ShowFrames(true);
            GameUI.I.Flash();
            GameAudio.I?.Pop();
            Haptics.Medium();
            yield return new WaitForSecondsRealtime(0.3f);
            Share.Send(card, Loc.T(Share.Text), "studio_photo");
            Destroy(card);
        }
    }
}
