using System;
using Pawtchwork;
// the title in Ramadan (20 Feb 2027), back from the wallpaper
Days.Override = new DateTime(2027, 2, 20);
if (GameController.I.WallView) GameController.I.LeaveWallpaper(); else GameController.I.GoToTitle();
Days.Now + " bday " + Days.BirthdayCat()
