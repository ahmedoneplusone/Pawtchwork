using System.Reflection;
var ui = Pawtchwork.GameUI.I;
var m = typeof(Pawtchwork.GameUI).GetMethod("ShowSettings", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
m.Invoke(ui, new object[] { true });
"ok"
