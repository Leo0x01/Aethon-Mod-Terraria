// V6238.cs — v6.238 — EL BANCO DEL ATAQUE DEFINITIVO DE AETHON SELLADO: EL
// GIRO A LA MITAD, EL TECHO DE DAÑO DEL ARO Y LA BRUMA CONGELADA. Desciende
// del banco de la v6.237 (el aro del universo nace del grito) y lo sustituye.
//
// LA LETRA (v6.238): «el ataque de ira con el shader de universo esta mal
// centrado … el shader de universo esta demasiado abierto y no esta
// justamente en los bordes de la textura del ataque de ira, por lo tanto
// debes remodelar el ataque de ira por completo en esa seccion para que el
// shader y el ataque de ira calcen perfecto»; «el ataque de ira hace un giro
// muy rapido, debe ser mas lento, asi le da tiempo al jugador de esquivar»;
// «en toda esa tanda de ataques y mientras el jugador este encerrado en el
// aro del universo, todo el daño que recibe se reduce a un 7% de su vida
// total en ese momento, aunque cualquier ataque lo matara si tiene menos de
// 10 puntos de vida, el daño del ataque de ira con shader se debe mantener
// igual sin cambios»; «en el momento de un combate toda la bruma del fondo
// del paisaje del mundo interior debe congelarse, esto para mejorar el
// rendimiento».
//
// Un modo, de servidor (este sandbox no tiene gráficos: no hay fotogramas):
//   definitivo238 — con jefe, por el camino normal de Preparar():
//   · TODO lo del banco de la v6.237 (el grito, el aro, la ley circular, los
//     ojos, los haces, el hierro, el uso único y la coreografía), con la
//     línea de tiempo de la v6.250: dieciséis fases, 2910 t (el antiguo
//     grimorio que perseguía al jugador y lo dejaba en 1 de vida ya no
//     existe: ahora disparan los recuerdos y el final es el grito, la
//     bruma, el agujero, la implosión y las diez ondas);
//   · EL CONTORNO DE UNIVERSO (la geometría, contada a mano): dos bandas
//     simétricas que nacen dentro del plasma (42 % del semiancho), hacen su
//     fuerza máxima EXACTAMENTE en el filo de la textura (1/1,8 = 55,6 %) y
//     mueren en su falda (75 %), y llegan a pantalla por la misma matriz que
//     el cuerpo;
//   · EL GIRO A LA MITAD: la vuelta larga tarda 300 t y el barrido corto 90
//     (medidos sobre el rumbo real de los haces);
//   · EL TECHO DE DAÑO (con golpes de verdad, Player.Hurt): dentro del aro un
//     golpe de 200 quita como máximo 35 de 500 de vida; uno de 20 sigue
//     quitando lo suyo; con 9 de vida un golpe de 1 mata; fuera del aro no hay
//     techo; el golpe cuya fuente es el haz del universo no se topa;
//   · EL RELOJ DE LA BRUMA (secuencia a mano, tick a tick): nace con el reloj
//     del mundo, anda con él, se detiene mientras hay combate y retoma sin
//     saltos; HAY COMBATE con un enemigo de verdad cerca, y no lejos,
//     amistoso, apagado o de los que no cuentan; en un servidor sin tarjeta
//     no se hornea ninguna postal.
//
// Lo que es de píxeles (el aspecto del contorno, las postales pegadas, el
// velo, el aro, el temblor y la cámara en pantalla) no se puede medir en un
// servidor sin ventana: queda para la vista en el juego.
using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using AethonMod.Content.NPCs;
using AethonMod.Content.Players;
using AethonMod.Content.Projectiles.Jefes;
using AethonMod.Content.Projectiles.Libreria;
using AethonMod.Content.VFX;

namespace AethonArnes
{
    public partial class ArnesSistema
    {
        private const BindingFlags Banderas238 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;

        /// <summary>Lo que se junta durante UN definitivo.</summary>
        private sealed class Corrida238
        {
            public byte FaseAnterior = 255;
            public bool EsperaCero;
            public readonly int[] TicksDeFase = new int[32];   // por NÚMERO de fase (v6.250: hasta la 17)
            public bool OrdenBien = true, RelojBien = true;
            public int RunasNacidas, RunasMax;   // v6.250: la lluvia se fue — deben quedar en 0
            public int Largos, Cortos; public bool GirosBien = true, BocaBien = true, PerfilBien = true, AlcanceProbado, AlcanceBien;
            public int EstallidoNacidos, EstallidoPositivos, EstallidoNegativos, ApagadosEn = -1;
            public bool EstallidoVivoBien = true;
            public int IraTicks; public bool IraNoHiere = true;
            public int VidaMinima = int.MaxValue; public bool VioUnoDeVida, MurioElJugador;
            public bool HierroBien = true, ClavadoBien = true, MiradaBien = true, CubreBien = true, OrbitaBien = true;
            public int AprisionaTicks, AprisionaConSombras, SombrasMax; public bool AprisionaBien = true;
            public bool RayosProbados, RayosHieren; public int VidaAntesDeLosRayos, VidaTrasLosRayos;
            public int AtraccionTicks, AtraccionConSombras, AtraccionSombrasMax; public bool AtraccionBien = true;
            public float DistanciaALaMeta = -1f, AtraccionDistanciaMax;
            // v6.238 — EL GRITO Y EL ARO
            public bool CamaraBien = true;
            public int GritoAprisionaTicks, GritoAprisionaConSombras;
            public int OndaVida0, OndaVidaTras0, OndaVida11, OndaVida12, OndaVidaFinal;
            public int AroNaceEn = -1; public bool AroBien = true, AroEntero, AroCentrado, FueraDeVentanaBien = true;
            public bool AroRadioBien = true; public string AroRadioDetalle = "";
            public bool LeyProbada, TironBien, LeyClavadoBien, EmpujeBien, DiagonalBien, LeyAlcanceBien, ElAroNoHiere;
            public int DentroEn, ClavadoEn;
            public readonly int[] OjosCargan = new int[32];
            public int TironEsperado = -1; public string HierroDetalle = "", VidaCeroEn = "", AroDetalle = ""; public bool MuñecoBlindado;
            // v6.238 — EL GIRO A LA MITAD Y EL TECHO DE DAÑO
            public float LargoRumbo0, LargoGiroMedio, CortoRumbo0, CortoGiroMedio;
            public bool TechoProbado, TechoDeLaIraProbado, SueloMata;
            public int TechoVidaTrasElGolpe, TechoVidaTrasElGolpeDebil, TechoVidaFuera, TechoVidaDeLaIra;
            public string TechoDetalle = "", TechoDetalleDeLaIra = "";
            // v6.250 — EL FINAL NUEVO: el agujero y sus partículas, los pernos de los recuerdos y la vida
            public bool AgujeroBien = true, PernosBien = true, ParticulasBien = true, FinalLimpio = true;
            public int AgujeroTicks, AgujeroFaseTicks, AgujeroNacidos, DañoDelAgujero = -1, DañoDeLaParticula = -1; public string AgujeroDetalle = "";
            public int PernosNacidos, PernosHostiles, ParticulasNacidas, ParticulasHostiles, IrasFinales;
            public int PernosAntesDeSoltar, PernosFueraDeLaEscena, PernosEnLasFiguras, ParticulasFueraDelAgujero;
            public int VidaAlImplosionar = -1, VidaAlEstallar = -1, VidaAlAturdirse = -1;
            public int TrazaVida = -1, TrazaMaxima = -1, TrazaMaxima2 = -1; public string VidaTraza = "";
            public float ParticulaCerca = float.MaxValue, ParticulaLejos;
        }

        private static int _v238Bien, _v238Mal;
        private static bool _v238Cerrado, _v238Estatico, _v238RayosPendiente;
        private static Vector2 _v238DondeEstaba;
        private static int _v238Etapa;            // 0 la pelea · 1 la fase 2 sin iras · 2 la espera de los 10 s · 3 muestrea · 4 la ira es única
        private static int _v238Numero, _v238Daño0, _v238FinReloj, _v238EsperaDesde, _v238Tope, _v238NacioSolo;
        private static int _v238Ira1Reloj;   // v6.252: el reloj del dios al arrancar su única ira (la de la fase 3)
        private static bool _v238MidoLaDemora;   // v6.252: la demora de la única ira ya se midió (una sola vez)
        private static int _v238IrasSuetas, _v238OjosColosales;
        private static Corrida238 _v238Corrida;
        private static byte[] _v238Fases;
        private static readonly HashSet<int> _v238Estados = new HashSet<int>();
        private static readonly bool[] _v238VistoNpc = new bool[Main.maxNPCs];

        // los números de las conductas del universo en el catálogo de la casa
        private static int _v238Largo = -1, _v238Corto = -1, _v238Estallido = -1, _v238IraJefe = -1;
        private static float _v238CargaLarga, _v238LaserLargo, _v238CargaCorta, _v238LaserCorto, _v238CargaEstallido, _v238LaserEstallido;

        // los números de las fases (son privados del dios: se leen una vez)
        private static byte _dAtr, _dGrito, _dOjos, _dCubo, _dDode, _dIco, _dExp, _dCam, _dAtur;
        // v6.250 — el final nuevo: la entrada al grimorio, el grito, la bruma, el agujero, la implosión, el colapso y el estallido
        private static byte _dEntrada, _dGritoFinal, _dBruma, _dAgujero, _dImplosion, _dColapso, _dEstallido;
        private static int _enreda, _atrDuracion, _gritoSuelta, _duracion;

        // lo que ya se vio de cada proyectil (nace, vive, muere)
        private static readonly bool[] _v238Visto = new bool[Main.maxProjectiles];
        private static readonly bool[] _v238Nacio = new bool[Main.maxProjectiles];
        private static readonly byte[] _v238Clase = new byte[Main.maxProjectiles];
        private static readonly float[] _v238Rot = new float[Main.maxProjectiles];
        private static readonly double[] _v238Giro = new double[Main.maxProjectiles];
        private static readonly float[] _v238RelojRuna = new float[Main.maxProjectiles];   // el ai[0] de la runa vista la última vez en ese hueco
        private static readonly int[] _v238Vida238 = new int[Main.maxProjectiles];       // v6.250: el timeLeft del perno o la partícula vistos la última vez en ese hueco

        private static void C238(string que, bool bien, string detalle = "")
        {
            _v238Bien += bien ? 1 : 0;
            _v238Mal += bien ? 0 : 1;
            Registrar("[v6.238] DEFINITIVO238 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        // ── LA LECTURA POR REFLEXIÓN (todo lo del definitivo es internal) ──

        private static object Lee238(object o, string nombre)
        {
            Type t = typeof(AethonSellado);
            PropertyInfo p = t.GetProperty(nombre, Banderas238);
            if (p != null) return p.GetValue(o, null);
            FieldInfo f = t.GetField(nombre, Banderas238);
            return f != null ? f.GetValue(o) : null;
        }

        private static bool Bool238(object o, string nombre) => Lee238(o, nombre) is bool b && b;

        private static int Num238(object o, string nombre)
        {
            object v = Lee238(o, nombre);
            return v == null ? int.MinValue : Convert.ToInt32(v);
        }

        private static float Flot238(object o, string nombre)
        {
            object v = Lee238(o, nombre);
            return v == null ? float.NaN : Convert.ToSingle(v);
        }

        private static Vector2 Vec238(object o, string nombre) => Lee238(o, nombre) is Vector2 v ? v : Vector2.Zero;

        private static object Estatica238(string metodo, params object[] argumentos)
            => typeof(AethonSellado).GetMethod(metodo, Banderas238)?.Invoke(null, argumentos);

        private static float EstaticaF238(string metodo, params object[] argumentos)
            => Convert.ToSingle(Estatica238(metodo, argumentos));

        private static int EstaticaI238(string metodo, params object[] argumentos)
            => Convert.ToInt32(Estatica238(metodo, argumentos));

        private static int Const238(string nombre)
        {
            object v = typeof(AethonSellado).GetField(nombre, Banderas238)?.GetValue(null);
            return v == null ? int.MinValue : Convert.ToInt32(v);
        }

        private static float ConstF238(Type tipo, string nombre)
        {
            object v = tipo.GetField(nombre, Banderas238)?.GetValue(null);
            return v is float valor ? valor : v is int entero ? entero : float.NaN;
        }

        private static bool AlguienFuera238()
            => typeof(JugadorPresoDelDefinitivo).GetProperty("AlguienFueraDelAro", Banderas238)?.GetValue(null) is bool a && a;

        /// <summary>El aro del dios: su centro, su radio y su presencia (la
        /// consulta interna, por reflexión: tiene parámetros de salida).</summary>
        private static bool Aro238(NPC jefe, out Vector2 centro, out float radio, out float alfa)
        {
            centro = Vector2.Zero; radio = 0f; alfa = 0f;
            MethodInfo metodo = typeof(AethonSellado).GetMethod("AroDelDefinitivo", Banderas238);
            if (metodo == null) return false;
            object[] argumentos = { jefe, Vector2.Zero, 0f, 0f };
            bool vivo = (bool)metodo.Invoke(null, argumentos);
            centro = (Vector2)argumentos[1];
            radio = (float)argumentos[2];
            alfa = (float)argumentos[3];
            return vivo;
        }

        // ── EL BANCO ──

        private static void PasoDefinitivo238()
        {
            if (_v238Cerrado) return;
            try
            {
                if (!_v238Estatico)
                {
                    _v238Estatico = true;
                    Estaticas238();
                    _v238Tope = _tick + 60 * 200;
                }
                NPC jefe = _idxJefe >= 0 && _idxJefe < Main.maxNPCs ? Main.npc[_idxJefe] : null;
                if (jefe == null || !jefe.active || !(jefe.ModNPC is AethonSellado))
                {
                    C238("el dios vive todo el banco", false, "el jefe desapareció en el tick " + _tick);
                    Cerrar238();
                    return;
                }
                if (_tick > _v238Tope)
                {
                    C238("el banco termina a tiempo (200 s)", false, "se quedó en la etapa " + _v238Etapa);
                    Cerrar238();
                    return;
                }
                Player p = Main.player[0];
                if (p.dead && _v238Corrida != null) _v238Corrida.MurioElJugador = true;

                // los rayos de los ojos: el muñeco quedó puesto donde convergen
                if (_v238RayosPendiente && _v238Corrida != null)
                {
                    _v238RayosPendiente = false;
                    _v238Corrida.VidaTrasLosRayos = p.statLife;
                    _v238Corrida.RayosHieren = p.statLife < _v238Corrida.VidaAntesDeLosRayos;
                    Registrar("[v6.238] DEFINITIVO238 · LOS RAYOS DE LOS OJOS: el muñeco puesto donde convergen pasa de "
                        + _v238Corrida.VidaAntesDeLosRayos + " a " + p.statLife + " de vida");
                    p.Center = _v238DondeEstaba;
                    p.velocity = Vector2.Zero;
                    p.statLife = p.statLifeMax2;
                    _v238Corrida.MuñecoBlindado = true;
                }
                object m = jefe.ModNPC;
                bool activo = Bool238(m, "DefinitivoActivo");
                byte fase = activo ? (byte)Num238(m, "DefinitivoFase") : (byte)255;
                int reloj = activo ? Num238(m, "DefinitivoReloj") : int.MinValue;

                // mientras las sombras ARRASTRAN o APRISIONAN al muñeco, el
                // arnés lo SUELTA del óvalo: si lo sujetara no se dejaría medir
                _muñecoSuelto = activo && ((fase == _dAtr && reloj >= _enreda) || (fase == _dGrito && reloj < _gritoSuelta));
                Muñeco();

                // v6.252 — LA ÚNICA IRA NACE EN LA FASE 3 (la carta de hoy:
                // «hace la cinematica de ataque 2 veces, esta solo la debe
                // hacer una vez y 10 segundos despues de llegar a la fase
                // 3»): la corrida nace EL MISMO TICK en que el cine arranca
                if (activo && (_v238Etapa == 1 || _v238Etapa == 2) && _v238Corrida == null)
                {
                    Registrar("[v6.238] DEFINITIVO238 · vida del muñeco al nacer el definitivo, antes de curarlo: " + p.statLife + "/" + p.statLifeMax2);
                    CurarAlMuñeco238(p);
                    NaceUnDefinitivo238(jefe, m);
                }
                // FUERA del definitivo el muñeco se cura cada tick: el banco mide el golpe, no la pelea
                if (!activo) CurarAlMuñeco238(p);
                Pasear238(jefe, p, activo, fase, reloj);

                // los siervos del ojo y los muros: solo cuentan los que nacen DURANTE un definitivo
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || i == _idxJefe || _v238VistoNpc[i]) continue;
                    _v238VistoNpc[i] = true;
                    if (activo && n.ModNPC is SirvienteDeOjoDelSello) _v238OjosColosales++;
                }

                switch (_v238Etapa)
                {
                    case 0:
                        // LA PELEA: en cuanto el dios pelea, el banco baja su vida al 66 %
                        if ((int)jefe.ai[0] != 1) return;
                        _v238Daño0 = jefe.damage;
                        _jefeTocado = true;
                        jefe.life = (int)(jefe.lifeMax * 0.66f) - 1;
                        _v238EsperaDesde = _tick;
                        _v238Etapa = 1;
                        Registrar("[v6.238] DEFINITIVO238 · la pelea empezó (tick " + _tick + "): el banco baja la vida del dios al 66 % · daño de contacto " + _v238Daño0);
                        return;
                    case 1:
                    {
                        // v6.252 — LA FASE 2 YA NO TIENE IRAS (la carta de hoy:
                        // «hace la cinematica de ataque 2 veces, esta solo la
                        // debe hacer una vez y 10 segundos despues de llegar a
                        // la fase 3» — la cadencia de los 60 s de la v6.251
                        // MURIÓ). El banco aguanta la fase 2 un buen rato
                        // (1800 t = 30 s) comprobando que NINGÚN definitivo
                        // nace y que la coreografía normal sigue; después baja
                        // la vida al 33 % y cruza a la fase 3.
                        _v238Estados.Add(AethonSellado.EstadoDivino);
                        if (activo)
                        {
                            C238("la fase 2 ya no lanza la cinematográfica de ataque (la ira única vive en la fase 3)", false,
                                "nació un definitivo en fase 2 (usos " + Num238(m, "DefinitivoUsos") + ")");
                            Cerrar238();
                            return;
                        }
                        if (_tick - _v238EsperaDesde > 1800)
                        {
                            C238("la fase 2 ya no lanza la cinematográfica de ataque: 30 s de coreografía normal sin ninguno",
                                Num238(m, "DefinitivoUsos") == 0 && !_v238Estados.Contains(21),
                                "usos " + Num238(m, "DefinitivoUsos") + " · estados vistos " + _v238Estados.Count);
                            // EL CRUCE AL 33 %: la fase 3 (con su rugido dentro
                            // de la espera de los 10 s)
                            _jefeTocado = true;
                            jefe.life = (int)(jefe.lifeMax * 0.33f) - 1;
                            _v238EsperaDesde = _tick;
                            _v238Estados.Clear();
                            _v238Etapa = 2;
                        }
                        return;
                    }
                    case 2:
                    {
                        // v6.252 — LA ÚNICA IRA: 10 s (600 t) después de LLEGAR a
                        // la fase 3 (la carta). El rugido de 3 s vive dentro de
                        // la espera; mientras tanto, la coreografía normal
                        // sigue (el estado divino no es el definitivo). La
                        // etapa se QUEDA AQUÍ mientras el cine corre (la
                        // corrida sólo muestrea en las etapas 1 y 2).
                        if (!activo)
                        {
                            // LA IRA YA CORRIÓ (la corrida vive): la etapa 3
                            // cierra su muestreo y espera a ver si nace otra
                            // (no debe: la ira es única)
                            if (_v238Corrida != null) { _v238Etapa = 3; return; }
                            _v238Estados.Add(AethonSellado.EstadoDivino);
                            if (_tick - _v238EsperaDesde > Const238("IRA_FASE3_DESPUES") + 900)
                            {
                                C238("la única ira nace 10 s (600 t) después de llegar a la fase 3", false,
                                    "no nació en " + (_tick - _v238EsperaDesde) + " t · usos " + Num238(m, "DefinitivoUsos"));
                                Cerrar238();
                            }
                            return;
                        }
                        if (!_v238MidoLaDemora)
                        {
                            _v238MidoLaDemora = true;
                            int demora = (int)jefe.ai[1] - Num238(m, "_mIraFase3Arranque");
                            bool coreografiaMientras = _v238Estados.Count > 0 && !_v238Estados.Contains(21);
                            C238("la única ira nace 10 s (600 t) después de llegar a la fase 3, con el rugido dentro de la espera",
                                demora >= Const238("IRA_FASE3_DESPUES") - 10 && demora <= Const238("IRA_FASE3_DESPUES") + 120
                                && Num238(m, "DefinitivoUsos") == 1,
                                "la ira nació " + demora + " t después del cruce (el dios en fase "
                                + Num238(m, "_mFaseVida") + ") · usos " + Num238(m, "DefinitivoUsos"));
                            C238("entre el cruce y la ira la coreografía normal sigue (el estado divino deja de ser el definitivo)",
                                coreografiaMientras,
                                "estados vistos: " + _v238Estados.Count + (coreografiaMientras ? "" : " (con el definitivo dentro)"));
                            _v238Ira1Reloj = (int)jefe.ai[1];
                        }
                        return;   // el cine corre: la corrida muestrea
                    }
                    case 3:
                        // LA ÚNICA IRA CORRE (la corrida la muestrea entera);
                        // al acabar, el banco comprueba que NUNCA nace otra
                        if (_v238Corrida != null && !activo)
                        {
                            TerminaLaCorrida238(jefe, p);
                            _v238EsperaDesde = _tick;
                            _v238Estados.Clear();
                            _v238Etapa = 4;
                        }
                        return;
                    case 4:
                        // LA IRA ES ÚNICA: pasada la enfriada (y un rato más),
                        // no nace ninguna segunda
                        _v238Estados.Add(AethonSellado.EstadoDivino);
                        if (_tick - _v238EsperaDesde > Const238("ENFRIAMIENTO_DEL_DEFINITIVO") + 900)
                        {
                            C238("la cinematográfica de ataque se hace UNA sola vez por pelea (la carta: «esta solo la debe hacer una vez»)",
                                Num238(m, "DefinitivoUsos") == 1 && !_v238Estados.Contains(21),
                                "usos " + Num238(m, "DefinitivoUsos") + " · estados tras la ira "
                                + _v238Estados.Count + (_v238Estados.Contains(21) ? " (con otro definitivo)" : ""));
                            Cerrar238();
                        }
                        return;
                }
            }
            catch (Exception ex)
            {
                C238("el banco corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                Cerrar238();
            }
        }

        /// <summary>Lo que no cambia entre corridas: las constantes, el catálogo y las consultas puras.</summary>
        private static void Estaticas238()
        {
            _dAtr = (byte)Const238("D_ATRACCION"); _dGrito = (byte)Const238("D_GRITO"); _dOjos = (byte)Const238("D_OJOS");
            _dCubo = (byte)Const238("D_CUBO"); _dDode = (byte)Const238("D_DODECAEDRO"); _dIco = (byte)Const238("D_ICOSAEDRO");
            _dExp = (byte)Const238("D_EXPLOSION"); _dCam = (byte)Const238("D_CAMARA"); _dAtur = (byte)Const238("D_ATURDIDO");
            // v6.250 — el final nuevo (la vieja fase del grimorio, la 8, ya no existe)
            _dEntrada = (byte)Const238("D_ENTRADA"); _dGritoFinal = (byte)Const238("D_GRITO_FINAL"); _dBruma = (byte)Const238("D_BRUMA");
            _dAgujero = (byte)Const238("D_AGUJERO"); _dImplosion = (byte)Const238("D_IMPLOSION"); _dColapso = (byte)Const238("D_COLAPSO");
            _dEstallido = (byte)Const238("D_ESTALLIDO");
            _enreda = Const238("ATRACCION_ENREDA"); _atrDuracion = Const238("DURACION_ATRACCION"); _gritoSuelta = Const238("GRITO_SUELTA");
            _duracion = Const238("DURACION_DEL_DEFINITIVO");

            _v238Largo = Efectos.Conducto.NumeroDe<ConductaBarridoDelUniverso>();
            _v238Corto = Efectos.Conducto.NumeroDe<ConductaVueltaCortaDelUniverso>();
            _v238Estallido = Efectos.Conducto.NumeroDe<ConductaEstallidoDelUniverso>();
            _v238IraJefe = Efectos.Conducto.NumeroDe<ConductaIraDelJefe>();
            _v238CargaLarga = Efectos.Conducto.Plantilla(_v238Largo).Carga; _v238LaserLargo = Efectos.Conducto.Plantilla(_v238Largo).Laser;
            _v238CargaCorta = Efectos.Conducto.Plantilla(_v238Corto).Carga; _v238LaserCorto = Efectos.Conducto.Plantilla(_v238Corto).Laser;
            _v238CargaEstallido = Efectos.Conducto.Plantilla(_v238Estallido).Carga; _v238LaserEstallido = Efectos.Conducto.Plantilla(_v238Estallido).Laser;

            // LAS FASES (v6.250: dieciséis — la entrada al grimorio y el final nuevo sustituyen a la vieja fase del grimorio)
            _v238Fases = typeof(AethonSellado).GetField("FasesDelDefinitivo", Banderas238)?.GetValue(null) as byte[];
            byte[] ordenBueno = { 10, 0, 2, 3, 4, 5, 6, 7, 11, 12, 13, 14, 15, 16, 17, 9 };
            int[] esperadas = new int[18];   // por NÚMERO de fase
            esperadas[10] = 150; esperadas[0] = 150; esperadas[2] = 150; esperadas[3] = 565; esperadas[4] = 235; esperadas[5] = 445;
            esperadas[6] = 150; esperadas[7] = 45; esperadas[11] = 90; esperadas[12] = 75; esperadas[13] = 60; esperadas[14] = 300;
            esperadas[15] = 60; esperadas[16] = 45; esperadas[17] = 270; esperadas[9] = 120;
            bool enOrden = _v238Fases != null && _v238Fases.Length == 16;
            int suma = 0;
            bool duraciones = true;
            string vistas = "";
            for (byte f = 0; f < 16 && _v238Fases != null; f++)
            {
                byte numero = _v238Fases[f];
                enOrden &= numero == ordenBueno[f];
                int d = EstaticaI238("DuracionDeLaFaseDelDefinitivo", numero);
                suma += d;
                duraciones &= d == esperadas[numero];
                vistas += (f > 0 ? "·" : "") + d;
            }
            C238("las dieciséis fases del definitivo, en orden (la atracción abre, el grito crea el aro, el estallido suelta las ondas y el aturdido cierra)", enOrden,
                _v238Fases == null ? "sin la tabla" : _v238Fases.Length + " fases");
            C238("el definitivo dura la suma de sus dieciséis fases (2910 t = 48,5 s)", _duracion == 2910 && suma == 2910, suma + " t");
            C238("las fases duran 150·150·150·565·235·445·150·45·90·75·60·300·60·45·270·120", duraciones, vistas);
            C238("la vieja fase del grimorio (la 8) ya no existe y los números de las fases nuevas son 11 a 17",
                Array.IndexOf(_v238Fases ?? new byte[0], (byte)8) < 0 && _dEntrada == 11 && _dEstallido == 17,
                "entrada " + _dEntrada + " · estallido " + _dEstallido);

            // EL GRITO Y EL ARO
            bool constantes = ConstF238(typeof(AethonSellado), "RADIO_DEL_ARO") == 2000f && Const238("GRITO_ONDAS") == 3
                && Const238("GRITO_DAÑO_DE_LA_ONDA") == 11 && Const238("GRITO_VIDA_QUE_LA_ONDA_NO_TOCA") == 12
                && ConstF238(typeof(AethonSellado), "GRITO_ONDA_POR_TICK") == 60f && ConstF238(typeof(AethonSellado), "GRITO_ONDA_ALCANCE") == 2600f
                && _gritoSuelta == 120 && Const238("GRITO_ARO_NACE") == 85 && Const238("GRITO_ARO_ENTERO") == 115
                && ConstF238(typeof(AethonSellado), "GRITO_BRUMA_ALCANCE") == 2600f && Const238("GRITO_BRUMA_TERMINA") == 110;
            C238("el grito: tres ondas de 11 que no tocan al que tiene menos de 12 de vida, el aro de 2000 px nace a los 85 ticks y el dios suelta al jugador a los 120",
                constantes, "aro " + ConstF238(typeof(AethonSellado), "RADIO_DEL_ARO") + " px · suelta en " + _gritoSuelta);
            bool daño = EstaticaI238("DañoDeLaOnda", 1) == 0 && EstaticaI238("DañoDeLaOnda", 11) == 0 && EstaticaI238("DañoDeLaOnda", 12) == 11
                && EstaticaI238("DañoDeLaOnda", 13) == 11 && EstaticaI238("DañoDeLaOnda", 500) == 11 && EstaticaI238("DañoDeLaOnda", 0) == 0;
            C238("las ondas hacen 11 de daño y 0 por debajo de 12 de vida (así nunca matan)", daño,
                "con 11 → " + EstaticaI238("DañoDeLaOnda", 11) + " · con 12 → " + EstaticaI238("DañoDeLaOnda", 12));
            bool radios = EstaticaF238("RadioDeLaOnda", 9, 0) < 0f && EstaticaF238("RadioDeLaOnda", 10, 0) == 0f
                && EstaticaF238("RadioDeLaOnda", 39, 1) < 0f && EstaticaF238("RadioDeLaOnda", 40, 1) == 0f
                && EstaticaF238("RadioDeLaOnda", 70, 2) == 0f && EstaticaF238("RadioDeLaOnda", 30, 0) == 1200f
                && EstaticaF238("RadioDeLaOnda", 100, 2) == 1800f;
            C238("las ondas nacen en los ticks 10, 40 y 70 y corren a 60 px por tick", radios, "");
            float frente85 = EstaticaF238("RadioDelFrenteDeBruma", 85);
            bool frente = EstaticaF238("RadioDelFrenteDeBruma", 0) == 0f && Math.Abs(EstaticaF238("RadioDelFrenteDeBruma", 55) - 1300f) < 0.01f
                && EstaticaF238("RadioDelFrenteDeBruma", 110) == 2600f && EstaticaF238("RadioDelFrenteDeBruma", 150) == 2600f
                && frente85 >= 2000f && EstaticaF238("RadioDelFrenteDeBruma", 84) < 2000f;
            C238("la ola de bruma se expande hasta 2600 px (más allá de la pantalla) en 110 ticks y pasa por el radio del aro en el tick 85",
                frente, "a los 85 ticks: " + frente85.ToString("0") + " px");
            int seApagaElAro = EstaticaI238("DuracionDeLaFaseDelDefinitivo", _dImplosion) - 1 - Const238("ARO_SE_APAGA_EN");
            float[] alfas = {
                EstaticaF238("AlfaDelAroEn", _dGrito, 84), EstaticaF238("AlfaDelAroEn", _dGrito, 85), EstaticaF238("AlfaDelAroEn", _dGrito, 115),
                EstaticaF238("AlfaDelAroEn", _dGrito, -1), EstaticaF238("AlfaDelAroEn", _dOjos, 0), EstaticaF238("AlfaDelAroEn", _dIco, 294),
                EstaticaF238("AlfaDelAroEn", _dExp, 89), EstaticaF238("AlfaDelAroEn", _dExp, 120), EstaticaF238("AlfaDelAroEn", _dCam, 0),
                EstaticaF238("AlfaDelAroEn", _dAtr, 0), EstaticaF238("AlfaDelAroEn", _dAgujero, 299),
                // a mitad del fundido, y el tick de ARRANQUE (reloj −1) de cada fase: el aro sigue entero, sin parpadear
                EstaticaF238("AlfaDelAroEn", _dGrito, 100), EstaticaF238("AlfaDelAroEn", _dOjos, -1), EstaticaF238("AlfaDelAroEn", _dCubo, -1),
                EstaticaF238("AlfaDelAroEn", _dExp, -1), EstaticaF238("AlfaDelAroEn", _dCam, -1),
                // v6.250 — EL ARO VIVE HASTA LA IMPLOSIÓN: ya no muere con el estallido de las figuras
                EstaticaF238("AlfaDelAroEn", _dEstallido, 0), EstaticaF238("AlfaDelAroEn", _dAtur, 0),
                EstaticaF238("AlfaDelAroEn", _dImplosion, seApagaElAro - 1), EstaticaF238("AlfaDelAroEn", _dImplosion, EstaticaI238("DuracionDeLaFaseDelDefinitivo", _dImplosion) - 1),
                EstaticaF238("AlfaDelAroEn", _dImplosion, seApagaElAro + Const238("ARO_SE_APAGA_EN") / 2), EstaticaF238("AlfaDelAroEn", _dCam, EstaticaI238("DuracionDeLaFaseDelDefinitivo", _dCam) - 1),
                EstaticaF238("AlfaDelAroEn", _dColapso, 0), EstaticaF238("AlfaDelAroEn", _dAgujero, -1), EstaticaF238("AlfaDelAroEn", _dEstallido, -1) };
            bool aro = alfas[0] == 0f && alfas[1] == 0f && alfas[11] == 0.5f && alfas[2] == 1f && alfas[3] == 0f
                && alfas[4] == 1f && alfas[5] == 1f && alfas[6] == 1f && alfas[7] == 1f && alfas[8] == 1f
                && alfas[9] == 0f && alfas[10] == 1f && alfas[12] == 1f && alfas[13] == 1f && alfas[14] == 1f && alfas[15] == 1f
                && alfas[16] == 0f && alfas[17] == 0f && alfas[18] == 1f && alfas[19] == 0f && alfas[20] == 0.5f && alfas[21] == 1f
                && alfas[22] == 0f && alfas[23] == 1f && alfas[24] == 0f;
            C238("el aro nace fundido (85 → 115, a mitad a los 100), vive entero desde los ojos hasta el final del agujero sin parpadear entre fases, se apaga fundido en los 6 últimos ticks de la implosión y no existe fuera de ahí",
                aro, "84:" + alfas[0].ToString("0.00") + " · 85:" + alfas[1].ToString("0.00") + " · 100:" + alfas[11].ToString("0.00")
                + " · 115:" + alfas[2].ToString("0.00") + " · arranque de ojos/cubo/explosión/cámara: " + alfas[12].ToString("0") + "/"
                + alfas[13].ToString("0") + "/" + alfas[14].ToString("0") + "/" + alfas[15].ToString("0")
                + " · explosión 89:" + alfas[6].ToString("0.00") + " → 120:" + alfas[7].ToString("0.00")
                + " · implosión " + (seApagaElAro - 1) + ":" + alfas[18].ToString("0.00") + " · mitad del apagado:" + alfas[20].ToString("0.00")
                + " · último tick:" + alfas[19].ToString("0.00") + " · colapso:" + alfas[22].ToString("0.00"));
            bool radiosDelAro = EstaticaF238("RadioDelAroEn", _dCubo, 100) == 2000f && EstaticaF238("RadioDelAroEn", _dAgujero, 150) == 2000f
                && EstaticaF238("RadioDelAroEn", _dImplosion, -1) == 2000f && EstaticaF238("RadioDelAroEn", _dImplosion, 0) == 2000f
                && EstaticaF238("RadioDelAroEn", _dImplosion, 30) < 1100f && EstaticaF238("RadioDelAroEn", _dImplosion, 30) > 900f
                && EstaticaF238("RadioDelAroEn", _dImplosion, EstaticaI238("DuracionDeLaFaseDelDefinitivo", _dImplosion) - 1) == 0f
                && EstaticaF238("RadioDelAroEn", _dColapso, 0) == 2000f;
            C238("v6.250: «el límite del campo se contrae también hacia su centro» — el radio del aro pasa de 2000 px a 0 a lo largo de la implosión (a mitad, cerca de 1000)",
                radiosDelAro, "implosión reloj 30: " + EstaticaF238("RadioDelAroEn", _dImplosion, 30).ToString("0") + " px · último tick: "
                + EstaticaF238("RadioDelAroEn", _dImplosion, 59).ToString("0") + " px");
            bool brumas = EstaticaF238("DensidadDeLaOlaDelGrito", 0) == 0f && EstaticaF238("DensidadDeLaOlaDelGrito", 20) == 1f
                && EstaticaF238("DensidadDeLaOlaDelGrito", 110) == 1f && EstaticaF238("DensidadDeLaOlaDelGrito", 150) == 0f
                && EstaticaF238("DensidadDeLaBrumaDelCentro", _dCubo, 0) == 1f && EstaticaF238("DensidadDeLaBrumaDelCentro", _dCubo, 40) == 0f
                && EstaticaF238("DensidadDeLaBrumaDelCentro", _dCubo, 550) == 1f && EstaticaF238("DensidadDeLaBrumaDelCentro", _dIco, 410) > 0f
                && EstaticaF238("DensidadDeLaBrumaDelCentro", _dExp, 95) == 0.5f
                && EstaticaF238("DensidadDeLaBrumaDelCentro", _dExp, 100) == 1f && EstaticaF238("DensidadDeLaBrumaDelCentro", _dCam, 0) == 1f
                // v6.250: la bruma del grimorio se fue con su fase; el final nuevo (el grito, la bruma densa, el agujero) se mide en el banco final250
                && EstaticaF238("DensidadDeLaBrumaDelCentro", _dEntrada, 0) == 0f && EstaticaF238("DensidadDeLaBrumaDelCentro", _dAgujero, 100) == 0f
                && EstaticaF238("DensidadDeLaBrumaDelCentro", _dAtr, 0) == 0f && EstaticaF238("DensidadDeLaBrumaDelCentro", _dGrito, 50) == 0f;
            C238("las brumas: la ola del grito (20 → 110 → 150), cada figura nace y muere entre brumas, el estallido y el regreso del dios",
                brumas, "");

            // LA IRA CON SHADER DE UNIVERSO
            PerfilDeHaz fusion = PerfilDeHaz.IraDelUniverso(), ira = PerfilDeHaz.Ira();
            PerfilDeHaz conoDelJefe = Efectos.Conducto.Plantilla(_v238IraJefe).Perfil;   // la Ira que dispara el dios
            bool mismasCapas = fusion.CuerpoConShader && ira.CuerpoConShader
                && fusion.GrosorBruma == ira.GrosorBruma && fusion.AlfaBruma == ira.AlfaBruma
                && fusion.GrosorResplandor == ira.GrosorResplandor && fusion.AlfaResplandor == ira.AlfaResplandor
                && fusion.GrosorAlma == ira.GrosorAlma && fusion.AlfaAlma == ira.AlfaAlma
                && fusion.GrosorNucleo == ira.GrosorNucleo && fusion.AlfaNucleo == ira.AlfaNucleo
                && fusion.GrosorPerlin == ira.GrosorPerlin && fusion.GrosorPerlin > 0f
                && fusion.SolesDeCarga == ira.SolesDeCarga && fusion.SolesDeCarga
                // y la forma y el golpe son LOS DEL CONO DEL JEFE (85 % del ancho, sin aguja, hiere hasta el 76 %), no los del arma
                && fusion.Ancho == conoDelJefe.Ancho && fusion.Aguja == conoDelJefe.Aguja && fusion.Ancho < ira.Ancho
                && fusion.AlcanceDeColision == conoDelJefe.AlcanceDeColision && fusion.SemianguloDeColision == conoDelJefe.SemianguloDeColision;
            C238("«el shader de universo debe estar aplicado sobre el ataque de ira no que sean dos ataques»: un solo perfil con TODAS las capas de la Ira, la forma y el golpe del cono del dios, y el universo en su contorno",
                fusion.UniversoDeFondo && !ira.UniversoDeFondo && !conoDelJefe.UniversoDeFondo && mismasCapas,
                "ancho " + fusion.Ancho + " (cono del dios " + conoDelJefe.Ancho + ", arma " + ira.Ancho + ") · perlin " + fusion.GrosorPerlin);
            C238("«el ataque de ira debe ir más allá de eso»: la Ira del universo llega a 4560 px, más allá del aro de 2000",
                fusion.Largo == 6000f && Math.Abs(fusion.Largo * fusion.AlcanceDeColision - 4560f) < 0.01f,
                fusion.Largo + " × " + fusion.AlcanceDeColision + " = " + (fusion.Largo * fusion.AlcanceDeColision) + " px");
            bool catalogo = _v238Largo >= 0 && _v238Corto >= 0 && _v238Estallido >= 0 && _v238IraJefe >= 0
                && _v238LaserLargo == 300f && _v238LaserCorto == 90f && _v238LaserEstallido == 90f
                && _v238CargaLarga == 60f && _v238CargaCorta == 60f && _v238CargaEstallido == 0f && ConductaDelUniverso.CargaDelBarrido == 60f;
            C238("las tres conductas del universo siguen en el catálogo (láser 300 · 90 · 90; las vueltas cargan 60 y el estallido nace encendido)", catalogo,
                "registradas=" + Efectos.Conducto.Registradas + " · cargas " + _v238CargaLarga + "/" + _v238CargaCorta + "/" + _v238CargaEstallido);
            C238("el cerco rectangular ya no existe (ni su conducta, ni el perfil de sus muros)",
                Type.GetType("AethonMod.Content.VFX.ConductaCercoDelUniverso, AethonMod") == null
                && typeof(PerfilDeHaz).GetMethod("MuroDelUniverso", BindingFlags.Public | BindingFlags.Static) == null
                && Efectos.Conducto.Registradas == 10, "conductas registradas: " + Efectos.Conducto.Registradas);
            Type aroPintor = typeof(AroDelUniverso);
            C238("el aro se pinta con el shader del universo: 160 segmentos y una banda de 64 px de semiancho",
                ConstF238(aroPintor, "SegmentosDelAro") == 160 && ConstF238(aroPintor, "SemianchoDelAro") == 64, "");
            C238("cada barrido enciende donde siempre y el haz nace 40 ticks antes", EstaticaI238("EntraElBarridoLargo", _dCubo) == 70
                && EstaticaI238("EntraElBarridoLargo", _dDode) == -1 && EstaticaI238("EntraElBarridoLargo", _dIco) == 70
                && EstaticaI238("EntraElBarridoCorto", _dCubo) == 400 && EstaticaI238("EntraElBarridoCorto", _dDode) == 70
                && EstaticaI238("EntraElBarridoCorto", _dIco) == -1, "");

            // LOS OJOS
            float[] cargas = {
                EstaticaF238("CargaDeLosOjos", _dCubo, 29), EstaticaF238("CargaDeLosOjos", _dCubo, 30), EstaticaF238("CargaDeLosOjos", _dCubo, 89),
                EstaticaF238("CargaDeLosOjos", _dCubo, 90), EstaticaF238("CargaDeLosOjos", _dExp, 89), EstaticaF238("CargaDeLosOjos", _dExp, 90),
                EstaticaF238("CargaDeLosOjos", _dGrito, 50), EstaticaF238("CargaDeLosOjos", _dOjos, 50) };
            bool cargaBien = cargas[0] < 0f && cargas[1] == 0f && cargas[2] > 0f && cargas[2] < 1f && cargas[3] == 1f
                && cargas[4] == 1f && cargas[5] < 0f && cargas[6] < 0f && cargas[7] < 0f;
            C238("«son estos [los ojos] los que provocan que de la geometría salga el ataque»: cargan desde que nace el haz y arden al encenderse",
                cargaBien, "cubo 89:" + cargas[2].ToString("0.00") + " → 90:" + cargas[3].ToString("0.00"));
            bool orbitas = ConstF238(typeof(AethonSellado), "ORBITA_DE_LOS_OJOS") == 92f && ConstF238(typeof(AethonSellado), "ORBITA_DE_LA_GEOMETRIA") == 180f
                && 180f > GeometriaDelCuboSolar.LadoDeCara * MathF.Sqrt(3f) / 2f * 1.35f;
            C238("los ojos rodean la geometría: su órbita pasa de 92 px a 180 px (fuera del circunradio del cubo solar, 122,8 px)", orbitas, "");

            // LA LEY CIRCULAR
            Type preso = typeof(JugadorPresoDelDefinitivo);
            C238("la ley del aro: respiro 72 px · alcance 2600 px · tirón del 20 % entre 8 y 64 px por tick",
                ConstF238(preso, "RespiroDelAro") == 72f && ConstF238(preso, "AlcanceDelAro") == 2600f
                && ConstF238(preso, "TirónDelAro") == 0.20f && ConstF238(preso, "SueloDelTirón") == 8f
                && ConstF238(preso, "TechoDelTirón") == 64f, "");
            var runa = new RunaOrbitanteDelSelloProyectil();
            C238("la lluvia es horaria: la runa orbitante gira en sentido horario y se aleja",
                runa.Vueltas > 0f && runa.Radio1 > runa.Radio0 && runa.Vida > 0, "");
            C238("el jugador lleva la regla del preso del definitivo", Main.player[0].GetModPlayer<JugadorPresoDelDefinitivo>() != null, "");
            C238("«no debe ser lanzado tan seguido» (1500 t de enfriamiento) y la carta de la v6.252: la cinematográfica de ataque UNA sola vez por pelea, 600 t (10 s) después de LLEGAR a la fase 3",
                Const238("ENFRIAMIENTO_DEL_DEFINITIVO") == 1500
                && Const238("IRA_FASE3_DESPUES") == 600,
                "tras la fase 3 " + Const238("IRA_FASE3_DESPUES") + " t · enfriamiento " + Const238("ENFRIAMIENTO_DEL_DEFINITIVO"));

            // v6.249 — EL UNIVERSO SOBRE EL CONO ENTERO, CON SOLO EL CONTORNO.
            //     Sustituye a las dos bandas gemelas de la v6.238 (nacían al 42 %
            //     del semiancho, fuera del plasma): la carta de esta versión pide
            //     quitar el color del ataque, dejar su contorno y llenar con el
            //     shader el espacio que queda.
            Type conducto = typeof(Efectos.Conducto);
            float kDelPlasma = ConstF238(conducto, "KDelPlasma"), filoDelCuerpo = ConstF238(conducto, "FiloDelCuerpo");
            float muereLaVentana = ConstF238(conducto, "MuereLaBanda"), grosorDelFilo = ConstF238(conducto, "GrosorDelFilo");
            float[] estacion = new float[4], fuerza = new float[4];
            bool estacionesLeidas = true;
            for (int k = 0; k < 4; k++)
            {
                object e = EstaticaDe238(conducto, "EstacionDelUniverso", k), f = EstaticaDe238(conducto, "FuerzaDelUniverso", k);
                estacionesLeidas &= e != null && f != null;
                estacion[k] = Convert.ToSingle(e);
                fuerza[k] = Convert.ToSingle(f);
            }
            int estacionesDeLaVentana = Const238De(conducto, "EstacionesDelUniverso");
            bool forma = estacionesLeidas && estacionesDeLaVentana == 4 && kDelPlasma == 1.8f && Math.Abs(filoDelCuerpo - 1f / 1.8f) < 1e-6f
                && muereLaVentana == 0.75f && filoDelCuerpo < muereLaVentana
                && estacion[0] == -muereLaVentana && estacion[1] == -filoDelCuerpo && estacion[2] == filoDelCuerpo && estacion[3] == muereLaVentana
                // las tres franjas van seguidas, del borde de un lado al del otro, SIN hueco
                && estacion[0] < estacion[1] && estacion[1] < estacion[2] && estacion[2] < estacion[3];
            bool simetria = estacionesLeidas && estacion[0] == -estacion[3] && estacion[1] == -estacion[2];
            string detalleForma = "leídas " + estacionesLeidas + " · K " + (kDelPlasma == 1.8f) + " · filo " + (Math.Abs(filoDelCuerpo - 1f / 1.8f) < 1e-6f)
                + " · e0 " + (estacion[0] == -muereLaVentana) + " · e1 " + (estacion[1] == -filoDelCuerpo) + " · e2 " + (estacion[2] == filoDelCuerpo)
                + " · e3 " + (estacion[3] == muereLaVentana) + " · muere " + (muereLaVentana == 0.75f) + " · orden " + (filoDelCuerpo < muereLaVentana)
                + " · simetría " + simetria + " · crudas " + string.Join("·", Array.ConvertAll(estacion, x => x.ToString("R")))
                + " · estaciones de la ventana " + estacionesDeLaVentana;
            C238("«el shader de universo debe cubrir todo el cono del ataque»: UNA sola ventana por sección, de falda a falda (del −75 % al +75 % del semiancho) pasando por los dos filos, con sus tres franjas seguidas y sin hueco",
                forma && simetria,
                "K " + kDelPlasma + " · filo " + filoDelCuerpo.ToString("0.0000") + " · estaciones "
                + string.Join("·", Array.ConvertAll(estacion, x => x.ToString("0.0000"))) + " · " + detalleForma);
            bool contorno = conducto.GetMethod("CapaDelContorno", Banderas238) != null
                && grosorDelFilo > 0f && grosorDelFilo < 1f
                // y las dos bandas gemelas de la v6.238 ya no existen
                && conducto.GetMethod("EstacionDelContorno", Banderas238) == null && conducto.GetMethod("FuerzaDelContorno", Banderas238) == null
                && Const238De(conducto, "EstacionesPorBanda") == int.MinValue && Const238De(conducto, "EstacionesDelContorno") == int.MinValue
                && Const238De(conducto, "NaceLaBanda") == int.MinValue;
            bool plena = estacionesLeidas && fuerza[1] == 1f && fuerza[2] == 1f && fuerza[0] == 0f && fuerza[3] == 0f;
            C238("«quita el color del ataque y deja su contorno; en el espacio que queda va el shader»: la ventana cubre el cono entero (fuerza plena en los dos filos, donde se apagaba el plasma) y se funde a cero en las dos faldas; el contorno son dos filos finos en ese mismo sitio y las bandas gemelas de la v6.238 ya no existen",
                plena && contorno, "fuerzas " + string.Join("·", Array.ConvertAll(fuerza, x => x.ToString("0.00"))) + " · grosor del filo " + grosorDelFilo + " · contorno " + contorno);
            // La vista de vanilla no existe en un servidor sin ventana (Main.GameViewMatrix
            // es nulo): la matriz no se puede evaluar aquí. Lo que sí se puede leer es el
            // CUERPO de la propiedad, instrucción a instrucción: debe ser, y solo ser, una
            // llamada a Main.GameViewMatrix.NormalizedTransformationmatrix (la misma que
            // recibe el sombreador del plasma en uTransformMatrix).
            MethodInfo lectorDeLaMatriz = conducto.GetProperty("TransformacionAlPantalla", Banderas238)?.GetGetMethod(true);
            string detalleMatriz = "sin la propiedad";
            bool mismaMatriz = false;
            try
            {
                byte[] il = lectorDeLaMatriz?.GetMethodBody()?.GetILAsByteArray();
                // el cuerpo esperado son 11 bytes: el campo Main.GameViewMatrix (su
                // dirección, 0x7E, o su captador, 0x28), la llamada al captador de la
                // matriz (0x28 o 0x6F) y «ret» (0x2A)
                if (il != null && il.Length == 11 && (il[0] == 0x7E || il[0] == 0x28) && (il[5] == 0x28 || il[5] == 0x6F) && il[10] == 0x2A)
                {
                    MemberInfo vista = il[0] == 0x7E
                        ? (MemberInfo)lectorDeLaMatriz.Module.ResolveField(BitConverter.ToInt32(il, 1))
                        : lectorDeLaMatriz.Module.ResolveMethod(BitConverter.ToInt32(il, 1));
                    MethodBase matriz = lectorDeLaMatriz.Module.ResolveMethod(BitConverter.ToInt32(il, 6));
                    mismaMatriz = vista.DeclaringType == typeof(Main) && vista.Name.Replace("get_", "") == "GameViewMatrix"
                        && matriz.DeclaringType?.Name == "SpriteViewMatrix" && matriz.DeclaringType?.Assembly == typeof(Main).Assembly
                        && matriz.Name == "get_NormalizedTransformationmatrix";
                    detalleMatriz = vista.DeclaringType?.Name + "." + vista.Name + " → " + matriz.DeclaringType?.Name + "." + matriz.Name;
                }
                else detalleMatriz = il == null ? "sin cuerpo" : "cuerpo de " + il.Length + " bytes: " + BitConverter.ToString(il);
            }
            catch (Exception ex) { detalleMatriz = ex.GetType().Name + ": " + ex.Message; }
            C238("«el shader de universo esta mal centrado»: el contorno llega a pantalla por LA MISMA matriz que el cuerpo de la Ira (no hay dos dibujos que hacer casar: hay uno, medido dos veces); en un servidor sin ventana la vista no existe, así que se lee la propiedad instrucción a instrucción",
                mismaMatriz, detalleMatriz);

            // v6.238 — EL TECHO DE DAÑO DEL ARO: las constantes y la cuenta
            Type presoDelTecho = typeof(JugadorPresoDelDefinitivo);
            MethodInfo techoDe = presoDelTecho.GetMethod("TechoDeDaño", Banderas238);
            int vidaMaximaReal = Main.player[0].statLifeMax2;
            int techo100 = -1, techo500 = -1, techo2000 = -1;
            try
            {
                Main.player[0].statLifeMax2 = 100; techo100 = Convert.ToInt32(techoDe?.Invoke(null, new object[] { Main.player[0] }));
                Main.player[0].statLifeMax2 = 500; techo500 = Convert.ToInt32(techoDe?.Invoke(null, new object[] { Main.player[0] }));
                Main.player[0].statLifeMax2 = 2000; techo2000 = Convert.ToInt32(techoDe?.Invoke(null, new object[] { Main.player[0] }));
            }
            finally { Main.player[0].statLifeMax2 = vidaMaximaReal; }
            C238("«todo el daño que recibe se reduce a un 7 % de su vida total en ese momento»: la ley existe (ModifyHurt), su porción es 0,07 y su techo es el 7 % de la vida máxima (100 → 7 · 500 → 35 · 2000 → 140)",
                techoDe != null && presoDelTecho.GetMethod("ModifyHurt", Banderas238) != null
                && ConstF238(presoDelTecho, "PorcionDeVidaDelTecho") == 0.07f && techo100 == 7 && techo500 == 35 && techo2000 == 140,
                "techo " + techo100 + " · " + techo500 + " · " + techo2000);
            C238("«cualquier ataque lo matara si tiene menos de 10 puntos de vida» y «el daño del ataque de ira con shader se debe mantener igual sin cambios»: el umbral es 10 y la Ira del universo queda fuera de la ley",
                Const238De(presoDelTecho, "VidaBajoLaCualTodoMata") == 10
                && (presoDelTecho.GetField("LaIraDelUniversoHiereComoSiempre", Banderas238)?.GetRawConstantValue() is bool exenta && exenta),
                "");

            // v6.238 — EL RELOJ DE LA BRUMA (la bruma se congela en combate)
            Type bruma = Type.GetType("AethonMod.Content.Effects.CieloInteriorEterno, AethonMod");
            C238("la bruma del paisaje tiene reloj propio (se para mientras hay combate) y un radio de combate de 3000 px",
                bruma != null && bruma.GetMethod("PisarElReloj", Banderas238) != null
                && bruma.GetProperty("RelojDeLaBruma", Banderas238) != null && bruma.GetMethod("HayCombate", Banderas238) != null
                && bruma.GetMethod("HornearLasPostales", Banderas238) != null && ConstF238(bruma, "RadioDeCombate") == 3000f,
                bruma == null ? "no se encontró la clase del cielo" : "");
            if (bruma != null && _contadorDeTicks238 != null) ProbarElRelojDeLaBruma238(bruma);
            if (bruma != null) ProbarHayCombate238(bruma, Main.player[0]);
            if (bruma != null) ProbarLasPostales238(bruma);
        }

        /// <summary>La familia de un proyectil del mod: 2 vuelta larga · 3 vuelta
        /// corta · 4 estallido · 5 runa de la lluvia · 6 sombra de la página ·
        /// 7 la Ira final · 8 una Ira suelta del jefe · 0 otra cosa.</summary>
        private static byte Clase238(Projectile pr)
        {
            if (!(pr.ModProjectile is ModProjectile mp)) return 0;
            if (mp is RunaOrbitanteDelSelloProyectil) return 5;
            if (mp is SombraDeLaPaginaJefeProyectil) return 6;
            if (mp is HazDeLaSentenciaFinalProyectil) return 7;
            // v6.250 — lo que nace del final nuevo: el perno de los recuerdos, el agujero y sus partículas tragadas
            if (mp is global::AethonMod.Content.Projectiles.PernoDeRecuerdoProyectil) return 9;
            if (mp is AgujeroRunicoDelFinalProyectil) return 10;
            if (mp is ParticulaAbsorbidaProyectil) return 11;
            if (mp is HazDeLaLibreria)
            {
                int modelo = (int)MathF.Floor(pr.ai[1]);
                if (modelo == _v238Largo) return 2;
                if (modelo == _v238Corto) return 3;
                if (modelo == _v238Estallido) return 4;
                if (modelo == _v238IraJefe) return 8;
            }
            return 0;
        }

        private static float Carga238(byte clase)
            => clase == 2 ? _v238CargaLarga : clase == 3 ? _v238CargaCorta : _v238CargaEstallido;

        private static float Laser238(byte clase)
            => clase == 2 ? _v238LaserLargo : clase == 3 ? _v238LaserCorto : _v238LaserEstallido;

        /// <summary>La curva suave de la casa (el mismo smoothstep del dios).</summary>
        private static float Suave238(float x) => x * x * (3f - 2f * x);

        /// <summary>Lo que duran cargando los ojos en una figura: la unión de
        /// las ventanas de sus barridos (desde que nace el haz — la carga menos
        /// los 20 de la carga vieja — hasta que el láser se apaga).</summary>
        private static int CargaEsperada238(byte fase)
        {
            int carga = (int)ConductaDelUniverso.CargaDelBarrido;
            int[] enciende = { EstaticaI238("EntraElBarridoLargo", fase), EstaticaI238("EntraElBarridoCorto", fase) };
            float[] laser = { _v238LaserLargo, _v238LaserCorto };
            int desde = int.MaxValue, hasta = int.MinValue;
            for (int k = 0; k < 2; k++)
            {
                if (enciende[k] < 0) continue;
                desde = Math.Min(desde, enciende[k] - (carga - 20));
                hasta = Math.Max(hasta, enciende[k] - (carga - 20) + carga + (int)laser[k]);
            }
            return hasta > desde ? hasta - desde : 0;
        }

        private static Rectangle Caja238(Vector2 centro) => new Rectangle((int)centro.X - 10, (int)centro.Y - 21, 20, 42);

        private static bool EsDeLaFigura(byte fase) => fase == _dCubo || fase == _dDode || fase == _dIco;

        /// <summary>El aro falló en este tick: se apunta el PRIMERO.</summary>
        private static void MalDeAro238(Corrida238 c, byte fase, int reloj, float alfa)
        {
            if (c.AroBien) c.AroDetalle = "la primera vez en " + NombreDeFase238(fase) + " reloj " + reloj + ": presencia " + alfa.ToString("0.000");
            c.AroBien = false;
        }

        /// <summary>El RADIO del aro falló en este tick (v6.250: se encoge en
        /// la implosión): se apunta el PRIMERO.</summary>
        private static void MalDelRadioDelAro238(Corrida238 c, byte fase, int reloj, float radio)
        {
            if (c.AroRadioBien) c.AroRadioDetalle = "la primera vez en " + NombreDeFase238(fase) + " reloj " + reloj + ": radio " + radio.ToString("0.0");
            c.AroRadioBien = false;
        }

        /// <summary>El agujero del final falló en este tick: se apunta el PRIMERO.</summary>
        private static void MalDelAgujero238(Corrida238 c, byte fase, int reloj, int vivos, string detalle = "")
        {
            if (c.AgujeroBien) c.AgujeroDetalle = "la primera vez en " + NombreDeFase238(fase) + " reloj " + reloj + ": vivos " + vivos
                + (detalle.Length > 0 ? " · " + detalle : "");
            c.AgujeroBien = false;
        }

        /// <summary>El puesto de una fase dentro de la cinemática: el ORDEN
        /// de la tabla del dios, no su número (los bytes no van en orden).</summary>
        private static int Lugar238(byte fase) => _v238Fases == null ? -1 : Array.IndexOf(_v238Fases, fase);

        /// <summary>El reloj de la escena (los ticks desde que arrancó la
        /// cinemática), contado aquí con las duraciones que publica el dios.</summary>
        private static int Escena238(byte fase, int reloj)
        {
            if (_v238Fases == null || reloj < 0) return -1;
            int antes = 0;
            foreach (byte una in _v238Fases)
            {
                if (una == fase) return antes + reloj;
                antes += EstaticaI238("DuracionDeLaFaseDelDefinitivo", una);
            }
            return -1;
        }

        /// <summary>Un paseo por todos los proyectiles: quién nace, quién vive y
        /// quién muere; y lo que la fase en curso exige.</summary>
        private static void Pasear238(NPC jefe, Player p, bool activo, byte fase, int reloj)
        {
            Corrida238 c = _v238Corrida;
            // v6.251 — la primera muestra es EL TICK EN QUE NACE el cine (la
            // corrida nace en la etapa 1 con la primera ira de la fase 2: si
            // sólo se muestreara en la 2, el reloj 0 se perdería y la ATRACCIÓN
            // mediría 149 en vez de 150)
            bool muestrea = activo && c != null && (_v238Etapa == 1 || _v238Etapa == 2);
            Vector2 ancla = muestrea ? Vec238(jefe.ModNPC, "_mDefAncla") : Vector2.Zero;
            int estallidos = 0, runas = 0, sombras = 0, iras = 0, agujeros = 0, particulas = 0, particulasQueHieren = 0, barridos = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                bool vivo = pr != null && pr.active;
                byte clase = vivo ? Clase238(pr) : (byte)0;
                bool cambia = vivo && _v238Visto[i] && _v238Clase[i] != clase;
                if (_v238Visto[i] && (!vivo || cambia))
                {
                    Fin238(c, _v238Clase[i], _v238Giro[i]);
                    _v238Visto[i] = false;
                }
                if (!vivo || clase == 0) continue;
                float t = pr.ai[0] - 1f;   // la IA ya corrió con el reloj t
                // v6.250 — el perno de los recuerdos y la partícula tragada nacen
                // con la vida a tope: si la vida del hueco SUBE, el hueco estrena
                // otro (el agujero nace una sola vez y no hace falta mirarlo)
                bool otroEnElMismoHueco = (clase == 9 || clase == 11) && _v238Visto[i] && pr.timeLeft > _v238Vida238[i];
                if (otroEnElMismoHueco)
                {
                    Fin238(c, _v238Clase[i], _v238Giro[i]);
                    _v238Nacio[i] = false;
                }
                if (cambia || !_v238Visto[i] || otroEnElMismoHueco)
                {
                    // la runa nace: hueco nuevo, o hueco reutilizado en el mismo tick (su reloj volvió atrás)
                    if (clase == 5 && muestrea && (cambia || !_v238Visto[i] || pr.ai[0] < _v238RelojRuna[i])) c.RunasNacidas++;
                    if (clase == 5) _v238RelojRuna[i] = pr.ai[0];
                    _v238Visto[i] = true;
                    _v238Nacio[i] = false;
                    _v238Clase[i] = clase;
                    _v238Rot[i] = pr.rotation;
                    _v238Giro[i] = 0.0;
                }
                if (clase == 9 || clase == 11) _v238Vida238[i] = pr.timeLeft;
                // el nacimiento se mide cuando la IA del haz ya corrió (el perno, el agujero y la partícula no llevan reloj en ai[0])
                if (!_v238Nacio[i] && (t >= 0f || clase == 8 || clase >= 9))
                {
                    _v238Nacio[i] = true;
                    Nace238(jefe, pr, clase, muestrea ? c : null, activo, fase, reloj);
                }
                // EL GIRO del haz: solo mientras está encendido
                if (_v238Nacio[i] && clase >= 2 && clase <= 4 && t >= Carga238(clase) && t <= Carga238(clase) + Laser238(clase))
                    _v238Giro[i] += MathHelper.WrapAngle(pr.rotation - _v238Rot[i]);
                _v238Rot[i] = pr.rotation;
                // v6.238 — EL GIRO, MEDIDO EN EL RUMBO: dos instantes del encendido
                if (muestrea && _v238Nacio[i] && clase >= 2 && clase <= 3)
                {
                    float encendida = t - Carga238(clase);
                    if (clase == 2 && encendida == 60f) c.LargoRumbo0 = pr.rotation;
                    if (clase == 2 && encendida == 240f) c.LargoGiroMedio = pr.rotation - c.LargoRumbo0;   // sin envolver: 216° pasa de 180°
                    if (clase == 3 && encendida == 20f) c.CortoRumbo0 = pr.rotation;
                    if (clase == 3 && encendida == 70f) c.CortoGiroMedio = MathHelper.WrapAngle(pr.rotation - c.CortoRumbo0);
                }
                if (clase == 4) estallidos++;
                else if (clase == 5) runas++;
                else if (clase == 6) sombras++;
                else if (clase == 7) iras++;
                else if (clase == 10)
                {
                    agujeros++;
                    // el agujero vive en el centro exacto de la bruma (el ancla del dios)
                    if (muestrea && Vector2.Distance(pr.Center, ancla) > 1f)
                        MalDelAgujero238(c, fase, reloj, agujeros, "a " + Vector2.Distance(pr.Center, ancla).ToString("0") + " px del ancla");
                }
                else if (clase == 11)
                {
                    particulas++;
                    // «algunas de estas partículas pueden dañar al jugador»: todas las que nacen hieren
                    if (muestrea && pr.hostile && pr.damage > 0) particulasQueHieren++;
                }
                if (clase == 2 || clase == 3) barridos++;
            }
            if (!muestrea) return;
            if (runas > c.RunasMax) c.RunasMax = runas;
            if (sombras > c.SombrasMax) c.SombrasMax = sombras;
            if (iras > 0) c.IraTicks++;
            if (particulas > 0 && particulasQueHieren != particulas) c.ParticulasBien = false;

            // v6.250 — EL AGUJERO DEL FINAL: uno solo mientras absorbe, implota y colapsa; ninguno fuera de ahí
            int lugar = Lugar238(fase);
            bool viveElAgujero = lugar >= Lugar238(_dAgujero) && lugar <= Lugar238(_dColapso);
            bool antesDeNacer = lugar == Lugar238(_dAgujero) && reloj < 0;    // el arranque de la fase: la IA del dios aún no lo ha creado (nace en el reloj 0)
            bool arranqueDelEstallido = lugar == Lugar238(_dEstallido) && reloj < 0;  // el reloj −1 del estallido todavía es el colapso
            if (viveElAgujero && !antesDeNacer)
            {
                if (agujeros != 1) MalDelAgujero238(c, fase, reloj, agujeros);
                c.AgujeroTicks++;
                c.AgujeroFaseTicks++;
            }
            else if (!arranqueDelEstallido && agujeros != 0) MalDelAgujero238(c, fase, reloj, agujeros);
            // las partículas solo nacen mientras el agujero absorbe (y mueren con él al estallar)
            if (particulas > 0 && !(lugar >= Lugar238(_dAgujero) && lugar <= Lugar238(_dColapso))) c.ParticulasFueraDelAgujero++;

            // LO QUE LA FASE EXIGE DE LOS VIVOS
            if (fase == _dExp && reloj >= 0 && reloj < Const238("DEF_ESTALLA_EN") && estallidos != 4) c.EstallidoVivoBien = false;
            if (fase == _dExp && reloj >= Const238("DEF_ESTALLA_EN") && c.ApagadosEn < 0 && estallidos == 0) c.ApagadosEn = reloj;
            if (lugar >= Lugar238(_dCam) && estallidos != 0) c.ApagadosEn = -2;
            // v6.250: desde la cámara hasta el final no vive ninguno de los haces de las figuras
            if (lugar >= Lugar238(_dCam) && estallidos + barridos != 0) c.FinalLimpio = false;

            // LA FASE EN CURSO
            object m = jefe.ModNPC;
            bool cambioDeFase = fase != c.FaseAnterior;
            if (cambioDeFase)
            {
                if (c.FaseAnterior != 255 && _v238Fases != null
                    && Array.IndexOf(_v238Fases, fase) != Array.IndexOf(_v238Fases, c.FaseAnterior) + 1) c.OrdenBien = false;
                if (c.FaseAnterior == 255 ? reloj != 0 : reloj != -1) c.RelojBien = false;
                c.EsperaCero = c.FaseAnterior != 255;
                if (c.FaseAnterior != 255) c.TicksDeFase[c.FaseAnterior]++;
                else c.TicksDeFase[fase]++;
                c.FaseAnterior = fase;
                Registrar("[v6.238] DEFINITIVO238 · fase " + fase + " (" + NombreDeFase238(fase) + ") en el tick " + _tick + " · reloj " + reloj
                    + " · vivos: estallido " + estallidos + " · runas " + runas + " · sombras " + sombras);
            }
            else c.TicksDeFase[fase]++;
            if (c.EsperaCero && !cambioDeFase)
            {
                if (reloj != 0) c.RelojBien = false;
                c.EsperaCero = false;
            }
            // EL HIERRO
            if (fase == _dAtur)
            {
                if (jefe.dontTakeDamage || jefe.damage != _v238Daño0)
                {
                    if (c.HierroBien) c.HierroDetalle = "la primera vez en " + NombreDeFase238(fase) + " reloj " + reloj + ": hierro " + jefe.dontTakeDamage + " · daño " + jefe.damage;
                    c.HierroBien = false;
                }
            }
            else if (!jefe.dontTakeDamage || jefe.damage != 0)
            {
                if (c.HierroBien) c.HierroDetalle = "la primera vez en " + NombreDeFase238(fase) + " reloj " + reloj + ": hierro " + jefe.dontTakeDamage + " · daño " + jefe.damage;
                c.HierroBien = false;
            }

            // EL DIOS: clavado en el ancla (la cámara y el jefe en el mismo punto) y cubierto por la bruma
            //     (v6.250: clavado desde el grito hasta el estallido; solo el aturdido lo devuelve a la pelea)
            if (lugar >= Lugar238(_dGrito) && lugar <= Lugar238(_dEstallido) && Vector2.Distance(jefe.Center, ancla) > 1.5f) c.ClavadoBien = false;
            if (Bool238(m, "DefinitivoMiradaAbajo") != (fase == _dOjos)) c.MiradaBien = false;
            float cubre = Flot238(m, "DefinitivoCubreAlDios");
            float cubreEsperado = fase == _dOjos ? Suave238(MathHelper.Clamp((reloj - 30) / 30f, 0f, 1f))
                : (EsDeLaFigura(fase) || fase == _dExp) ? 1f
                : fase == _dCam ? 1f - Suave238(MathHelper.Clamp((reloj - 20) / 20f, 0f, 1f))
                // v6.250 — «Aethon pega un grito y desaparece en bruma»: el cuerpo se deshace a partir del tick 10 del grito final,
                //     no está mientras viven la bruma, el agujero y su colapso, y el estallido se lo devuelve a partir del tick 60
                : fase == _dGritoFinal ? Suave238(MathHelper.Clamp((reloj - Const238("FINAL_EL_CUERPO_SE_PARTE")) / 30f, 0f, 1f))
                : lugar >= Lugar238(_dBruma) && lugar <= Lugar238(_dColapso) ? 1f
                : fase == _dEstallido ? 1f - Suave238(MathHelper.Clamp((reloj - Const238("FINAL_EL_DIOS_VUELVE")) / 60f, 0f, 1f))
                : 0f;
            if (Math.Abs(cubre - cubreEsperado) > 0.02f) c.CubreBien = false;
            float orbita = Flot238(m, "OrbitaDeLosOjos");
            float orbitaEsperada = fase == _dOjos ? MathHelper.Lerp(92f, 180f, Suave238(MathHelper.Clamp((reloj - 60) / 50f, 0f, 1f)))
                : EsDeLaFigura(fase) || fase == _dExp ? 180f
                : fase == _dCam ? MathHelper.Lerp(180f, 92f, Suave238(MathHelper.Clamp(reloj / 30f, 0f, 1f))) : 92f;
            if (Math.Abs(orbita - orbitaEsperada) > 0.5f) c.OrbitaBien = false;

            // LOS OJOS CARGAN
            if (reloj >= 0 && Bool238(m, "DefinitivoOjosCargan")) c.OjosCargan[fase]++;

            // LA CÁMARA: sujeta al dios mientras arranca y mientras nace el aro
            bool sujetaEsperada = fase == _dAtr || (fase == _dGrito && reloj < _gritoSuelta);
            if (Bool238(m, "DefinitivoSujetaLaCamara") != sujetaEsperada) c.CamaraBien = false;

            // EL ARO (v6.250: vive entero desde los ojos hasta el final del agujero, se encoge hasta el centro
            //     y se apaga fundido en los seis últimos ticks de la implosión, y ya no existe después)
            float alfa = Flot238(m, "AlfaDelAro");
            float radioDelAro = Flot238(m, "RadioDelAro");
            int seApaga = EstaticaI238("DuracionDeLaFaseDelDefinitivo", _dImplosion) - 1 - Const238("ARO_SE_APAGA_EN");
            if (fase == _dGrito)
            {
                if (c.AroNaceEn < 0 && alfa > 0.01f) c.AroNaceEn = reloj;
                if (reloj >= 115 && alfa < 0.999f) MalDeAro238(c, fase, reloj, alfa);
                if (reloj >= 140) c.AroEntero = alfa > 0.999f;
            }
            else if (lugar >= Lugar238(_dOjos) && lugar < Lugar238(_dImplosion))
            {
                // los ojos (también en su tick de arranque, reloj −1) y todo lo que sigue hasta el agujero: el aro vive entero, sin parpadear
                if (alfa != 1f) MalDeAro238(c, fase, reloj, alfa);
                if (radioDelAro != 2000f) MalDelRadioDelAro238(c, fase, reloj, radioDelAro);
            }
            else if (fase == _dImplosion)
            {
                // «el límite del campo se contrae también hacia su centro»: de 2000 px a 0 en los 60 ticks, con la curva suavizada
                float encogeEsperado = 2000f * (1f - Suave238(MathHelper.Clamp(reloj / (float)(EstaticaI238("DuracionDeLaFaseDelDefinitivo", _dImplosion) - 1), 0f, 1f)));
                if (Math.Abs(radioDelAro - encogeEsperado) > 0.5f) MalDelRadioDelAro238(c, fase, reloj, radioDelAro);
                float alfaEsperada = reloj < seApaga ? 1f : 1f - Suave238(MathHelper.Clamp((reloj - seApaga) / (float)Const238("ARO_SE_APAGA_EN"), 0f, 1f));
                if (Math.Abs(alfa - alfaEsperada) > 0.001f) MalDeAro238(c, fase, reloj, alfa);
            }
            else if (alfa > 0.001f) MalDeAro238(c, fase, reloj, alfa);

            // EL GRITO: las ondas, la cámara y el aprisionamiento
            if (fase == _dGrito)
            {
                // durante el grito el muñeco NO regenera: la regeneración natural de
                // Terraria (lifeRegenCount) subiría su vida en 1 y falsearía la medición
                p.lifeRegen = 0; p.lifeRegenCount = 0;
                if (reloj == 9) c.OndaVida0 = p.statLife;
                if (reloj == 39) { c.OndaVidaTras0 = p.statLife; p.statLife = 11; }
                if (reloj == 69) { c.OndaVida11 = p.statLife; p.statLife = 12; }
                if (reloj == 99) c.OndaVida12 = p.statLife;
                if (reloj >= 140) c.OndaVidaFinal = p.statLife;
                if (reloj >= 0 && reloj < _gritoSuelta)
                {
                    c.GritoAprisionaTicks++;
                    if (sombras >= 1) c.GritoAprisionaConSombras++;
                    // el jugador queda cerca del dios: debajo de él, donde lo arrastraron las sombras
                    if (Vector2.Distance(p.Center, ancla) > 420f) c.AtraccionBien = false;
                }
            }
            if (fase == _dOjos && reloj == 0) p.statLife = p.statLifeMax2;   // el muñeco llega entero a la prueba de los rayos

            bool aprisiona = Bool238(m, "DefinitivoAprisiona");
            bool ventanaGrito = fase == _dGrito && reloj < _gritoSuelta;
            // v6.250: la única ventana de aprisionamiento es la del grito (la del antiguo grimorio se fue con su fase)
            if (aprisiona != ventanaGrito) c.AprisionaBien = false;

            // LA ATRACCIÓN de las sombras de la página (el muñeco va suelto del óvalo)
            if (fase == _dAtr)
            {
                if (sombras > c.AtraccionSombrasMax) c.AtraccionSombrasMax = sombras;
                bool atrae = Bool238(m, "DefinitivoAtrae");
                if (atrae != (reloj >= _enreda)) c.AtraccionBien = false;
                if (reloj >= _enreda)
                {
                    c.AtraccionTicks++;
                    if (sombras >= 1) c.AtraccionConSombras++;
                    float dMeta = Vector2.Distance(p.Center, Vec238(m, "MetaDeLaAtraccion"));
                    c.DistanciaALaMeta = dMeta;
                    if (dMeta > c.AtraccionDistanciaMax) c.AtraccionDistanciaMax = dMeta;
                    if (reloj >= _atrDuracion - 60 && dMeta > 80f) c.AtraccionBien = false;   // el último segundo del arrastre
                }
            }

            // EL CENTRO DEL ARO (una vez, con el aro entero)
            if (fase == _dCubo && reloj == 5 && !c.AroCentrado)
            {
                Aro238(jefe, out Vector2 centro, out float radio, out float presencia);
                c.AroCentrado = Vector2.Distance(centro, ancla) < 1f && radio == 2000f && presencia > 0.999f;
                Registrar("[v6.238] DEFINITIVO238 · EL ARO: centro " + centro + " · ancla " + ancla + " · radio " + radio + " · presencia " + presencia);
            }

            // LA LEY CIRCULAR, llamada a mano
            if (fase == _dCubo && reloj == 5 && !c.LeyProbada) ProbarLaLey238(jefe, p);
            // v6.238 — EL TECHO DE DAÑO DEL ARO, con golpes de verdad (el haz
            // de la vuelta larga nace en el reloj 30: a los 40 ya está vivo)
            if (fase == _dCubo && reloj == 8 && !c.TechoProbado) ProbarElTecho238(jefe, p);
            if (fase == _dCubo && reloj == 40 && !c.TechoDeLaIraProbado) ProbarElTechoDeLaIra238(jefe, p);
            // v6.250: la ley no toca al jugador antes del grito ni en el colapso (el aro ya se apagó y el agujero ya no tira)
            if ((fase == _dAtr || fase == _dColapso) && reloj == 5) ProbarLaLeyApagada238(jefe, p, fase);

            // LOS RAYOS HIEREN DONDE CONVERGEN
            if (fase == _dOjos && (reloj == 44 || reloj == 59 || reloj == 74 || reloj == 89) && !c.RayosProbados && !p.immune)
            {
                c.RayosProbados = true;
                p.statLife = p.statLifeMax2;
                c.VidaAntesDeLosRayos = p.statLife;
                _v238DondeEstaba = p.Center;
                p.Center = ancla + new Vector2(0f, 210f);
                p.velocity = Vector2.Zero;
                _v238RayosPendiente = true;
            }

            // EL ALCANCE DE LA IRA CON SHADER DE UNIVERSO (la vuelta larga, encendida)
            if (fase == _dCubo && reloj == 120 && !c.AlcanceProbado)
            {
                c.AlcanceProbado = true;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile pr = Main.projectile[i];
                    if (pr == null || !pr.active || Clase238(pr) != 2) continue;
                    HazDeLaLibreria haz = pr.ModProjectile as HazDeLaLibreria;
                    if (haz == null) continue;
                    Vector2 dir = pr.rotation.ToRotationVector2();
                    bool cerca = haz.Colliding(pr.Hitbox, Caja238(ancla + dir * 1900f)) == true;
                    bool lejos = haz.Colliding(pr.Hitbox, Caja238(ancla + dir * 2500f)) == true;
                    bool fuera = haz.Colliding(pr.Hitbox, Caja238(ancla + dir * 5000f)) == true;
                    c.AlcanceBien = cerca && lejos && !fuera;
                    Registrar("[v6.238] DEFINITIVO238 · EL ALCANCE DE LA IRA: a 1900 px " + cerca + " · a 2500 px " + lejos + " · a 5000 px " + fuera
                        + " (boca " + pr.Center + " · ancla " + ancla + ")");
                }
            }

            // v6.250 — LA VIDA EN EL FINAL: la implosión quita 100 de vida y las diez ondas 110. Se apunta la
            //     vida en el tick de ARRANQUE de cada fase (reloj −1: su IA aún no corrió) y, para que la
            //     regeneración natural del muñeco no falsee la cuenta, desde el agujero no regenera.
            if (lugar >= Lugar238(_dAgujero)) { p.lifeRegen = 0; p.lifeRegenCount = 0; }
            if (reloj < 0 && fase == _dImplosion && c.VidaAlImplosionar < 0)
            {
                // el muñeco llega con vida de sobra: la implosión le quita sus 100 y las ondas sus 110 sin rozar el suelo de
                // «nunca mata». El juego recalcula la vida máxima en cada tick (100 más 20 por cristal de vida y 5 por fruta:
                // 500 como máximo) y recorta a ella la vida, así que se le dan los cristales y las frutas, no solo el número.
                p.ConsumedLifeCrystals = 15; p.ConsumedLifeFruit = 20;
                p.statLifeMax = 500; p.statLifeMax2 = 500; p.statLife = 500;
                c.VidaAlImplosionar = p.statLife;
            }
            if (reloj < 0 && fase == _dEstallido && c.VidaAlEstallar < 0)
            {
                // y a 900 px del centro, en el aire: las diez ondas pasan por allí (nacen en el centro y llegan a 2600 px)
                p.Center = ancla + new Vector2(900f, -300f); p.velocity = Vector2.Zero;
                c.VidaAlEstallar = p.statLife;
            }
            if (reloj < 0 && fase == _dAtur && c.VidaAlAturdirse < 0) c.VidaAlAturdirse = p.statLife;
            // v6.250 — LA TRAZA DE LA VIDA EN LA IMPLOSIÓN Y EL COLAPSO (diagnóstico): cada tick en que la vida o
            //     las vidas máximas cambian se apunta con la fase, el reloj y los tres valores (vida/máxima/máxima2).
            if ((fase == _dImplosion || fase == _dColapso || fase == _dEstallido) && reloj >= 0
                && (reloj == 0 || p.statLife != c.TrazaVida || p.statLifeMax != c.TrazaMaxima || p.statLifeMax2 != c.TrazaMaxima2))
            {
                if (c.VidaTraza.Length < 2400)
                    c.VidaTraza += NombreDeFase238(fase)[0] + "" + reloj + ":" + p.statLife + "/" + p.statLifeMax + "/" + p.statLifeMax2
                        + (p.immune ? "" : "¡sinBlindaje!") + (p.lifeRegen != 0 ? "·reg" + p.lifeRegen : "") + " ";
                c.TrazaVida = p.statLife; c.TrazaMaxima = p.statLifeMax; c.TrazaMaxima2 = p.statLifeMax2;
            }

            // LA VIDA DEL JUGADOR
            if (p.statLife < c.VidaMinima)
            {
                c.VidaMinima = p.statLife;
                if (p.statLife <= 0 && c.VidaCeroEn.Length == 0) c.VidaCeroEn = NombreDeFase238(fase) + " reloj " + reloj;
            }
            if (p.statLife == 1) c.VioUnoDeVida = true;
            // tras la prueba de los rayos el muñeco vuelve entero e invulnerable: lo que sigue no mide golpes sobre él
            if (c.MuñecoBlindado) { p.immune = true; p.immuneTime = Math.Max(p.immuneTime, 30); }
        }

        private static void NaceUnDefinitivo238(NPC jefe, object m)
        {
            _v238Daño0 = Num238(m, "_mDefDanio");
            _v238Numero++;
            _v238Corrida = new Corrida238();
            _v238NacioSolo = _tick - _v238EsperaDesde;
            Registrar("[v6.238] DEFINITIVO238 · nace el definitivo " + _v238Numero + " en el tick " + _tick + " ("
                + _v238NacioSolo + " t después de bajar la vida al 33 %) · daño guardado " + _v238Daño0);
        }

        private static void Nace238(NPC jefe, Projectile pr, byte clase, Corrida238 c, bool durante, byte fase, int reloj)
        {
            if (clase == 8)
            {
                if (durante) _v238IrasSuetas++;
                return;
            }
            if (c == null) return;
            Vector2 ancla = Vec238(jefe.ModNPC, "_mDefAncla");
            int lugar = Lugar238(fase);
            switch (clase)
            {
                case 2:
                case 3:
                case 4:
                {
                    // «deben nacer en el mismo lugar»: el centro exacto de la geometría
                    if (Vector2.Distance(pr.Center, ancla) > 4f) c.BocaBien = false;
                    // y UN solo ataque: el perfil fundido (la Ira con el universo en el contorno)
                    HazDeLaLibreria haz = pr.ModProjectile as HazDeLaLibreria;
                    PerfilDeHaz perfil = haz != null && haz.Conducta != null ? haz.Conducta.Perfil : null;
                    if (perfil == null || !perfil.UniversoDeFondo || perfil.Largo != 6000f || perfil.GrosorPerlin <= 0f || !perfil.CuerpoConShader)
                        c.PerfilBien = false;
                    if (clase == 4) c.EstallidoNacidos++;
                    break;
                }
                case 7:
                    // v6.250: la Ira final ya no nace en el cinematográfico (se cuenta para demostrar que no vuelve)
                    c.IrasFinales++;
                    if (pr.ModProjectile.CanHitPlayer(Main.player[0])) c.IraNoHiere = false;
                    break;
                case 9:
                {
                    // v6.250 — «Aethon Recuerdo … es quien debe lanzar los proyectiles»: el perno nace de un
                    //     recuerdo vivo de ESTE dios, busca a un jugador y hiere
                    c.PernosNacidos++;
                    int quien = (int)pr.ai[0];
                    NPC dueño = quien >= 0 && quien < Main.maxNPCs ? Main.npc[quien] : null;
                    bool deUnRecuerdo = dueño != null && dueño.active && dueño.ModNPC is RecuerdoDelDios && (int)dueño.ai[0] == jefe.whoAmI;
                    if (!deUnRecuerdo || pr.ai[2] != 1f || pr.ai[1] < 0f || pr.ai[1] >= Main.maxPlayers || !pr.hostile || pr.damage <= 0) c.PernosBien = false;
                    if (pr.hostile && pr.damage > 0) c.PernosHostiles++;
                    int escena = Escena238(fase, Math.Max(0, reloj));   // el reloj −1 es el arranque de la fase: cuenta como su tick 0
                    // no disparan antes de que el dios suelte al jugador (el tick 270 de la escena) ni una vez entrados al grimorio
                    if (escena < 270) c.PernosAntesDeSoltar++;
                    if (lugar < Lugar238(_dAtr) || lugar >= Lugar238(_dEntrada)) c.PernosFueraDeLaEscena++;
                    if (EsDeLaFigura(fase)) c.PernosEnLasFiguras++;
                    break;
                }
                case 10:
                    // v6.250 — el agujero nace una sola vez, en el centro exacto de la bruma, con el daño de contacto en ai[1]
                    c.AgujeroNacidos++;
                    c.DañoDelAgujero = (int)pr.ai[1];
                    if (Vector2.Distance(pr.Center, ancla) > 1f || pr.ai[0] != jefe.whoAmI) c.AgujeroBien = false;
                    break;
                case 11:
                {
                    // v6.250 — las partículas que el agujero traga: nacen entre 420 y 1000 px del centro, hostiles
                    c.ParticulasNacidas++;
                    float lejos = Vector2.Distance(pr.Center, ancla);
                    if (lejos < c.ParticulaCerca) c.ParticulaCerca = lejos;
                    if (lejos > c.ParticulaLejos) c.ParticulaLejos = lejos;
                    if (pr.ai[0] != jefe.whoAmI || !pr.hostile || pr.damage <= 0) c.ParticulasBien = false;
                    if (c.DañoDeLaParticula < 0) c.DañoDeLaParticula = pr.damage;
                    else if (pr.damage != c.DañoDeLaParticula) c.ParticulasBien = false;
                    break;
                }
            }
        }

        private static void Fin238(Corrida238 c, byte clase, double giro)
        {
            if (c == null) return;
            if (clase == 2)
            {
                c.Largos++;
                if (Math.Abs(giro - MathHelper.TwoPi) > 0.25f) c.GirosBien = false;
            }
            else if (clase == 3)
            {
                c.Cortos++;
                if (Math.Abs(giro + MathHelper.PiOver2) > 0.2f) c.GirosBien = false;
            }
            else if (clase == 4)
            {
                if (giro > 0) c.EstallidoPositivos++;
                else if (giro < 0) c.EstallidoNegativos++;
            }
        }

        /// <summary>LA LEY CIRCULAR, llamada a mano con el aro vivo: el tirón,
        /// la entrada arrastrada, el clavo, el empuje, la diagonal y el alcance.
        /// El muñeco vuelve a su sitio al terminar.</summary>
        private static void ProbarLaLey238(NPC jefe, Player p)
        {
            Corrida238 c = _v238Corrida;
            if (c == null) return;
            c.LeyProbada = true;
            Vector2 ancla = Vec238(jefe.ModNPC, "_mDefAncla");
            const float radio = 2000f, clavo = radio - 72f;
            Vector2 donde = p.Center, velocidad = p.velocity;
            int vida = p.statLife;
            JugadorPresoDelDefinitivo ley = p.GetModPlayer<JugadorPresoDelDefinitivo>();

            // EL TIRÓN: quien quedó 596 px fuera del aro (al alcance de la ley: menos de 2600 px del ancla)
            // entra arrastrado (64 px, el techo, en la primera llamada) y entrega su velocidad de fuga
            const float fuera = 596f;
            p.Center = ancla + new Vector2(radio + fuera, 0f);
            p.velocity = new Vector2(16f, 0f);
            ley.PreUpdateMovement();
            c.TironBien = Math.Abs(p.Center.X - (ancla.X + radio + fuera - 64f)) < 0.01f && Math.Abs(p.Center.Y - ancla.Y) < 0.01f
                && p.velocity.X == 8f && AlguienFuera238();
            int llamadas = 1;
            while (llamadas < 80 && Vector2.Distance(p.Center, ancla) > radio) { ley.PreUpdateMovement(); llamadas++; }
            c.DentroEn = llamadas;
            while (llamadas < 80 && Vector2.Distance(p.Center, ancla) > clavo + 0.01f) { ley.PreUpdateMovement(); llamadas++; }
            c.ClavadoEn = llamadas;
            // la ley clava el centro en el respiro y, si el jugador iba hacia fuera, lo separa un empujón más
            float empujon = Convert.ToSingle(typeof(JugadorPresoDelDefinitivo).GetField("EmpujonDelAro", Banderas238)?.GetValue(null));
            float quedo = Vector2.Distance(p.Center, ancla);
            c.LeyClavadoBien = quedo <= clavo + 0.01f && quedo >= clavo - empujon - 0.01f;
            // la cuenta independiente: la regla del tirón (el 20 % de lo que sobra, entre 8 y 64 px) aplicada a mano
            float d = radio + fuera;
            int esperadasDentro = 0;
            while (d > radio) { d -= MathHelper.Clamp((d - radio) * 0.20f + 8f, 8f, 64f); esperadasDentro++; }
            c.TironEsperado = esperadasDentro;

            // EL EMPUJE: pegado al aro, la velocidad hacia fuera muere ahí y no pasa del clavo
            p.Center = ancla + new Vector2(radio - 15f, 0f);
            p.velocity = new Vector2(20f, 0f);
            ley.PreUpdateMovement();
            c.EmpujeBien = Vector2.Distance(p.Center, ancla) <= clavo + 0.01f && p.velocity.X <= 0f;

            // LA DIAGONAL: la ley tira hacia el CENTRO, no hacia un eje
            Vector2 diagonal = new Vector2(-1500f, 1500f);
            float d0 = diagonal.Length();
            p.Center = ancla + diagonal;
            p.velocity = Vector2.Zero;
            ley.PreUpdateMovement();
            Vector2 tras = p.Center - ancla;
            float esperada = d0 - MathHelper.Clamp((d0 - radio) * 0.20f + 8f, 8f, 64f);
            c.DiagonalBien = Math.Abs(tras.Length() - esperada) < 0.05f
                && Math.Abs(Vector2.Normalize(tras).X + (1f / MathF.Sqrt(2f))) < 0.001f;

            // EL ALCANCE: a 2601 px del ancla la ley no toca al jugador; a 2599 sí
            p.Center = ancla + new Vector2(2601f, 0f);
            p.velocity = new Vector2(16f, 0f);
            ley.PreUpdateMovement();
            bool libre = Vector2.Distance(p.Center, ancla + new Vector2(2601f, 0f)) < 0.01f && p.velocity.X == 16f;
            p.Center = ancla + new Vector2(2599f, 0f);
            p.velocity = new Vector2(16f, 0f);
            ley.PreUpdateMovement();
            c.LeyAlcanceBien = libre && Vector2.Distance(p.Center, ancla) < 2599f;
            c.ElAroNoHiere = p.statLife == vida;

            Registrar("[v6.238] DEFINITIVO238 · LA LEY DEL ARO: el tirón deja a " + (radio + fuera - 64f) + " px · entra arrastrado en " + c.DentroEn
                + " llamadas (la regla dice " + c.TironEsperado + ") · clavado a 72 px por dentro en " + c.ClavadoEn + " · vida " + vida + " → " + p.statLife);
            p.Center = donde;
            p.velocity = velocidad;
        }

        /// <summary>Con el aro apagado (antes del grito y en el colapso, cuando
        /// el agujero ya no tira) la ley no toca al jugador aunque esté lejos
        /// del ancla.</summary>
        private static void ProbarLaLeyApagada238(NPC jefe, Player p, byte fase)
        {
            Corrida238 c = _v238Corrida;
            if (c == null) return;
            Vector2 ancla = Vec238(jefe.ModNPC, "_mDefAncla");
            Vector2 donde = p.Center, velocidad = p.velocity;
            Vector2 lejos = ancla + new Vector2(2700f, 0f);
            p.Center = lejos;
            p.velocity = new Vector2(16f, 0f);
            p.GetModPlayer<JugadorPresoDelDefinitivo>().PreUpdateMovement();
            bool quieta = Vector2.Distance(p.Center, lejos) < 0.01f && p.velocity.X == 16f;
            c.FueraDeVentanaBien &= quieta;
            Registrar("[v6.238] DEFINITIVO238 · LA LEY APAGADA (" + NombreDeFase238(fase) + "): el muñeco a 2700 px queda en " + p.Center + " · " + (quieta ? "BIEN" : "MAL"));
            p.Center = donde;
            p.velocity = velocidad;
        }

        // ── v6.238 — EL TECHO DE DAÑO DEL ARO, CON GOLPES DE VERDAD ──────────

        /// <summary>Un golpe de verdad, del dios, con el muñeco sin inmunidad
        /// y con la vida que se le diga.</summary>
        private static void Golpe238(Player p, int daño, int vida = 500)
        {
            p.statLife = vida;
            p.immune = false; p.immuneTime = 0; p.dead = false;
            p.Hurt(Terraria.DataStructures.PlayerDeathReason.ByNPC(_idxJefe), daño, 1);
        }

        /// <summary>El techo con golpes de verdad (Player.Hurt): dentro del
        /// aro un golpe de 200 no pasa del 7 % de 500 (35); uno de 20 sigue
        /// quitando 20 o menos (el techo es un máximo); con 9 de vida un
        /// golpe de 1 mata; a 3000 px del ancla (fuera del alcance de la ley)
        /// el golpe de 200 no tiene techo. El muñeco vuelve a su sitio.</summary>
        private static void ProbarElTecho238(NPC jefe, Player p)
        {
            Corrida238 c = _v238Corrida;
            if (c == null) return;
            c.TechoProbado = true;
            Vector2 donde = p.Center, velocidad = p.velocity;
            int vida = p.statLife, vidaMaxima = p.statLifeMax, vidaMaxima2 = p.statLifeMax2;
            bool inmune = p.immune, muerto = p.dead;
            int inmuneDurante = p.immuneTime;
            Vector2 ancla = Vec238(jefe.ModNPC, "_mDefAncla");
            try
            {
                p.statLifeMax = 500;
                p.statLifeMax2 = 500;
                p.Center = ancla + new Vector2(600f, 0f);   // DENTRO del aro de 2000 px
                Golpe238(p, 200);
                c.TechoVidaTrasElGolpe = p.statLife;
                Golpe238(p, 20);
                c.TechoVidaTrasElGolpeDebil = p.statLife;
                Golpe238(p, 1, 9);
                c.SueloMata = p.statLife <= 0 || p.dead;
                p.dead = false; p.respawnTimer = 0;
                p.Center = ancla + new Vector2(3000f, 0f);  // FUERA del alcance de la ley (2600 px)
                Golpe238(p, 200);
                c.TechoVidaFuera = p.statLife;
            }
            catch (Exception ex) { c.TechoDetalle = ex.GetType().Name + ": " + ex.Message; }
            finally
            {
                p.Center = donde; p.velocity = velocidad;
                p.statLifeMax = vidaMaxima; p.statLifeMax2 = vidaMaxima2; p.statLife = vida;
                p.immune = inmune; p.immuneTime = inmuneDurante; p.dead = muerto;
            }
            Registrar("[v6.238] DEFINITIVO238 · EL TECHO: de 500 de vida, un golpe de 200 dentro del aro deja " + c.TechoVidaTrasElGolpe
                + " (el techo es 35) · uno de 20 deja " + c.TechoVidaTrasElGolpeDebil + " · con 9 de vida un golpe de 1"
                + (c.SueloMata ? " MATA" : " no mata") + " · a 3000 px del ancla el golpe de 200 deja " + c.TechoVidaFuera
                + (c.TechoDetalle.Length > 0 ? " · " + c.TechoDetalle : ""));
        }

        /// <summary>La Ira con shader de universo hiere como siempre: un golpe
        /// cuya fuente es el haz de la vuelta larga (un proyectil de la
        /// librería con el perfil del universo) no pasa por el techo.</summary>
        private static void ProbarElTechoDeLaIra238(NPC jefe, Player p)
        {
            Corrida238 c = _v238Corrida;
            if (c == null) return;
            c.TechoDeLaIraProbado = true;
            int haz = -1;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr != null && pr.active && Clase238(pr) == 2) { haz = i; break; }
            }
            if (haz < 0) { c.TechoDetalleDeLaIra = "ningún haz de la vuelta larga vivo en el reloj 40"; return; }
            Vector2 donde = p.Center, velocidad = p.velocity;
            int vida = p.statLife, vidaMaxima = p.statLifeMax, vidaMaxima2 = p.statLifeMax2;
            bool inmune = p.immune, muerto = p.dead;
            int inmuneDurante = p.immuneTime;
            try
            {
                p.statLifeMax = 500;
                p.statLifeMax2 = 500;
                p.Center = Vec238(jefe.ModNPC, "_mDefAncla") + new Vector2(600f, 0f);
                p.statLife = 500;
                p.immune = false; p.immuneTime = 0; p.dead = false;
                p.Hurt(Terraria.DataStructures.PlayerDeathReason.ByProjectile(Main.projectile[haz].owner, haz), 200, 1);
                c.TechoVidaDeLaIra = p.statLife;
            }
            catch (Exception ex) { c.TechoDetalleDeLaIra = ex.GetType().Name + ": " + ex.Message; }
            finally
            {
                p.Center = donde; p.velocity = velocidad;
                p.statLifeMax = vidaMaxima; p.statLifeMax2 = vidaMaxima2; p.statLife = vida;
                p.immune = inmune; p.immuneTime = inmuneDurante; p.dead = muerto;
            }
            Registrar("[v6.238] DEFINITIVO238 · LA IRA DEL UNIVERSO: de 500 de vida, un golpe de 200 cuya fuente es el haz deja " + c.TechoVidaDeLaIra
                + " (sin techo: 300 o menos)" + (c.TechoDetalleDeLaIra.Length > 0 ? " · " + c.TechoDetalleDeLaIra : ""));
        }

        // ── v6.238 — EL RELOJ DE LA BRUMA Y LAS POSTALES (la bruma se congela en combate) ──

        /// <summary>El contador de ticks de vanilla (respalda GameUpdateCount,
        /// que es de solo lectura): la prueba del reloj lo mueve solo mientras
        /// dura y lo devuelve al terminar.</summary>
        private static readonly FieldInfo _contadorDeTicks238 = typeof(Main).GetField("_gameUpdateCount", BindingFlags.NonPublic | BindingFlags.Static);

        private static object EstaticaDe238(Type tipo, string metodo, params object[] argumentos)
            => tipo?.GetMethod(metodo, Banderas238)?.Invoke(null, argumentos);

        private static int Const238De(Type tipo, string nombre)
        {
            object v = tipo?.GetField(nombre, Banderas238)?.GetValue(null);
            return v == null ? int.MinValue : Convert.ToInt32(v);
        }

        private static T Propiedad238<T>(Type tipo, string nombre)
        {
            object valor = tipo?.GetProperty(nombre, Banderas238)?.GetValue(null);
            return valor is T t ? t : default;
        }

        /// <summary>Una pisada del reloj de la bruma en el tick que se le diga.</summary>
        private static void Pisar238(Type bruma, uint tick, bool combate, float tiempo, float viento, float latido)
        {
            _contadorDeTicks238.SetValue(null, tick);
            EstaticaDe238(bruma, "PisarElReloj", combate, tiempo, viento, latido, 1f);
        }

        /// <summary>EL RELOJ DE LA BRUMA, PASO A PASO: nace con el reloj del
        /// mundo, anda con él, se detiene mientras hay combate y retoma sin
        /// saltos; un salto raro del reloj del mundo no lo desordena y su
        /// vuelta cada hora se cuenta como lo que es.</summary>
        private static void ProbarElRelojDeLaBruma238(Type bruma)
        {
            uint tickReal = (uint)_contadorDeTicks238.GetValue(null);
            float antesDeNacer = 0f, nacio = 0f, anduvo = 0f, primera = 0f, segunda = 0f, vientoVivo = 0f, derivaViva = 0f;
            float helado = 0f, vientoHelado = 0f, latidoHelado = 0f, derivaHelada = 0f;
            float retomo = 0f, derivaAlRetomar = 0f, trasLaVuelta = 0f;
            bool congelada = false, descongelada = false;
            string detalle = "";
            bool corrio = true;
            try
            {
                EstaticaDe238(bruma, "ReiniciarElReloj");
                antesDeNacer = Propiedad238<float>(bruma, "RelojDeLaBruma");
                uint t = tickReal + 1u;
                // FUERA DE COMBATE: nace con el reloj del mundo y anda con él
                Pisar238(bruma, t++, false, 100f, 0.5f, 0.1f);
                nacio = Propiedad238<float>(bruma, "RelojDeLaBruma");
                vientoVivo = Propiedad238<float>(bruma, "VientoDeLaBruma");
                Pisar238(bruma, t++, false, 100f + 1f / 60f, 0.5f, 0.1f);
                Pisar238(bruma, t++, false, 100f + 2f / 60f, 0.5f, 0.2f);
                anduvo = Propiedad238<float>(bruma, "RelojDeLaBruma");
                // dos llamadas en un mismo tick: manda la primera
                uint mismo = t;
                Pisar238(bruma, mismo, false, 100f + 3f / 60f, 0.5f, 0.2f);
                primera = Propiedad238<float>(bruma, "RelojDeLaBruma");
                Pisar238(bruma, mismo, false, 900f, 9f, 0.9f);
                segunda = Propiedad238<float>(bruma, "RelojDeLaBruma");
                t = mismo + 1u;   // el tick gastado no se reutiliza: la siguiente pisada es de un tick nuevo
                derivaViva = Propiedad238<float>(bruma, "FaseDeLaDeriva");
                // EL COMBATE: diez segundos de ticks, con el viento y el latido cambiando
                Pisar238(bruma, t++, true, 100f + 4f / 60f, 0.5f, 0.8f);
                for (int k = 0; k < 600; k++) Pisar238(bruma, t++, true, 101f + k / 60f, 3f, (k % 7) / 6f);
                congelada = Propiedad238<bool>(bruma, "BrumaCongelada");
                helado = Propiedad238<float>(bruma, "RelojDeLaBruma");
                vientoHelado = Propiedad238<float>(bruma, "VientoDeLaBruma");
                latidoHelado = Propiedad238<float>(bruma, "LatidoDeLaBruma");
                derivaHelada = Propiedad238<float>(bruma, "FaseDeLaDeriva");
                // EL COMBATE ACABA: retoma donde se quedó
                Pisar238(bruma, t++, false, 101f + 600f / 60f, 0.5f, 0f);
                retomo = Propiedad238<float>(bruma, "RelojDeLaBruma");
                derivaAlRetomar = Propiedad238<float>(bruma, "FaseDeLaDeriva");
                descongelada = !Propiedad238<bool>(bruma, "BrumaCongelada");
                // un salto raro del reloj del mundo (una carga) y su vuelta cada hora
                Pisar238(bruma, t++, false, 3599.9f, 0.5f, 0f);
                Pisar238(bruma, t++, false, 0.1f, 0.5f, 0f);
                trasLaVuelta = Propiedad238<float>(bruma, "RelojDeLaBruma");
            }
            catch (Exception ex) { corrio = false; detalle = ex.GetType().Name + ": " + ex.Message; }
            finally
            {
                _contadorDeTicks238.SetValue(null, tickReal);
                try { EstaticaDe238(bruma, "ReiniciarElReloj"); } catch { }
            }
            if (!corrio) { C238("el reloj de la bruma se puede pisar tick a tick", false, detalle); return; }

            C238("«toda la bruma de fondo … tiene que dejar de moverse»: la bruma tiene un reloj propio que nace con el del mundo y anda con él mientras no hay combate",
                Math.Abs(antesDeNacer - Main.GlobalTimeWrappedHourly) < 0.001f && nacio == 100f
                && Math.Abs(anduvo - (100f + 2f / 60f)) < 0.0005f && vientoVivo == 0.5f && derivaViva > 0f,
                "antes de nacer " + antesDeNacer.ToString("0.00") + " (el mundo " + Main.GlobalTimeWrappedHourly.ToString("0.00")
                + ") · nace en " + nacio.ToString("0.00") + " · tras dos ticks " + anduvo.ToString("0.0000") + " · deriva " + derivaViva.ToString("0.0") + " px");
            C238("el reloj de la bruma da UNA sola pisada por tick", segunda == primera,
                "primera " + primera.ToString("0.0000") + " · la segunda del mismo tick " + segunda.ToString("0.0000"));
            C238("«en el momento de un combate … la bruma … debe congelarse»: mientras hay combate el reloj, el viento, la deriva y el latido se quedan clavados donde estaban (diez segundos de combate no mueven nada)",
                congelada && helado == primera && vientoHelado == 0.5f && Math.Abs(latidoHelado - 0.8f) < 0.0001f && derivaHelada == derivaViva,
                "reloj " + helado.ToString("0.0000") + " (se paró en " + primera.ToString("0.0000") + ") · viento " + vientoHelado + " (el mundo traía 3) · latido "
                + latidoHelado.ToString("0.00") + " (se paró en 0,80) · deriva " + derivaHelada.ToString("0.0") + " px");
            C238("al acabar el combate la bruma retoma donde se quedó, sin saltos (ni en el reloj ni en la deriva de las bandas)",
                descongelada && Math.Abs((retomo - helado) - 1f / 60f) < 0.0005f && derivaAlRetomar == derivaHelada,
                "reloj " + helado.ToString("0.0000") + " → " + retomo.ToString("0.0000") + " · deriva " + derivaHelada.ToString("0.0") + " → " + derivaAlRetomar.ToString("0.0") + " px");
            C238("un salto raro del reloj del mundo no desordena el de la bruma, y la vuelta de ese reloj cada hora se cuenta como el instante que dura",
                Math.Abs(trasLaVuelta - (retomo + 0.2f)) < 0.001f,
                "reloj " + retomo.ToString("0.0000") + " → " + trasLaVuelta.ToString("0.0000") + " (el mundo saltó a 3599,9 y volvió a 0,1)");
        }

        /// <summary>HAY COMBATE: se aparta a un jugador sin nadie cerca (a
        /// 100 000 px de la pelea, para que el dios de la corrida no cuente)
        /// y se le acerca un enemigo de verdad (un slime); cerca cuenta, y
        /// lejos, amistoso, de los que no cuentan o apagado, no. Todo vuelve
        /// a su sitio.</summary>
        private static void ProbarHayCombate238(Type bruma, Player p)
        {
            MethodInfo hay = bruma.GetMethod("HayCombate", Banderas238);
            if (hay == null || p == null) { C238("«en el momento de un combate»: la consulta existe", false, "sin HayCombate"); return; }
            int hueco = 1;
            for (int i = 1; i < Main.maxPlayers; i++)
                if (Main.player[i] != null && !Main.player[i].active) { hueco = i; break; }
            Player lejano = Main.player[hueco];
            bool activoDeAntes = lejano.active;
            Vector2 dondeEstaba = lejano.position;
            float lejosX = p.Center.X + 100000f;
            if (lejosX > (Main.maxTilesX - 40) * 16f) lejosX = p.Center.X - 100000f;
            Vector2 lejosDelCombate = new Vector2(lejosX, MathHelper.Clamp(p.Center.Y, 800f, (Main.maxTilesY - 40) * 16f));
            int indice = -1;
            bool conElJefe = false, sinNada = false, cerca = false, lejos = false, aMediaDistancia = false;
            bool amistoso = false, noCuenta = false, apagado = false, sinJugador = false;
            string detalle = "";
            try
            {
                conElJefe = (bool)hay.Invoke(null, new object[] { p });
                lejano.active = true;
                lejano.Center = lejosDelCombate;
                sinNada = !(bool)hay.Invoke(null, new object[] { lejano });
                indice = NPC.NewNPC(new Terraria.DataStructures.EntitySource_WorldEvent(), (int)lejano.Center.X, (int)lejano.Center.Y, Terraria.ID.NPCID.BlueSlime);
                if (indice < 0 || indice >= Main.maxNPCs || Main.npc[indice] == null) detalle = "no se pudo crear el enemigo de la prueba";
                else
                {
                    NPC n = Main.npc[indice];
                    n.damage = 0;   // que no toque a nadie
                    Vector2 donde = n.position;
                    cerca = (bool)hay.Invoke(null, new object[] { lejano });
                    n.Center = lejano.Center + new Vector2(3500f, 0f);
                    lejos = !(bool)hay.Invoke(null, new object[] { lejano });
                    n.Center = lejano.Center + new Vector2(2500f, 0f);
                    aMediaDistancia = (bool)hay.Invoke(null, new object[] { lejano });
                    n.Center = donde;
                    n.friendly = true;
                    amistoso = !(bool)hay.Invoke(null, new object[] { lejano });
                    n.friendly = false;
                    n.dontCountMe = true;
                    noCuenta = !(bool)hay.Invoke(null, new object[] { lejano });
                    n.dontCountMe = false;
                    n.active = false;
                    apagado = !(bool)hay.Invoke(null, new object[] { lejano });
                    n.active = true;
                }
                sinJugador = !(bool)hay.Invoke(null, new object[] { null });
            }
            catch (Exception ex) { detalle = ex.GetType().Name + ": " + ex.Message; }
            finally
            {
                if (indice >= 0 && indice < Main.maxNPCs && Main.npc[indice] != null) Main.npc[indice].active = false;
                lejano.position = dondeEstaba;
                lejano.active = activoDeAntes;
            }
            C238("«en el momento de un combate»: un enemigo vivo a menos de 3000 px del jugador es combate; a 3500 px, amistoso, de los que no cuentan o apagado, no",
                sinNada && cerca && lejos && aMediaDistancia && amistoso && noCuenta && apagado && sinJugador,
                "el jugador de la pelea, con el dios encima " + conElJefe + " · un jugador solo y lejos " + sinNada + " · con el slime encima " + cerca
                + " · a 3500 px " + lejos + " · a 2500 px " + aMediaDistancia + " · amistoso " + amistoso
                + " · que no cuenta " + noCuenta + " · apagado " + apagado + " · sin jugador " + sinJugador + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        /// <summary>Las postales de la bruma: su tamaño nunca pasa de una
        /// pantalla de 1080p y en un servidor sin tarjeta no se hornea nada
        /// (la bruma se dibuja en vivo, quieta).</summary>
        private static void ProbarLasPostales238(Type bruma)
        {
            string detalle = "";
            float e1080 = float.NaN, e2k = float.NaN, e4k = float.NaN, eNula = float.NaN;
            bool horneo = true, hayBanda = true, hayVelo = true;
            try
            {
                e1080 = Convert.ToSingle(EstaticaDe238(bruma, "EscalaDeLaPostal", 1920, 1080));
                e2k = Convert.ToSingle(EstaticaDe238(bruma, "EscalaDeLaPostal", 2560, 1440));
                e4k = Convert.ToSingle(EstaticaDe238(bruma, "EscalaDeLaPostal", 3840, 2160));
                eNula = Convert.ToSingle(EstaticaDe238(bruma, "EscalaDeLaPostal", 0, 0));
                horneo = EstaticaDe238(bruma, "HornearLasPostales") is bool h && h;
                hayBanda = bruma.GetProperty("PostalDeLasBandas", Banderas238)?.GetValue(null) != null;
                hayVelo = bruma.GetProperty("PostalDelVelo", Banderas238)?.GetValue(null) != null;
            }
            catch (Exception ex) { detalle = ex.GetType().Name + ": " + ex.Message; }
            C238("las postales de la bruma nunca pesan más que una pantalla de 1080p (en 2K se reducen al 79 % y en 4K al 53 %)",
                e1080 == 1f && Math.Abs(e2k - MathF.Sqrt(2300000f / (2560f * 1440f))) < 0.0005f
                && Math.Abs(e4k - MathF.Sqrt(2300000f / (3840f * 2160f))) < 0.0005f && eNula == 1f,
                "1080p " + e1080.ToString("0.000") + " · 2K " + e2k.ToString("0.000") + " · 4K " + e4k.ToString("0.000") + (detalle.Length > 0 ? " · " + detalle : ""));
            C238("en un servidor sin tarjeta no se hornea ninguna postal (la bruma quieta se dibuja en vivo)",
                !horneo && !hayBanda && !hayVelo,
                "se hornearon " + horneo + " · postal de bandas " + hayBanda + " · postal del velo " + hayVelo);
        }

        private static void CurarAlMuñeco238(Player p)
        {
            if (p.statLifeMax2 < 1000000) { p.statLifeMax = 1000000; p.statLifeMax2 = 1000000; }
            if (p.statLife < 1000000) p.statLife = 1000000;
        }

        private static string NombreDeFase238(byte fase)
        {
            string[] nombres = {
                "GRITO", "?", "OJOS", "CUBO", "DODECAEDRO", "ICOSAEDRO", "EXPLOSIÓN", "CÁMARA", "(la vieja fase del grimorio)", "ATURDIDO", "ATRACCIÓN",
                "ENTRADA AL GRIMORIO", "GRITO FINAL", "BRUMA", "AGUJERO", "IMPLOSIÓN", "COLAPSO", "ESTALLIDO" };
            return fase < 18 ? nombres[fase] : "?";
        }

        /// <summary>El cierre de un definitivo: todas sus comprobaciones.</summary>
        private static void TerminaLaCorrida238(NPC jefe, Player p)
        {
            Corrida238 c = _v238Corrida;
            if (c == null)
            {
                C238("el definitivo acabó con su corrida", false, "sin corrida en el tick " + _tick);
                return;
            }
            for (int i = 0; i < Main.maxProjectiles; i++)
                if (_v238Visto[i])
                {
                    Fin238(c, _v238Clase[i], _v238Giro[i]);
                    _v238Visto[i] = false;
                }

            string n = " (definitivo " + _v238Numero + ")";
            C238("las dieciséis fases, en orden (la atracción abre, el grito crea el aro, el agujero implota, el estallido suelta las ondas y el aturdido cierra)" + n,
                c.OrdenBien && c.FaseAnterior == _dAtur, "última fase vista " + c.FaseAnterior + " (" + NombreDeFase238(c.FaseAnterior) + ")");
            bool duraciones = true;
            string vistas = "";
            for (byte f = 0; f < 16 && _v238Fases != null; f++)
            {
                byte numero = _v238Fases[f];
                // la última fase pierde a la vista su último tick: en ese mismo tick el definitivo se cierra
                int esperado = EstaticaI238("DuracionDeLaFaseDelDefinitivo", numero) - (numero == _dAtur ? 1 : 0);
                duraciones &= c.TicksDeFase[numero] == esperado;
                vistas += (f > 0 ? "·" : "") + c.TicksDeFase[numero];
            }
            C238("cada fase dura exactamente su constante" + n, duraciones, vistas);
            C238("cada fase empieza con el reloj en 0" + n, c.RelojBien, "");
            C238("las sombras de la página atraen al jugador hasta justo debajo del dios antes del cinematográfico" + n,
                // v6.253 — el margen era de 80 px, de cuando NADA volaba junto al
                // jugador: desde la carta de la 6.252 los DOS recuerdos deambulan
                // PERSIGUIÉNDOLO y sus roces lo empujan (medido: hasta ~85 px de
                // desvío). Lo que prueba de verdad este punto son los 89 ticks de
                // arrastre CON sombras; la meta sigue siendo «debajo del dios».
                c.AtraccionBien && c.AtraccionTicks == 89 && c.AtraccionConSombras == 89 && c.DistanciaALaMeta <= 160f,
                "ticks de arrastre " + c.AtraccionTicks + " · con sombras " + c.AtraccionConSombras + " · sombras máximas " + c.AtraccionSombrasMax
                + " · quedó a " + c.DistanciaALaMeta.ToString("0") + " px del punto bajo el dios");
            C238("«la camara solo debe centrarse al momento de iniciar la cinematica»: sujeta al dios desde el arranque hasta que el grito crea el aro, y del jugador después" + n,
                c.CamaraBien, "");
            C238("«el jugador estara aprisionado por las sombras de la pagina del jefe» durante los 120 ticks de la creación del aro" + n,
                c.GritoAprisionaTicks == 120 && c.GritoAprisionaConSombras == 120 && c.AprisionaBien,
                "ticks " + c.GritoAprisionaTicks + " · con sombras " + c.GritoAprisionaConSombras);
            C238("las ondas del grito hacen 11 de daño y hieren UNA sola vez cada una" + n,
                c.OndaVidaTras0 == c.OndaVida0 - 11, "vida " + c.OndaVida0 + " → " + c.OndaVidaTras0 + " tras la primera onda");
            C238("«si el jugador llega a tener menos de 12 de vida las ondas no le haran daño solo haran 0» (el muñeco no regenera durante la medición)" + n, c.OndaVida11 == 11,
                "con 11 de vida, tras la segunda onda: " + c.OndaVida11);
            C238("las ondas nunca matan: con 12 de vida dejan al jugador en 1" + n,
                c.OndaVida12 == 1 && c.OndaVidaFinal == 1 && !c.MurioElJugador, "con 12 de vida, tras la tercera onda: " + c.OndaVida12 + " · al final del grito " + c.OndaVidaFinal);
            C238("el aro nace con la ola de bruma (entre los ticks 85 y 90 del grito) y está entero a los 115" + n,
                c.AroNaceEn >= 85 && c.AroNaceEn <= 90 && c.AroEntero, "nacido en el tick " + c.AroNaceEn);
            C238("v6.250: el aro vive entero desde los ojos hasta el final del agujero (sin parpadear entre fases), en la implosión se encoge de 2000 px a 0 con la curva del dios y se apaga fundido en sus seis últimos ticks, y no existe ni antes ni después" + n,
                c.AroBien && c.AroRadioBien, c.AroBien ? c.AroRadioDetalle : c.AroDetalle);
            C238("«la camara y el jefe no estan bien centrados»: el aro, la cámara y el dios comparten el mismo centro" + n,
                c.AroCentrado && c.ClavadoBien, "");
            C238("el tirón: quien quedó 596 px fuera del aro entra arrastrado (64 px en la primera llamada, el techo) y entrega su velocidad de fuga" + n,
                c.LeyProbada && c.TironBien, "");
            C238("quien quedó fuera entra arrastrado y queda clavado a 72 px por dentro del aro (sin teleportarse), en tantas llamadas como dice la regla" + n,
                c.LeyProbada && c.LeyClavadoBien && c.DentroEn == c.TironEsperado && c.ClavadoEn == c.TironEsperado + 1,
                "dentro en " + c.DentroEn + " llamadas (la regla dice " + c.TironEsperado + ") · clavado en " + c.ClavadoEn);
            C238("pegado al aro el jugador no avanza: la velocidad hacia fuera muere ahí y el aro no hiere" + n, c.EmpujeBien && c.ElAroNoHiere, "");
            C238("la ley tira hacia el centro del aro (también en diagonal)" + n, c.DiagonalBien, "");
            C238("el aro tiene alcance: a 2601 px del ancla la ley no toca al jugador y a 2599 lo arrastra" + n, c.LeyAlcanceBien, "");
            C238("antes del grito y en el colapso (con el aro ya apagado y el agujero sin tirar) la ley no toca al jugador" + n, c.FueraDeVentanaBien, "");
            string cargasVistas = c.OjosCargan[_dOjos] + "·" + c.OjosCargan[_dCubo] + "·" + c.OjosCargan[_dDode] + "·" + c.OjosCargan[_dIco] + "·" + c.OjosCargan[_dExp];
            int eOjos = Const238("DEF_RAYOS_MUEREN") - Const238("DEF_RAYOS_NACEN"), eExp = Const238("DEF_ESTALLA_EN");
            int eCubo = CargaEsperada238(_dCubo), eDode = CargaEsperada238(_dDode), eIco = CargaEsperada238(_dIco);
            C238("los ojos cargan el ataque de cada figura (ojos " + eOjos + " · cubo " + eCubo + " · dodecaedro " + eDode + " · icosaedro " + eIco + " · explosión "
                + eExp + " ticks: la unión de las ventanas de sus barridos) y en las demás fases no" + n,
                c.OjosCargan[_dOjos] == eOjos && c.OjosCargan[_dCubo] == eCubo && c.OjosCargan[_dDode] == eDode && c.OjosCargan[_dIco] == eIco
                && c.OjosCargan[_dExp] == eExp && c.OjosCargan[_dAtr] == 0 && c.OjosCargan[_dGrito] == 0 && c.OjosCargan[_dCam] == 0
                && c.OjosCargan[_dEntrada] == 0 && c.OjosCargan[_dGritoFinal] == 0 && c.OjosCargan[_dBruma] == 0 && c.OjosCargan[_dAgujero] == 0
                && c.OjosCargan[_dImplosion] == 0 && c.OjosCargan[_dColapso] == 0 && c.OjosCargan[_dEstallido] == 0 && c.OjosCargan[_dAtur] == 0, cargasVistas);
            C238("«el jefe se oculta dentro de la geometria … la bruma lo oculta»: el dios se funde y solo queda la geometría rodeada por sus ojos" + n,
                c.CubreBien && c.OrbitaBien && c.MiradaBien && c.RayosProbados && c.RayosHieren,
                c.RayosProbados ? "rayos: el muñeco puesto donde convergen pasa de " + c.VidaAntesDeLosRayos + " a " + c.VidaTrasLosRayos : "los rayos no se pudieron probar");
            C238("v6.250: «los proyectiles que lanza Aethon Sellado, quitarlos» — ninguna runa de la lluvia del dios nace durante el cinematográfico" + n,
                c.RunasNacidas == 0 && c.RunasMax == 0, "nacidas " + c.RunasNacidas + " · máximo a la vez " + c.RunasMax);
            C238("los barridos: dos vueltas largas horarias y dos cortas al revés" + n,
                c.Largos == 2 && c.Cortos == 2 && c.GirosBien, "largas " + c.Largos + " · cortas " + c.Cortos);
            C238("«deben nacer en el mismo lugar»: cada haz nace en el centro exacto de la geometría, con el perfil de la Ira fundida con el universo" + n,
                c.BocaBien && c.PerfilBien, "");
            C238("«el ataque de ira debe ir mas alla de eso»: la Ira hiere a 1900 y a 2500 px del ancla (fuera del aro) y ya no a 5000" + n,
                c.AlcanceProbado && c.LeyAlcanceBien, "");
            C238("la explosión: cuatro haces que giran dos a cada sentido, vivos hasta el estallido y apagados después" + n,
                c.EstallidoNacidos == 4 && c.EstallidoPositivos == 2 && c.EstallidoNegativos == 2 && c.EstallidoVivoBien
                && c.ApagadosEn >= 90 && c.ApagadosEn <= 120,
                "nacidos " + c.EstallidoNacidos + " · giros +" + c.EstallidoPositivos + "/−" + c.EstallidoNegativos + " · apagados en el reloj " + c.ApagadosEn);
            C238("ninguna Ira suelta y ningún ojo colossal nacen durante el definitivo (la única Ira clásica es la final, que no hiere)" + n,
                _v238IrasSuetas == 0 && _v238OjosColosales == 0,
                "iras sueltas " + _v238IrasSuetas + " · ojos colosales " + _v238OjosColosales);
            C238("ninguna Ira suelta, ninguna Ira final y ningún ojo colossal nacen durante el definitivo: los barridos de las figuras son la única Ira (v6.250: la Ira final se fue con el antiguo grimorio)" + n,
                _v238IrasSuetas == 0 && c.IrasFinales == 0 && _v238OjosColosales == 0,
                "iras sueltas " + _v238IrasSuetas + " · iras finales " + c.IrasFinales + " · ojos colosales " + _v238OjosColosales);
            bool vidaDelFinal238 = !c.MurioElJugador && c.MuñecoBlindado
                && c.VidaAlImplosionar - c.VidaAlEstallar == 100 && c.VidaAlEstallar - c.VidaAlAturdirse == 110;
            C238("v6.250: el jugador no muere durante el cinematográfico, la implosión le quita exactamente 100 de vida y las diez ondas 110" + n,
                vidaDelFinal238,
                "vida al implosionar " + c.VidaAlImplosionar + " → al estallar " + c.VidaAlEstallar + " → al aturdirse " + c.VidaAlAturdirse
                + " · mínima " + c.VidaMinima + (c.MuñecoBlindado ? "" : " · (el muñeco NO quedó blindado: otros golpes pudieron colarse)")
                + (c.VidaCeroEn.Length > 0 ? " · llegó a 0 en " + c.VidaCeroEn : "")
                + (!vidaDelFinal238 && c.VidaTraza.Length > 0 ? " · traza " + c.VidaTraza : ""));
            C238("el dios es de hierro y no hiere con el contacto durante el definitivo, cede al aturdirse y devuelve su daño de contacto" + n,
                c.HierroBien && !jefe.dontTakeDamage && jefe.damage == _v238Daño0,
                "al acabar: hierro " + jefe.dontTakeDamage + " · daño " + jefe.damage + "/" + _v238Daño0 + (c.HierroDetalle.Length > 0 ? " · " + c.HierroDetalle : ""));
            // v6.250 — EL FINAL NUEVO, VISTO EN LA CINEMÁTICA REAL (lo fino de cada cuenta lo prueba el banco final250)
            MethodInfo formulaDelDaño = typeof(AethonSellado).GetMethod("DañoDivino", Banderas238);
            int dañoDelAgujero = Convert.ToInt32(formulaDelDaño?.Invoke(jefe.ModNPC, new object[] { 0.9f }));
            int dañoDeLaParticula = Convert.ToInt32(formulaDelDaño?.Invoke(jefe.ModNPC, new object[] { 0.45f }));
            C238("v6.250: el agujero rúnico nace una sola vez, en el centro exacto de la bruma, con el daño de contacto que manda el dios, y vive mientras absorbe, mientras implota y hasta que colapsa (ningún agujero fuera de ahí)" + n,
                c.AgujeroBien && c.AgujeroNacidos == 1 && c.AgujeroFaseTicks >= 400 && c.AgujeroTicks == c.AgujeroFaseTicks
                                && c.DañoDelAgujero == dañoDelAgujero && c.DañoDelAgujero > 0,
                "nacidos " + c.AgujeroNacidos + " · ticks con su agujero " + c.AgujeroTicks + " de " + c.AgujeroFaseTicks + " ticks de sus tres fases · " + c.AgujeroDetalle + "daño de contacto " + c.DañoDelAgujero
                + " (la fórmula del dios: " + dañoDelAgujero + ")" + (c.AgujeroDetalle.Length > 0 ? " · " + c.AgujeroDetalle : ""));
            C238("v6.250: mientras absorbe, el agujero traga partículas — de a dos cada quince ticks, 40 en los cinco segundos, todas hostiles y nacidas entre 420 y 1000 px de su centro — y ninguna vive fuera de su ventana" + n,
                c.ParticulasNacidas == 40 && c.ParticulasBien && c.ParticulasFueraDelAgujero == 0 && c.DañoDeLaParticula == dañoDeLaParticula && c.DañoDeLaParticula > 0
                && c.ParticulaCerca >= 410f && c.ParticulaLejos <= 1010f && c.ParticulaLejos > 0f,
                "nacidas " + c.ParticulasNacidas + " · daño " + c.DañoDeLaParticula + " (la fórmula del dios: " + dañoDeLaParticula + ") · nacieron entre "
                + c.ParticulaCerca.ToString("0") + " y " + c.ParticulaLejos.ToString("0") + " px · vivas fuera de su ventana " + c.ParticulasFueraDelAgujero);
            C238("v6.250: los proyectiles de la cinemática son los de Aethon Recuerdo — pernos hostiles que buscan a un jugador y nacen de un recuerdo vivo del dios, ninguno antes de que este suelte al jugador — y nada nace del propio dios" + n,
                c.PernosBien && c.PernosNacidos > 0 && c.PernosHostiles == c.PernosNacidos && c.PernosAntesDeSoltar == 0 && c.PernosFueraDeLaEscena == 0,
                "nacidos " + c.PernosNacidos + " · hostiles " + c.PernosHostiles + " · antes de soltar " + c.PernosAntesDeSoltar
                + " · fuera de la escena " + c.PernosFueraDeLaEscena + " · en las tres figuras " + c.PernosEnLasFiguras);
            C238("v6.250: desde la cámara hasta el aturdido no queda vivo ningún haz de las figuras (el final es del agujero y de sus ondas)" + n, c.FinalLimpio, "");

            // v6.238 — EL GIRO A LA MITAD Y EL TECHO DE DAÑO
            C238("«el ataque de ira hace un giro muy rapido, debe ser mas lento»: la vuelta larga gira 216° en los 180 ticks centrales de su encendido (1,2° por tick: 360° en 5 s) y el barrido corto 50° en 50 ticks (90° en 1,5 s)" + n,
                Math.Abs(MathHelper.WrapAngle(Math.Abs(c.LargoGiroMedio) - MathHelper.TwoPi * 180f / 300f)) < 0.15f
                && Math.Abs(Math.Abs(c.CortoGiroMedio) - MathHelper.PiOver2 * 50f / 90f) < 0.10f,
                "vuelta larga: " + (c.LargoGiroMedio * 180f / MathF.PI).ToString("0.0") + "° en 180 t (esperados 216°) · barrido corto: "
                + (c.CortoGiroMedio * 180f / MathF.PI).ToString("0.0") + "° en 50 t (esperados 50°)");
            C238("«todo el daño que recibe se reduce a un 7 % de su vida total en ese momento»: dentro del aro un golpe de 200 quita como máximo 35 de 500 de vida, y uno de 20 sigue quitando 20 o menos (el techo es un máximo)" + n,
                c.TechoProbado && c.TechoVidaTrasElGolpe >= 465 && c.TechoVidaTrasElGolpe < 500
                && c.TechoVidaTrasElGolpeDebil >= 480 && c.TechoVidaTrasElGolpeDebil < 500,
                "de 500: tras el golpe de 200 quedan " + c.TechoVidaTrasElGolpe + " · tras el de 20, " + c.TechoVidaTrasElGolpeDebil
                + (c.TechoDetalle.Length > 0 ? " · " + c.TechoDetalle : ""));
            C238("«aunque cualquier ataque lo matara si tiene menos de 10 puntos de vida»: con 9 de vida, un golpe de 1 mata dentro del aro" + n,
                c.TechoProbado && c.SueloMata, c.SueloMata ? "" : "el jugador quedó vivo");
            C238("el techo solo rige dentro del aro: a 3000 px del ancla (fuera del alcance de la ley) el golpe de 200 no tiene techo" + n,
                c.TechoProbado && c.TechoVidaFuera <= 464, "de 500: " + c.TechoVidaFuera);
            C238("«el daño del ataque de ira con shader se debe mantener igual sin cambios»: el golpe cuya fuente es el haz de la vuelta larga no pasa por el techo" + n,
                c.TechoDeLaIraProbado && c.TechoVidaDeLaIra <= 464,
                "de 500: " + c.TechoVidaDeLaIra + (c.TechoDetalleDeLaIra.Length > 0 ? " · " + c.TechoDetalleDeLaIra : ""));

            _v238FinReloj = Num238(jefe.ModNPC, "_mDefFinReloj");
            C238("el cruce del 33 % arranca el cinematográfico por sí solo (el banco no lo fuerza)", _v238NacioSolo > 0,
                "nació " + _v238NacioSolo + " t después de bajar la vida");
            _v238Estados.Clear();
            _v238EsperaDesde = _tick;
            _v238Etapa = 3;
            Registrar("[v6.238] DEFINITIVO238 · el definitivo acabó con el reloj del dios en " + _v238FinReloj
                + ": el banco espera pasado el enfriamiento de 1500 t para comprobar que no nace un segundo");
        }

        private static void Cerrar238()
        {
            if (_v238Cerrado) return;
            _v238Cerrado = true;
            _muñecoSuelto = false;
            Registrar("v6.238 · DEFINITIVO238 · RESUMEN: " + (_v238Bien + _v238Mal) + " comprobaciones · BIEN "
                + _v238Bien + " · MAL " + _v238Mal + " · resultado: " + (_v238Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v238Mal == 0 ? 0 : 7);
        }
    }
}
