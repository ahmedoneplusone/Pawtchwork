using System.Collections;
using System.IO;
using UnityEngine;

namespace Pawtchwork
{
    // How your own cat looks: a coat from the cast (its face shape and patterns), and - each on its own - the colour of
    // its eyes, a hat and something round its neck. -1 means "what the cat with that coat wears" (saves from before
    // 2.2 have only the coat).
    public struct OwnLook
    {
        public int coat, eyes, hat, neck;

        // hats: 0 none, 1-5 the plain ones (Hat), HatOfCat + n the hat of cat n
        public const int HatOfCat = 6;
        // round the neck: 0 nothing, 1-4 bell collars, 5-8 bows, 9 the little fish, 10 a scarf, NeckOfCat + n what cat n wears
        public const int NeckFish = 9, NeckScarf = 10, NeckOfCat = 11;

        // what the page offers, in this order
        public static readonly int[] HatPage = Page(new[] { 0 }, HatOfCat, CatModels.Piece.Hat);
        public static readonly int[] NeckPage = Page(new[] { 0, 1, 2, 3, 4, NeckScarf }, NeckOfCat, CatModels.Piece.Neck);
        static int[] Page(int[] first, int start, CatModels.Piece piece)
        {
            var l = new System.Collections.Generic.List<int>(first);
            for (int c = 0; c < Cast.All.Length; c++) if (CatModels.Has(c, piece)) l.Add(start + c);
            return l.ToArray();
        }

        public static Mesh NeckMesh(int neck)
        {
            if (neck >= NeckOfCat) return CatModels.Get(neck - NeckOfCat, CatModels.Piece.Neck);
            if (neck >= 1 && neck <= 4) return CatFactory.AccessoryMesh(Accessory.Collar, neck - 1);
            if (neck >= 5 && neck <= 8) return CatFactory.AccessoryMesh(Accessory.Bow, neck - 5);
            return neck == NeckFish ? CatFactory.AccessoryMesh(Accessory.Fish, 0) : null;
        }

        // 0 is the coat's own eye colour
        public static readonly Color[] Eyes =
        {
            Color.clear, Palette.Hex("#FFD23A"), Palette.Hex("#F59A2E"), Palette.Hex("#C98352"), Palette.Hex("#8ED64F"), Palette.Hex("#3FB98A"),
            Palette.Hex("#2FC4C4"), Palette.Hex("#5AB4F0"), Palette.Hex("#3B6FE8"), Palette.Hex("#9B6BE8"),
        };

        public static OwnLook Saved => new OwnLook
        {
            coat = SaveData.OwnCoat, eyes = PlayerPrefs.GetInt(SaveData.Prefix + "own.eyes", 0),
            hat = PlayerPrefs.GetInt(SaveData.Prefix + "own.hat", -1), neck = PlayerPrefs.GetInt("paw.own.neck", -1),
        };

        public void Save()
        {
            PlayerPrefs.SetInt(SaveData.Prefix + "own.eyes", eyes);
            PlayerPrefs.SetInt(SaveData.Prefix + "own.hat", hat);
            PlayerPrefs.SetInt(SaveData.Prefix + "own.neck", neck);
            SaveData.OwnCoat = coat;
        }

        // the look with every -1 filled in
        public OwnLook Full()
        {
            var l = this;
            l.coat = ((coat % Palette.Coats.Length) + Palette.Coats.Length) % Palette.Coats.Length;
            l.eyes = Mathf.Clamp(eyes, 0, Eyes.Length - 1);
            int cats = Cast.All.Length;
            if (l.hat < 0 || l.hat >= HatOfCat + cats) l.hat = HatOfCat + l.coat;
            if (l.neck < 0 || l.neck >= NeckOfCat + cats) l.neck = CatView.NeckFor(l.coat);
            return l;
        }

        public string Key { get { var f = Full(); return "2." + f.coat + "." + f.eyes + "." + f.hat + "." + f.neck; } }

        public CatDef Def(string name) => new CatDef { name = name, shape = "L3", own = true, coat = Full().coat, look = Full() };

        // ------------------------------------------------------------------ its portrait
        static Texture2D _face;
        static string _faceKey, _making;
        static string File1 => Path.Combine(Application.persistentDataPath, "own_face.png");

        // your cat's own face; until it has been drawn, the face of the cat whose coat it wears
        public static Texture2D Face()
        {
            var l = Saved;
            string key = l.Key;
            if (_face != null && _faceKey == key) return _face;
            if (PlayerPrefs.GetString(SaveData.Prefix + "own.face", "") == key)
            {
                try
                {
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = "OwnFace", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
                    if (File.Exists(File1) && t.LoadImage(File.ReadAllBytes(File1))) { _face = t; _faceKey = key; return t; }
                    Object.Destroy(t);
                }
                catch (System.Exception) { }
            }
            if (_making != key && GameController.I != null) { _making = key; GameController.I.StartCoroutine(Draw(l)); }
            return TexGen.CatFace(l.Full().coat);
        }

        static IEnumerator Draw(OwnLook l)
        {
            yield return Portrait.Make(l.Def("You"), 256, t => Keep(l, t));
            _making = null;
        }

        public static void Keep(OwnLook l, Texture2D t)
        {
            if (t == null) return;
            _face = t; _faceKey = l.Key;
            try { File.WriteAllBytes(File1, t.EncodeToPNG()); PlayerPrefs.SetString(SaveData.Prefix + "own.face", _faceKey); }
            catch (System.Exception) { }
        }
    }
}
