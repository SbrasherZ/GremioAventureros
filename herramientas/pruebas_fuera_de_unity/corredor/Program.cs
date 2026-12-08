using System.Reflection; using NUnit.Framework;
// Runs [Test]/[TestCase] methods of a test dll by reflection; prints PASS/FAIL per test.
var dir = args[0]; var dllPath = args[1]; var filter = args.Length > 2 ? args[2] : "";
AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { foreach (var d in new[]{dir, @"C:\Program Files\Unity 6000.5.2f1\Editor\Data\Managed\UnityEngine"}) { var p = Path.Combine(d, new AssemblyName(e.Name).Name + ".dll"); if (File.Exists(p)) return Assembly.LoadFrom(p); } return null; };
var asm = Assembly.LoadFrom(dllPath); int pass = 0, fail = 0;
Type[] types; try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException ex) { types = ex.Types.Where(t => t != null).ToArray(); }
foreach (var t in types.Where(t => t.IsClass && !t.IsAbstract).OrderBy(t => t.FullName)) {
  if (filter != "" && !t.Name.Contains(filter)) continue;
  MethodInfo[] ms; try { ms = t.GetMethods(); } catch { continue; }
  var setup = ms.Where(m => m.GetCustomAttribute<SetUpAttribute>() != null).ToList();
  var tear = ms.Where(m => m.GetCustomAttribute<TearDownAttribute>() != null).ToList();
  var oneSetup = ms.Where(m => m.GetCustomAttribute<OneTimeSetUpAttribute>() != null).ToList();
  bool any = false; object inst = null;
  foreach (var m in ms.OrderBy(m => m.Name)) {
    var cases = m.GetCustomAttributes<TestCaseAttribute>().Select(c => c.Arguments).ToList();
    if (m.GetCustomAttribute<TestAttribute>() != null) cases.Add(Array.Empty<object>());
    var src = m.GetCustomAttribute<TestCaseSourceAttribute>();
    if (src != null) { try { var f = (object)t.GetField(src.SourceName, (BindingFlags)60) ?? t.GetProperty(src.SourceName,(BindingFlags)60) ?? (object)t.GetMethod(src.SourceName,(BindingFlags)60);
        var en = f is FieldInfo fi ? fi.GetValue(null) : f is PropertyInfo pi ? pi.GetValue(null) : ((MethodInfo)f).Invoke(null, null);
        foreach (var o in (System.Collections.IEnumerable)en) cases.Add(o is object[] oa ? oa : o is TestCaseData d ? d.Arguments : new[] { o }); } catch { } }
    if (cases.Count == 0) continue;
    if (!any) { any = true; try { inst = Activator.CreateInstance(t); foreach (var s in oneSetup) s.Invoke(inst, null); } catch (Exception e) { Console.WriteLine($"FAIL {t.Name}.<fixture> {Inner(e)}"); fail++; break; } }
    foreach (var a in cases) {
      var name = $"{t.Name}.{m.Name}" + (a.Length > 0 ? "(" + string.Join(",", a) + ")" : "");
      try { foreach (var s in setup) s.Invoke(inst, null); object r = null; var task = Task.Run(() => r = m.Invoke(inst, Conv(m, a))); if (!task.Wait(20000)) throw new TimeoutException("over 20 s"); if (r is System.Collections.IEnumerator) throw new Exception("coroutine test skipped"); pass++; Console.WriteLine("PASS " + name); }
      catch (Exception e) { if (e is AggregateException ag) e = ag.InnerException; fail++; Console.WriteLine($"FAIL {name} {Inner(e)}"); }
      finally { foreach (var s in tear) try { s.Invoke(inst, null); } catch { } }
    }
  }
}
Console.WriteLine($"TOTAL pass {pass} fail {fail}");
static string Inner(Exception e) { while (e is TargetInvocationException && e.InnerException != null) e = e.InnerException; return (e.GetType().Name + ": " + e.Message).Replace("\n", " ").Substring(0, Math.Min(200, (e.GetType().Name + ": " + e.Message).Length)); }
static object[] Conv(MethodInfo m, object[] a) { var ps = m.GetParameters(); var r = new object[ps.Length]; for (int i = 0; i < ps.Length; i++) { var v = i < a.Length ? a[i] : ps[i].DefaultValue; r[i] = v == null || ps[i].ParameterType.IsInstanceOfType(v) ? v : ps[i].ParameterType.IsEnum ? Enum.ToObject(ps[i].ParameterType, v) : Convert.ChangeType(v, ps[i].ParameterType); } return r; }
