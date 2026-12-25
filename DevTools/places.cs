using Pawtchwork;
// the place and time of the 4th and 8th level of every chapter (gift levels), and their cats' coats
string r = "";
for (int k = 0; k < 10; k++)
    foreach (int o in new[] { 3, 7 })
    {
        int i = k * 10 + o;
        var s = Setting.ForIndex(i);
        string coats = "";
        foreach (var c in LevelData.All[i].cats) coats += c.coat + ",";
        r += i + ":" + LevelData.All[i].id + " " + s.place + "/" + s.time + " [" + coats + "]  ";
    }
r
