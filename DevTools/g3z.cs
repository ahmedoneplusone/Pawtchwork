using Pawtchwork;
using UnityEngine;
// undo the kitten + own-cat tests: 11-5 back to not done, the test cat gone (first launch asks again),
// and any letter that only the 11-5 win announced goes back to locked
string before = "";
for (int c = 0; c < Cast.All.Length; c++) before += SaveData.Letter(c);
PlayerPrefs.DeleteKey("paw.done.11-5");
PlayerPrefs.DeleteKey("paw.stars.11-5");
foreach (var k in new[] { "paw.own.coat", "paw.own.name", "paw.own.born", "paw.own.asked", "paw.pets.30" }) PlayerPrefs.DeleteKey(k);
var naps = Memories.Naps(out _);
for (int c = 0; c < Cast.All.Length; c++)
    if (SaveData.Letter(c) == 1 && !Memories.LetterOpen(c, naps)) PlayerPrefs.DeleteKey("paw.letter." + c);
PlayerPrefs.Save();
string after = "";
for (int c = 0; c < Cast.All.Length; c++) after += SaveData.Letter(c);
"letters " + before + " -> " + after + "; 11-5 done " + SaveData.IsDone("11-5") + "; own " + SaveData.HasOwnCat + " asked " + SaveData.OwnAsked
