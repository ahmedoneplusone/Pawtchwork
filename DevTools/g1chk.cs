using Pawtchwork;
using UnityEngine;
string r = "gift levels: ";
for (int g = 0; g < Memories.Gifts.Length; g++) r += Memories.GiftLevelId(g) + (Memories.Found(g) ? "+ " : "- ");
r
