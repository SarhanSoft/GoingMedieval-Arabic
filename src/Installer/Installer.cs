// Going Medieval Arabic Installer.
// Patches the user's own copy of the game so Arabic text is shaped, ordered and wrapped correctly.
// No game code is shipped: the tool rewrites the user's files in place and keeps backups (*.orig).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Win32;
using Mono.Cecil;
using Mono.Cecil.Cil;

static class Installer
{
    const string GameFolder = "Going Medieval";
    const string ModFolderName = "Arabic Localization Mod";

    static int Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            string p = Path.Combine(AppDir(), new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(p) ? Assembly.LoadFrom(p) : null;
        };
        try { return Run(args); }
        catch (Exception ex)
        {
            Console.WriteLine();
            Console.WriteLine("ERROR: " + ex.Message);
            Console.WriteLine("Nothing was left half-done if the message says so; otherwise run Uninstall, then Steam > Verify integrity of game files.");
            Pause();
            return 1;
        }
    }

    static string AppDir() { return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location); }

    static void Pause() { if (!Console.IsInputRedirected) { Console.WriteLine("Press Enter to close."); Console.ReadLine(); } }

    static int Run(string[] args)
    {
        bool uninstall = args.Any(a => a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase));
        string pathArg = args.FirstOrDefault(a => !a.StartsWith("/"));
        Console.WriteLine("Going Medieval - Arabic Installer");
        Console.WriteLine("---------------------------------");
        string managed = FindManaged(pathArg);
        if (managed == null) { Console.WriteLine("Could not find Going Medieval. Run: Install.exe \"D:\\path\\to\\Going Medieval\""); Pause(); return 2; }
        Console.WriteLine("Game: " + managed);
        if (Process.GetProcessesByName("Going Medieval").Length > 0)
        {
            Console.WriteLine("Going Medieval is running. Close the game and run this again.");
            Pause(); return 3;
        }
        if (uninstall) { Uninstall(managed); Pause(); return 0; }
        Install(managed);
        Console.WriteLine();
        Console.WriteLine("Done. Start the game, open Settings > Language and choose Arabic.");
        Console.WriteLine("After a game update, run this installer again.");
        Pause();
        return 0;
    }

    static string FindManaged(string given)
    {
        var roots = new List<string>();
        if (given != null) { roots.Add(given); }
        try
        {
            string steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            if (steam != null)
            {
                roots.Add(Path.Combine(steam, "steamapps", "common", GameFolder));
                string vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdf))
                    foreach (string line in File.ReadAllLines(vdf))
                    {
                        string t = line.Trim();
                        if (t.StartsWith("\"path\""))
                        {
                            string[] q = t.Split(new[] { '"' });
                            if (q.Length >= 4) roots.Add(Path.Combine(q[3].Replace("\\\\", "\\"), "steamapps", "common", GameFolder));
                        }
                    }
            }
        }
        catch { }
        roots.Add(@"C:\Program Files (x86)\Steam\steamapps\common\" + GameFolder);
        foreach (string r in roots)
        {
            string m = Path.Combine(r, "Going Medieval_Data", "Managed");
            if (File.Exists(Path.Combine(m, "Assembly-CSharp.dll"))) return m;
            if (File.Exists(Path.Combine(r, "Assembly-CSharp.dll"))) return r;
        }
        return null;
    }

    static bool IsPatched(string dll)
    {
        using (var a = AssemblyDefinition.ReadAssembly(dll))
            return a.MainModule.AssemblyReferences.Any(r => r.Name == "ArabicFont");
    }

    // Keep a clean backup of the game file. A game update replaces the file with a clean one, so the backup is refreshed.
    static string EnsureBackup(string managed, string name)
    {
        string cur = Path.Combine(managed, name), bak = cur + ".orig";
        if (!IsPatched(cur)) { File.Copy(cur, bak, true); return bak; }
        if (!File.Exists(bak)) throw new Exception(name + " is already patched but its backup (" + name + ".orig) is missing. In Steam run Verify integrity of game files, then run this installer again.");
        return bak;
    }

    static void Install(string managed)
    {
        string fontDll = Path.Combine(AppDir(), "ArabicFont.dll");
        if (!File.Exists(fontDll)) throw new Exception("ArabicFont.dll was not found next to the installer. Extract the whole zip first.");
        string acBak = EnsureBackup(managed, "Assembly-CSharp.dll");
        string tmBak = EnsureBackup(managed, "Unity.TextMeshPro.dll");
        File.Copy(fontDll, Path.Combine(managed, "ArabicFont.dll"), true);

        var res = new DefaultAssemblyResolver(); res.AddSearchDirectory(managed);
        var rp = new ReaderParameters { AssemblyResolver = res };
        var ar = AssemblyDefinition.ReadAssembly(fontDll);
        TypeDefinition at = ar.MainModule.GetType("ArabicFont");

        var asm = AssemblyDefinition.ReadAssembly(acBak, rp);
        Func<string, MethodReference> imp = n => asm.MainModule.ImportReference(at.Methods.First(x => x.Name == n));

        // 1) install the Arabic fallback font when the language changes
        var m = Need(asm, "NSMedieval.UI.FontFallbackSwitcher").Methods.First(x => x.Name == "OnLanguageChange");
        var il = m.Body.GetILProcessor(); var first = m.Body.Instructions[0];
        il.InsertBefore(first, il.Create(OpCodes.Ldarg_1));
        il.InsertBefore(first, il.Create(OpCodes.Call, imp("Init")));

        // 2) switch off the built-in right-to-left fixes (they reverse text twice)
        var rf = Need(asm, "I2.Loc.LocalizationManager").Methods.First(x => x.Name == "ApplyRTLfix" && x.Parameters.Count == 3);
        var il2 = rf.Body.GetILProcessor(); var f2 = rf.Body.Instructions[0];
        il2.InsertBefore(f2, il2.Create(OpCodes.Ldarg_0));
        il2.InsertBefore(f2, il2.Create(OpCodes.Call, imp("Skip")));
        il2.InsertBefore(f2, il2.Create(OpCodes.Brfalse, f2));
        il2.InsertBefore(f2, il2.Create(OpCodes.Ldarg_0));
        il2.InsertBefore(f2, il2.Create(OpCodes.Ret));
        var rt = Need(asm, "I2.Loc.I2Utils").Methods.First(x => x.Name == "ReverseText");
        var il5 = rt.Body.GetILProcessor(); var f5 = rt.Body.Instructions[0];
        il5.InsertBefore(f5, il5.Create(OpCodes.Ldarg_0));
        il5.InsertBefore(f5, il5.Create(OpCodes.Ret));

        // 3) mirror text alignment for Arabic
        var ia = Need(asm, "I2.Loc.LocalizeTarget_TextMeshPro_Label").Methods.First(x => x.Name == "InitAlignment_TMPro");
        var il3 = ia.Body.GetILProcessor();
        var ret = ia.Body.Instructions.Last(x => x.OpCode == OpCodes.Ret);
        var skipI = il3.Create(OpCodes.Nop);
        var firstI = il3.Create(OpCodes.Ldarg_0);
        foreach (var ins in ia.Body.Instructions.ToList()) if (ins.Operand == ret) ins.Operand = firstI;
        il3.InsertBefore(ret, firstI);
        il3.InsertBefore(ret, il3.Create(OpCodes.Brtrue, skipI));
        il3.InsertBefore(ret, il3.Create(OpCodes.Ldarg_3));
        il3.InsertBefore(ret, il3.Create(OpCodes.Ldarg_1));
        il3.InsertBefore(ret, il3.Create(OpCodes.Call, imp("Mirror")));
        il3.InsertBefore(ret, il3.Create(OpCodes.Stind_I4));
        il3.InsertBefore(ret, skipI);

        var tmp = AssemblyDefinition.ReadAssembly(tmBak, rp);
        var proc = tmp.MainModule.ImportReference(at.Methods.First(x => x.Name == "Process"));
        var tt = Need(tmp, "TMPro.TMP_Text");
        var targets = new List<MethodDefinition>();
        targets.Add(tt.Properties.First(x => x.Name == "text").SetMethod);
        targets.Add(tt.Methods.First(x => x.Name == "SetText" && x.Parameters.Count == 2
            && x.Parameters[0].ParameterType.FullName == "System.String" && x.Parameters[1].ParameterType.FullName == "System.Boolean"));
        foreach (var setter in targets)
        {
            var il4 = setter.Body.GetILProcessor(); var f4 = setter.Body.Instructions[0];
            il4.InsertBefore(f4, il4.Create(OpCodes.Ldarg_0));
            il4.InsertBefore(f4, il4.Create(OpCodes.Ldarg_1));
            il4.InsertBefore(f4, il4.Create(OpCodes.Call, proc));
            il4.InsertBefore(f4, il4.Create(OpCodes.Starg_S, setter.Parameters[0]));
        }

        // write both files only after both patches were built
        string acOut = Path.Combine(managed, "Assembly-CSharp.dll"), tmOut = Path.Combine(managed, "Unity.TextMeshPro.dll");
        asm.Write(acOut);
        tmp.Write(tmOut);
        Console.WriteLine("Patched Assembly-CSharp.dll and Unity.TextMeshPro.dll (backups: *.orig).");

        InstallMod();
    }

    static TypeDefinition Need(AssemblyDefinition a, string name)
    {
        var t = a.MainModule.GetType(name);
        if (t == null) throw new Exception("This game version has no " + name + ". The game was probably updated; check for a newer installer.");
        return t;
    }

    static void InstallMod()
    {
        string src = Path.Combine(AppDir(), ModFolderName);
        if (!Directory.Exists(src)) { Console.WriteLine("Mod folder not found next to the installer; install the translation from the Workshop instead."); return; }
        string mods = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Foxy Voxel", "Going Medieval", "Mods");
        string dst = Path.Combine(mods, ModFolderName);
        CopyDir(src, dst);
        Console.WriteLine("Translation mod copied to: " + dst);
    }

    static void CopyDir(string s, string d)
    {
        Directory.CreateDirectory(d);
        foreach (string f in Directory.GetFiles(s)) File.Copy(f, Path.Combine(d, Path.GetFileName(f)), true);
        foreach (string sub in Directory.GetDirectories(s)) CopyDir(sub, Path.Combine(d, Path.GetFileName(sub)));
    }

    static void Uninstall(string managed)
    {
        foreach (string n in new[] { "Assembly-CSharp.dll", "Unity.TextMeshPro.dll" })
        {
            string cur = Path.Combine(managed, n), bak = cur + ".orig";
            if (File.Exists(bak) && IsPatched(cur)) { File.Copy(bak, cur, true); Console.WriteLine("Restored " + n); }
            if (File.Exists(bak)) File.Delete(bak);
        }
        string f = Path.Combine(managed, "ArabicFont.dll");
        if (File.Exists(f)) File.Delete(f);
        Console.WriteLine("Original game files restored. The translation mod folder was left in place.");
    }
}
