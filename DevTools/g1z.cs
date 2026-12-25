using Pawtchwork;
using UnityEngine;
// undo g1a.cs: Mochi's pets and her letter as they were (level 2-4 was already finished before the test, so it stays)
PlayerPrefs.SetInt("paw.pets.0", PlayerPrefs.GetInt("paw.test.pets0", 0));
PlayerPrefs.DeleteKey("paw.test.pets0");
PlayerPrefs.DeleteKey("paw.letter.0");
PlayerPrefs.Save();
"restored: pets0 " + SaveData.Pets(0) + ", 2-4 done " + SaveData.IsDone("2-4") + ", letter0 " + SaveData.Letter(0)
