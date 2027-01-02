using System.Collections;
using UnityEngine;

namespace Pawtchwork
{
    // A quiet win: the buttons, names and wishes go away, the camera moves in on the mat, the light goes down and the
    // cats fall asleep one after another; then the ad, if there is one (Ads.cs), and a photo of the nap drops onto the win card.
    public sealed partial class GameController
    {
        bool _winView;

        IEnumerator WinSequence()
        {
            Current = State.Won;
            bool noHints = _hintsUsed == 0, bonus = _bonusNow;
            int stars = !noHints ? 1 : (bonus ? 3 : 2);
            // keepsakes (Memories.cs): a level's gift comes the first time it is finished
            int gift = !IsDaily && !SaveData.IsDone(Level.id) ? Memories.GiftAt(LevelIndex) : -1;
            SaveData.Board = "";
            SaveData.MarkDone(Level.id, stars);
            int letter = IsDaily ? -1 : Memories.NewLetterIn(Level);
            if (IsShow) SaveData.MarkShow(ShowWeek(System.DateTime.Now), stars);      // GameController5.cs
            else if (IsDaily) SaveData.MarkDaily(DailyDate, stars);
            yield return new WaitForSeconds(0.25f);
            GameAudio.I?.Win(Level.chapter);
            Haptics.Success();
            GameUI.I.HudAway();
            foreach (var cv in _cats) { cv.ShowBubbles(false); cv.HideName(); cv.StopHighlight(); }
            Fx.I?.Confetti(_quilt.QuiltBounds.center, Mathf.Max(Board.W, Board.H) * 0.5f, 12);
            // one after another they nuzzle into place and drop off
            float each = Mathf.Min(0.24f, 1.7f / Mathf.Max(1, _cats.Count));
            for (int i = 0; i < _cats.Count; i++) _cats[i].Celebrate(0.35f + i * each);
            StartCoroutine(MoveIn(2.4f));
            for (int i = 0; i < _cats.Count; i++)
            {
                yield return new WaitForSeconds(each);
                Fx.I?.Hearts(_cats[i].HeadWorld + Vector3.up * 0.3f, 1);
            }
            yield return new WaitForSeconds(1.25f);
            foreach (var cv in _cats) cv.SleepyZ();
            yield return new WaitForSeconds(0.35f);
            yield return Ads.AfterLevel();
            var photo = WinPhoto();
            GameUI.I.Flash();
            GameAudio.I?.Pop();
            // the gift hops out of the cat that left it
            Vector2 from = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (gift >= 0)
                foreach (var cv in _cats)
                    if (cv != null && cv.Def.coat == Memories.Gifts[gift].giver) { Vector3 sp = _cam.WorldToScreenPoint(cv.HeadWorld); from = new Vector2(sp.x, sp.y); break; }
            GameUI.I.ShowWin(Level, !IsDaily && LevelIndex + 1 < LevelData.All.Length, _cats.Count, noHints, bonus, BonusText(), photo);
            GameUI.I.ShowKeepsakes(gift, letter, from);
            if (IsShow) GameUI.I.ShowRosette(stars);      // GameUI14.cs: a rosette for the collection
        }

        // the camera glides in on the mat while the light goes down
        IEnumerator MoveIn(float time)
        {
            _introT = 1f;
            Vector3 c0 = _camCenter; float d0 = _camDist;
            _winView = true;
            FrameCamera(false, false);
            Vector3 c1 = _camCenter; float d1 = _camDist;
            for (float t = 0f; t < 1f && Current == State.Won && _winView; t += Time.deltaTime / time)
            {
                float e = Mathf.SmoothStep(0f, 1f, t);
                _camCenter = Vector3.Lerp(c0, c1, e); _camDist = Mathf.Lerp(d0, d1, e);
                ApplyCamera(_camYaw);
                Look.Dim(0.5f * e);
                yield return null;
            }
            if (Current == State.Won && _winView) { _camCenter = c1; _camDist = d1; ApplyCamera(_camYaw); }
        }

        // a square photo of the mat, in the level's own light
        Texture2D WinPhoto() => Snap(1f, 900, 900, 1f);

        // also makes the wide chapter pictures for the map (Resources/Map), closer in
        public Texture2D Snap(float aspect, int w, int h, float near)
        {
            Vector3 c = _camCenter; float d = _camDist, yaw = _camYaw;
            var pos = _cam.transform.position; var rot = _cam.transform.rotation;
            float dim = Look.DimNow;
            Look.Dim(-0.3f);        // a photo is a touch brighter
            float keepAspect = _aspectOverride;
            _aspectOverride = aspect; _photoView = true;
            FrameCamera(false, false);
            _camDist *= near;
            ApplyCamera(0f);
            var tex = RenderView(w, h);
            _aspectOverride = keepAspect; _photoView = false;
            _camCenter = c; _camDist = d;
            _cam.transform.position = pos; _cam.transform.rotation = rot;
            Look.Dim(dim);
            return tex;
        }
        bool _photoView;
    }
}
