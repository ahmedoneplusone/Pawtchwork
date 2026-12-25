using UnityEngine;
using System.Collections.Generic;
using Pawtchwork;
// Exercises SaveData.ExportProgress / MergeProgress on the editor's progress, then puts everything back as it was.
var all = LevelData.All;
var keep = new Dictionary<string, int>();
foreach (var l in all) { foreach (var k in new[] { "paw.done." + l.id, "paw.stars." + l.id }) if (PlayerPrefs.HasKey(k)) keep[k] = PlayerPrefs.GetInt(k); }
string keepReset = PlayerPrefs.GetString("paw.reset", null);
string keepDays = PlayerPrefs.GetString("paw.days", null);
bool keepIdx = PlayerPrefs.HasKey("paw.daysidx");
int keepTip = PlayerPrefs.GetInt("paw.tip.bulb", -1);
string testDay = "20260101";
int keepDay = PlayerPrefs.GetInt("paw.day." + testDay, -1);
var log = new List<string>();
try
{
    string a = SaveData.ExportProgress();
    log.Add("export len " + a.Length + " head " + a.Substring(0, Mathf.Min(60, a.Length)));
    // pick a level that's not done and one that's done with < 3 stars (or any done one)
    string notDone = null, done = null;
    foreach (var l in all) { if (!SaveData.IsDone(l.id) && notDone == null) notDone = l.id; if (SaveData.IsDone(l.id) && done == null) done = l.id; }
    if (notDone == null) { notDone = all[all.Length - 1].id; PlayerPrefs.DeleteKey("paw.done." + notDone); PlayerPrefs.DeleteKey("paw.stars." + notDone); }
    log.Add("notDone=" + notDone + " done=" + done + " stars(done)=" + (done != null ? SaveData.Stars(done) : -1));
    // 1. remote has an extra level (2 stars), a daily stamp and the bulb note
    string remote = "nyatto1|r=0|L=" + notDone + ":2|D=" + testDay + ":3|T=bulb";
    bool c1 = SaveData.MergeProgress(remote);
    log.Add("merge1 changed=" + c1 + " -> done=" + SaveData.IsDone(notDone) + " stars=" + SaveData.Stars(notDone) + " day=" + PlayerPrefs.GetInt("paw.day." + testDay, 0) + " tip=" + SaveData.TipSeen("bulb"));
    // 2. the same again: nothing new
    bool c2 = SaveData.MergeProgress(remote);
    log.Add("merge2 changed=" + c2);
    // 3. remote with fewer stars: local keeps the better
    bool c3 = SaveData.MergeProgress("nyatto1|r=0|L=" + notDone + ":1|D=|T=");
    log.Add("merge3 changed=" + c3 + " stars=" + SaveData.Stars(notDone));
    // 4. export round trip contains the new level and day
    string b = SaveData.ExportProgress();
    log.Add("export has level=" + b.Contains(notDone + ":2") + " day=" + b.Contains(testDay + ":3"));
    // 5. a reset made on another device later than ours: local levels go, remote ones come in
    long later = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 100;
    bool c5 = SaveData.MergeProgress("nyatto1|r=" + later + "|L=" + all[0].id + ":3|D=|T=");
    int doneNow = SaveData.DoneCount();
    log.Add("merge5 (newer reset) changed=" + c5 + " doneCount=" + doneNow + " first=" + SaveData.IsDone(all[0].id));
    // 6. a stale copy (older reset than ours): its levels are ignored
    bool c6 = SaveData.MergeProgress("nyatto1|r=5|L=" + notDone + ":3|D=|T=");
    log.Add("merge6 (stale) changed=" + c6 + " notDone done=" + SaveData.IsDone(notDone));
    // 7. junk is ignored
    log.Add("junk changed=" + SaveData.MergeProgress("hello") + "," + SaveData.MergeProgress(null));
}
finally
{
    foreach (var l in all) { PlayerPrefs.DeleteKey("paw.done." + l.id); PlayerPrefs.DeleteKey("paw.stars." + l.id); }
    foreach (var kv in keep) PlayerPrefs.SetInt(kv.Key, kv.Value);
    if (keepReset == null) PlayerPrefs.DeleteKey("paw.reset"); else PlayerPrefs.SetString("paw.reset", keepReset);
    if (keepDays == null) PlayerPrefs.DeleteKey("paw.days"); else PlayerPrefs.SetString("paw.days", keepDays);
    if (!keepIdx) PlayerPrefs.DeleteKey("paw.daysidx");
    if (keepTip < 0) PlayerPrefs.DeleteKey("paw.tip.bulb"); else PlayerPrefs.SetInt("paw.tip.bulb", keepTip);
    if (keepDay < 0) PlayerPrefs.DeleteKey("paw.day." + testDay); else PlayerPrefs.SetInt("paw.day." + testDay, keepDay);
    PlayerPrefs.Save();
}
log.Add("restored doneCount=" + SaveData.DoneCount());
return string.Join(" || ", log);
