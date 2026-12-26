using UnityEngine;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The undo button in the HUD (GameController2.cs keeps the steps) and the share button on the win card (Share.cs).
    public sealed partial class GameUI
    {
        void BuildShareButton()
        {
            var b = UiKit.Button(_polaroid, "Share", "Share", Sky, new Vector2(236, 100), 42, "share");
            UiKit.Place(RT(b), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-22, 18), new Vector2(236, 100));
            b.onClick.AddListener(() => GameController.I.ShareQuilt());
        }

        // Android's back button: close the panel that is open over the title or the map (album, daily, settings,
        // languages, unlock) instead of leaving the screen; false when nothing was open
        public bool CloseOpenPanel()
        {
            if (_langs != null && _langs.gameObject.activeSelf) { ShowLanguages(false); return true; }
            if (_decor != null && _decor.gameObject.activeSelf) { ShowDecor(false); return true; }
            if (_about != null && _about.gameObject.activeSelf) { ShowAbout(false); return true; }
            if (_own != null && _own.gameObject.activeSelf) { SaveData.OwnAsked = true; ShowOwnCat(false); return true; }
            if (_letter != null && _letter.gameObject.activeSelf) { AnimateModal(_letter, false); if (_memories != null && _memories.gameObject.activeSelf) RefreshMemories(); return true; }
            if (_memories != null && _memories.gameObject.activeSelf) { ShowMemories(false); if (_title.gameObject.activeSelf) ShowAlbum(true); return true; }
            if (_walls != null && _walls.gameObject.activeSelf) { CloseWallpapers(); return true; }
            if (_catPage != null && _catPage.gameObject.activeSelf) { ShowCatPage(-1); return true; }
            if (_album != null && _album.gameObject.activeSelf) { ShowAlbum(false); return true; }
            if (_daily != null && _daily.gameObject.activeSelf) { ShowDaily(false); return true; }
            if (_show != null && _show.gameObject.activeSelf) { ShowCatShow(false); return true; }
            if (_studio != null && _studio.gameObject.activeSelf) { ShowStudio(false); return true; }
            if (_unlock != null && _unlock.gameObject.activeSelf) { ShowUnlock(false); return true; }
            if (_settings != null && _settings.gameObject.activeSelf) { ShowSettings(false); return true; }
            return false;
        }

        Button _undoBtn;
        CanvasGroup _undoGroup;

        // the button fades back while there is nothing to take back
        public void SetUndo(bool can)
        {
            if (_undoBtn == null) return;
            if (_undoGroup == null)
            {
                _undoGroup = _undoBtn.GetComponent<CanvasGroup>();
                if (_undoGroup == null) _undoGroup = _undoBtn.gameObject.AddComponent<CanvasGroup>();
            }
            _undoGroup.alpha = can ? 1f : 0.45f;
        }
    }
}
