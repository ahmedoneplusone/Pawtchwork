using System.Reflection;
using UnityEngine;

namespace Pawtchwork.EditorTools
{
    // Play-mode probes driven from the command line: they feed screen positions through the same
    // press / move / release path a finger uses, then report what the game did.
    public static class PawTests
    {
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;

        static void Call(string method, Vector2 pos) =>
            typeof(GameController).GetMethod(method, F).Invoke(GameController.I, new object[] { pos });

        static Vector3 CellWorld(Vector2Int c)
        {
            var b = GameController.I.Board;
            return new Vector3(c.x + 0.5f - b.W * 0.5f, 0f, c.y + 0.5f - b.H * 0.5f);
        }

        public static string DragCatToSolution(int index)
        {
            var gc = GameController.I;
            if (gc == null || gc.Current != GameController.State.Playing) return "not playing";
            var cat = gc.Cats[index];
            var cam = Camera.main;
            Vector2 p0 = cam.WorldToScreenPoint(cat.Position + Vector3.up * 0.25f * cat.Scale);
            // tap to rotate until it matches the solution orientation
            int taps = 0;
            while (cat.Rot != cat.Def.solRot && taps < 4)
            {
                Call("OnPress", p0); Call("OnRelease", p0); taps++;
            }
            Call("OnPress", p0);
            Call("OnMove", p0 + new Vector2(0f, 60f));
            var grab = (Vector3)typeof(GameController).GetField("_grabOffset", F).GetValue(gc);
            Vector3 target = CellWorld(cat.Def.solAnchor) - grab - new Vector3(0f, 0f, 0.25f);
            Vector2 p1 = cam.WorldToScreenPoint(target);
            Call("OnMove", Vector2.Lerp(p0, p1, 0.5f));
            Call("OnMove", p1);
            bool valid = (bool)typeof(GameController).GetField("_previewValid", F).GetValue(gc);
            Call("OnRelease", p1);
            return $"cat {cat.Def.name} taps={taps} previewValid={valid} placed={cat.Placed} anchor={cat.Anchor} sol={cat.Def.solAnchor} rot={cat.Rot}/{cat.Def.solRot}";
        }

        public static string DragCatToInvalid(int index)
        {
            var gc = GameController.I;
            var cat = gc.Cats[index];
            var cam = Camera.main;
            Vector2 p0 = cam.WorldToScreenPoint(cat.Position + Vector3.up * 0.25f * cat.Scale);
            Call("OnPress", p0);
            Call("OnMove", p0 + new Vector2(0f, 60f));
            Vector2 p1 = cam.WorldToScreenPoint(new Vector3(gc.Board.W * 0.5f + 3f, 0f, 0f));
            Call("OnMove", p1);
            Call("OnRelease", p1);
            return $"cat {cat.Def.name} placed={cat.Placed} held={cat.Held}";
        }

        static Vector2 _lastPos;

        // press a cat and carry it over a cell without letting go (for capturing the held state)
        public static string HoldOver(int index, int x, int z)
        {
            var gc = GameController.I;
            var cat = gc.Cats[index];
            var cam = Camera.main;
            Vector2 p0 = cam.WorldToScreenPoint(cat.Position + Vector3.up * 0.25f * cat.Scale);
            Call("OnPress", p0);
            Call("OnMove", p0 + new Vector2(0f, 60f));
            var grab = (Vector3)typeof(GameController).GetField("_grabOffset", F).GetValue(gc);
            Vector3 target = CellWorld(new Vector2Int(x, z)) - grab - new Vector3(0f, 0f, 0.25f);
            _lastPos = cam.WorldToScreenPoint(target);
            Call("OnMove", _lastPos);
            typeof(GameController).GetField("_wasDown", F).SetValue(gc, false);
            return $"holding {cat.Def.name} valid={(bool)typeof(GameController).GetField("_previewValid", F).GetValue(gc)}";
        }

        public static string Release()
        {
            Call("OnRelease", _lastPos);
            return "released";
        }

        public static string SolveAllButOne()
        {
            var gc = GameController.I;
            string s = "";
            for (int i = 0; i < gc.Cats.Count - 1; i++) s += DragCatToSolution(i) + "\n";
            return s;
        }

        public static string Tap(string kind, int flap, int x, int z)
        {
            var gc = GameController.I;
            var t = new GameObject("probe").AddComponent<TapTag>();
            t.Kind = (TapKind)System.Enum.Parse(typeof(TapKind), kind);
            t.Flap = flap;
            t.Cell = new Vector2Int(x, z);
            typeof(GameController).GetMethod("HandleTap", F).Invoke(gc, new object[] { t });
            Object.Destroy(t.gameObject);
            return $"paws left {gc.Board.pawsLeft}/{gc.Board.pawsTotal}";
        }
    }
}
