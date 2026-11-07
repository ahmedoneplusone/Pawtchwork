using UnityEngine;

namespace Pawtchwork
{
    // Marks a wish bubble so a tap on it can show the explanation card.
    public sealed class WishTag : MonoBehaviour
    {
        public CatView Cat;
        public Wish Wish;

        public void Set(CatView cat, Wish wish)
        {
            Cat = cat;
            Wish = wish;
        }
    }
}
