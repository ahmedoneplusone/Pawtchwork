using UnityEngine;
using UnityEngine.UIElements;
// experiment: can UI Toolkit's Advanced Text Generator draw shaped text into a texture?
var old = GameObject.Find("AtgTest");
if (old != null) Object.Destroy(old);
var go = new GameObject("AtgTest");
var rt = new RenderTexture(1024, 512, 0, RenderTextureFormat.ARGB32);
rt.name = "AtgRT";
var ps = ScriptableObject.CreateInstance<PanelSettings>();
ps.targetTexture = rt;
ps.clearColor = true;
ps.colorClearValue = new Color(1f, 1f, 1f, 1f);
ps.scaleMode = PanelScaleMode.ConstantPixelSize;
var doc = go.AddComponent<UIDocument>();
doc.panelSettings = ps;
var root = doc.rootVisualElement;
string[] fonts = { "Nirmala UI", "Nirmala UI", "Segoe UI", "Leelawadee UI", "Segoe UI" };
string[] texts = { "नमस्ते! बिल्ली को धूप में सोना है।", "বিড়ালটি রোদে ঘুমাতে চায়।", "القطة Mochi تريد النوم في الشمس 3", "แมวอยากนอนในแสงแดด น้ำ ปี่", "Plain English, standard generator" };
string report = "";
for (int i = 0; i < texts.Length; i++)
{
    var l = new Label(texts[i]);
    var f = Font.CreateDynamicFontFromOSFont(fonts[i], 48);
    l.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(f));
    l.style.fontSize = 48;
    l.style.color = Color.black;
    if (i < 4) l.style.unityTextGenerator = new StyleEnum<TextGeneratorType>(TextGeneratorType.Advanced);
    if (i == 2) l.languageDirection = LanguageDirection.RTL;
    root.Add(l);
    report += fonts[i] + (f != null ? " ok; " : " MISSING; ");
}
report
