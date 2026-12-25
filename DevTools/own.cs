using Pawtchwork;
// arg.txt: 1 = pretend the full game is bought (for editor checks), 0 = not bought
SaveData.FullGame = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim() == "1";
"owned=" + Shop.Owned + " paid levels=" + Shop.PaidLevels + " chapters=" + Shop.PaidChapters
