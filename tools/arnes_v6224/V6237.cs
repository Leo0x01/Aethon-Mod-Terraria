// V6237.cs — v6.237 — EL BANCO DEL ATAQUE DEFINITIVO DE AETHON SELLADO:
// EL ARO DEL UNIVERSO NACE DEL GRITO. Sustituye al banco de la v6.234
// (el cerco rectangular ya no existe: sus muros, su conducta y su perfil
// fueron retirados en la v6.237).
//
// LA LETRA (v6.237): «los muros son bastante pequeños, mejor usar el mismo
// sistema que usa El Muro de Carne en [el mod estudiado], pero con el shader
// de universo»; «quiero que los limites que se creen se creen con un grito
// del jefe Aethon Sellado, el jefe grita y de el salen ondas expansivas que
// hacen 11 de daño al jugador por onda pero nunca matan al jugador si el
// jugador llega a tener menos de 12 de vida las ondas no le haran daño solo
// haran 0»; «del centro del jefe una onda densa de bruma se expande hasta
// mas alla de los bordes de la pantalla y es esta onda de bruma densa la
// que creara los limites circulares»; «durante todo este proceso la camara
// estara sujeta al jefe y el jugador estara aprisionado por las sombras de
// la pagina del jefe, una vez todo el proceso de la creacion de los limites
// termine entonces el jefe suelta al jugador y devuelve el control de la
// camara»; «los ojos del jefe Aethon sellado se quedan rodeando la geometria
// y son estos los que provocan que de la geometria salga el ataque de ira
// con shader de universo»; «el shader de universo debe estar aplicado sobre
// el ataque de ira no que sean dos ataques»; «el ataque de ira debe ir mas
// alla de eso».
//
// Un modo, de servidor (este sandbox no tiene gráficos: no hay fotogramas):
//   definitivo237 — con jefe, por el camino normal de Preparar():
//   · EL 66 % NO NACE NADA y en el 33 % el definitivo nace solo;
//   · LA ATRACCIÓN de las sombras de la página (como en la v6.235);
//   · EL GRITO: las tres ondas hieren UNA vez cada una y hacen 11; con 11 de
//     vida hacen 0; con 12 de vida dejan en 1 y el jugador no muere;
//   · LA CÁMARA sujeta al dios hasta el tick 120 del grito y libre después;
//   · EL APRISIONAMIENTO por las sombras durante los 120 ticks de la creación;
//   · EL ARO: nace entre los ticks 85 y 90 del grito, entero a los 115, vivo
//     hasta el estallido, centrado en el ancla y con 2000 px de radio;
//   · LA LEY CIRCULAR (llamada a mano, como en la v6.236): el tirón, la
//     entrada arrastrada, el clavo a 72 px por dentro, el empuje, la
//     diagonal, el alcance y la ley apagada fuera de la ventana;
//   · LOS OJOS: cargan en cada figura lo que sus barridos duran y rodean la
//     geometría (órbita de 180 px); el dios queda fundido bajo la bruma;
//   · LOS HACES: un solo haz por barrido, nacido en el ancla, con el perfil
//     fundido (las capas de la Ira y el universo en el contorno), que hiere
//     a 1900 y a 2500 px del ancla (más allá del aro) y ya no a 5000;
//   · NINGÚN haz del cerco, ninguna Ira suelta, ningún ojo colossal;
//   · el grimorio, el hierro, la Ira final, el 1 de vida, el uso único y la
//     coreografía que sigue, como en la v6.234.
//
// Lo que es de píxeles (el shader del aro, el velo, las brumas, el temblor,
// el flash y la cámara en pantalla) no se puede medir en un servidor sin
// ventana: queda para la vista en el juego.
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
        private const BindingFlags Banderas237 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;

        /// <summary>Lo que se junta durante UN definitivo.</summary>
        private sealed class Corrida237
        {
            public byte FaseAnterior = 255;
            public bool EsperaCero;
            public readonly int[] TicksDeFase = new int[11];   // por NÚMERO de fase
            public bool OrdenBien = true, RelojBien = true;
            public int RunasNacidas, RunasMax;
            public int Largos, Cortos; public bool GirosBien = true, BocaBien = true, PerfilBien = true, AlcanceProbado, AlcanceBien;
            public int EstallidoNacidos, EstallidoPositivos, EstallidoNegativos, ApagadosEn = -1;
            public bool EstallidoVivoBien = true;
            public int IraTicks; public bool IraNoHiere = true;
            public int VidaMinima = int.MaxValue; public bool VioUnoDeVida, MurioElJugador;
            public bool HierroBien = true, ClavadoBien = true, MiradaBien = true, CubreBien = true, OrbitaBien = true;
            public int AprisionaTicks, AprisionaConSombras, SombrasMax; public bool AprisionaBien = true, CercaBien = true;
            public float DistanciaAlJugadorMax;
            public bool RayosProbados, RayosHieren; public int VidaAntesDeLosRayos, VidaTrasLosRayos;
            public int AtraccionTicks, AtraccionConSombras, AtraccionSombrasMax; public bool AtraccionBien = true;
            public float DistanciaALaMeta = -1f, AtraccionDistanciaMax;
            // v6.237 — EL GRITO Y EL ARO
            public bool CamaraBien = true;
            public int GritoAprisionaTicks, GritoAprisionaConSombras;
            public int OndaVida0, OndaVidaTras0, OndaVida11, OndaVida12, OndaVidaFinal;
            public int AroNaceEn = -1; public bool AroBien = true, AroEntero, AroCentrado, FueraDeVentanaBien = true;
            public bool LeyProbada, TironBien, LeyClavadoBien, EmpujeBien, DiagonalBien, LeyAlcanceBien, ElAroNoHiere;
            public int DentroEn, ClavadoEn;
            public readonly int[] OjosCargan = new int[11];
            public int TironEsperado = -1; public string HierroDetalle = "", VidaCeroEn = "", AroDetalle = ""; public bool MuñecoBlindado;
        }

        private static int _v237Bien, _v237Mal;
        private static bool _v237Cerrado, _v237Estatico, _v237RayosPendiente;
        private static Vector2 _v237DondeEstaba;
        private static int _v237Etapa;            // 0 la pelea · 1 el 66 % no nace nada · 2 muestrea · 3 pasado el enfriamiento no nace un segundo
        private static int _v237Numero, _v237Daño0, _v237FinReloj, _v237EsperaDesde, _v237Tope, _v237NacioSolo;
        private static int _v237IrasSuetas, _v237OjosColosales;
        private static Corrida237 _v237Corrida;
        private static byte[] _v237Fases;
        private static readonly HashSet<int> _v237Estados = new HashSet<int>();
        private static readonly bool[] _v237VistoNpc = new bool[Main.maxNPCs];

        // los números de las conductas del universo en el catálogo de la casa
        private static int _v237Largo = -1, _v237Corto = -1, _v237Estallido = -1, _v237IraJefe = -1;
        private static float _v237CargaLarga, _v237LaserLargo, _v237CargaCorta, _v237LaserCorto, _v237CargaEstallido, _v237LaserEstallido;

        // los números de las fases (son privados del dios: se leen una vez)
        private static byte _dAtr, _dGrito, _dOjos, _dCubo, _dDode, _dIco, _dExp, _dCam, _dGrim, _dAtur;
        private static int _enreda, _atrDuracion, _gritoSuelta, _grimEnreda, _grimSuelta, _duracion;

        // lo que ya se vio de cada proyectil (nace, vive, muere)
        private static readonly bool[] _v237Visto = new bool[Main.maxProjectiles];
        private static readonly bool[] _v237Nacio = new bool[Main.maxProjectiles];
        private static readonly byte[] _v237Clase = new byte[Main.maxProjectiles];
        private static readonly float[] _v237Rot = new float[Main.maxProjectiles];
        private static readonly double[] _v237Giro = new double[Main.maxProjectiles];
        private static readonly float[] _v237RelojRuna = new float[Main.maxProjectiles];   // el ai[0] de la runa vista la última vez en ese hueco

        private static void C237(string que, bool bien, string detalle = "")
        {
            _v237Bien += bien ? 1 : 0;
            _v237Mal += bien ? 0 : 1;
            Registrar("[v6.237] DEFINITIVO237 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        // ── LA LECTURA POR REFLEXIÓN (todo lo del definitivo es internal) ──

        private static object Lee237(object o, string nombre)
        {
            Type t = typeof(AethonSellado);
            PropertyInfo p = t.GetProperty(nombre, Banderas237);
            if (p != null) return p.GetValue(o, null);
            FieldInfo f = t.GetField(nombre, Banderas237);
            return f != null ? f.GetValue(o) : null;
        }

        private static bool Bool237(object o, string nombre) => Lee237(o, nombre) is bool b && b;

        private static int Num237(object o, string nombre)
        {
            object v = Lee237(o, nombre);
            return v == null ? int.MinValue : Convert.ToInt32(v);
        }

        private static float Flot237(object o, string nombre)
        {
            object v = Lee237(o, nombre);
            return v == null ? float.NaN : Convert.ToSingle(v);
        }

        private static Vector2 Vec237(object o, string nombre) => Lee237(o, nombre) is Vector2 v ? v : Vector2.Zero;

        private static object Estatica237(string metodo, params object[] argumentos)
            => typeof(AethonSellado).GetMethod(metodo, Banderas237)?.Invoke(null, argumentos);

        private static float EstaticaF237(string metodo, params object[] argumentos)
            => Convert.ToSingle(Estatica237(metodo, argumentos));

        private static int EstaticaI237(string metodo, params object[] argumentos)
            => Convert.ToInt32(Estatica237(metodo, argumentos));

        private static int Const237(string nombre)
        {
            object v = typeof(AethonSellado).GetField(nombre, Banderas237)?.GetValue(null);
            return v == null ? int.MinValue : Convert.ToInt32(v);
        }

        private static float ConstF237(Type tipo, string nombre)
        {
            object v = tipo.GetField(nombre, Banderas237)?.GetValue(null);
            return v is float valor ? valor : v is int entero ? entero : float.NaN;
        }

        private static bool AlguienFuera237()
            => typeof(JugadorPresoDelDefinitivo).GetProperty("AlguienFueraDelAro", Banderas237)?.GetValue(null) is bool a && a;

        /// <summary>El aro del dios: su centro, su radio y su presencia (la
        /// consulta interna, por reflexión: tiene parámetros de salida).</summary>
        private static bool Aro237(NPC jefe, out Vector2 centro, out float radio, out float alfa)
        {
            centro = Vector2.Zero; radio = 0f; alfa = 0f;
            MethodInfo metodo = typeof(AethonSellado).GetMethod("AroDelDefinitivo", Banderas237);
            if (metodo == null) return false;
            object[] argumentos = { jefe, Vector2.Zero, 0f, 0f };
            bool vivo = (bool)metodo.Invoke(null, argumentos);
            centro = (Vector2)argumentos[1];
            radio = (float)argumentos[2];
            alfa = (float)argumentos[3];
            return vivo;
        }

        // ── EL BANCO ──

        private static void PasoDefinitivo237()
        {
            if (_v237Cerrado) return;
            try
            {
                if (!_v237Estatico)
                {
                    _v237Estatico = true;
                    Estaticas237();
                    _v237Tope = _tick + 60 * 170;
                }
                NPC jefe = _idxJefe >= 0 && _idxJefe < Main.maxNPCs ? Main.npc[_idxJefe] : null;
                if (jefe == null || !jefe.active || !(jefe.ModNPC is AethonSellado))
                {
                    C237("el dios vive todo el banco", false, "el jefe desapareció en el tick " + _tick);
                    Cerrar237();
                    return;
                }
                if (_tick > _v237Tope)
                {
                    C237("el banco termina a tiempo (170 s)", false, "se quedó en la etapa " + _v237Etapa);
                    Cerrar237();
                    return;
                }
                Player p = Main.player[0];
                if (p.dead && _v237Corrida != null) _v237Corrida.MurioElJugador = true;

                // los rayos de los ojos: el muñeco quedó puesto donde convergen
                if (_v237RayosPendiente && _v237Corrida != null)
                {
                    _v237RayosPendiente = false;
                    _v237Corrida.VidaTrasLosRayos = p.statLife;
                    _v237Corrida.RayosHieren = p.statLife < _v237Corrida.VidaAntesDeLosRayos;
                    Registrar("[v6.237] DEFINITIVO237 · LOS RAYOS DE LOS OJOS: el muñeco puesto donde convergen pasa de "
                        + _v237Corrida.VidaAntesDeLosRayos + " a " + p.statLife + " de vida");
                    p.Center = _v237DondeEstaba;
                    p.velocity = Vector2.Zero;
                    p.statLife = p.statLifeMax2;
                    _v237Corrida.MuñecoBlindado = true;
                }
                object m = jefe.ModNPC;
                bool activo = Bool237(m, "DefinitivoActivo");
                byte fase = activo ? (byte)Num237(m, "DefinitivoFase") : (byte)255;
                int reloj = activo ? Num237(m, "DefinitivoReloj") : int.MinValue;

                // mientras las sombras ARRASTRAN o APRISIONAN al muñeco, el
                // arnés lo SUELTA del óvalo: si lo sujetara no se dejaría medir
                _muñecoSuelto = activo && ((fase == _dAtr && reloj >= _enreda) || (fase == _dGrito && reloj < _gritoSuelta));
                Muñeco();

                if (activo && _v237Etapa == 2 && _v237Corrida == null)
                {
                    Registrar("[v6.237] DEFINITIVO237 · vida del muñeco al nacer el definitivo, antes de curarlo: " + p.statLife + "/" + p.statLifeMax2);
                    CurarAlMuñeco237(p);
                    NaceUnDefinitivo237(jefe, m);
                }
                // FUERA del definitivo el muñeco se cura cada tick: el banco mide el golpe, no la pelea
                if (!activo) CurarAlMuñeco237(p);
                Pasear237(jefe, p, activo, fase, reloj);

                // los siervos del ojo y los muros: solo cuentan los que nacen DURANTE un definitivo
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || i == _idxJefe || _v237VistoNpc[i]) continue;
                    _v237VistoNpc[i] = true;
                    if (activo && n.ModNPC is SirvienteDeOjoDelSello) _v237OjosColosales++;
                }

                switch (_v237Etapa)
                {
                    case 0:
                        // LA PELEA: en cuanto el dios pelea, el banco baja su vida al 66 %
                        if ((int)jefe.ai[0] != 1) return;
                        _v237Daño0 = jefe.damage;
                        _jefeTocado = true;
                        jefe.life = (int)(jefe.lifeMax * 0.66f) - 1;
                        _v237EsperaDesde = _tick;
                        _v237Etapa = 1;
                        Registrar("[v6.237] DEFINITIVO237 · la pelea empezó (tick " + _tick + "): el banco baja la vida del dios al 66 % · daño de contacto " + _v237Daño0);
                        return;
                    case 1:
                        // EL 66 % YA NO NACE NADA: todo el cinematográfico es con el dios en fase 3
                        if (activo)
                        {
                            C237("el cruce del 66 % ya no arranca el cinematográfico (todo el cinematográfico es con el dios en fase 3)", false, "nació uno");
                            Cerrar237();
                            return;
                        }
                        _v237Daño0 = jefe.damage;
                        if (_tick - _v237EsperaDesde > 900)
                        {
                            C237("el cruce del 66 % ya no arranca el cinematográfico (todo el cinematográfico es con el dios en fase 3)", true, "900 t sin nacer nada");
                            p.statLife = 1000000;
                            jefe.life = (int)(jefe.lifeMax * 0.33f) - 1;
                            _jefeTocado = true;
                            _v237EsperaDesde = _tick;
                            _v237Etapa = 2;
                            Registrar("[v6.237] DEFINITIVO237 · 900 t sin nacer nada tras el 66 %: el banco baja la vida al 33 % (la fase 3)");
                        }
                        return;
                    case 2:
                        // EL 33 %: el definitivo nace solo (tras su rugido) y el banco muestrea
                        if (_v237Corrida != null && !activo) TerminaLaCorrida237(jefe, p);
                        else if (_v237Corrida == null && _tick - _v237EsperaDesde > 900)
                        {
                            C237("el cruce del 33 % arranca el cinematográfico por sí solo (el banco no lo fuerza)", false, "no nació en 900 t");
                            Cerrar237();
                        }
                        return;
                    case 3:
                        // PASADO EL ENFRIAMIENTO no nace un segundo (máximo UNO) y la coreografía normal sigue
                        if (activo)
                        {
                            C237("como máximo UNO por pelea: pasado el enfriamiento no nace un segundo", false, "nació un segundo");
                            Cerrar237();
                            return;
                        }
                        _v237Estados.Add(AethonSellado.EstadoDivino);
                        bool otro = false;
                        foreach (int e in _v237Estados) if (e != 21) otro = true;
                        if ((int)jefe.ai[1] - _v237FinReloj < 1500 + 600) return;
                        if (!(otro && _tick - _v237EsperaDesde >= 120) && _tick - _v237EsperaDesde < 600) return;
                        bool sigue = otro && !_v237Estados.Contains(21);
                        C237("tras el definitivo la coreografía normal sigue (el estado divino deja de ser el definitivo)", sigue,
                            "estados vistos: " + string.Join(",", _v237Estados));
                        C237("como máximo UNO por pelea: pasado el enfriamiento no nace un segundo", Num237(m, "DefinitivoUsos") == 1 && !activo,
                            "usos=" + Num237(m, "DefinitivoUsos"));
                        Cerrar237();
                        return;
                }
            }
            catch (Exception ex)
            {
                C237("el banco corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                Cerrar237();
            }
        }

        /// <summary>Lo que no cambia entre corridas: las constantes, el catálogo y las consultas puras.</summary>
        private static void Estaticas237()
        {
            _dAtr = (byte)Const237("D_ATRACCION"); _dGrito = (byte)Const237("D_GRITO"); _dOjos = (byte)Const237("D_OJOS");
            _dCubo = (byte)Const237("D_CUBO"); _dDode = (byte)Const237("D_DODECAEDRO"); _dIco = (byte)Const237("D_ICOSAEDRO");
            _dExp = (byte)Const237("D_EXPLOSION"); _dCam = (byte)Const237("D_CAMARA"); _dGrim = (byte)Const237("D_GRIMORIO"); _dAtur = (byte)Const237("D_ATURDIDO");
            _enreda = Const237("ATRACCION_ENREDA"); _atrDuracion = Const237("DURACION_ATRACCION"); _gritoSuelta = Const237("GRITO_SUELTA");
            _grimEnreda = Const237("GRIM_ENREDA"); _grimSuelta = Const237("GRIM_SUELTA"); _duracion = Const237("DURACION_DEL_DEFINITIVO");

            _v237Largo = Efectos.Conducto.NumeroDe<ConductaBarridoDelUniverso>();
            _v237Corto = Efectos.Conducto.NumeroDe<ConductaVueltaCortaDelUniverso>();
            _v237Estallido = Efectos.Conducto.NumeroDe<ConductaEstallidoDelUniverso>();
            _v237IraJefe = Efectos.Conducto.NumeroDe<ConductaIraDelJefe>();
            _v237CargaLarga = Efectos.Conducto.Plantilla(_v237Largo).Carga; _v237LaserLargo = Efectos.Conducto.Plantilla(_v237Largo).Laser;
            _v237CargaCorta = Efectos.Conducto.Plantilla(_v237Corto).Carga; _v237LaserCorto = Efectos.Conducto.Plantilla(_v237Corto).Laser;
            _v237CargaEstallido = Efectos.Conducto.Plantilla(_v237Estallido).Carga; _v237LaserEstallido = Efectos.Conducto.Plantilla(_v237Estallido).Laser;

            // LAS FASES
            _v237Fases = typeof(AethonSellado).GetField("FasesDelDefinitivo", Banderas237)?.GetValue(null) as byte[];
            byte[] ordenBueno = { 10, 0, 2, 3, 4, 5, 6, 7, 8, 9 };
            int[] esperadas = { 150, 0, 150, 370, 190, 295, 150, 45, 210, 120, 150 };
            bool enOrden = _v237Fases != null && _v237Fases.Length == 10;
            int suma = 0;
            bool duraciones = true;
            string vistas = "";
            for (byte f = 0; f < 10 && _v237Fases != null; f++)
            {
                byte numero = _v237Fases[f];
                enOrden &= numero == ordenBueno[f];
                int d = EstaticaI237("DuracionDeLaFaseDelDefinitivo", numero);
                suma += d;
                duraciones &= d == esperadas[numero];
                vistas += (f > 0 ? "·" : "") + d;
            }
            C237("las diez fases del definitivo, en orden (la atracción abre, el grito crea el aro y el aturdido cierra)", enOrden,
                _v237Fases == null ? "sin la tabla" : _v237Fases.Length + " fases");
            C237("el definitivo dura la suma de sus diez fases (1830 t = 30,5 s)", _duracion == 1830 && suma == 1830, suma + " t");
            C237("las fases duran 150·150·150·370·190·295·150·45·210·120", duraciones, vistas);

            // EL GRITO Y EL ARO
            bool constantes = ConstF237(typeof(AethonSellado), "RADIO_DEL_ARO") == 2000f && Const237("GRITO_ONDAS") == 3
                && Const237("GRITO_DAÑO_DE_LA_ONDA") == 11 && Const237("GRITO_VIDA_QUE_LA_ONDA_NO_TOCA") == 12
                && ConstF237(typeof(AethonSellado), "GRITO_ONDA_POR_TICK") == 60f && ConstF237(typeof(AethonSellado), "GRITO_ONDA_ALCANCE") == 2600f
                && _gritoSuelta == 120 && Const237("GRITO_ARO_NACE") == 85 && Const237("GRITO_ARO_ENTERO") == 115
                && ConstF237(typeof(AethonSellado), "GRITO_BRUMA_ALCANCE") == 2600f && Const237("GRITO_BRUMA_TERMINA") == 110;
            C237("el grito: tres ondas de 11 que no tocan al que tiene menos de 12 de vida, el aro de 2000 px nace a los 85 ticks y el dios suelta al jugador a los 120",
                constantes, "aro " + ConstF237(typeof(AethonSellado), "RADIO_DEL_ARO") + " px · suelta en " + _gritoSuelta);
            bool daño = EstaticaI237("DañoDeLaOnda", 1) == 0 && EstaticaI237("DañoDeLaOnda", 11) == 0 && EstaticaI237("DañoDeLaOnda", 12) == 11
                && EstaticaI237("DañoDeLaOnda", 13) == 11 && EstaticaI237("DañoDeLaOnda", 500) == 11 && EstaticaI237("DañoDeLaOnda", 0) == 0;
            C237("las ondas hacen 11 de daño y 0 por debajo de 12 de vida (así nunca matan)", daño,
                "con 11 → " + EstaticaI237("DañoDeLaOnda", 11) + " · con 12 → " + EstaticaI237("DañoDeLaOnda", 12));
            bool radios = EstaticaF237("RadioDeLaOnda", 9, 0) < 0f && EstaticaF237("RadioDeLaOnda", 10, 0) == 0f
                && EstaticaF237("RadioDeLaOnda", 39, 1) < 0f && EstaticaF237("RadioDeLaOnda", 40, 1) == 0f
                && EstaticaF237("RadioDeLaOnda", 70, 2) == 0f && EstaticaF237("RadioDeLaOnda", 30, 0) == 1200f
                && EstaticaF237("RadioDeLaOnda", 100, 2) == 1800f;
            C237("las ondas nacen en los ticks 10, 40 y 70 y corren a 60 px por tick", radios, "");
            float frente85 = EstaticaF237("RadioDelFrenteDeBruma", 85);
            bool frente = EstaticaF237("RadioDelFrenteDeBruma", 0) == 0f && Math.Abs(EstaticaF237("RadioDelFrenteDeBruma", 55) - 1300f) < 0.01f
                && EstaticaF237("RadioDelFrenteDeBruma", 110) == 2600f && EstaticaF237("RadioDelFrenteDeBruma", 150) == 2600f
                && frente85 >= 2000f && EstaticaF237("RadioDelFrenteDeBruma", 84) < 2000f;
            C237("la ola de bruma se expande hasta 2600 px (más allá de la pantalla) en 110 ticks y pasa por el radio del aro en el tick 85",
                frente, "a los 85 ticks: " + frente85.ToString("0") + " px");
            float[] alfas = {
                EstaticaF237("AlfaDelAroEn", _dGrito, 84), EstaticaF237("AlfaDelAroEn", _dGrito, 85), EstaticaF237("AlfaDelAroEn", _dGrito, 115),
                EstaticaF237("AlfaDelAroEn", _dGrito, -1), EstaticaF237("AlfaDelAroEn", _dOjos, 0), EstaticaF237("AlfaDelAroEn", _dIco, 294),
                EstaticaF237("AlfaDelAroEn", _dExp, 89), EstaticaF237("AlfaDelAroEn", _dExp, 120), EstaticaF237("AlfaDelAroEn", _dCam, 0),
                EstaticaF237("AlfaDelAroEn", _dAtr, 0), EstaticaF237("AlfaDelAroEn", _dGrim, 100),
                // a mitad del fundido, y el tick de ARRANQUE (reloj −1) de cada fase: el aro sigue entero, sin parpadear
                EstaticaF237("AlfaDelAroEn", _dGrito, 100), EstaticaF237("AlfaDelAroEn", _dOjos, -1), EstaticaF237("AlfaDelAroEn", _dCubo, -1),
                EstaticaF237("AlfaDelAroEn", _dExp, -1), EstaticaF237("AlfaDelAroEn", _dCam, -1) };
            bool aro = alfas[0] == 0f && alfas[1] == 0f && alfas[11] == 0.5f && alfas[2] == 1f && alfas[3] == 0f
                && alfas[4] == 1f && alfas[5] == 1f && alfas[6] == 1f && alfas[7] == 0f && alfas[8] == 0f
                && alfas[9] == 0f && alfas[10] == 0f && alfas[12] == 1f && alfas[13] == 1f && alfas[14] == 1f && alfas[15] == 0f;
            C237("el aro nace fundido (85 → 115, a mitad a los 100), vive entero desde los ojos hasta el icosaedro sin parpadear entre fases, muere en los 30 ticks tras el estallido y no existe fuera de ahí",
                aro, "84:" + alfas[0].ToString("0.00") + " · 85:" + alfas[1].ToString("0.00") + " · 100:" + alfas[11].ToString("0.00")
                + " · 115:" + alfas[2].ToString("0.00") + " · arranque de ojos/cubo/explosión/cámara: " + alfas[12].ToString("0") + "/"
                + alfas[13].ToString("0") + "/" + alfas[14].ToString("0") + "/" + alfas[15].ToString("0")
                + " · explosión 89:" + alfas[6].ToString("0.00") + " → 120:" + alfas[7].ToString("0.00"));
            bool brumas = EstaticaF237("DensidadDeLaOlaDelGrito", 0) == 0f && EstaticaF237("DensidadDeLaOlaDelGrito", 20) == 1f
                && EstaticaF237("DensidadDeLaOlaDelGrito", 110) == 1f && EstaticaF237("DensidadDeLaOlaDelGrito", 150) == 0f
                && EstaticaF237("DensidadDeLaBrumaDelCentro", _dCubo, 0) == 1f && EstaticaF237("DensidadDeLaBrumaDelCentro", _dCubo, 40) == 0f
                && EstaticaF237("DensidadDeLaBrumaDelCentro", _dCubo, 355) == 1f && EstaticaF237("DensidadDeLaBrumaDelCentro", _dIco, 279) > 0f
                && EstaticaF237("DensidadDeLaBrumaDelCentro", _dExp, 95) == 0.5f
                && EstaticaF237("DensidadDeLaBrumaDelCentro", _dExp, 100) == 1f && EstaticaF237("DensidadDeLaBrumaDelCentro", _dCam, 0) == 1f
                && EstaticaF237("DensidadDeLaBrumaDelCentro", _dGrim, 0) > 0f && EstaticaF237("DensidadDeLaBrumaDelCentro", _dGrim, 30) == 0f
                && EstaticaF237("DensidadDeLaBrumaDelCentro", _dAtr, 0) == 0f && EstaticaF237("DensidadDeLaBrumaDelCentro", _dGrito, 50) == 0f;
            C237("las brumas: la ola del grito (20 → 110 → 150), cada figura nace y muere entre brumas, el estallido, el regreso del dios y el grimorio",
                brumas, "");

            // LA IRA CON SHADER DE UNIVERSO
            PerfilDeHaz fusion = PerfilDeHaz.IraDelUniverso(), ira = PerfilDeHaz.Ira();
            PerfilDeHaz conoDelJefe = Efectos.Conducto.Plantilla(_v237IraJefe).Perfil;   // la Ira que dispara el dios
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
            C237("«el shader de universo debe estar aplicado sobre el ataque de ira no que sean dos ataques»: un solo perfil con TODAS las capas de la Ira, la forma y el golpe del cono del dios, y el universo en su contorno",
                fusion.UniversoDeFondo && !ira.UniversoDeFondo && !conoDelJefe.UniversoDeFondo && mismasCapas,
                "ancho " + fusion.Ancho + " (cono del dios " + conoDelJefe.Ancho + ", arma " + ira.Ancho + ") · perlin " + fusion.GrosorPerlin);
            C237("«el ataque de ira debe ir más allá de eso»: la Ira del universo llega a 4560 px, más allá del aro de 2000",
                fusion.Largo == 6000f && Math.Abs(fusion.Largo * fusion.AlcanceDeColision - 4560f) < 0.01f,
                fusion.Largo + " × " + fusion.AlcanceDeColision + " = " + (fusion.Largo * fusion.AlcanceDeColision) + " px");
            bool catalogo = _v237Largo >= 0 && _v237Corto >= 0 && _v237Estallido >= 0 && _v237IraJefe >= 0
                && _v237LaserLargo == 150f && _v237LaserCorto == 45f && _v237LaserEstallido == 90f
                && _v237CargaLarga == 60f && _v237CargaCorta == 60f && _v237CargaEstallido == 0f && ConductaDelUniverso.CargaDelBarrido == 60f;
            C237("las tres conductas del universo siguen en el catálogo (láser 150 · 45 · 90; las vueltas cargan 60 y el estallido nace encendido)", catalogo,
                "registradas=" + Efectos.Conducto.Registradas + " · cargas " + _v237CargaLarga + "/" + _v237CargaCorta + "/" + _v237CargaEstallido);
            C237("el cerco rectangular ya no existe (ni su conducta, ni el perfil de sus muros)",
                Type.GetType("AethonMod.Content.VFX.ConductaCercoDelUniverso, AethonMod") == null
                && typeof(PerfilDeHaz).GetMethod("MuroDelUniverso", BindingFlags.Public | BindingFlags.Static) == null
                && Efectos.Conducto.Registradas == 10, "conductas registradas: " + Efectos.Conducto.Registradas);
            Type aroPintor = typeof(AroDelUniverso);
            C237("el aro se pinta con el shader del universo: 160 segmentos y una banda de 64 px de semiancho",
                ConstF237(aroPintor, "SegmentosDelAro") == 160 && ConstF237(aroPintor, "SemianchoDelAro") == 64, "");
            C237("cada barrido enciende donde siempre y el haz nace 40 ticks antes", EstaticaI237("EntraElBarridoLargo", _dCubo) == 70
                && EstaticaI237("EntraElBarridoLargo", _dDode) == -1 && EstaticaI237("EntraElBarridoLargo", _dIco) == 70
                && EstaticaI237("EntraElBarridoCorto", _dCubo) == 250 && EstaticaI237("EntraElBarridoCorto", _dDode) == 70
                && EstaticaI237("EntraElBarridoCorto", _dIco) == -1, "");

            // LOS OJOS
            float[] cargas = {
                EstaticaF237("CargaDeLosOjos", _dCubo, 29), EstaticaF237("CargaDeLosOjos", _dCubo, 30), EstaticaF237("CargaDeLosOjos", _dCubo, 89),
                EstaticaF237("CargaDeLosOjos", _dCubo, 90), EstaticaF237("CargaDeLosOjos", _dExp, 89), EstaticaF237("CargaDeLosOjos", _dExp, 90),
                EstaticaF237("CargaDeLosOjos", _dGrito, 50), EstaticaF237("CargaDeLosOjos", _dOjos, 50) };
            bool cargaBien = cargas[0] < 0f && cargas[1] == 0f && cargas[2] > 0f && cargas[2] < 1f && cargas[3] == 1f
                && cargas[4] == 1f && cargas[5] < 0f && cargas[6] < 0f && cargas[7] < 0f;
            C237("«son estos [los ojos] los que provocan que de la geometría salga el ataque»: cargan desde que nace el haz y arden al encenderse",
                cargaBien, "cubo 89:" + cargas[2].ToString("0.00") + " → 90:" + cargas[3].ToString("0.00"));
            bool orbitas = ConstF237(typeof(AethonSellado), "ORBITA_DE_LOS_OJOS") == 92f && ConstF237(typeof(AethonSellado), "ORBITA_DE_LA_GEOMETRIA") == 180f
                && 180f > GeometriaDelCuboSolar.LadoDeCara * MathF.Sqrt(3f) / 2f * 1.35f;
            C237("los ojos rodean la geometría: su órbita pasa de 92 px a 180 px (fuera del circunradio del cubo solar, 122,8 px)", orbitas, "");

            // LA LEY CIRCULAR
            Type preso = typeof(JugadorPresoDelDefinitivo);
            C237("la ley del aro: respiro 72 px · alcance 2600 px · tirón del 20 % entre 8 y 64 px por tick",
                ConstF237(preso, "RespiroDelAro") == 72f && ConstF237(preso, "AlcanceDelAro") == 2600f
                && ConstF237(preso, "TirónDelAro") == 0.20f && ConstF237(preso, "SueloDelTirón") == 8f
                && ConstF237(preso, "TechoDelTirón") == 64f, "");
            var runa = new RunaOrbitanteDelSelloProyectil();
            C237("la lluvia es horaria: la runa orbitante gira en sentido horario y se aleja",
                runa.Vueltas > 0f && runa.Radio1 > runa.Radio0 && runa.Vida > 0, "");
            C237("el jugador lleva la regla del preso del definitivo", Main.player[0].GetModPlayer<JugadorPresoDelDefinitivo>() != null, "");
            var iraFinal = new HazDeLaSentenciaFinalProyectil();
            C237("la Ira final no puede herir (CanHitPlayer y Colliding cerrados)",
                !iraFinal.CanHitPlayer(Main.player[0]) && iraFinal.Colliding(new Rectangle(), new Rectangle()) == false, "");
            C237("«no debe ser lanzado tan seguido»: 1500 t de enfriamiento y como máximo UNO por pelea",
                Const237("ENFRIAMIENTO_DEL_DEFINITIVO") == 1500 && Const237("MAXIMO_DE_DEFINITIVOS") == 1, "");
        }

        /// <summary>La familia de un proyectil del mod: 2 vuelta larga · 3 vuelta
        /// corta · 4 estallido · 5 runa de la lluvia · 6 sombra de la página ·
        /// 7 la Ira final · 8 una Ira suelta del jefe · 0 otra cosa.</summary>
        private static byte Clase237(Projectile pr)
        {
            if (!(pr.ModProjectile is ModProjectile mp)) return 0;
            if (mp is RunaOrbitanteDelSelloProyectil) return 5;
            if (mp is SombraDeLaPaginaJefeProyectil) return 6;
            if (mp is HazDeLaSentenciaFinalProyectil) return 7;
            if (mp is HazDeLaLibreria)
            {
                int modelo = (int)MathF.Floor(pr.ai[1]);
                if (modelo == _v237Largo) return 2;
                if (modelo == _v237Corto) return 3;
                if (modelo == _v237Estallido) return 4;
                if (modelo == _v237IraJefe) return 8;
            }
            return 0;
        }

        private static float Carga237(byte clase)
            => clase == 2 ? _v237CargaLarga : clase == 3 ? _v237CargaCorta : _v237CargaEstallido;

        private static float Laser237(byte clase)
            => clase == 2 ? _v237LaserLargo : clase == 3 ? _v237LaserCorto : _v237LaserEstallido;

        /// <summary>La curva suave de la casa (el mismo smoothstep del dios).</summary>
        private static float Suave237(float x) => x * x * (3f - 2f * x);

        /// <summary>Lo que duran cargando los ojos en una figura: la unión de
        /// las ventanas de sus barridos (desde que nace el haz — la carga menos
        /// los 20 de la carga vieja — hasta que el láser se apaga).</summary>
        private static int CargaEsperada237(byte fase)
        {
            int carga = (int)ConductaDelUniverso.CargaDelBarrido;
            int[] enciende = { EstaticaI237("EntraElBarridoLargo", fase), EstaticaI237("EntraElBarridoCorto", fase) };
            float[] laser = { _v237LaserLargo, _v237LaserCorto };
            int desde = int.MaxValue, hasta = int.MinValue;
            for (int k = 0; k < 2; k++)
            {
                if (enciende[k] < 0) continue;
                desde = Math.Min(desde, enciende[k] - (carga - 20));
                hasta = Math.Max(hasta, enciende[k] - (carga - 20) + carga + (int)laser[k]);
            }
            return hasta > desde ? hasta - desde : 0;
        }

        /// <summary>Las tandas de la lluvia de una figura: una cada LLUVIA_CADA
        /// ticks desde el tick 20 hasta el último de su vida.</summary>
        private static int TandasDeLluvia237(int duracion)
        {
            int cada = Const237("LLUVIA_CADA"), n = 0;
            for (int r = 20; r < duracion; r++) if (r % cada == 0) n++;
            return n;
        }

        private static Rectangle Caja237(Vector2 centro) => new Rectangle((int)centro.X - 10, (int)centro.Y - 21, 20, 42);

        private static bool EsDeLaFigura(byte fase) => fase == _dCubo || fase == _dDode || fase == _dIco;

        /// <summary>El aro falló en este tick: se apunta el PRIMERO.</summary>
        private static void MalDeAro237(Corrida237 c, byte fase, int reloj, float alfa)
        {
            if (c.AroBien) c.AroDetalle = "la primera vez en " + NombreDeFase237(fase) + " reloj " + reloj + ": presencia " + alfa.ToString("0.000");
            c.AroBien = false;
        }

        /// <summary>Un paseo por todos los proyectiles: quién nace, quién vive y
        /// quién muere; y lo que la fase en curso exige.</summary>
        private static void Pasear237(NPC jefe, Player p, bool activo, byte fase, int reloj)
        {
            Corrida237 c = _v237Corrida;
            bool muestrea = activo && c != null && _v237Etapa == 2;
            Vector2 ancla = muestrea ? Vec237(jefe.ModNPC, "_mDefAncla") : Vector2.Zero;
            int estallidos = 0, runas = 0, sombras = 0, iras = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                bool vivo = pr != null && pr.active;
                byte clase = vivo ? Clase237(pr) : (byte)0;
                bool cambia = vivo && _v237Visto[i] && _v237Clase[i] != clase;
                if (_v237Visto[i] && (!vivo || cambia))
                {
                    Fin237(c, _v237Clase[i], _v237Giro[i]);
                    _v237Visto[i] = false;
                }
                if (!vivo || clase == 0) continue;
                float t = pr.ai[0] - 1f;   // la IA ya corrió con el reloj t
                if (cambia || !_v237Visto[i])
                {
                    // la runa nace: hueco nuevo, o hueco reutilizado en el mismo tick (su reloj volvió atrás)
                    if (clase == 5 && muestrea && (cambia || !_v237Visto[i] || pr.ai[0] < _v237RelojRuna[i])) c.RunasNacidas++;
                    if (clase == 5) _v237RelojRuna[i] = pr.ai[0];
                    _v237Visto[i] = true;
                    _v237Nacio[i] = false;
                    _v237Clase[i] = clase;
                    _v237Rot[i] = pr.rotation;
                    _v237Giro[i] = 0.0;
                }
                // el nacimiento se mide cuando la IA del haz ya corrió
                if (!_v237Nacio[i] && (t >= 0f || clase == 8))
                {
                    _v237Nacio[i] = true;
                    Nace237(jefe, pr, clase, muestrea ? c : null, activo);
                }
                // EL GIRO del haz: solo mientras está encendido
                if (_v237Nacio[i] && clase >= 2 && clase <= 4 && t >= Carga237(clase) && t <= Carga237(clase) + Laser237(clase))
                    _v237Giro[i] += MathHelper.WrapAngle(pr.rotation - _v237Rot[i]);
                _v237Rot[i] = pr.rotation;
                if (clase == 4) estallidos++;
                else if (clase == 5) runas++;
                else if (clase == 6) sombras++;
                else if (clase == 7) iras++;
            }
            if (!muestrea) return;
            if (runas > c.RunasMax) c.RunasMax = runas;
            if (sombras > c.SombrasMax) c.SombrasMax = sombras;
            if (iras > 0) c.IraTicks++;

            // LO QUE LA FASE EXIGE DE LOS VIVOS
            if (fase == _dExp && reloj >= 0 && reloj < Const237("DEF_ESTALLA_EN") && estallidos != 4) c.EstallidoVivoBien = false;
            if (fase == _dExp && reloj >= Const237("DEF_ESTALLA_EN") && c.ApagadosEn < 0 && estallidos == 0) c.ApagadosEn = reloj;
            if (fase >= _dCam && estallidos != 0) c.ApagadosEn = -2;

            // LA FASE EN CURSO
            object m = jefe.ModNPC;
            bool cambioDeFase = fase != c.FaseAnterior;
            if (cambioDeFase)
            {
                if (c.FaseAnterior != 255 && _v237Fases != null
                    && Array.IndexOf(_v237Fases, fase) != Array.IndexOf(_v237Fases, c.FaseAnterior) + 1) c.OrdenBien = false;
                if (c.FaseAnterior == 255 ? reloj != 0 : reloj != -1) c.RelojBien = false;
                c.EsperaCero = c.FaseAnterior != 255;
                if (c.FaseAnterior != 255) c.TicksDeFase[c.FaseAnterior]++;
                else c.TicksDeFase[fase]++;
                c.FaseAnterior = fase;
                Registrar("[v6.237] DEFINITIVO237 · fase " + fase + " (" + NombreDeFase237(fase) + ") en el tick " + _tick + " · reloj " + reloj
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
                if (jefe.dontTakeDamage || jefe.damage != _v237Daño0)
                {
                    if (c.HierroBien) c.HierroDetalle = "la primera vez en " + NombreDeFase237(fase) + " reloj " + reloj + ": hierro " + jefe.dontTakeDamage + " · daño " + jefe.damage;
                    c.HierroBien = false;
                }
            }
            else if (!jefe.dontTakeDamage || jefe.damage != 0)
            {
                if (c.HierroBien) c.HierroDetalle = "la primera vez en " + NombreDeFase237(fase) + " reloj " + reloj + ": hierro " + jefe.dontTakeDamage + " · daño " + jefe.damage;
                c.HierroBien = false;
            }

            // EL DIOS: clavado en el ancla (la cámara y el jefe en el mismo punto) y cubierto por la bruma
            if (fase >= _dGrito && fase <= _dExp && Vector2.Distance(jefe.Center, ancla) > 1.5f) c.ClavadoBien = false;
            if (Bool237(m, "DefinitivoMiradaAbajo") != (fase == _dOjos)) c.MiradaBien = false;
            float cubre = Flot237(m, "DefinitivoCubreAlDios");
            float cubreEsperado = fase == _dOjos ? Suave237(MathHelper.Clamp((reloj - 30) / 30f, 0f, 1f))
                : (EsDeLaFigura(fase) || fase == _dExp) ? 1f
                : fase == _dCam ? 1f - Suave237(MathHelper.Clamp((reloj - 20) / 20f, 0f, 1f)) : 0f;
            if (Math.Abs(cubre - cubreEsperado) > 0.02f) c.CubreBien = false;
            float orbita = Flot237(m, "OrbitaDeLosOjos");
            float orbitaEsperada = fase == _dOjos ? MathHelper.Lerp(92f, 180f, Suave237(MathHelper.Clamp((reloj - 60) / 50f, 0f, 1f)))
                : EsDeLaFigura(fase) || fase == _dExp ? 180f
                : fase == _dCam ? MathHelper.Lerp(180f, 92f, Suave237(MathHelper.Clamp(reloj / 30f, 0f, 1f))) : 92f;
            if (Math.Abs(orbita - orbitaEsperada) > 0.5f) c.OrbitaBien = false;

            // LOS OJOS CARGAN
            if (reloj >= 0 && Bool237(m, "DefinitivoOjosCargan")) c.OjosCargan[fase]++;

            // LA CÁMARA: sujeta al dios mientras arranca y mientras nace el aro
            bool sujetaEsperada = fase == _dAtr || (fase == _dGrito && reloj < _gritoSuelta);
            if (Bool237(m, "DefinitivoSujetaLaCamara") != sujetaEsperada) c.CamaraBien = false;

            // EL ARO
            float alfa = Flot237(m, "AlfaDelAro");
            if (fase == _dGrito)
            {
                if (c.AroNaceEn < 0 && alfa > 0.01f) c.AroNaceEn = reloj;
                if (reloj >= 115 && alfa < 0.999f) MalDeAro237(c, fase, reloj, alfa);
                if (reloj >= 140) c.AroEntero = alfa > 0.999f;
            }
            else if (EsDeLaFigura(fase) || fase == _dOjos || (fase == _dExp && reloj < Const237("DEF_ESTALLA_EN")))
            {
                // los ojos (también en su tick de arranque, reloj −1) y las figuras: el aro vive entero, sin parpadear
                if (alfa != 1f) MalDeAro237(c, fase, reloj, alfa);
            }
            else if (fase == _dExp)
            {
                if (reloj >= Const237("DEF_ESTALLA_EN") + Const237("ARO_SE_APAGA_EN") && alfa > 0.001f) MalDeAro237(c, fase, reloj, alfa);
            }
            else if (alfa > 0.001f) MalDeAro237(c, fase, reloj, alfa);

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

            bool aprisiona = Bool237(m, "DefinitivoAprisiona");
            bool ventanaGrito = fase == _dGrito && reloj < _gritoSuelta;
            bool ventanaGrimorio = fase == _dGrim && reloj >= _grimEnreda && reloj < _grimSuelta;
            if (aprisiona != (ventanaGrito || ventanaGrimorio)) c.AprisionaBien = false;
            if (ventanaGrimorio)
            {
                c.AprisionaTicks++;
                if (sombras >= 1) c.AprisionaConSombras++;
                float d = Vector2.Distance(jefe.Center, p.Center + new Vector2(0f, -110f));
                if (d > c.DistanciaAlJugadorMax) c.DistanciaAlJugadorMax = d;
                if (d > 240f) c.CercaBien = false;
            }

            // LA ATRACCIÓN de las sombras de la página (el muñeco va suelto del óvalo)
            if (fase == _dAtr)
            {
                if (sombras > c.AtraccionSombrasMax) c.AtraccionSombrasMax = sombras;
                bool atrae = Bool237(m, "DefinitivoAtrae");
                if (atrae != (reloj >= _enreda)) c.AtraccionBien = false;
                if (reloj >= _enreda)
                {
                    c.AtraccionTicks++;
                    if (sombras >= 1) c.AtraccionConSombras++;
                    float dMeta = Vector2.Distance(p.Center, Vec237(m, "MetaDeLaAtraccion"));
                    c.DistanciaALaMeta = dMeta;
                    if (dMeta > c.AtraccionDistanciaMax) c.AtraccionDistanciaMax = dMeta;
                    if (reloj >= _atrDuracion - 60 && dMeta > 80f) c.AtraccionBien = false;   // el último segundo del arrastre
                }
            }

            // EL CENTRO DEL ARO (una vez, con el aro entero)
            if (fase == _dCubo && reloj == 5 && !c.AroCentrado)
            {
                Aro237(jefe, out Vector2 centro, out float radio, out float presencia);
                c.AroCentrado = Vector2.Distance(centro, ancla) < 1f && radio == 2000f && presencia > 0.999f;
                Registrar("[v6.237] DEFINITIVO237 · EL ARO: centro " + centro + " · ancla " + ancla + " · radio " + radio + " · presencia " + presencia);
            }

            // LA LEY CIRCULAR, llamada a mano
            if (fase == _dCubo && reloj == 5 && !c.LeyProbada) ProbarLaLey237(jefe, p);
            if ((fase == _dAtr || fase == _dGrim) && reloj == 5) ProbarLaLeyApagada237(jefe, p, fase);

            // LOS RAYOS HIEREN DONDE CONVERGEN
            if (fase == _dOjos && (reloj == 44 || reloj == 59 || reloj == 74 || reloj == 89) && !c.RayosProbados && !p.immune)
            {
                c.RayosProbados = true;
                p.statLife = p.statLifeMax2;
                c.VidaAntesDeLosRayos = p.statLife;
                _v237DondeEstaba = p.Center;
                p.Center = ancla + new Vector2(0f, 210f);
                p.velocity = Vector2.Zero;
                _v237RayosPendiente = true;
            }

            // EL ALCANCE DE LA IRA CON SHADER DE UNIVERSO (la vuelta larga, encendida)
            if (fase == _dCubo && reloj == 120 && !c.AlcanceProbado)
            {
                c.AlcanceProbado = true;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile pr = Main.projectile[i];
                    if (pr == null || !pr.active || Clase237(pr) != 2) continue;
                    HazDeLaLibreria haz = pr.ModProjectile as HazDeLaLibreria;
                    if (haz == null) continue;
                    Vector2 dir = pr.rotation.ToRotationVector2();
                    bool cerca = haz.Colliding(pr.Hitbox, Caja237(ancla + dir * 1900f)) == true;
                    bool lejos = haz.Colliding(pr.Hitbox, Caja237(ancla + dir * 2500f)) == true;
                    bool fuera = haz.Colliding(pr.Hitbox, Caja237(ancla + dir * 5000f)) == true;
                    c.AlcanceBien = cerca && lejos && !fuera;
                    Registrar("[v6.237] DEFINITIVO237 · EL ALCANCE DE LA IRA: a 1900 px " + cerca + " · a 2500 px " + lejos + " · a 5000 px " + fuera
                        + " (boca " + pr.Center + " · ancla " + ancla + ")");
                }
            }

            // LA VIDA DEL JUGADOR
            if (p.statLife < c.VidaMinima)
            {
                c.VidaMinima = p.statLife;
                if (p.statLife <= 0 && c.VidaCeroEn.Length == 0) c.VidaCeroEn = NombreDeFase237(fase) + " reloj " + reloj;
            }
            if (p.statLife == 1) c.VioUnoDeVida = true;
            // tras la prueba de los rayos el muñeco vuelve entero e invulnerable: lo que sigue no mide golpes sobre él
            if (c.MuñecoBlindado) { p.immune = true; p.immuneTime = Math.Max(p.immuneTime, 30); }
        }

        private static void NaceUnDefinitivo237(NPC jefe, object m)
        {
            _v237Daño0 = Num237(m, "_mDefDanio");
            _v237Numero++;
            _v237Corrida = new Corrida237();
            _v237NacioSolo = _tick - _v237EsperaDesde;
            Registrar("[v6.237] DEFINITIVO237 · nace el definitivo " + _v237Numero + " en el tick " + _tick + " ("
                + _v237NacioSolo + " t después de bajar la vida al 33 %) · daño guardado " + _v237Daño0);
        }

        private static void Nace237(NPC jefe, Projectile pr, byte clase, Corrida237 c, bool durante)
        {
            if (clase == 8)
            {
                if (durante) _v237IrasSuetas++;
                return;
            }
            if (c == null) return;
            Vector2 ancla = Vec237(jefe.ModNPC, "_mDefAncla");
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
                    if (pr.ModProjectile.CanHitPlayer(Main.player[0])) c.IraNoHiere = false;
                    break;
            }
        }

        private static void Fin237(Corrida237 c, byte clase, double giro)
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
        private static void ProbarLaLey237(NPC jefe, Player p)
        {
            Corrida237 c = _v237Corrida;
            if (c == null) return;
            c.LeyProbada = true;
            Vector2 ancla = Vec237(jefe.ModNPC, "_mDefAncla");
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
                && p.velocity.X == 8f && AlguienFuera237();
            int llamadas = 1;
            while (llamadas < 80 && Vector2.Distance(p.Center, ancla) > radio) { ley.PreUpdateMovement(); llamadas++; }
            c.DentroEn = llamadas;
            while (llamadas < 80 && Vector2.Distance(p.Center, ancla) > clavo + 0.01f) { ley.PreUpdateMovement(); llamadas++; }
            c.ClavadoEn = llamadas;
            // la ley clava el centro en el respiro y, si el jugador iba hacia fuera, lo separa un empujón más
            float empujon = Convert.ToSingle(typeof(JugadorPresoDelDefinitivo).GetField("EmpujonDelAro", Banderas237)?.GetValue(null));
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

            Registrar("[v6.237] DEFINITIVO237 · LA LEY DEL ARO: el tirón deja a " + (radio + fuera - 64f) + " px · entra arrastrado en " + c.DentroEn
                + " llamadas (la regla dice " + c.TironEsperado + ") · clavado a 72 px por dentro en " + c.ClavadoEn + " · vida " + vida + " → " + p.statLife);
            p.Center = donde;
            p.velocity = velocidad;
        }

        /// <summary>Con el aro apagado (antes del grito y en el grimorio) la
        /// ley no toca al jugador aunque esté lejos del ancla.</summary>
        private static void ProbarLaLeyApagada237(NPC jefe, Player p, byte fase)
        {
            Corrida237 c = _v237Corrida;
            if (c == null) return;
            Vector2 ancla = Vec237(jefe.ModNPC, "_mDefAncla");
            Vector2 donde = p.Center, velocidad = p.velocity;
            Vector2 lejos = ancla + new Vector2(2700f, 0f);
            p.Center = lejos;
            p.velocity = new Vector2(16f, 0f);
            p.GetModPlayer<JugadorPresoDelDefinitivo>().PreUpdateMovement();
            bool quieta = Vector2.Distance(p.Center, lejos) < 0.01f && p.velocity.X == 16f;
            c.FueraDeVentanaBien &= quieta;
            Registrar("[v6.237] DEFINITIVO237 · LA LEY APAGADA (" + NombreDeFase237(fase) + "): el muñeco a 2700 px queda en " + p.Center + " · " + (quieta ? "BIEN" : "MAL"));
            p.Center = donde;
            p.velocity = velocidad;
        }

        private static void CurarAlMuñeco237(Player p)
        {
            if (p.statLifeMax2 < 1000000) { p.statLifeMax = 1000000; p.statLifeMax2 = 1000000; }
            if (p.statLife < 1000000) p.statLife = 1000000;
        }

        private static string NombreDeFase237(byte fase)
        {
            string[] nombres = { "GRITO", "?", "OJOS", "CUBO", "DODECAEDRO", "ICOSAEDRO", "EXPLOSIÓN", "CÁMARA", "GRIMORIO", "ATURDIDO", "ATRACCIÓN" };
            return fase < 11 ? nombres[fase] : "?";
        }

        /// <summary>El cierre de un definitivo: todas sus comprobaciones.</summary>
        private static void TerminaLaCorrida237(NPC jefe, Player p)
        {
            Corrida237 c = _v237Corrida;
            if (c == null)
            {
                C237("el definitivo acabó con su corrida", false, "sin corrida en el tick " + _tick);
                return;
            }
            for (int i = 0; i < Main.maxProjectiles; i++)
                if (_v237Visto[i])
                {
                    Fin237(c, _v237Clase[i], _v237Giro[i]);
                    _v237Visto[i] = false;
                }

            string n = " (definitivo " + _v237Numero + ")";
            C237("las diez fases, en orden (la atracción abre, el grito crea el aro y el aturdido cierra)" + n,
                c.OrdenBien && c.FaseAnterior == _dAtur, "última fase vista " + c.FaseAnterior);
            bool duraciones = true;
            string vistas = "";
            for (byte f = 0; f < 10 && _v237Fases != null; f++)
            {
                byte numero = _v237Fases[f];
                // la última fase pierde a la vista su último tick: en ese mismo tick el definitivo se cierra
                int esperado = EstaticaI237("DuracionDeLaFaseDelDefinitivo", numero) - (numero == _dAtur ? 1 : 0);
                duraciones &= c.TicksDeFase[numero] == esperado;
                vistas += (f > 0 ? "·" : "") + c.TicksDeFase[numero];
            }
            C237("cada fase dura exactamente su constante" + n, duraciones, vistas);
            C237("cada fase empieza con el reloj en 0" + n, c.RelojBien, "");
            C237("las sombras de la página atraen al jugador hasta justo debajo del dios antes del cinematográfico" + n,
                c.AtraccionBien && c.AtraccionTicks == 89 && c.AtraccionConSombras == 89 && c.DistanciaALaMeta <= 80f,
                "ticks de arrastre " + c.AtraccionTicks + " · con sombras " + c.AtraccionConSombras + " · sombras máximas " + c.AtraccionSombrasMax
                + " · quedó a " + c.DistanciaALaMeta.ToString("0") + " px del punto bajo el dios");
            C237("«la camara solo debe centrarse al momento de iniciar la cinematica»: sujeta al dios desde el arranque hasta que el grito crea el aro, y del jugador después" + n,
                c.CamaraBien, "");
            C237("«el jugador estara aprisionado por las sombras de la pagina del jefe» durante los 120 ticks de la creación del aro" + n,
                c.GritoAprisionaTicks == 120 && c.GritoAprisionaConSombras == 120 && c.AprisionaBien,
                "ticks " + c.GritoAprisionaTicks + " · con sombras " + c.GritoAprisionaConSombras);
            C237("las ondas del grito hacen 11 de daño y hieren UNA sola vez cada una" + n,
                c.OndaVidaTras0 == c.OndaVida0 - 11, "vida " + c.OndaVida0 + " → " + c.OndaVidaTras0 + " tras la primera onda");
            C237("«si el jugador llega a tener menos de 12 de vida las ondas no le haran daño solo haran 0» (el muñeco no regenera durante la medición)" + n, c.OndaVida11 == 11,
                "con 11 de vida, tras la segunda onda: " + c.OndaVida11);
            C237("las ondas nunca matan: con 12 de vida dejan al jugador en 1" + n,
                c.OndaVida12 == 1 && c.OndaVidaFinal == 1 && !c.MurioElJugador, "con 12 de vida, tras la tercera onda: " + c.OndaVida12 + " · al final del grito " + c.OndaVidaFinal);
            C237("el aro nace con la ola de bruma (entre los ticks 85 y 90 del grito) y está entero a los 115" + n,
                c.AroNaceEn >= 85 && c.AroNaceEn <= 90 && c.AroEntero, "nacido en el tick " + c.AroNaceEn);
            C237("el aro vive entero hasta el estallido, se apaga fundido y ya no existe con la cámara del jugador" + n, c.AroBien, c.AroDetalle);
            C237("«la camara y el jefe no estan bien centrados»: el aro, la cámara y el dios comparten el mismo centro" + n,
                c.AroCentrado && c.ClavadoBien, "");
            C237("el tirón: quien quedó 596 px fuera del aro entra arrastrado (64 px en la primera llamada, el techo) y entrega su velocidad de fuga" + n,
                c.LeyProbada && c.TironBien, "");
            C237("quien quedó fuera entra arrastrado y queda clavado a 72 px por dentro del aro (sin teleportarse), en tantas llamadas como dice la regla" + n,
                c.LeyProbada && c.LeyClavadoBien && c.DentroEn == c.TironEsperado && c.ClavadoEn == c.TironEsperado + 1,
                "dentro en " + c.DentroEn + " llamadas (la regla dice " + c.TironEsperado + ") · clavado en " + c.ClavadoEn);
            C237("pegado al aro el jugador no avanza: la velocidad hacia fuera muere ahí y el aro no hiere" + n, c.EmpujeBien && c.ElAroNoHiere, "");
            C237("la ley tira hacia el centro del aro (también en diagonal)" + n, c.DiagonalBien, "");
            C237("el aro tiene alcance: a 2601 px del ancla la ley no toca al jugador y a 2599 lo arrastra" + n, c.LeyAlcanceBien, "");
            C237("antes del grito y en el grimorio (con el aro apagado) la ley no toca al jugador" + n, c.FueraDeVentanaBien, "");
            string cargasVistas = c.OjosCargan[_dOjos] + "·" + c.OjosCargan[_dCubo] + "·" + c.OjosCargan[_dDode] + "·" + c.OjosCargan[_dIco] + "·" + c.OjosCargan[_dExp];
            int eOjos = Const237("DEF_RAYOS_MUEREN") - Const237("DEF_RAYOS_NACEN"), eExp = Const237("DEF_ESTALLA_EN");
            int eCubo = CargaEsperada237(_dCubo), eDode = CargaEsperada237(_dDode), eIco = CargaEsperada237(_dIco);
            C237("los ojos cargan el ataque de cada figura (ojos " + eOjos + " · cubo " + eCubo + " · dodecaedro " + eDode + " · icosaedro " + eIco + " · explosión "
                + eExp + " ticks: la unión de las ventanas de sus barridos) y en las demás fases no" + n,
                c.OjosCargan[_dOjos] == eOjos && c.OjosCargan[_dCubo] == eCubo && c.OjosCargan[_dDode] == eDode && c.OjosCargan[_dIco] == eIco
                && c.OjosCargan[_dExp] == eExp && c.OjosCargan[_dAtr] == 0 && c.OjosCargan[_dGrito] == 0 && c.OjosCargan[_dCam] == 0
                && c.OjosCargan[_dGrim] == 0 && c.OjosCargan[_dAtur] == 0, cargasVistas);
            C237("«el jefe se oculta dentro de la geometria … la bruma lo oculta»: el dios se funde y solo queda la geometría rodeada por sus ojos" + n,
                c.CubreBien && c.OrbitaBien && c.MiradaBien && c.RayosProbados && c.RayosHieren,
                c.RayosProbados ? "rayos: el muñeco puesto donde convergen pasa de " + c.VidaAntesDeLosRayos + " a " + c.VidaTrasLosRayos : "los rayos no se pudieron probar");
            int tandas = TandasDeLluvia237(EstaticaI237("DuracionDeLaFaseDelDefinitivo", _dCubo)) + TandasDeLluvia237(EstaticaI237("DuracionDeLaFaseDelDefinitivo", _dDode))
                + TandasDeLluvia237(EstaticaI237("DuracionDeLaFaseDelDefinitivo", _dIco));
            int runasEsperadas = tandas * Const237("LLUVIA_RUNAS");
            C237("la lluvia horaria de runas: una tanda cada 6 ticks de cada figura, tres runas por tanda" + n,
                c.RunasNacidas == runasEsperadas && c.RunasMax >= 50, "nacidas " + c.RunasNacidas + " (esperadas " + runasEsperadas + ") · máximo a la vez " + c.RunasMax);
            C237("los barridos: dos vueltas largas horarias y dos cortas al revés" + n,
                c.Largos == 2 && c.Cortos == 2 && c.GirosBien, "largas " + c.Largos + " · cortas " + c.Cortos);
            C237("«deben nacer en el mismo lugar»: cada haz nace en el centro exacto de la geometría, con el perfil de la Ira fundida con el universo" + n,
                c.BocaBien && c.PerfilBien, "");
            C237("«el ataque de ira debe ir mas alla de eso»: la Ira hiere a 1900 y a 2500 px del ancla (fuera del aro) y ya no a 5000" + n,
                c.AlcanceProbado && c.LeyAlcanceBien, "");
            C237("la explosión: cuatro haces que giran dos a cada sentido, vivos hasta el estallido y apagados después" + n,
                c.EstallidoNacidos == 4 && c.EstallidoPositivos == 2 && c.EstallidoNegativos == 2 && c.EstallidoVivoBien
                && c.ApagadosEn >= 90 && c.ApagadosEn <= 120,
                "nacidos " + c.EstallidoNacidos + " · giros +" + c.EstallidoPositivos + "/−" + c.EstallidoNegativos + " · apagados en el reloj " + c.ApagadosEn);
            C237("ninguna Ira suelta y ningún ojo colossal nacen durante el definitivo (la única Ira clásica es la final, que no hiere)" + n,
                _v237IrasSuetas == 0 && _v237OjosColosales == 0,
                "iras sueltas " + _v237IrasSuetas + " · ojos colosales " + _v237OjosColosales);
            C237("la Ira final existe y no puede herir" + n, c.IraTicks >= 100 && c.IraNoHiere, "ticks viva " + c.IraTicks);
            C237("el jugador queda en 1 de vida y no muere" + n, c.VioUnoDeVida && !c.MurioElJugador && c.VidaMinima == 1,
                "vida mínima " + c.VidaMinima + (c.VidaCeroEn.Length > 0 ? " · llegó a 0 en " + c.VidaCeroEn : ""));
            C237("el dios es de hierro y no hiere con el contacto durante el definitivo, cede al aturdirse y devuelve su daño de contacto" + n,
                c.HierroBien && !jefe.dontTakeDamage && jefe.damage == _v237Daño0,
                "al acabar: hierro " + jefe.dontTakeDamage + " · daño " + jefe.damage + "/" + _v237Daño0 + (c.HierroDetalle.Length > 0 ? " · " + c.HierroDetalle : ""));
            C237("el grimorio persigue al jugador y lo aprisiona con las sombras de la página" + n,
                c.AprisionaTicks == 110 && c.AprisionaConSombras == 110 && c.CercaBien,
                "ticks de aprisionamiento " + c.AprisionaTicks + " · con sombras " + c.AprisionaConSombras + " · sombras máximas " + c.SombrasMax
                + " · distancia máxima al jugador " + c.DistanciaAlJugadorMax.ToString("0") + " px");

            _v237FinReloj = Num237(jefe.ModNPC, "_mDefFinReloj");
            C237("el cruce del 33 % arranca el cinematográfico por sí solo (el banco no lo fuerza)", _v237NacioSolo > 0,
                "nació " + _v237NacioSolo + " t después de bajar la vida");
            _v237Estados.Clear();
            _v237EsperaDesde = _tick;
            _v237Etapa = 3;
            Registrar("[v6.237] DEFINITIVO237 · el definitivo acabó con el reloj del dios en " + _v237FinReloj
                + ": el banco espera pasado el enfriamiento de 1500 t para comprobar que no nace un segundo");
        }

        private static void Cerrar237()
        {
            if (_v237Cerrado) return;
            _v237Cerrado = true;
            _muñecoSuelto = false;
            Registrar("v6.237 · DEFINITIVO237 · RESUMEN: " + (_v237Bien + _v237Mal) + " comprobaciones · BIEN "
                + _v237Bien + " · MAL " + _v237Mal + " · resultado: " + (_v237Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v237Mal == 0 ? 0 : 7);
        }
    }
}
