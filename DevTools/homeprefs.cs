using UnityEngine;
using Pawtchwork;
// cat home test: forget the "seen" count (the title's house shows its dot again) and set every piece out again
PlayerPrefs.DeleteKey("paw.home.seen");
foreach (var it in HomeDecor.All) PlayerPrefs.DeleteKey("paw.home.out." + it.id);
PlayerPrefs.Save();
"seen " + SaveData.HomeSeen + " unlocked " + HomeDecor.UnlockedCount() + " new " + HomeDecor.NewCount()
