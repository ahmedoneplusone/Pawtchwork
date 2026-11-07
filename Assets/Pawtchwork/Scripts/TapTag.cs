using UnityEngine;

namespace Pawtchwork
{
    public enum TapKind { Clutter, Ghost, FlapOpen, FlapClose }

    // Marks tappable board things (clutter, tidied-clutter ghosts, flap tabs).
    public sealed class TapTag : MonoBehaviour
    {
        public TapKind Kind;
        public Vector2Int Cell;
        public int Flap = -1;
    }
}
