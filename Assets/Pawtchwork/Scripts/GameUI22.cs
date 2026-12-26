using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Pawtchwork
{
    // The curtain between screens: a cream sheet with a paw-shaped hole that closes to nothing and opens again.
    public sealed partial class GameUI
    {
        // drawn only where the paw (a Mask above it) is not
        sealed class HoleImage : Image
        {
            Material _made, _from;
            public override Material materialForRendering
            {
                get
                {
                    var b = base.materialForRendering;
                    if (_made == null || _from != b)
                    {
                        if (_made != null) Destroy(_made);
                        _from = b;
                        _made = new Material(b);
                        _made.SetInt("_StencilComp", (int)CompareFunction.NotEqual);
                    }
                    return _made;
                }
            }
        }

        const float PawHole = 7200f;
        RectTransform _pawHole, _pawSheet;

        void BuildPawCurtain(RectTransform fade)
        {
            var hole = UiKit.Image(fade, "Hole", Color.white, UiKit.Icon("paw"));
            _pawHole = UiKit.Place(hole.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.36f), Vector2.zero, Vector2.one);
            hole.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var go = new GameObject("Sheet", typeof(RectTransform));
            go.transform.SetParent(_pawHole, false);
            var sheet = go.AddComponent<HoleImage>();
            sheet.color = Palette.Hex("#FFE6CF");
            sheet.raycastTarget = false;
            _pawSheet = UiKit.Place(sheet.rectTransform, new Vector2(0.5f, 0.36f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9000, 9000));
            // takes the taps while the curtain is there
            var block = UiKit.Image(fade, "Block", new Color(1, 1, 1, 0f), null, true);
            UiKit.Stretch(block.rectTransform);
            var paw = UiKit.Image(fade, "Paw", Pink, UiKit.Icon("paw"));
            _fadePaw = UiKit.Place(paw.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220, 220));
            _pawHole.sizeDelta = Vector2.zero;
        }

        void OpenHole(float size) => _pawHole.sizeDelta = Vector2.one * Mathf.Max(0f, size);

        IEnumerator TransitionRoutine(Action mid)
        {
            _fade.blocksRaycasts = true;
            if (_fade.alpha < 0.5f)
            {
                _fade.alpha = 1f;
                _fadePaw.localScale = Vector3.zero;
                yield return Ease.Tween(0.34f, t => OpenHole(PawHole * Mathf.Pow(1f - t, 2.6f)), t => t);
                OpenHole(0f);
                yield return Ease.Tween(0.2f, t => _fadePaw.localScale = Vector3.one * t, Ease.OutBack);
            }
            mid?.Invoke();
            yield return null;
            yield return null;
            yield return Ease.Tween(0.14f, t => _fadePaw.localScale = Vector3.one * (1f - t), Ease.OutCubic);
            yield return Ease.Tween(0.44f, t => OpenHole(PawHole * Mathf.Pow(t, 2.6f)), t => t);
            _fade.alpha = 0f;
            _fade.blocksRaycasts = false;
        }

        // the level's buttons fade while the cats fall asleep (GameController9.cs)
        public void HudAway()
        {
            HideCoach();
            if (_tipCo != null) { StopCoroutine(_tipCo); _tipCo = null; }
            _tipCard.gameObject.SetActive(false); _wishCard.gameObject.SetActive(false);
            _hud.gameObject.SetActive(false);
        }
    }
}
