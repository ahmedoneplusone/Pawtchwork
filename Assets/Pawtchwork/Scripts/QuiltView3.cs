using System.Collections.Generic;
using UnityEngine;

namespace Pawtchwork
{
    // Where a carried cat will land: its squares are filled in green and drawn round with one clear line that shows
    // through the cat, with a small tick; red with small crosses when it does not fit (told by shape, not only colour).
    // A cat that lands presses a soft dent into the mat, which slowly springs back.
    public sealed partial class QuiltView
    {
        MeshFilter _footFill, _footLine;
        MeshRenderer _footFillR, _footLineR;
        static Material _footFillMat, _footLineMat, _dentMat;
        static readonly Color FitGreen = Palette.Hex("#35C46B"), NoRed = Palette.Hex("#B3123C");

        MeshFilter FootPart(string name, Material m, out MeshRenderer mr)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mf = go.AddComponent<MeshFilter>();
            mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mf;
        }

        void ShowFootprint(Vector2Int[] cells, bool valid)
        {
            if (cells == null)
            {
                if (_footFill != null) { _footFill.gameObject.SetActive(false); _footLine.gameObject.SetActive(false); }
                return;
            }
            if (_footFillMat == null)
            {
                _footFillMat = Look.Sprite("footFill", Texture2D.whiteTexture, false, 3012);
                _footLineMat = Look.Sprite("footLine", Texture2D.whiteTexture, false, 3190, true);
            }
            if (_footFill == null)
            {
                _footFill = FootPart("FootFill", _footFillMat, out _footFillR);
                _footLine = FootPart("FootLine", _footLineMat, out _footLineR);
            }
            var set = new HashSet<Vector2Int>();
            foreach (var c in cells) if (_b.In(c) && _b.Exists(c)) set.Add(c);
            Color tint = valid ? FitGreen : NoRed;
            var fill = new MeshBuilder();
            var line = new MeshBuilder();
            var uv = new Vector4(0.4f, 0.4f, 0.6f, 0.6f);
            const float w = 0.085f, y = 0.03f;
            foreach (var c in set)
            {
                Vector3 p = Cell(c);
                fill.FlatQuad(p + Vector3.up * 0.012f, Vector2.one, Palette.WithAlpha(valid ? Color.Lerp(tint, Color.white, 0.2f) : tint, valid ? 0.78f : 0.6f), uv, Vector3.up);
                // the outer edges only, so the squares read as one shape; dashed when it does not fit
                Edge(line, p, c, set, Vector2Int.right, y, w, tint, valid, uv); Edge(line, p, c, set, Vector2Int.left, y, w, tint, valid, uv);
                Edge(line, p, c, set, Vector2Int.up, y, w, tint, valid, uv); Edge(line, p, c, set, Vector2Int.down, y, w, tint, valid, uv);
                if (!valid)
                    for (int k = 0; k < 7; k++)      // a small cross drawn in dots, so it needs no picture of its own
                    {
                        float d = (k - 3) * 0.062f;
                        line.FlatQuad(p + new Vector3(d, y, d), new Vector2(0.075f, 0.075f), Palette.WithAlpha(Color.white, 0.92f), uv, Vector3.up);
                        if (k != 3) line.FlatQuad(p + new Vector3(d, y, -d), new Vector2(0.075f, 0.075f), Palette.WithAlpha(Color.white, 0.92f), uv, Vector3.up);
                    }
            }
            Swap(_footFill, fill); Swap(_footLine, line);
            _footFill.gameObject.SetActive(set.Count > 0);
            _footLine.gameObject.SetActive(set.Count > 0);
        }

        static void Swap(MeshFilter mf, MeshBuilder mb)
        {
            if (mf.sharedMesh != null) Destroy(mf.sharedMesh);
            mf.sharedMesh = mb.Count > 0 ? mb.ToMesh("Footprint") : null;
        }

        static void Edge(MeshBuilder mb, Vector3 p, Vector2Int c, HashSet<Vector2Int> set, Vector2Int dir, float y, float w, Color col, bool solid, Vector4 uv)
        {
            if (set.Contains(c + dir)) return;
            Vector3 d = new Vector3(dir.x, 0f, dir.y), along = new Vector3(dir.y, 0f, dir.x);
            Vector3 mid = p + d * 0.5f + Vector3.up * y;
            bool xWay = dir.y != 0;
            if (solid)
            {
                float len = 1f + w;
                mb.FlatQuad(mid, xWay ? new Vector2(len, w) : new Vector2(w, len), Palette.WithAlpha(col, 0.98f), uv, Vector3.up);
                return;
            }
            for (int k = -1; k <= 1; k++)
                mb.FlatQuad(mid + along * (k * 0.34f), xWay ? new Vector2(0.2f, w) : new Vector2(w, 0.2f), Palette.WithAlpha(col, 0.98f), uv, Vector3.up);
        }

        // ------------------------------------------------------------------ the dent under a cat that just landed
        sealed class DentMark { public MeshRenderer r; public Mesh mesh; public float t; }
        readonly List<DentMark> _dents = new List<DentMark>();
        MaterialPropertyBlock _dentBlock;

        public void Dent(Vector2Int[] cells)
        {
            if (cells == null || _b == null) return;
            if (_dentMat == null) _dentMat = Look.Sprite("dent", TexGen.SoftSquare, false, 3003);
            var mb = new MeshBuilder();
            foreach (var c in cells)
                mb.FlatQuad(Cell(c) + Vector3.up * 0.008f, new Vector2(1.55f, 1.55f), Palette.WithAlpha(Palette.Hex("#2A1820"), 0.34f), new Vector4(0, 0, 1, 1), Vector3.up);
            var mf = FootPart("Dent", _dentMat, out var mr);
            mf.sharedMesh = mb.ToMesh("Dent");
            _dents.Add(new DentMark { r = mr, mesh = mf.sharedMesh });
        }

        void UpdateDents()
        {
            for (int i = _dents.Count - 1; i >= 0; i--)
            {
                var d = _dents[i];
                d.t += Time.deltaTime;
                if (d.r == null) { _dents.RemoveAt(i); continue; }
                float k = 1f - Mathf.Clamp01(d.t / 0.9f);
                d.r.transform.localScale = Vector3.one;
                if (_dentBlock == null) _dentBlock = new MaterialPropertyBlock();
                _dentBlock.SetColor("_Color", new Color(1f, 1f, 1f, k * k));
                d.r.SetPropertyBlock(_dentBlock);
                if (k <= 0f) { Destroy(d.r.gameObject); Destroy(d.mesh); _dents.RemoveAt(i); }
            }
        }
    }
}
