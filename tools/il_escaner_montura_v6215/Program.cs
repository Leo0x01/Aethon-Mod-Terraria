// il_escaner_montura_v6215 — EL CENSO DE LAS MONTURAS del tModLoader real.
//
//   dotnet il_escaner_montura_v6215.dll <NúmeroDeMontura>
//
// Recorre TODOS los métodos del ensamblado del juego y lista los que
// tocan una montura (un campo o método de Terraria.Mount, un campo de
// MountData, un gancho de MountLoader). De cada uno dice:
//   · qué miembros de Mount / MountData / MountLoader / ModMount lee,
//   · si el número de montura pedido aparece escrito a mano en su IL
//     (una rama «si la montura es LA Nº X»).
//
// v6.215 — nació para responder una sola pregunta con pruebas: ¿basta
// con copiar los datos de la escoba de bruja (la Nº 23, «WitchBroom»;
// la 49 es el tiburón de lava) para que una montura de mod se comporte
// igual, o el juego le tiene reglas escritas para su número?
// (Respuesta: le tiene — ver ESTADO_v6.215.md.)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

class Escaner
{
    static Dictionary<short, OpCode> ops = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.FieldType == typeof(OpCode)).Select(f => (OpCode)f.GetValue(null))
        .ToDictionary(o => o.Value);

    static Type[] Tipos(Assembly a)
    {
        try { return a.GetTypes(); }
        catch (ReflectionTypeLoadException e) { return e.Types.Where(t => t != null).ToArray(); }
    }

    // «--ids MountID 49 50»: el NOMBRE que el juego le da a cada número de una
    // tabla de identificadores (para saber a ciencia cierta qué montura es la 49)
    static void Ids(string[] args)
    {
        Type tabla = Juego().GetType("Terraria.ID." + args[1]) ?? throw new Exception("no existe Terraria.ID." + args[1]);
        var constantes = tabla.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral).Select(f => new { f.Name, V = f.GetRawConstantValue() }).ToList();
        foreach (string pedido in args.Skip(2))
        {
            // «~texto» → todas las constantes cuyo nombre contiene ese texto
            if (pedido.StartsWith("~"))
            {
                foreach (var c in constantes.Where(c => c.Name.Contains(pedido.Substring(1), StringComparison.OrdinalIgnoreCase)))
                    Console.WriteLine(args[1] + "." + c.Name + " = " + c.V);
                continue;
            }
            // un número → qué nombres lo llevan · un nombre → qué número es
            var porNombre = tabla.GetFields(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(f => f.IsLiteral && f.Name.Equals(pedido, StringComparison.OrdinalIgnoreCase));
            if (porNombre != null)
            {
                Console.WriteLine(args[1] + "." + porNombre.Name + " = " + porNombre.GetRawConstantValue());
                continue;
            }
            object valor = int.Parse(pedido);
            var hallados = constantes.Where(c => Equals(c.V, valor)).Select(c => c.Name).ToList();
            Console.WriteLine(args[1] + " " + pedido + " = " + (hallados.Count > 0 ? string.Join(" / ", hallados) : "(sin nombre)"));
        }
    }

    // «--miembros Terraria.Tile <texto>»: los miembros (campos, propiedades, métodos) de un
    // tipo del juego cuyo nombre contiene el texto; sin texto, todos los declarados por el tipo
    static void Miembros(string[] args)
    {
        Type tipo = Juego().GetType(args[1]) ?? throw new Exception("no existe " + args[1]);
        string filtro = args.Length > 2 ? args[2] : "";
        foreach (MemberInfo m in tipo.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                     | BindingFlags.Static | BindingFlags.DeclaredOnly).OrderBy(m => m.ToString()))
            if (m.ToString().IndexOf(filtro, StringComparison.OrdinalIgnoreCase) >= 0)
                Console.WriteLine(m.MemberType + "  " + m);
    }

    // el ensamblado del juego, con sus bibliotecas al lado
    static Assembly Juego()
    {
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            string n = new AssemblyName(e.Name).Name + ".dll";
            string r = Directory.EnumerateFiles("/tmp/tml/Libraries", n, SearchOption.AllDirectories).FirstOrDefault();
            return r != null ? Assembly.LoadFrom(r) : null;
        };
        return Assembly.LoadFrom("/tmp/tml/tModLoader.dll");
    }

    static void Main(string[] args)
    {
        if (args.Length > 1 && args[0] == "--ids") { Ids(args); return; }
        if (args.Length > 1 && args[0] == "--miembros") { Miembros(args); return; }
        int numero = args.Length > 0 ? int.Parse(args[0]) : 49;
        Assembly juego = Juego();

        int total = 0, conNumero = 0;
        foreach (Type tipo in Tipos(juego))
        {
            MethodBase[] metodos;
            try
            {
                metodos = tipo.GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Cast<MethodBase>().ToArray();
            }
            catch { continue; }
            foreach (MethodBase m in metodos)
            {
                byte[] il;
                try { il = m.GetMethodBody()?.GetILAsByteArray(); } catch { continue; }
                if (il == null) continue;

                var miembros = new SortedSet<string>();
                bool tiene49 = false, esSwitch = false;
                int i = 0;
                while (i < il.Length)
                {
                    short v = il[i++];
                    if (v == 0xFE) v = (short)(0xFE00 | il[i++]);
                    var op = ops[v];
                    switch (op.OperandType)
                    {
                        case OperandType.InlineNone: break;
                        case OperandType.ShortInlineBrTarget: i += 1; break;
                        case OperandType.InlineBrTarget: i += 4; break;
                        case OperandType.ShortInlineI: if ((sbyte)il[i] == numero) tiene49 = true; i += 1; break;
                        case OperandType.ShortInlineVar: i += 1; break;
                        case OperandType.InlineVar: i += 2; break;
                        case OperandType.InlineI: if (BitConverter.ToInt32(il, i) == numero) tiene49 = true; i += 4; break;
                        case OperandType.InlineI8: i += 8; break;
                        case OperandType.ShortInlineR: i += 4; break;
                        case OperandType.InlineR: i += 8; break;
                        case OperandType.InlineString: i += 4; break;
                        case OperandType.InlineSwitch:
                            {
                                // la tabla salta con el valor del índice: un salto que
                                // ARRANCA en el número pedido también es una rama a mano
                                int n = BitConverter.ToInt32(il, i);
                                if (n > numero) esSwitch = true;
                                i += 4 + 4 * n;
                            }
                            break;
                        default:
                            int tk = BitConverter.ToInt32(il, i); i += 4;
                            try
                            {
                                MemberInfo info;
                                if (op.OperandType == OperandType.InlineField)
                                    info = m.Module.ResolveField(tk, null, null);
                                else if (op.OperandType == OperandType.InlineMethod)
                                    info = m.Module.ResolveMethod(tk, null, null);
                                else continue;
                                string duenio = info.DeclaringType != null ? info.DeclaringType.Name : "?";
                                string duenioFull = info.DeclaringType != null ? info.DeclaringType.FullName : "?";
                                if (duenioFull == "Terraria.Mount" || duenioFull == "Terraria.Mount+MountData" ||
                                    duenioFull == "Terraria.ModLoader.MountLoader" || duenioFull == "Terraria.ModLoader.ModMount")
                                    miembros.Add(duenio + "::" + info.Name);
                            }
                            catch { }
                            break;
                    }
                }
                if (miembros.Count == 0) continue;
                total++;
                if (tiene49) conNumero++;
                Console.WriteLine((tiene49 ? "[" + numero + "] " : "     ") + tipo.FullName + "::" + m.Name
                    + (esSwitch ? "  (salto de tabla)" : ""));
                Console.WriteLine("         " + string.Join(" · ", miembros));
            }
        }
        Console.WriteLine();
        Console.WriteLine("== métodos que tocan monturas: " + total + " · con el número " + numero + " escrito a mano: " + conNumero);
    }
}
