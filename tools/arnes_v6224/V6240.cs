// V6240.cs — v6.240 — EL BANCO DE LA LLEGADA.
//
// LA LETRA: «asegurate de que el evento de La Llegada se ejecute correctamente
// al llegar al mundo sin el grimorio del eterno, en el evento de La Llegada debe
// aparecer el grimorio del eterno y el altar, y dale el item que ya existe Tinta
// de la Llegada al jugador al entrar al mundo».
//
// Un modo, de servidor (este sandbox no tiene gráficos: no hay fotogramas):
//   llegada240 — sin jefe:
//   · LA TINTA al entrar al mundo: una, y entrar otra vez no la duplica;
//   · LOS TRES CAMINOS al cielo: el primer vecino, la primera noche y la tinta;
//   · EL LIBRO Y EL ALTAR: sobre terreno natural (seis puntos al azar) y sobre
//     ocho terrenos de prueba construidos bajo la bruma antes de su pico;
//   · LA TOMA: el Eterno en la mano, la pendiente apagada en el acto y ningún
//     libro fantasma en los 300 ticks siguientes.
//
// El banco usa solo lo público del mod, así que corre igual contra el .tmod de
// la v6.238 (el ANTES) y contra el de la v6.240 (el DESPUÉS).
using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using AethonMod.Content.Systems;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const BindingFlags Banderas240 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;

        private static int _v240Bien, _v240Mal;
        private static bool _v240Cerrado, _v240Empezado;
        private static int _v240Etapa;            // 0 la tinta · 1 un caso de llegada · 2 la toma y su espera
        private static int _v240Caso;             // el caso que corre (índice de la tabla)
        private static int _v240Sub;              // 0 el caso aún no se disparó · 1 esperando la bruma o el libro
        private static int _v240Desde;            // el tick en que se disparó el caso
        private static int _v240Fantasmas;        // libros que nacieron DESPUÉS de la toma
        private static bool _v240HabiaLibro;      // ¿había un libro vivo en el tick anterior?
        private static Vector2 _v240Destino;
        private static bool _v240PrimerAltar;     // ¿ya se midió el primer altar de la llegada?

        // Los casos: el nombre, la clase (-2 el primer vecino, -1 la primera noche, 0 terreno natural,
        // 1..8 los terrenos de prueba) y si al cerrarlo se toma el libro.
        private static readonly string[] Nombres240 =
        {
            "el primer vecino (red de seguridad)", "la primera noche", "terreno natural 1", "terreno natural 2",
            "terreno natural 3", "terreno natural 4", "terreno natural 5", "terreno natural 6",
            "suelo plano (control)", "escalón a la izquierda", "escalón a la derecha", "terreno más alto a la derecha",
            "agua sobre el suelo", "planta y tronco en la columna", "suelo de plataformas", "cueva a la altura del jugador",
            "suelo plano final (la toma)"
        };
        private static readonly int[] Clases240 = { -2, -1, 0, 0, 0, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 1 };
        private const int CASO_TOMA = 16;

        private static void C240(string que, bool bien, string detalle = "")
        {
            _v240Bien += bien ? 1 : 0;
            _v240Mal += bien ? 0 : 1;
            Registrar("[v6.240] LLEGADA240 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        private static void PasoLlegada240()
        {
            if (_v240Cerrado) return;
            try
            {
                if (!_v240Empezado)
                {
                    _v240Empezado = true;
                    Empezar240();
                }
                if (_v240Etapa == 1) Caso240();
                else if (_v240Etapa == 2) Toma240();
            }
            catch (Exception ex)
            {
                C240("el banco corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                Cerrar240();
            }
        }

        private static void Cerrar240()
        {
            if (_v240Cerrado) return;
            _v240Cerrado = true;
            Registrar("v6.240 · LLEGADA240 · RESUMEN: " + (_v240Bien + _v240Mal) + " comprobaciones · BIEN "
                + _v240Bien + " · MAL " + _v240Mal + " · resultado: " + (_v240Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v240Mal == 0 ? 0 : 7);
        }

        // ── ETAPA 0 · LO QUE EL JUEGO DICE DE SÍ MISMO Y LA TINTA AL ENTRAR ──

        private static void Empezar240()
        {
            Player p = Main.player[0];
            if (string.IsNullOrEmpty(p.name)) p.name = "Arnes";
            var mod = ModContent.GetInstance<AethonMod.AethonMod>();
            Registrar("v6.240 · el mod dice ser la versión " + (mod != null ? mod.Version.ToString() : "?")
                + " · mundo " + Main.maxTilesX + "×" + Main.maxTilesY + " · inventario de " + p.inventory.Length + " ranuras");

            // EL EXPERIMENTO DEL ai (el banco anterior vio a la bruma nacer con
            // ai = [0, 0, 0] en este servidor): un proyectil de vanilla y la
            // bruma nacen AQUÍ con ai explícito y se leen en el mismo tick.
            foreach (MethodInfo m in typeof(Projectile).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (m.Name != "NewProjectile") continue;
                var firma = new System.Text.StringBuilder();
                foreach (ParameterInfo par in m.GetParameters())
                    firma.Append(firma.Length > 0 ? ", " : "").Append(par.ParameterType.Name).Append(' ').Append(par.Name)
                        .Append(par.HasDefaultValue ? "=" + (par.DefaultValue ?? "null") : "");
                Registrar("v6.240 · NewProjectile(" + firma + ")");
            }
            int tipoBruma0 = ModContent.ProjectileType<AethonMod.Content.Projectiles.BrumaDeLlegadaProyectil>();
            float expX = 30000f, expY = 1500f;
            int iv = Projectile.NewProjectile(new EntitySource_Misc("arnes"), expX, expY, 0f, 0f, ProjectileID.WoodenArrowFriendly, 0, 0f, 0, 1.5f, expX / 1000f, expY / 1000f);
            int ib = Projectile.NewProjectile(new EntitySource_Misc("arnes"), expX, expY, 0f, 0f, tipoBruma0, 0, 0f, 0, 1.5f, expX / 1000f, expY / 1000f);
            string leido = iv >= 0 && iv < Main.maxProjectiles
                ? "vanilla ai=[" + Main.projectile[iv].ai[0] + ", " + Main.projectile[iv].ai[1] + ", " + Main.projectile[iv].ai[2] + "]" : "vanilla: sin ranura";
            leido += ib >= 0 && ib < Main.maxProjectiles
                ? " · bruma ai=[" + Main.projectile[ib].ai[0] + ", " + Main.projectile[ib].ai[1] + ", " + Main.projectile[ib].ai[2] + "] (ranuras " + iv + "/" + ib + ")"
                : " · bruma: sin ranura";
            Registrar("v6.240 · el experimento del ai (leído en el mismo tick, se pidió [1.5, 30, 1.5]): " + leido);
            if (iv >= 0 && iv < Main.maxProjectiles) Main.projectile[iv].active = false;
            if (ib >= 0 && ib < Main.maxProjectiles) Main.projectile[ib].active = false;

            // LA TINTA: el servidor no es «mi jugador», así que el banco le presta
            // la partida individual durante la entrega (el mismo préstamo de la
            // sonda de entregas de la v6.214).
            int tipoTinta = ModContent.ItemType<AethonMod.Content.Items.Llamados.TintaDelCometa>();
            int antes = Contar240(p, tipoTinta);
            int myViejo = Main.myPlayer, redVieja = Main.netMode;
            bool dedViejo = Main.dedServ;
            try
            {
                Main.myPlayer = 0;
                Main.netMode = 0;
                Main.dedServ = false;   // la entrega exige «no soy servidor»
                RegaloDeEntradaSistema.Entregar(p);
                int trasEntrar = Contar240(p, tipoTinta);
                RegaloDeEntradaSistema.Entregar(p);
                int trasSegunda = Contar240(p, tipoTinta);
                C240("al entrar al mundo la Tinta de la Llegada llega a la mano", trasEntrar - antes == 1,
                    "nacen " + (trasEntrar - antes) + " (deben ser 1)");
                C240("entrar otra vez no duplica la Tinta", trasSegunda == trasEntrar,
                    "tras la segunda entrada: " + trasSegunda + " (antes: " + trasEntrar + ")");
            }
            finally { Main.myPlayer = myViejo; Main.netMode = redVieja; Main.dedServ = dedViejo; }

            // El nombre visible del ítem es el que pidió el usuario.
            string nombreTinta = Lang.GetItemNameValue(tipoTinta);
            C240("el ítem se llama «Tinta de la Llegada»", nombreTinta == "Tinta de la Llegada", nombreTinta);

            _v240Etapa = 1;
            _v240Caso = 0;
            _v240Sub = 0;
        }

        /// <summary>Los campos de una estructura del juego, leídos por reflexión (sus nombres cambian entre versiones).</summary>
        private static string Campos240(object estructura)
        {
            if (estructura == null) return "?";
            var texto = new System.Text.StringBuilder();
            foreach (FieldInfo campo in estructura.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (texto.Length > 0) texto.Append(", ");
                texto.Append(campo.Name).Append('=').Append(campo.GetValue(estructura));
            }
            return texto.ToString();
        }

        private static int Contar240(Player p, int tipo)
        {
            int n = 0;
            for (int k = 0; k < p.inventory.Length; k++)
            {
                Item it = p.inventory[k];
                if (it != null && !it.IsAir && it.type == tipo) n++;
            }
            return n;
        }

        // ── ETAPA 1 · UN CASO DE LLEGADA ──

        private static void Limpiar240(Player p)
        {
            int tipoBruma = ModContent.ProjectileType<AethonMod.Content.Projectiles.BrumaDeLlegadaProyectil>();
            int tipoLibro = ModContent.NPCType<AethonMod.Content.NPCs.GrimorioDormido>();
            for (int i = 0; i < Main.maxProjectiles; i++)
                if (Main.projectile[i] != null && Main.projectile[i].active && Main.projectile[i].type == tipoBruma)
                    Main.projectile[i].active = false;
            for (int i = 0; i < Main.maxNPCs; i++)
                if (Main.npc[i] != null && Main.npc[i].active && (Main.npc[i].type == tipoLibro || Main.npc[i].type == NPCID.Merchant))
                    Main.npc[i].active = false;
            var caida = ModContent.GetInstance<LaCaidaSistema>();
            if (caida != null) caida.CaidasPendientes.Clear();
            LaCaidaSistema.OlvidarCaidaDelMundo(p.name);
            // El camino del primer vecino también marca «esta noche ya cayó»: el banco lo devuelve a su sitio.
            FieldInfo campoNoche = typeof(LaCaidaSistema).GetField("_cayoEstaNoche", Banderas240);
            if (campoNoche != null && caida != null && campoNoche.GetValue(caida) is System.Collections.IList noches)
                noches[p.whoAmI] = false;
            Main.dayTime = true;
            Main.time = 1000.0;
            p.dead = false;
        }

        private static int BrumaDe240(Player p)
        {
            int tipoBruma = ModContent.ProjectileType<AethonMod.Content.Projectiles.BrumaDeLlegadaProyectil>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr != null && pr.active && pr.type == tipoBruma && pr.owner == p.whoAmI) return i;
            }
            return -1;
        }

        private static int LibroVivo240()
        {
            int tipoLibro = ModContent.NPCType<AethonMod.Content.NPCs.GrimorioDormido>();
            for (int i = 0; i < Main.maxNPCs; i++)
                if (Main.npc[i] != null && Main.npc[i].active && Main.npc[i].type == tipoLibro) return i;
            return -1;
        }

        private static int SueloDe240(int tx, int desde)
        {
            for (int y = Math.Max(10, desde); y < Main.maxTilesY - 40; y++)
            {
                Tile t = Main.tile[tx, y];
                if (t != null && t.HasTile && Main.tileSolid[t.TileType]) return y;
            }
            return -1;
        }

        private static void Caso240()
        {
            Player p = Main.player[0];
            string nombre = Nombres240[_v240Caso];
            int clase = Clases240[_v240Caso];
            var caida = ModContent.GetInstance<LaCaidaSistema>();

            if (_v240Sub == 0)
            {
                Limpiar240(p);
                if (clase == -2)
                {
                    // LA RED DE SEGURIDAD: el momento del primer vecino vuelve a no haber pasado.
                    FieldInfo momento = typeof(LaCaidaSistema).GetField("_llegoPrimerNpc", Banderas240);
                    if (momento != null && caida != null) momento.SetValue(caida, false);
                    NPC.NewNPC(new EntitySource_Misc("arnes"), (int)p.Center.X + 48, (int)p.Center.Y, NPCID.Merchant);
                    Registrar("v6.240 · caso " + nombre + ": nace un Mercader junto al muñeco · día=" + Main.dayTime);
                }
                else if (clase == -1)
                {
                    Main.dayTime = false;
                    Main.time = 600.0;
                    Registrar("v6.240 · caso " + nombre + ": se hace de noche (time=" + Main.time + ")");
                }
                else
                {
                    if (clase == 0) MoverAlAzar240(p);
                    else if (clase == 8) MoverBajoTierra240(p);
                    int resultado = LaCaidaSistema.ForzarCaida(p);
                    C240(nombre + ": la tinta llama al cielo", resultado == 0, "ForzarCaida = " + resultado);
                    int recienNacida = BrumaDe240(p);
                    if (recienNacida >= 0)
                    {
                        Projectile pr = Main.projectile[recienNacida];
                        // EL DESTINO DE LA BRUMA en el mismo tick en que nace: debe viajar en ai[1]/ai[2] (X/1000, Y/1000).
                        Vector2 destino = new Vector2(pr.ai[1] * 1000f, pr.ai[2] * 1000f);
                        Registrar("v6.240 · caso " + nombre + ": la bruma al nacer · ai=[" + pr.ai[0] + ", " + pr.ai[1] + ", " + pr.ai[2]
                            + "] · destino=(" + (int)destino.X + ", " + (int)destino.Y + ") · posición=(" + (int)pr.position.X + ", "
                            + (int)pr.position.Y + ") · muñeco=(" + (int)p.Center.X + ", " + (int)p.Center.Y + ") · hueco=" + recienNacida);
                        bool dentro = pr.Center.X >= 199f * 16f && pr.Center.X <= (Main.maxTilesX - 199) * 16f;
                        C240(nombre + ": la bruma nace dentro de los límites del mundo, a un lado del destinatario", dentro,
                            "a " + ((pr.Center.X - p.Center.X) / 16f).ToString("0.0") + " tiles del muñeco · ai=[" + pr.ai[0] + ", "
                            + pr.ai[1] + ", " + pr.ai[2] + "]");
                    }
                }
                _v240Desde = _tick;
                _v240Sub = 1;
                return;
            }

            int bruma = BrumaDe240(p);
            if (bruma < 0)
            {
                if (_tick - _v240Desde > 240)
                {
                    C240(nombre + ": el mar de bruma nace", false, "sin bruma tras " + (_tick - _v240Desde) + " ticks");
                    Siguiente240();
                }
                return;
            }
            if (_tick - _v240Desde == 1 && clase > 0)
            {
                Projectile pr = Main.projectile[bruma];
                Registrar("v6.240 · caso " + nombre + ": la bruma un tick después · ai=[" + pr.ai[0] + ", " + pr.ai[1] + ", " + pr.ai[2]
                    + "] · centro=(" + (int)pr.Center.X + ", " + (int)pr.Center.Y + ") · owner=" + pr.owner
                    + " · reloj=" + pr.localAI[0]);
            }
            if (clase < 0)
            {
                // Los caminos automáticos solo se miden hasta la bruma.
                C240(nombre + ": el mar de bruma nace", true, (_tick - _v240Desde) + " ticks");
                Siguiente240();
                return;
            }

            if (clase >= 0 && _v240Destino == Vector2.Zero)
            {
                Projectile pr = Main.projectile[bruma];
                Vector2 destino = pr.ai[1] != 0f || pr.ai[2] != 0f
                    ? new Vector2(pr.ai[1] * 1000f, pr.ai[2] * 1000f)
                    : new Vector2(pr.Center.X, pr.Center.Y + 60f);
                _v240Destino = destino;
                if (clase > 0) ConstruirTerreno240(clase, (int)(destino.X / 16f));
            }

            int libro = LibroVivo240();
            if (libro < 0)
            {
                if (_tick - _v240Desde > 480)
                {
                    C240(nombre + ": el Grimorio Dormido llega", false, "la bruma no trajo libro");
                    Siguiente240();
                }
                return;
            }

            // EL LIBRO Y EL ALTAR.
            NPC elLibro = Main.npc[libro];
            int tipoAltar = ModContent.TileType<AethonMod.Content.Tiles.AltarDeOfrendasBloque>();
            int bx = (int)(elLibro.Center.X / 16f), by = (int)(elLibro.Center.Y / 16f);
            int altares = 0, axTop = -1, ayTop = -1;
            float altarMasCerca = float.MaxValue;
            for (int dx = -14; dx <= 14; dx++)
                for (int dy = -12; dy <= 12; dy++)
                {
                    Tile t = Framing.GetTileSafely(bx + dx, by + dy);
                    if (t.HasTile && t.TileType == (ushort)tipoAltar)
                    {
                        altares++;
                        // El altar que trajo el libro es el que queda MÁS CERCA en X del libro, no el más
                        // alto de la ventana: con un mundo nuevo, el altar del caso anterior (el escalón
                        // de al lado, más alto) puede asomar aquí y tapar al bueno.
                        float distancia = Math.Abs(elLibro.Center.X - (bx + dx + 1) * 16f);
                        if (distancia < altarMasCerca) { altarMasCerca = distancia; axTop = bx + dx; ayTop = by + dy; }
                    }
                }
            C240(nombre + ": el Grimorio Dormido llega", true, "libro en (" + (int)elLibro.Center.X + ", " + (int)elLibro.Center.Y + ")");
            float lejos = Math.Abs(elLibro.Center.X - p.Center.X) / 16f;
            C240(nombre + ": el libro nace a la vista del destinatario (a menos de 120 tiles)", lejos < 120f,
                "a " + lejos.ToString("0.0") + " tiles");
            C240(nombre + ": la llegada deja escrita una pendiente", caida != null && caida.CaidasPendientes.Count == 1,
                "pendientes: " + (caida != null ? caida.CaidasPendientes.Count : -1));
            C240(nombre + ": el altar de la consagración llega junto al libro", altares > 0, DescribeTerreno240(clase));
            if (altares > 0)
            {
                float centroPropio = (axTop + 1) * 16f;
                C240(nombre + ": el libro flota centrado sobre el altar que trajo",
                    Math.Abs(elLibro.Center.X - centroPropio) <= 8f,
                    "libro a " + (elLibro.Center.X - centroPropio).ToString("0") + " px del centro de su altar · cima (" + axTop + ", " + ayTop + ")");
                // v6.248 — el caso que salió rojo por azar (un terreno natural con el
                // altar de la llegada anterior al lado) medido ahora SIEMPRE, sobre el
                // terreno plano de control.
                if (_v240Caso == CASO_TOMA) AltarQueYaEstaba240(axTop, ayTop);
                // La ley del altar único: SOLO el primero que trae la llegada es el ACTIVO del mundo.
                if (!_v240PrimerAltar)
                {
                    _v240PrimerAltar = true;
                    float centroActivo = (AltarUnicoSistema.ActivoX + 1) * 16f;
                    C240(nombre + ": el primer altar de la llegada es el ACTIVO del mundo",
                        AltarUnicoSistema.HayActivo && Math.Abs(elLibro.Center.X - centroActivo) <= 8f && AltarUnicoSistema.ActivoY == ayTop,
                        "activo (" + AltarUnicoSistema.ActivoX + ", " + AltarUnicoSistema.ActivoY + ") · cima (" + axTop + ", " + ayTop + ")");
                }
            }
            if (clase == 8)
            {
                // EL CONTRATO DE LA v6.241, tal como lo implementa el mod: si el
                // destinatario queda a más de 20 tiles bajo el PRIMER suelo de la
                // columna del punto (desde el cielo), el punto baja al primer suelo
                // con aire a su altura en esa columna (12 arriba, 24 abajo); si no
                // hay tal cueva —o el destinatario no queda tan hondo—, se queda en
                // la superficie de esa columna. El banco mide contra ESE contrato en
                // el terreno real: con un mundo recién hecho, la columna del punto
                // puede ser un saliente y la superficie del saliente es lo prometido
                // (una distancia fija al jugador daba rojo con suelos ajenos).
                int txD = bx;   // el libro flota sobre el punto que eligió el mod
                int filaJ = (int)(p.Center.Y / 16f);
                int filaSueloD = -1;
                for (int y = 20; y < Main.maxTilesY - 200; y++)
                {
                    Tile t2 = Framing.GetTileSafely(txD, y);
                    if (t2.HasTile && Main.tileSolid[t2.TileType] && t2.TileType != TileID.Trees) { filaSueloD = y; break; }
                }
                int filaEsperada = filaSueloD;
                if (filaSueloD >= 0 && filaJ > filaSueloD + 20)
                {
                    int aire = 0;
                    for (int y = Math.Max(25, filaJ - 12); y <= filaJ + 24; y++)
                    {
                        Tile t2 = Framing.GetTileSafely(txD, y);
                        if (t2.HasTile && Main.tileSolid[t2.TileType] && t2.TileType != TileID.Trees)
                        {
                            if (aire >= 5) { filaEsperada = y; break; }
                            aire = 0;
                        }
                        else aire++;
                    }
                }
                float alza = Math.Abs(elLibro.Center.Y / 16f - filaEsperada);
                C240(nombre + ": el libro nace en el sitio del contrato bajo tierra (la cueva a su altura o la superficie de esa columna)",
                    filaEsperada >= 0 && alza <= 12f,   // el altar y el flotado del libro: ~8-9 tiles sobre el suelo
                    "fila esperada " + filaEsperada + " · libro en la fila " + by + " · jugador en la fila " + filaJ
                    + " · primer suelo de la columna " + filaSueloD + " · a " + alza.ToString("0.0") + " tiles de la fila esperada");
            }
            if (altares == 0 && clase == 0)
                Registrar("v6.240 · caso " + nombre + ": el vecindario del punto (columnas -4..+4, filas suelo-6..suelo+2;"
                    + " 0 = aire · ~ = líquido · T = tronco) · " + Vecindario240());

            if (_v240Caso == CASO_TOMA)
            {
                _v240Etapa = 2;
                _v240Sub = 0;
                return;
            }
            Siguiente240();
        }

        private static void Siguiente240()
        {
            _v240Caso++;
            _v240Sub = 0;
            _v240Destino = Vector2.Zero;
            if (_v240Caso >= Nombres240.Length) Cerrar240();
        }

        private static bool EsAltar240(int x, int y, int tipoAltar)
        {
            Tile t = Framing.GetTileSafely(x, y);
            return t.HasTile && t.TileType == (ushort)tipoAltar;
        }

        private static int ContarAltares240(int x, int y, int tipoAltar)
        {
            int n = 0;
            for (int dx = -14; dx <= 14; dx++)
                for (int dy = -8; dy <= 8; dy++)
                    if (EsAltar240(x + dx, y + dy, tipoAltar)) n++;
            return n;
        }

        /// <summary>v6.248 — LA LLEGADA AL LADO DE UN ALTAR QUE YA ESTÁ: no se coloca
        /// otro y el libro nace centrado sobre el viejo. Se le pregunta a la propia
        /// función de la casa, con el terreno plano de control: un punto tres
        /// columnas a la izquierda del altar (lo acepta) y uno cinco columnas a
        /// la izquierda (demasiado lejos: no se coloca otro ni el libro salta
        /// hasta el viejo; se queda en el punto de la bruma, como hasta ahora).</summary>
        private static void AltarQueYaEstaba240(int axTop, int ayTop)
        {
            int tipoAltar = ModContent.TileType<AethonMod.Content.Tiles.AltarDeOfrendasBloque>();
            int izquierda = axTop;
            while (izquierda > 1 && EsAltar240(izquierda - 1, ayTop, tipoAltar)) izquierda--;
            MethodInfo colocar = typeof(LaCaidaSistema).GetMethod("ColocarElAltarDeLaLlegada", Banderas240);
            if (colocar == null)
            {
                C240("la llegada sabe colocar su altar", false, "ColocarElAltarDeLaLlegada no encontrada");
                return;
            }
            float sueloY = (ayTop + 3) * 16f;   // la fila en que descansa el mueble (2×3: cima + 3)
            int antes = ContarAltares240(izquierda, ayTop, tipoAltar);

            object[] cerca = { new Vector2((izquierda - 3) * 16f + 4f, sueloY), 0, false };
            object rCerca = colocar.Invoke(null, cerca);
            int despues = ContarAltares240(izquierda, ayTop, tipoAltar);
            C240("la llegada que cae al lado de un altar que ya está no coloca otro y deja el libro centrado sobre el viejo",
                (int)rCerca == ayTop && (int)cerca[1] == izquierda && (bool)cerca[2] && despues == antes,
                "punto a 3 columnas · devuelve la fila " + rCerca + " (cima " + ayTop + ") · ancla " + cerca[1] + " (izquierda " + izquierda
                + ") · ya estaba " + cerca[2] + " · celdas de altar en la ventana " + antes + " → " + despues);

            object[] lejos = { new Vector2((izquierda - 5) * 16f + 4f, sueloY), 0, false };
            object rLejos = colocar.Invoke(null, lejos);
            bool viejoEntero = EsAltar240(izquierda, ayTop, tipoAltar) && EsAltar240(izquierda + 1, ayTop + 2, tipoAltar);
            C240("a cinco columnas el altar viejo ya no alcanza: no se coloca otro, no se salta hasta él y el viejo queda intacto",
                (int)rLejos == -1 && !(bool)lejos[2] && ContarAltares240(izquierda, ayTop, tipoAltar) == antes && viejoEntero,
                "punto a 5 columnas · devuelve la fila " + rLejos + " · ancla " + lejos[1] + " (izquierda " + izquierda + ") · ya estaba " + lejos[2]);
        }

        private static void MoverAlAzar240(Player p)
        {
            int tx = Main.rand.Next(300, Main.maxTilesX - 300);
            int suelo = SueloDe240(tx, 60);
            if (suelo < 0) suelo = Main.maxTilesY / 3;
            p.Center = new Vector2(tx * 16f + 8f, (suelo - 4) * 16f);
            p.velocity = Vector2.Zero;
            Registrar("v6.240 · el muñeco va a la columna " + tx + " (suelo en la fila " + suelo + ")");
        }

        /// <summary>El jugador bajo tierra: una cueva con suelo de tierra a 60 tiles
        /// bajo la superficie, a lo ancho de todo el alcance del punto, para que
        /// la llegada la encuentre venga de donde venga.</summary>
        private static void MoverBajoTierra240(Player p)
        {
            int tc = Main.rand.Next(300, Main.maxTilesX - 300);
            int suelo = SueloDe240(tc, 60);
            if (suelo < 0) suelo = Main.maxTilesY / 3;
            int fila = suelo + 60;
            for (int dx = -70; dx <= 70; dx++)
            {
                int x = tc + dx;
                if (x < 20 || x >= Main.maxTilesX - 20) continue;
                for (int dy = -5; dy <= 2; dy++) WorldGen.KillTile(x, fila + dy, noItem: true);
                for (int dy = 3; dy <= 6; dy++) WorldGen.PlaceTile(x, fila + dy, TileID.Dirt, true, true);
            }
            p.Center = new Vector2(tc * 16f + 8f, fila * 16f);
            p.velocity = Vector2.Zero;
            Registrar("v6.240 · el muñeco baja a una cueva: columna " + tc + " · suelo " + suelo + " · cueva en la fila " + fila);
        }

        /// <summary>Las tiles que rodean al punto de la llegada (para leer por qué el altar no prendió).</summary>
        private static string Vecindario240()
        {
            var texto = new System.Text.StringBuilder();
            int tx = (int)(_v240Destino.X / 16f);
            int suelo = SueloDe240(tx, (int)(_v240Destino.Y / 16f) - 2);
            if (suelo < 0) return "sin suelo";
            for (int dy = -6; dy <= 2; dy++)
            {
                if (texto.Length > 0) texto.Append(" / ");
                texto.Append('f').Append(suelo + dy).Append(':');
                for (int dx = -4; dx <= 4; dx++)
                {
                    Tile t = Framing.GetTileSafely(tx + dx, suelo + dy);
                    texto.Append(' ');
                    if (!t.HasTile) texto.Append(t.LiquidAmount > 0 ? "~" : "0");
                    else texto.Append(t.TileType == TileID.Trees ? "T" : t.TileType.ToString());
                }
            }
            return texto.ToString();
        }

        /// <summary>Levanta el terreno de prueba alrededor de la columna del destino:
        /// una caja limpia y el suelo que pide el caso, todo en la fila de suelo
        /// que la llegada ya había elegido.</summary>
        private static void ConstruirTerreno240(int clase, int tx)
        {
            if (clase == 8) return;   // la cueva se levantó antes de disparar la llegada
            int suelo = SueloDe240(tx, (int)(_v240Destino.Y / 16f) - 2);
            if (suelo < 0) { Registrar("v6.240 · sin suelo bajo el destino (" + tx + ")"); return; }
            for (int dx = -14; dx <= 14; dx++)
                for (int dy = -12; dy <= 8; dy++)
                {
                    int x = tx + dx, y = suelo + dy;
                    if (x < 20 || y < 20 || x >= Main.maxTilesX - 20 || y >= Main.maxTilesY - 20) continue;
                    WorldGen.KillTile(x, y, noItem: true);
                    Tile t = Framing.GetTileSafely(x, y);
                    t.LiquidAmount = 0;
                }
            void Tierra(int desdeX, int hastaX, int fila)
            {
                for (int dx = desdeX; dx <= hastaX; dx++)
                    for (int dy = 0; dy < 5; dy++)
                        WorldGen.PlaceTile(tx + dx, fila + dy, TileID.Dirt, true, true);
            }
            switch (clase)
            {
                case 1: Tierra(-8, 8, suelo); break;
                case 2: Tierra(-8, -1, suelo + 1); Tierra(0, 8, suelo); break;
                case 3: Tierra(0, 8, suelo + 1); Tierra(-8, -1, suelo); break;
                case 4: Tierra(-8, 0, suelo); Tierra(1, 8, suelo - 1); break;
                case 5:
                    Tierra(-8, 8, suelo);
                    for (int dx = -8; dx <= 8; dx++)
                        for (int dy = -5; dy <= -1; dy++)
                        {
                            Tile t = Framing.GetTileSafely(tx + dx, suelo + dy);
                            t.LiquidAmount = 255;
                            t.LiquidType = LiquidID.Water;
                        }
                    break;
                case 6:
                    Tierra(-8, 8, suelo);
                    WorldGen.PlaceTile(tx - 1, suelo - 1, TileID.Plants, true, true);
                    WorldGen.PlaceTile(tx, suelo - 1, TileID.Plants, true, true);
                    WorldGen.PlaceTile(tx, suelo - 2, TileID.Trees, true, true);
                    WorldGen.PlaceTile(tx, suelo - 3, TileID.Trees, true, true);
                    break;
                case 7:
                    Tierra(-8, 8, suelo + 2);
                    for (int dx = -8; dx <= 8; dx++) WorldGen.PlaceTile(tx + dx, suelo, TileID.Platforms, true, true);
                    break;
            }
            Registrar("v6.240 · terreno de prueba clase " + clase + " levantado en la columna " + tx + " · suelo en la fila " + suelo);
        }

        /// <summary>Lo que hay en las seis celdas del altar y en su fila de apoyo (para leer el terreno natural).</summary>
        private static string DescribeTerreno240(int clase)
        {
            if (clase > 0) return "terreno de prueba clase " + clase;
            int tipoAltar = ModContent.TileType<AethonMod.Content.Tiles.AltarDeOfrendasBloque>();
            int tx = (int)(_v240Destino.X / 16f);
            int suelo = SueloDe240(tx, (int)(_v240Destino.Y / 16f) - 2);
            if (suelo < 0) return "sin suelo";
            int liquido = 0, solidos = 0, plantas = 0;
            for (int dx = -1; dx <= 0; dx++)
                for (int dy = -3; dy <= -1; dy++)
                {
                    Tile t = Framing.GetTileSafely(tx + dx, suelo + dy);
                    if (t.LiquidAmount > 0) liquido++;
                    if (t.HasTile && Main.tileSolid[t.TileType]) solidos++;
                    if (t.HasTile && (Main.tileCut[t.TileType] || Main.tileAxe[t.TileType])) plantas++;
                    if (t.HasTile && t.TileType == (ushort)tipoAltar) return "la llegada ya puso su altar";
                }
            var apoyo = new System.Text.StringBuilder();
            for (int dx = -3; dx <= 3; dx++)
            {
                Tile t = Framing.GetTileSafely(tx + dx, suelo);
                apoyo.Append(t.HasTile && Main.tileSolid[t.TileType] ? "#" : ".");
            }
            return "natural · apoyo en la fila del suelo (" + tx + ", " + suelo + ") de -3 a +3: " + apoyo
                + " · celdas del altar: " + liquido + " con líquido · " + solidos + " sólidas · " + plantas + " de planta o tronco";
        }

        // ── ETAPA 2 · LA TOMA Y LA ESPERA DEL FANTASMA ──

        private static void Toma240()
        {
            Player p = Main.player[0];
            var caida = ModContent.GetInstance<LaCaidaSistema>();
            if (_v240Sub == 0)
            {
                int libro = LibroVivo240();
                if (libro < 0) { C240("la toma encuentra su libro", false, "sin libro vivo"); Cerrar240(); return; }
                NPC elLibro = Main.npc[libro];
                LaCaidaSistema.TomarElLibro(elLibro, p);
                // El Eterno nace como ítem del mundo reservado al jugador (la
                // pantalla real lo recoge al pasar): el muñeco hace ese gesto.
                bool enLaMano = LaCaidaSistema.TieneGrimorio(p);
                if (!enLaMano)
                {
                    int tipoEterno = ModContent.ItemType<AethonMod.Content.Weapons.GrimorioEterno>();
                    for (int k = 0; k < 400 && !enLaMano; k++)
                    {
                        Item it = Main.item[k];
                        if (it == null || !it.active || it.type != tipoEterno) continue;
                        if (it.Center.DistanceSQ(p.Center) > 900f * 900f) continue;
                        for (int s = 0; s < 50; s++)
                            if (p.inventory[s] == null || p.inventory[s].IsAir)
                            {
                                p.inventory[s].SetDefaults(tipoEterno);
                                p.inventory[s].stack = 1;
                                break;
                            }
                        it.active = false;
                        it.stack = 0;
                        enLaMano = true;
                    }
                }
                C240("la toma entrega el Grimorio del Eterno", enLaMano, enLaMano ? "el Eterno en la mano" : "sin Eterno");
                C240("la pendiente se apaga en el acto de la toma", caida != null && caida.CaidasPendientes.Count == 0,
                    "pendientes: " + (caida != null ? caida.CaidasPendientes.Count : -1));
                C240("el libro dormido se marcha tras la toma", !elLibro.active, elLibro.active ? "sigue vivo" : "inactivo");
                C240("la marca del pacto queda escrita en el alma",
                    p.GetModPlayer<AethonMod.Content.Players.JugadorDeFragmentos>().CaidaRecibida, "sin marca");
                _v240Desde = _tick;
                _v240Sub = 1;
                _v240Fantasmas = 0;
                _v240HabiaLibro = LibroVivo240() >= 0;
                return;
            }

            bool hayLibro = LibroVivo240() >= 0;
            if (hayLibro && !_v240HabiaLibro)
            {
                _v240Fantasmas++;
                NPC fantasma = Main.npc[LibroVivo240()];
                Registrar("v6.240 · FANTASMA nº " + _v240Fantasmas + ": un Grimorio Dormido nació " + (_tick - _v240Desde)
                    + " ticks tras la toma en (" + (int)fantasma.Center.X + ", " + (int)fantasma.Center.Y + ")");
            }
            _v240HabiaLibro = hayLibro;

            if (_tick - _v240Desde >= 300)
            {
                C240("ningún libro fantasma nace tras la toma (300 ticks)", _v240Fantasmas == 0, "fantasmas: " + _v240Fantasmas);
                C240("la pendiente sigue apagada 300 ticks después", caida != null && caida.CaidasPendientes.Count == 0,
                    "pendientes: " + (caida != null ? caida.CaidasPendientes.Count : -1));
                Cerrar240();
            }
        }
    }
}
