using System.Reflection;
using Pawtchwork;
// start a dream on every cat that is asleep right now (to look at the bubbles)
var start = typeof(CatView).GetMethod("StartDream", BindingFlags.NonPublic | BindingFlags.Instance);
int n = 0;
var icons = new[] { TexGen.Icon.Heart, TexGen.Icon.Yarn, TexGen.Icon.Sun, TexGen.Icon.Paw, TexGen.Icon.Sparkle };
foreach (var c in GameController.I.Cats) { start.Invoke(c, new object[] { icons[n % icons.Length] }); n++; }
"dreams started: " + n + " state " + GameController.I.Current
