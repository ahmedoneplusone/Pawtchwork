using UnityEngine;
using System.Linq;
using System.Reflection;
// where is the "Enable Advanced Text Generator" project setting, and which characters do the game's fonts lack?
var sb = new System.Text.StringBuilder();
foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
{
    System.Type[] types;
    try { types = asm.GetTypes(); } catch { continue; }
    foreach (var t in types)
    {
        if (!t.FullName.Contains("UIToolkitProjectSettings") && !t.FullName.Contains("UIToolkitSettings")) continue;
        sb.Append("\nTYPE " + t.FullName + " @ " + asm.GetName().Name);
        foreach (var m in t.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            if (m.Name.ToLower().Contains("advanced") || m.Name.ToLower().Contains("atg") || m.Name.ToLower().Contains("icu")) sb.Append("\n   " + m.MemberType + " " + m.Name);
    }
}
string[] tests = { "es ¡¿ñáéíóúü", "pt ãõçêâôà", "fr àâçéèêëîïôœùû", "de äöüßÄÖÜ", "it àèéìòù", "tr ğşıİçöü", "pl ąćęłńóśźż", "vi ạảấầắươđệ", "ru Абвг" };
foreach (var f in new[] { Pawtchwork.UiKit.Display, Pawtchwork.UiKit.Body })
{
    sb.Append("\nFONT " + f.name + " mode=" + f.atlasPopulationMode + " fallbacks=" + (f.fallbackFontAssetTable == null ? 0 : f.fallbackFontAssetTable.Count));
    foreach (var s in tests)
    {
        bool ok = f.HasCharacters(s.Substring(3), out var missing, true, false);
        sb.Append("\n   " + s.Substring(0, 2) + (ok ? " ok" : " missing " + (missing == null ? 0 : missing.Length)));
    }
}
sb.Append("\nOS fonts: " + string.Join(", ", Font.GetOSInstalledFontNames().Where(n => n.Contains("Nirmala") || n.Contains("Segoe UI") || n.Contains("YaHei") || n.Contains("Malgun") || n.Contains("Yu Gothic") || n.Contains("Leelawadee") || n.Contains("JhengHei")).Take(14)));
sb.ToString()
