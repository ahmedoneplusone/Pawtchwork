using System.Runtime.InteropServices;

namespace Pawtchwork
{
    // One gentle reminder a day (early evening), off unless switched on in Settings. iPhone only for now.
    public static class Notify
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void _PawNotifySet(string title, string text, int hour, int minute);
        [DllImport("__Internal")] static extern void _PawNotifyClear();
        [DllImport("__Internal")] static extern int _PawNotifyState();
        public static bool Supported => true;
        public static bool Refused => _PawNotifyState() == 2;
        public static void Apply()
        {
            if (SaveData.Reminder) _PawNotifySet("Nyatto", Loc.T("The cats are getting sleepy. Come and tuck them in!"), 19, 0);
            else _PawNotifyClear();
        }
#else
        public static bool Supported => false;
        public static bool Refused => false;
        public static void Apply() { }
#endif
    }
}
