using UnityEngine;
using System.Reflection;
var sb = new System.Text.StringBuilder();
var t = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.UIElements.UIToolkitProjectSettings");
if (t == null) foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies()) { t = asm.GetType("UnityEditor.UIElements.UIToolkitProjectSettings"); if (t != null) break; }
foreach (var m in t.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
    sb.Append("\n" + m.MemberType + " " + m.Name);
sb.ToString()
