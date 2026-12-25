using Pawtchwork;
using UnityEngine;
// test: Mochi gets 30 pets for a moment (her letter opens), and level 2-4 (the seashell) starts; g1z.cs puts it all back
PlayerPrefs.SetInt("paw.test.pets0", SaveData.Pets(0));
PlayerPrefs.SetInt("paw.pets.0", 30);
GameController.I.StartLevel(13);
"pets0 was " + PlayerPrefs.GetInt("paw.test.pets0") + ", 2-4 done " + SaveData.IsDone("2-4") + ", letter0 " + SaveData.Letter(0)
