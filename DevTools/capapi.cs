using System.Linq;
var t = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).FirstOrDefault(x => x.FullName == "UnityEditor.iOS.Xcode.ProjectCapabilityManager");
if (t == null) return "no ProjectCapabilityManager";
string s = t.Assembly.GetName().Name + " | ctors: " + string.Join(" ; ", t.GetConstructors().Select(c => string.Join(",", c.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name))));
s += " | AddiCloud: " + string.Join(" ; ", t.GetMethods().Where(m => m.Name == "AddiCloud").Select(m => string.Join(",", m.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name))));
var pbx = t.Assembly.GetType("UnityEditor.iOS.Xcode.PBXProject");
s += " | GetUnityMainTargetGuid=" + (pbx != null && pbx.GetMethod("GetUnityMainTargetGuid") != null);
return s;
