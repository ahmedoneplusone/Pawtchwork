using Pawtchwork;
using UnityEngine;
// undo g1c.cs: level 2-8 back to not finished (only when it was not finished before the test), its gift unseen
if (PlayerPrefs.GetInt("paw.test.done28", 1) == 0) { PlayerPrefs.DeleteKey("paw.done.2-8"); PlayerPrefs.DeleteKey("paw.stars.2-8"); PlayerPrefs.DeleteKey("paw.giftSeen.3"); }
PlayerPrefs.DeleteKey("paw.test.done28");
PlayerPrefs.Save();
"2-8 done now: " + SaveData.IsDone("2-8")
