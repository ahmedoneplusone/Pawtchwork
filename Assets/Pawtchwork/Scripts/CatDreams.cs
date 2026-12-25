using UnityEngine;

namespace Pawtchwork
{
    // Dreams: now and then a sleeping cat dreams - a thought bubble swells above its head (on the screen) with what it
    // is dreaming of (a heart, a ball of yarn, a sunny spot, a paw, a sparkle, a pillow), bobs for a moment and pops.
    public sealed partial class CatView
    {
        static readonly TexGen.Icon[] DreamIcons = { TexGen.Icon.Heart, TexGen.Icon.Yarn, TexGen.Icon.Sun, TexGen.Icon.Paw, TexGen.Icon.Sparkle, TexGen.Icon.Pillow };
        const float DreamLife = 2.8f;
        Transform _dream;
        MeshFilter _dreamMesh;
        float _dreamT = -1f, _dreamTimer = -1f;

        // every frame from the acting update, once it knows whether the cat is asleep
        void DreamUpdate(float dt, bool asleep)
        {
            if (_dreamTimer < 0f) _dreamTimer = Random.Range(3f, 9f);
            if (_dreamT >= 0f)
            {
                _dreamT += dt;
                float u = _dreamT / DreamLife;
                if (u >= 1f || Held || _petting || !asleep) { EndDream(); return; }
                // swells in with a little overshoot, bobs, then shrinks away
                float s = u < 0.16f ? Ease.OutBack(u / 0.16f) : (u > 0.84f ? 1f - Seg(u, 0.84f, 1f) : 1f);
                var cam = GameController.I != null ? GameController.I.Cam : Camera.main;
                if (cam == null) return;
                float bob = Mathf.Sin(_dreamT * 2.4f);
                // above the head on the screen: up from the floor and a little "north" (the camera looks down, tilted)
                _dream.position = HeadWorld + new Vector3(0.05f * bob, 0.6f, 0.42f + 0.03f * bob);
                _dream.rotation = cam.transform.rotation;
                _dream.localScale = Vector3.one * Mathf.Max(0.001f, s) * (Placed ? 1f : 0.85f);
                return;
            }
            if (!asleep || Held || _petting) return;
            _dreamTimer -= dt;
            if (_dreamTimer > 0f) return;
            _dreamTimer = Random.Range(7f, 15f);
            StartDream(DreamIcons[Random.Range(0, DreamIcons.Length)]);
        }

        void StartDream(TexGen.Icon icon)
        {
            if (_dream == null)
            {
                _dream = NewChild("Dream", transform);
                _dreamMesh = _dream.gameObject.AddComponent<MeshFilter>();
                var mr = _dream.gameObject.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Look.IconOnTop;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // the thought bubble, two little bubbles trailing down towards the head, and the dream inside
            var mb = new MeshBuilder();
            AddBillboardQuad(mb, Vector3.zero, 0.52f, TexGen.Icon.Bubble, Color.white, 0f);
            AddBillboardQuad(mb, new Vector3(-0.17f, -0.31f, 0f), 0.13f, TexGen.Icon.Bubble, Color.white, 0f);
            AddBillboardQuad(mb, new Vector3(-0.25f, -0.43f, 0f), 0.08f, TexGen.Icon.Bubble, Color.white, 0f);
            AddBillboardQuad(mb, Vector3.zero, 0.32f, icon, Color.white, -0.01f);
            if (_dreamMesh.sharedMesh != null) Destroy(_dreamMesh.sharedMesh);
            _dreamMesh.sharedMesh = mb.ToMesh("Dream");
            _dream.localScale = Vector3.one * 0.001f;
            _dream.gameObject.SetActive(true);
            _dreamT = 0f;
        }

        void EndDream()
        {
            _dreamT = -1f;
            if (_dream != null) _dream.gameObject.SetActive(false);
        }

        // the wallpapers: fast asleep at once, and staying asleep (the title's cats wake up now and then; these don't),
        // the first dream coming soon
        public void NapNow()
        {
            Lively = false;
            _livelyInit = true;
            _happyT = 0f;
            _awakeT = 0f;
            _dreamTimer = Random.Range(2f, 16f);     // the first dreams come one by one
        }

        // a wallpaper is being saved: no half-grown thought bubble in the picture
        public void PopDream()
        {
            if (_dreamT < 0f) return;
            EndDream();
            _dreamTimer = Random.Range(3f, 10f);
        }
    }
}
