using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

// probe_jefes_v6189 — LA SONDA DE VERDAD (TAREA T2, v6.189).
// El sim de diálogos de devorar (tools/sim_dialogos_devorar_v6189.py) necesita
// saber QUÉ NPC de vanilla cuenta como jefe en ESTE tML (npc.boss ||
// NPCID.Sets.ShouldBeCountedAsBoss): leerlo del Terraria.dll REAL evita
// adivinar la lista. Solo reflexión pura sobre datos estáticos: no arranca el juego.
// Las DLL viven en /tmp/tml (no se copian): un AssemblyResolve las resuelve bajo demanda.
internal static class Program
{
    private static int Main()
    {
        AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
        {
            string corta = new AssemblyName(args.Name).Name + ".dll";
            string[] candidatos =
            {
                Path.Combine("/tmp/tml", corta),
                Path.Combine("/tmp/tml/Libraries/ReLogic/1.0.0", corta),
                Path.Combine("/tmp/tml/Libraries/FNA/1.0.0", corta),
            };
            foreach (string c in candidatos)
                if (File.Exists(c)) return Assembly.LoadFrom(c);
            foreach (string sub in Directory.GetDirectories("/tmp/tml/Libraries"))
            {
                string[] hallados = Directory.GetFiles(sub, corta, SearchOption.AllDirectories);
                if (hallados.Length > 0) return Assembly.LoadFrom(hallados[0]);
            }
            return null;
        };

        try
        {
            return Sondear();
        }
        catch (System.Exception ex)
        {
            Console.WriteLine("[sonda] FALLO: " + ex.GetType().Name + ": " + ex.Message);
            return 1;
        }
    }

    // Todo lo que toca Terraria va FUERA del cuerpo de Main: el JIT compila
    // Main antes de que el AssemblyResolve exista, y una referencia directa a
    // Terraria/tModLoader ahí arriba mataría el proceso antes de registrar el
    // resolutor. NoInlining garantiza que Sondear se compile recién al llamarse.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Sondear()
    {
        {
            // Fuerza el ctor estático de NPCID (crea NPCID.Search) y el de
            // NPCID.Sets (rellena ShouldBeCountedAsBoss y compañía).
            RuntimeHelpers.RunClassConstructor(typeof(Terraria.ID.NPCID).TypeHandle);
            RuntimeHelpers.RunClassConstructor(typeof(Terraria.ID.NPCID.Sets).TypeHandle);

            bool[] cuentaComoJefe = Terraria.ID.NPCID.Sets.ShouldBeCountedAsBoss;
            var nombres = new List<string>();
            for (int id = 0; id < cuentaComoJefe.Length; id++)
            {
                if (!cuentaComoJefe[id]) continue;
                string nombre;
                try { nombre = Terraria.ID.NPCID.Search.GetName(id); }
                catch { nombre = "?"; }
                nombres.Add(nombre + " = " + id);
            }
            Console.WriteLine("[sonda] ShouldBeCountedAsBoss: " + nombres.Count + " tipos");
            foreach (string n in nombres) Console.WriteLine("[sonda] " + n);

            // Los campos del NPCID que el código del mod puede necesitar:
            // que existan (o no) en ESTA versión se comprueba por reflexión.
            string[] candidatos =
            {
                "DungeonGuardian", "MartianSaucer", "MartianSaucerCore", "FlyingDutchman",
                "Betsy", "LunaticPillar", "TorchGod", "Deerclops", "EmpressOfLight",
                "HallowBoss", "GolemHeadFree", "GolemFistLeft", "GolemFistRight",
                "SkeletronHand", "WallOfFleshEye", "MoonLordHead", "MoonLordHand",
                "MoonLordCore", "TheDestroyerBody", "TheDestroyerTail", "EaterofWorldsBody",
                "PrimeCannon", "PrimeSaw", "PrimeVice", "PrimeScythe", "Golem",
            };
            foreach (string c in candidatos)
            {
                FieldInfo f = typeof(Terraria.ID.NPCID).GetField(c, BindingFlags.Public | BindingFlags.Static);
                Console.WriteLine("[sonda] campo " + c + ": " + (f == null ? "NO EXISTE" : f.GetValue(null).ToString()));
            }
            return 0;
        }
    }
}
