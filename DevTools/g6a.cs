using System;
using Pawtchwork;
// find Ramadan / Eid days in 2027 (Umm al-Qura), then show the title on a winter birthday (cat 2, 2 January)
var c = new System.Globalization.UmAlQuraCalendar();
string r = "";
DateTime d = new DateTime(2027, 1, 1);
int last = -1;
for (int i = 0; i < 200; i++, d = d.AddDays(1))
{
    int m = c.GetMonth(d), dd = c.GetDayOfMonth(d);
    if (m != last && (m == 9 || m == 10 || m == 12)) r += d.ToString("yyyy-MM-dd") + "=" + m + "/" + dd + " ";
    if (m == 12 && dd == 10) r += "adha:" + d.ToString("yyyy-MM-dd") + " ";
    last = m;
}
Days.Override = new DateTime(2027, 1, 2);
GameController.I.GoToTitle();
r + "| bday " + Days.BirthdayCat() + " " + Days.Now + " " + Days.BirthdayText(2)
