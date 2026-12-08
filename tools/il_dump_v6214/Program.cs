// il_dump_v6214 — DESENSAMBLADOR COMPLETO de un método del tML real.
//   dotnet il_dump_v6214.dll <TipoCompleto> <Método>      («.ctor» = constructor)
//   dotnet il_dump_v6214.dll ~<texto>                      (lista los tipos que lo contienen)
// Imprime TODOS los opcodes (con operando resuelto: campos, métodos, strings).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

class IlDump
{
    static Dictionary<short, OpCode> ops = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.FieldType == typeof(OpCode)).Select(f => (OpCode)f.GetValue(null))
        .ToDictionary(o => o.Value);

    static Type[] Tipos(Assembly a)
    {
        try { return a.GetTypes(); }
        catch (ReflectionTypeLoadException e) { return e.Types.Where(t => t != null).ToArray(); }
    }

    static string Nombre(Type t)
    {
        if (t == null) return "?";
        if (t.IsGenericType) return t.Name.Split('`')[0] + "<" + string.Join(",", t.GetGenericArguments().Select(Nombre)) + ">";
        return t.Name;
    }

    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            string n = new AssemblyName(e.Name).Name + ".dll";
            string r = Directory.EnumerateFiles("/tmp/tml/Libraries", n, SearchOption.AllDirectories).FirstOrDefault();
            return r != null ? Assembly.LoadFrom(r) : null;
        };
        // todos los ensamblados: el del juego y sus bibliotecas (ReLogic…)
        List<Assembly> ensamblados = new List<Assembly>();
        ensamblados.Add(Assembly.LoadFrom("/tmp/tml/tModLoader.dll"));
        foreach (string f in Directory.EnumerateFiles("/tmp/tml/Libraries", "*.dll", SearchOption.AllDirectories))
        {
            try { ensamblados.Add(Assembly.LoadFrom(f)); } catch { }
        }

        // ~texto: BUSCAR tipos por nombre
        if (args[0].StartsWith("~"))
        {
            string bus = args[0].Substring(1);
            foreach (Assembly a in ensamblados)
                foreach (Type x in Tipos(a))
                    if (x.FullName != null && x.FullName.Contains(bus))
                        Console.WriteLine(a.GetName().Name + "  ·  " + x.FullName);
            return;
        }

        // !Tipo: LISTAR los constructores de un tipo
        if (args[0].StartsWith("!"))
        {
            Type lt = null;
            foreach (Assembly a in ensamblados) { lt = Tipos(a).FirstOrDefault(x => x.FullName == args[0].Substring(1)); if (lt != null) break; }
            if (lt == null) { Console.WriteLine("TIPO NO ENCONTRADO"); return; }
            Console.WriteLine("¿es estructura? " + lt.IsValueType + " · ¿es clase? " + lt.IsClass + " · público " + lt.IsPublic + " · anidado " + lt.IsNested
                + (lt.IsNested ? (" (" + (lt.IsNestedPublic ? "público" : lt.IsNestedPrivate ? "privado" : "interno") + ")") : ""));
            foreach (var c in lt.GetConstructors(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                Console.WriteLine((c.IsStatic ? "static " : c.IsPublic ? "public " : "no-público ") + ".ctor("
                    + string.Join(", ", c.GetParameters().Select(p => Nombre(p.ParameterType) + " " + p.Name)) + ")");
            return;
        }

        // %Tipo: LISTAR los campos de un tipo (visibilidad y tipo)
        if (args[0].StartsWith("%"))
        {
            Type lt = null;
            foreach (Assembly a in ensamblados) { lt = Tipos(a).FirstOrDefault(x => x.FullName == args[0].Substring(1)); if (lt != null) break; }
            if (lt == null) { Console.WriteLine("TIPO NO ENCONTRADO"); return; }
            foreach (var x in lt.GetFields(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).OrderBy(x => x.Name))
                Console.WriteLine((x.IsPublic ? "public " : x.IsPrivate ? "private " : x.IsAssembly ? "internal " : x.IsFamily ? "protected " : "? ")
                    + Nombre(x.FieldType) + " " + x.Name);
            return;
        }

        // #Tipo: LISTAR los métodos de un tipo
        if (args[0].StartsWith("#"))
        {
            Type lt = null;
            foreach (Assembly a in ensamblados) { lt = Tipos(a).FirstOrDefault(x => x.FullName == args[0].Substring(1)); if (lt != null) break; }
            if (lt == null) { Console.WriteLine("TIPO NO ENCONTRADO"); return; }
            foreach (var x in lt.GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).OrderBy(x => x.Name))
                Console.WriteLine((x.IsPublic ? "public " : x.IsPrivate ? "private " : x.IsAssembly ? "internal " : x.IsFamily ? "protected " : "? ")
                    + x.Name + "(" + string.Join(", ", x.GetParameters().Select(p => Nombre(p.ParameterType))) + ")");
            return;
        }

        Type t = null;
        Assembly laAsm = null;
        foreach (Assembly a in ensamblados)
        {
            t = Tipos(a).FirstOrDefault(x => x.FullName == args[0]);
            if (t != null) { laAsm = a; break; }
        }
        if (t == null) { Console.WriteLine("TIPO NO ENCONTRADO: " + args[0]); return; }

        var candidatos = t.GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(m => m.Name == args[1]).Cast<MethodBase>().ToList();
        if (args[1] == ".ctor")
            candidatos.AddRange(t.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Cast<MethodBase>());
        if (candidatos.Count == 0) { Console.WriteLine("MÉTODO NO ENCONTRADO: " + args[1]); return; }

        foreach (var m in candidatos)
        {
            string[] ps = m.GetParameters().Select(p => Nombre(p.ParameterType) + " " + p.Name).ToArray();
            Console.WriteLine("// ensamblado: " + laAsm.GetName().Name);
            Console.WriteLine("== " + t.Name + "::" + m.Name + "(" + string.Join(", ", ps) + ")");
            var cuerpo = m.GetMethodBody();
            if (cuerpo == null) { Console.WriteLine("   (sin cuerpo)"); continue; }
            byte[] il = cuerpo.GetILAsByteArray();
            // #llamadores: ¿quién llama a este método? (busca su token tras call/callvirt)
            if (Environment.GetEnvironmentVariable("LLAMADORES") == "1")
            {
                int tok = m.MetadataToken;
                byte[] patron = new byte[] { 0, (byte)tok, (byte)(tok >> 8), (byte)(tok >> 16), (byte)(tok >> 24) };
                foreach (Assembly a in ensamblados)
                    foreach (Type x in Tipos(a))
                    {
                        MethodBase[] ms;
                        try { ms = x.GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Cast<MethodBase>().ToArray(); }
                        catch { continue; }
                        foreach (MethodBase mb in ms)
                        {
                            byte[] b; try { b = mb.GetMethodBody()?.GetILAsByteArray(); } catch { continue; }
                            if (b == null) continue;
                            for (int k = 0; k < b.Length - 4; k++)
                                if ((b[k] == 0x28 || b[k] == 0x6F) && b[k + 2] == patron[2] && b[k + 3] == patron[3] && b[k + 4] == patron[4] && b[k + 1] == patron[1])
                                { Console.WriteLine("  " + x.FullName + "::" + mb.Name); break; }
                        }
                    }
                continue;
            }
            int i = 0;
            while (i < il.Length)
            {
                int off = i;
                short v = il[i++];
                if (v == 0xFE) v = (short)(0xFE00 | il[i++]);
                var op = ops[v];
                string arg = "";
                switch (op.OperandType)
                {
                    case OperandType.InlineNone: break;
                    case OperandType.ShortInlineBrTarget: arg = "IL_" + (i + 1 + (sbyte)il[i]).ToString("X4"); i += 1; break;
                    case OperandType.InlineBrTarget: arg = "IL_" + (i + 4 + BitConverter.ToInt32(il, i)).ToString("X4"); i += 4; break;
                    case OperandType.ShortInlineI: arg = ((sbyte)il[i]).ToString(); i += 1; break;
                    case OperandType.ShortInlineVar: arg = il[i].ToString(); i += 1; break;
                    case OperandType.InlineVar: arg = BitConverter.ToUInt16(il, i).ToString(); i += 2; break;
                    case OperandType.InlineI: arg = BitConverter.ToInt32(il, i).ToString(); i += 4; break;
                    case OperandType.InlineI8: arg = BitConverter.ToInt64(il, i).ToString(); i += 8; break;
                    case OperandType.ShortInlineR: arg = BitConverter.ToSingle(il, i).ToString(); i += 4; break;
                    case OperandType.InlineR: arg = BitConverter.ToDouble(il, i).ToString(); i += 8; break;
                    case OperandType.InlineString: arg = "\"" + m.Module.ResolveString(BitConverter.ToInt32(il, i)) + "\""; i += 4; break;
                    case OperandType.InlineSwitch:
                        {
                            // N destinos de 4 bytes, relativos al final de la tabla
                            int n = BitConverter.ToInt32(il, i); i += 4;
                            int fin = i + 4 * n;
                            var xs = new List<string>();
                            for (int k = 0; k < n; k++) { xs.Add("IL_" + (fin + BitConverter.ToInt32(il, i)).ToString("X4")); i += 4; }
                            arg = "(" + n + ") " + string.Join(" ", xs);
                        }
                        break;
                    case OperandType.InlineField:
                    case OperandType.InlineMethod:
                    case OperandType.InlineType:
                    case OperandType.InlineTok:
                        int tk = BitConverter.ToInt32(il, i); i += 4;
                        try
                        {
                            // el contexto genérico (Asset`1, List`1…): sin él
                            // ResolveMethod falla y el nombre queda «(?)»
                            Type[] gc = m.DeclaringType != null && m.DeclaringType.IsGenericType
                                ? m.DeclaringType.GetGenericArguments() : null;
                            Type[] mg = m.IsGenericMethod ? m.GetGenericArguments() : null;
                            if (op.OperandType == OperandType.InlineField)
                            {
                                FieldInfo f;
                                try { f = m.Module.ResolveField(tk, gc, mg); }
                                catch { f = m.Module.ResolveField(tk); }
                                arg = Nombre(f.DeclaringType) + "::" + f.Name;
                            }
                            else if (op.OperandType == OperandType.InlineMethod)
                            {
                                MethodBase mm;
                                try { mm = m.Module.ResolveMethod(tk, gc, mg); }
                                catch { mm = m.Module.ResolveMethod(tk); }
                                arg = Nombre(mm.DeclaringType) + "::" + mm.Name;
                            }
                            else { var tt = m.Module.ResolveType(tk, gc, mg); arg = Nombre(tt); }
                        }
                        catch (Exception e) { arg = "(?) " + e.GetType().Name + " tok=0x" + tk.ToString("X8"); }
                        break;
                }
                Console.WriteLine("  IL_" + off.ToString("X4") + ":  " + op.Name.PadRight(14) + arg);
            }
        }
    }
}
