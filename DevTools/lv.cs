using Pawtchwork; string r = ""; for (int i = 0; i < LevelData.All.Length && r.Length < 60; i++) if (LevelData.All[i].paws > 0) r += i + "(" + LevelData.All[i].id + ") "; r
