using Pawtchwork;
// pretend the first N levels are finished (arg.txt = N), with mixed stars
int n = int.Parse(System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim());
for (int i = 0; i < n && i < LevelData.All.Length; i++) SaveData.MarkDone(LevelData.All[i].id, 1 + (i * 7 + 2) % 3);
"done " + SaveData.DoneCount() + " of " + LevelData.All.Length
