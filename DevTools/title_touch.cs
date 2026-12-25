using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Pawtchwork;
// arg.txt: "<cat index> <seconds held>" - presses the real (simulated) mouse on that title cat, so TitleTouch runs as on a phone
var gc = GameController.I;
string[] a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim().Split(' ');
int idx = int.Parse(a[0]);
float hold = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
var mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
var cat = gc.Cats[idx];
Vector3 s3 = gc.Cam.WorldToScreenPoint(cat.Position);
Vector2 sp = new Vector2(s3.x, s3.y);
System.Collections.IEnumerator Run()
{
    InputSystem.QueueStateEvent(mouse, new MouseState { position = sp }.WithButton(MouseButton.Left, true));
    float t = 0f;
    while (t < hold) { t += Time.unscaledDeltaTime; InputSystem.QueueStateEvent(mouse, new MouseState { position = sp }.WithButton(MouseButton.Left, true)); yield return null; }
    InputSystem.QueueStateEvent(mouse, new MouseState { position = sp }.WithButton(MouseButton.Left, false));
}
gc.StartCoroutine(Run());
"pressing " + cat.name + " at " + sp + " for " + hold + " state " + gc.Current + " pointer " + (Pointer.current != null ? Pointer.current.name : "none")
