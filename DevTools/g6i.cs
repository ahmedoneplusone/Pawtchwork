using System;
using Pawtchwork;
// the title at Eid al-Fitr (10 March 2027) or in spring (arg: eid / spring)
string a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg6.txt").Trim();
Days.Override = a == "eid" ? new DateTime(2027, 3, 10) : new DateTime(2027, 4, 15);
GameUI.I.ShowTitle();
Days.Now + " bday " + Days.BirthdayCat()
