using System;
using System.IO;
using System.Linq;
using ICSharpCode.Decompiler;
using ICSharpCode.Decompiler.CSharp;
using ICSharpCode.Decompiler.Metadata;

class P
{
    static void Main(string[] args)
    {
        var dec = new CSharpDecompiler(args[0], new DecompilerSettings(ICSharpCode.Decompiler.CSharp.LanguageVersion.Latest)
        { ThrowOnAssemblyResolveErrors = false });
        foreach (var t in dec.TypeSystem.MainModule.TypeDefinitions)
        {
            if (t.FullName != args[1]) continue;
            foreach (var m in t.Methods)
            {
                if (m.Name != args[2]) continue;
                try
                {
                    Console.WriteLine("=== " + t.FullName + "." + m.Name + " ===");
                    string s = dec.DecompileAsString(m.MetadataToken);
                    Console.WriteLine(s.Length > 9000 ? s.Substring(0, 9000) : s);
                }
                catch (Exception e) { Console.Error.WriteLine("fallo: " + e.Message); }
            }
        }
    }
}
