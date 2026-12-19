// V6234.cs — v6.234/v6.235 — EL BANCO DEL ATAQUE DEFINITIVO DE AETHON SELLADO.
//
// LA LETRA (v6.234): «el ataque de Aethon sellado ira de un ser exterior debe
// ser un ataque definitivo así que debes tratarlo como tal y no debe ser
// lanzado tan seguido, además que también tenga las geometrías como ataque
// definitivo, en este caso tendría una animación … luego el Aethon sellado
// queda aturdido 2 segundos y luego la coreografía normal de Aethon continua».
// LA LETRA (v6.235): «toda la animación y coreografía del nuevo ataque
// cinematográfico debe ser con el jefe Aethon sellado en fase 3» y «justo
// antes de iniciar el ataque cinematográfico el jefe debe usar sus sombras de
// la página para atraer al jugador justo debajo de él»; además «la estela
// debe ser lanzada con una animación igual al ataque ira de un ser exterior».
// LA LETRA (v6.236): «investiga sus técnicas y códigos y úsalo para mejorar
// nuestro ataque cinematográfico de aethon sellado, la versión actual deja
// mucho que desear y los muros no se ven bien»; «el ataque de barrido … se ve
// plano, que tenga las texturas del ataque ira de un ser exterior, pero con el
// fondo de universo como está ahora»; y «debes eliminar casi todas las
// sombras de la página que están en el fondo del mundo interior en el mapa,
// solo deja un máximo de 11».
//
// Un modo, de servidor (este sandbox no tiene gráficos: no hay fotogramas):
//   definitivo234 — con jefe, por el camino normal de Preparar():
//   · EL 66 % YA NO NACE NADA: el banco baja la vida al 66 % y comprueba que
//     el definitivo NO arranca (la carta de la v6.235: solo en fase 3);
//   · EL 33 %: el banco baja la vida al 33 % y el definitivo nace solo (no se
//     fuerza por reflejo: se mide la puerta verdadera del motor);
//   · LA ATRACCIÓN: las sombras de la página abrazan al muñeco (el arnés lo
//     SUELTA del óvalo para dejarse arrastrar) y lo dejan justo debajo del
//     dios, donde convergen los rayos de los ojos;
//   · LAS ONCE FASES en orden, cada una con el reloj en 0 al entrar y durando
//     EXACTAMENTE su constante (150·90·60·150·370·190·295·150·45·210·120);
//   · LA ESTELA (el barrido del universo) se lanza con la CARGA de la Ira:
//     nace 40 t antes, cargando (60 t), y enciende donde encendía siempre;
//   · EL CERCO, LOS OJOS, LA LLUVIA HORARIA, LOS BARRIDOS, EL ESTALLIDO, EL
//     GRIMORIO, EL HIERRO y LA IRA FINAL como en la v6.234;
//   · «NO DEBE SER LANZADO TAN SEGUIDO»: como máximo UNO por pelea — pasado
//     el enfriamiento no nace un segundo — y luego la coreografía sigue;
//   · LAS IRAS SUELTAS no nacen durante el definitivo (ni siervos del ojo
//     ni haces sueltos de la Ira del jefe).
//
// Lo que es de píxeles (el ensamblaje de las caras del cubo, el fondo del
// universo con paralaje, la onda expansiva, la cámara, el temblor y la
// campanilla de la carga) no se puede medir en un servidor sin ventana: el
// temblor y la campanilla quedan para la vista en el juego.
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
        private const BindingFlags Banderas234 = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;

        /// <summary>Lo que se junta durante UN definitivo (v6.235: solo hay uno).</summary>
        private sealed class Corrida234
        {
            public byte FaseAnterior = 255;
            public bool EsperaCero;                 // el tick del cambio vio el reloj en −1: el siguiente debe ver 0
            public readonly int[] TicksDeFase = new int[11];   // por NÚMERO de fase (la atracción es la 10)
            public bool OrdenBien = true, RelojBien = true;
            public int CercoNacidos, CercoMax;
            public bool CercoVivoBien = true, CercoFormaBien = true, EncierraBien = true;
            public int RunasNacidas, RunasMax;
            public double AvanceAngular; public int MuestrasDeAngulo;
            public int Largos, Cortos; public bool GirosBien = true, BocaBien = true;
            public int EstallidoNacidos, EstallidoPositivos, EstallidoNegativos, ApagadosEn = -1;
            public bool EstallidoVivoBien = true;
            public int IraTicks; public bool IraNoHiere = true;
            public int VidaMinima = int.MaxValue; public bool VioUnoDeVida, MurioElJugador;
            public bool HierroBien = true, OcultoBien = true, ClavadoBien = true, MiradaBien = true;
            public float DistanciaAlCentro = -1f; public bool CercaAlCentroBien = true;
            public float DistanciaAlJugadorMax; public bool CercaBien = true;
            public int AprisionaTicks, AprisionaConSombras, SombrasMax; public bool AprisionaBien = true;
            public bool RayosProbados, RayosHieren; public int VidaAntesDeLosRayos, VidaTrasLosRayos;
            public bool MuroProbado, MuroBien, LibreProbado, LibreBien;
            // v6.236 — LA SALA DEL UNIVERSO: el tirón, el alcance, el largo de los muros y la vena que arde
            public bool TironProbado, TironBien, AlcanceProbado, AlcanceBien, LargoProbado, LargoBien = true;
            public bool SalaMideBien = true, VenaArdio, VenaCalma, VenaProbada, MuroNoAlcanza = true;
            public int TironTicks;
            // v6.235 — LA ATRACCIÓN de las sombras de la página
            public int AtraccionTicks, AtraccionConSombras, AtraccionSombrasMax;
            public bool AtraccionBien = true;
            public float DistanciaALaMeta = -1f, AtraccionDistanciaMax;
        }

        private static int _v234Bien, _v234Mal;
        private static bool _v234Cerrado, _v234Estatico, _v234MuroPuesto, _v234RayosPendiente;
        private static Vector2 _v234DondeEstaba;   // el sitio del óvalo donde estaba el muñeco antes de una prueba
        private static int _v234Etapa;            // 0 la pelea · 1 el 66 % no nace nada · 2 muestrea · 3 pasado el enfriamiento no nace un segundo
        private static int _v234Numero;           // cuántos definitivos han nacido
        private static int _v234Daño0, _v234FinReloj, _v234EsperaDesde, _v234Tope, _v234NacioSolo;
        private static int _v234IrasDeSiervo, _v234IrasDeHaz;   // las nacidas DURANTE un definitivo
        private static Corrida234 _v234Corrida;
        private static byte[] _v234Fases;         // la tabla FasesDelDefinitivo, leída una vez
        private static readonly HashSet<int> _v234Estados = new HashSet<int>();
        private static readonly bool[] _v234VistoNpc = new bool[Main.maxNPCs];

        // los números de las conductas del universo en el catálogo de la casa
        private static int _v234Cerco = -1, _v234Largo = -1, _v234Corto = -1, _v234Estallido = -1, _v234IraJefe = -1;
        private static float _v234Carga1, _v234Laser1, _v234Carga2, _v234Laser2, _v234Carga3, _v234Laser3, _v234Carga4, _v234Laser4;

        // lo que ya se vio de cada proyectil (nace, vive, muere)
        private static readonly bool[] _v234Visto = new bool[Main.maxProjectiles];
        private static readonly bool[] _v234Nacio = new bool[Main.maxProjectiles];
        private static readonly byte[] _v234Clase = new byte[Main.maxProjectiles];
        private static readonly float[] _v234Rot = new float[Main.maxProjectiles];
        private static readonly float[] _v234Ang = new float[Main.maxProjectiles];
        private static readonly double[] _v234Giro = new double[Main.maxProjectiles];

        private static void C234(string que, bool bien, string detalle = "")
        {
            _v234Bien += bien ? 1 : 0;
            _v234Mal += bien ? 0 : 1;
            Registrar("[v6.234] DEFINITIVO234 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        // ── LA LECTURA POR REFLEXIÓN (todo lo del definitivo es internal) ──

        private static object Lee234(object o, string nombre)
        {
            Type t = typeof(AethonSellado);
            PropertyInfo p = t.GetProperty(nombre, Banderas234);
            if (p != null) return p.GetValue(o, null);
            FieldInfo f = t.GetField(nombre, Banderas234);
            return f != null ? f.GetValue(o) : null;
        }

        private static bool Bool234(object o, string nombre) => Lee234(o, nombre) is bool b && b;

        private static int Num234(object o, string nombre)
        {
            object v = Lee234(o, nombre);
            return v == null ? int.MinValue : Convert.ToInt32(v);
        }

        private static Vector2 Vec234(object o, string nombre) => Lee234(o, nombre) is Vector2 v ? v : Vector2.Zero;

        private static int Const234(string nombre)
        {
            object v = typeof(AethonSellado).GetField(nombre, Banderas234)?.GetValue(null);
            return v == null ? int.MinValue : Convert.ToInt32(v);
        }

        /// <summary>Una constante de coma flotante (internal) de cualquier tipo del mod.</summary>
        private static float ConstF234(Type tipo, string nombre)
        {
            object v = tipo.GetField(nombre, Banderas234)?.GetValue(null);
            return v is float valor ? valor : float.NaN;
        }

        /// <summary>v6.236 — Si algún jugador quedó fuera de la sala (lo leen
        /// los muros para encender su vena).</summary>
        private static bool AlguienFuera234()
            => typeof(JugadorPresoDelDefinitivo).GetProperty("AlguienFueraDelCerco", Banderas234)?.GetValue(null) is bool a && a;

        private static int Estatica234(string metodo, byte fase)
            => (int)typeof(AethonSellado).GetMethod(metodo, Banderas234).Invoke(null, new object[] { fase });

        // ── EL BANCO ──

        private static void PasoDefinitivo234()
        {
            if (_v234Cerrado) return;
            try
            {
                if (!_v234Estatico)
                {
                    _v234Estatico = true;
                    Estaticas234();
                    _v234Tope = _tick + 60 * 160;
                }
                NPC jefe = _idxJefe >= 0 && _idxJefe < Main.maxNPCs ? Main.npc[_idxJefe] : null;
                if (jefe == null || !jefe.active || !(jefe.ModNPC is AethonSellado))
                {
                    C234("el dios vive todo el banco", false, "el jefe desapareció en el tick " + _tick);
                    Cerrar234();
                    return;
                }
                if (_tick > _v234Tope)
                {
                    C234("el banco termina a tiempo (160 s)", false, "se quedó en la etapa " + _v234Etapa);
                    Cerrar234();
                    return;
                }
                Player p = Main.player[0];
                if (p.dead && _v234Corrida != null) _v234Corrida.MurioElJugador = true;

                // los rayos de los ojos: el muñeco quedó puesto donde convergen
                if (_v234RayosPendiente && _v234Corrida != null)
                {
                    _v234RayosPendiente = false;
                    _v234Corrida.VidaTrasLosRayos = p.statLife;
                    _v234Corrida.RayosHieren = p.statLife < _v234Corrida.VidaAntesDeLosRayos;
                    Registrar("[v6.234] DEFINITIVO234 · LOS RAYOS DE LOS OJOS: el muñeco puesto donde convergen pasa de "
                        + _v234Corrida.VidaAntesDeLosRayos + " a " + p.statLife + " de vida");
                    p.Center = _v234DondeEstaba;   // el muñeco vuelve a su sitio del óvalo
                    p.velocity = Vector2.Zero;
                }
                // el muro: el muñeco quedó fuera del cerco en el tick anterior
                if (_v234MuroPuesto) ExaminarElMuro234(jefe, p);
                object m = jefe.ModNPC;
                bool activo = Bool234(m, "DefinitivoActivo");
                byte fase = activo ? (byte)Num234(m, "DefinitivoFase") : (byte)255;
                int reloj = activo ? Num234(m, "DefinitivoReloj") : int.MinValue;
                // v6.235 — mientras las sombras ATRAEN al muñeco hasta debajo del
                // dios, el arnés lo SUELTA del óvalo: si lo sujetara, el arrastre
                // no se dejaría medir.
                _muñecoSuelto = activo && fase == 10 && reloj >= Const234("ATRACCION_ENREDA");
                Muñeco();

                if (activo && _v234Etapa == 2 && _v234Corrida == null)
                {
                    Registrar("[v6.234] DEFINITIVO234 · vida del muñeco al nacer el definitivo, antes de curarlo: " + p.statLife + "/" + p.statLifeMax2);
                    CurarAlMuñeco234(p);
                    NaceUnDefinitivo234(jefe, m);
                }
                // FUERA del definitivo el muñeco se cura cada tick: el banco mide el golpe, no la pelea
                if (!activo) CurarAlMuñeco234(p);
                Pasear234(jefe, p, activo, fase, reloj);

                // los siervos del ojo: solo cuentan los que nacen DURANTE un definitivo
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || i == _idxJefe || _v234VistoNpc[i]) continue;
                    _v234VistoNpc[i] = true;
                    if (activo && n.ModNPC is SirvienteDeOjoDelSello) _v234IrasDeSiervo++;
                }

                switch (_v234Etapa)
                {
                    case 0:
                        // LA PELEA: en cuanto el dios pelea, el banco baja su vida al 66 %
                        if ((int)jefe.ai[0] != 1) return;
                        _v234Daño0 = jefe.damage;
                        _jefeTocado = true;
                        jefe.life = (int)(jefe.lifeMax * 0.66f) - 1;
                        _v234EsperaDesde = _tick;
                        _v234Etapa = 1;
                        Registrar("[v6.234] DEFINITIVO234 · la pelea empezó (tick " + _tick + "): el banco baja la vida del dios al 66 % · daño de contacto " + _v234Daño0);
                        return;
                    case 1:
                        // v6.235 — EL 66 % YA NO NACE NADA: la carta pide todo el
                        // cinematográfico con el dios en FASE 3
                        if (activo)
                        {
                            C234("el cruce del 66 % ya no arranca el cinematográfico (todo el cinematográfico es con el dios en fase 3)", false, "nació uno");
                            Cerrar234();
                            return;
                        }
                        _v234Daño0 = jefe.damage;
                        if (_tick - _v234EsperaDesde > 900)
                        {
                            C234("el cruce del 66 % ya no arranca el cinematográfico (todo el cinematográfico es con el dios en fase 3)", true, "900 t sin nacer nada");
                            p.statLife = 1000000;   // el muñeco entero para el definitivo de verdad
                            jefe.life = (int)(jefe.lifeMax * 0.33f) - 1;
                            _jefeTocado = true;
                            _v234EsperaDesde = _tick;
                            _v234Etapa = 2;
                            Registrar("[v6.235] DEFINITIVO234 · 900 t sin nacer nada tras el 66 %: el banco baja la vida al 33 % (la fase 3)");
                        }
                        return;
                    case 2:
                        // EL 33 %: el definitivo nace solo (tras su rugido) y el banco muestrea
                        if (_v234Corrida != null && !activo) TerminaLaCorrida234(jefe, p);
                        else if (_v234Corrida == null && _tick - _v234EsperaDesde > 900)
                        {
                            C234("el cruce del 33 % arranca el cinematográfico por sí solo (el banco no lo fuerza)", false, "no nació en 900 t");
                            Cerrar234();
                        }
                        return;
                    case 3:
                        // v6.235 — PASADO EL ENFRIAMIENTO no nace un segundo (máximo
                        // UNO) y la coreografía normal sigue
                        if (activo)
                        {
                            C234("como máximo UNO por pelea: pasado el enfriamiento no nace un segundo", false, "nació un segundo");
                            Cerrar234();
                            return;
                        }
                        _v234Estados.Add(AethonSellado.EstadoDivino);
                        bool otro = false;
                        foreach (int e in _v234Estados) if (e != 21) otro = true;
                        if ((int)jefe.ai[1] - _v234FinReloj < 1500 + 600) return;   // el enfriamiento y su margen
                        if (!(otro && _tick - _v234EsperaDesde >= 120) && _tick - _v234EsperaDesde < 600) return;
                        bool sigue = otro && !_v234Estados.Contains(21);
                        C234("tras el definitivo la coreografía normal sigue (el estado divino deja de ser el definitivo)", sigue,
                            "estados vistos: " + string.Join(",", _v234Estados));
                        C234("como máximo UNO por pelea: pasado el enfriamiento no nace un segundo", Num234(m, "DefinitivoUsos") == 1 && !activo,
                            "usos=" + Num234(m, "DefinitivoUsos"));
                        Cerrar234();
                        return;
                }
            }
            catch (Exception ex)
            {
                C234("el banco corre sin caerse", false, ex.GetType().Name + ": " + ex.Message);
                Cerrar234();
            }
        }

        /// <summary>Lo que no cambia entre corridas: las constantes y el catálogo.</summary>
        private static void Estaticas234()
        {
            _v234Cerco = Efectos.Conducto.NumeroDe<ConductaCercoDelUniverso>();
            _v234Largo = Efectos.Conducto.NumeroDe<ConductaBarridoDelUniverso>();
            _v234Corto = Efectos.Conducto.NumeroDe<ConductaVueltaCortaDelUniverso>();
            _v234Estallido = Efectos.Conducto.NumeroDe<ConductaEstallidoDelUniverso>();
            _v234IraJefe = Efectos.Conducto.NumeroDe<ConductaIraDelJefe>();
            _v234Carga1 = Efectos.Conducto.Plantilla(_v234Cerco).Carga; _v234Laser1 = Efectos.Conducto.Plantilla(_v234Cerco).Laser;
            _v234Carga2 = Efectos.Conducto.Plantilla(_v234Largo).Carga; _v234Laser2 = Efectos.Conducto.Plantilla(_v234Largo).Laser;
            _v234Carga3 = Efectos.Conducto.Plantilla(_v234Corto).Carga; _v234Laser3 = Efectos.Conducto.Plantilla(_v234Corto).Laser;
            _v234Carga4 = Efectos.Conducto.Plantilla(_v234Estallido).Carga; _v234Laser4 = Efectos.Conducto.Plantilla(_v234Estallido).Laser;

            int suma = 0;
            // por NÚMERO de fase: la atracción nueva es la 10 (va PRIMERA en el orden)
            int[] esperadas = { 90, 60, 150, 370, 190, 295, 150, 45, 210, 120, 150 };
            bool duraciones = true;
            string vistas = "";
            for (byte f = 0; f < 11; f++)
            {
                int d = Estatica234("DuracionDeLaFaseDelDefinitivo", f);
                suma += d;
                duraciones &= d == esperadas[f];
                vistas += (f > 0 ? "·" : "") + d;
            }
            C234("el definitivo dura la suma de sus once fases", Const234("DURACION_DEL_DEFINITIVO") == 1830 && suma == 1830, suma + " t");
            C234("las once fases duran 90·60·150·370·190·295·150·45·210·120·150 (1830 t = 30,5 s)", duraciones, vistas);
            C234("la atracción de las sombras: 150 t con el abrazo en el 60", Const234("DURACION_ATRACCION") == 150 && Const234("ATRACCION_ENREDA") == 60,
                Const234("DURACION_ATRACCION") + " t · abrazo en " + Const234("ATRACCION_ENREDA"));
            C234("«no debe ser lanzado tan seguido»: 1500 t de enfriamiento", Const234("ENFRIAMIENTO_DEL_DEFINITIVO") == 1500,
                Const234("ENFRIAMIENTO_DEL_DEFINITIVO") + " t");
            C234("como máximo UNO por pelea (solo la de la fase 3)", Const234("MAXIMO_DE_DEFINITIVOS") == 1, Const234("MAXIMO_DE_DEFINITIVOS") + "");
            C234("el cerco vive hasta el estallido (60 + 150 + 855 + 90 = 1155 t)", Const234("DURACION_DEL_CERCO") == 1155,
                Const234("DURACION_DEL_CERCO") + " t");
            bool cuatro = _v234Cerco >= 0 && _v234Largo >= 0 && _v234Corto >= 0 && _v234Estallido >= 0;
            C234("las cuatro conductas del universo están en el catálogo de la casa", cuatro && Efectos.Conducto.Registradas == 11,
                "registradas=" + Efectos.Conducto.Registradas);
            bool laser = _v234Laser1 == 1155f && _v234Laser2 == 150f && _v234Laser3 == 45f && _v234Laser4 == 90f;
            C234("cada conducta con su láser: cerco 1155 · vuelta 150 · corta 45 · estallido 90", laser,
                _v234Laser1 + "·" + _v234Laser2 + "·" + _v234Laser3 + "·" + _v234Laser4);
            // v6.235 — LA ESTELA SE LANZA CON LA ANIMACIÓN DE LA IRA: la carga de
            // los barridos pasó de 20 a 60 t (el dios la compensa naciendo antes)
            C234("«la estela debe ser lanzada con una animación igual al ataque Ira de un Ser Exterior»: los barridos cargan 60 t antes de encender",
                _v234Carga2 == 60f && _v234Carga3 == 60f && ConductaDelUniverso.CargaDelBarrido == 60f,
                "carga de la vuelta " + _v234Carga2 + " · de la corta " + _v234Carga3);
            bool perfil = PerfilDeHaz.Universo().UniversoDeFondo && !PerfilDeHaz.Ira().UniversoDeFondo
                && !PerfilDeHaz.Alba().UniversoDeFondo && !PerfilDeHaz.Eclipse().UniversoDeFondo
                && !PerfilDeHaz.Marea().UniversoDeFondo;
            C234("solo los haces del universo (la estela, su estallido y los muros) llevan el fondo del universo",
                perfil && PerfilDeHaz.MuroDelUniverso().UniversoDeFondo, "");

            // v6.236 — «que tenga las texturas del ataque Ira de un Ser Exterior,
            // pero con el fondo de universo como está ahora»: la estela hereda
            // TODAS las capas de la Ira (bruma, dos resplandores, el cuerpo con
            // el shader, el alma, el núcleo, el perlin y los soles de carga) y
            // solo cambia su color de vértice del plasma.
            PerfilDeHaz universo = PerfilDeHaz.Universo(), iraDelPerfil = PerfilDeHaz.Ira();
            bool mismasCapas = universo.CuerpoConShader && iraDelPerfil.CuerpoConShader
                && universo.GrosorBruma == iraDelPerfil.GrosorBruma && universo.AlfaBruma == iraDelPerfil.AlfaBruma
                && universo.GrosorResplandor == iraDelPerfil.GrosorResplandor && universo.AlfaResplandor == iraDelPerfil.AlfaResplandor
                && universo.GrosorResplandor2 == iraDelPerfil.GrosorResplandor2 && universo.AlfaResplandor2 == iraDelPerfil.AlfaResplandor2
                && universo.GrosorAlma == iraDelPerfil.GrosorAlma && universo.AlfaAlma == iraDelPerfil.AlfaAlma
                && universo.GrosorNucleo == iraDelPerfil.GrosorNucleo && universo.AlfaNucleo == iraDelPerfil.AlfaNucleo
                && universo.GrosorPerlin == iraDelPerfil.GrosorPerlin && universo.AlfaPerlin == iraDelPerfil.AlfaPerlin
                && universo.GrosorPerlin > 0f && universo.SolesDeCarga == iraDelPerfil.SolesDeCarga && universo.SolesDeCarga
                && universo.Anillos == iraDelPerfil.Anillos && universo.Corona == iraDelPerfil.Corona;
            C234("la estela lleva las MISMAS capas que la Ira de un Ser Exterior (bruma, resplandores, cuerpo con el shader, alma, núcleo, perlin, soles, anillos y corona)",
                mismasCapas, "perlin " + universo.GrosorPerlin + " · núcleo " + universo.GrosorNucleo + " · bruma " + universo.GrosorBruma);
            C234("la estela guarda el fondo del universo y prende el plasma en ámbar (el shader HazConcentrado, sin tocar)",
                universo.UniversoDeFondo && universo.Plasma == new Color(255, 240, 60) && universo.Ancho > 0.1f,
                "plasma " + (universo.Plasma.HasValue ? universo.Plasma.Value.ToString() : "sin color"));

            // v6.236 — LOS MUROS: delgados, cerrados (sin puntas ni cola), con la
            // ventana del universo y las capas de luz, sin plasma ni perlin
            PerfilDeHaz muro = PerfilDeHaz.MuroDelUniverso();
            C234("el muro es delgado y cerrado: 42 px de semiancho, sin puntas, sin plasma ni perlin, con la ventana del universo y su corona",
                muro.SinPuntas && muro.Ancho == 0.011f && !muro.CuerpoConShader && muro.GrosorPerlin == 0f
                && muro.UniversoDeFondo && muro.Corona && muro.Anillos && !muro.SolesDeCarga && muro.RunasDelConducto == 0
                && muro.SacudidaSostenida == 0f && muro.GrosorBruma > 3f,
                "semiancho " + 3500 * muro.Ancho * 1.1f + " px · bruma ×" + muro.GrosorBruma);
            var muroNuevo = new ConductaCercoDelUniverso();
            bool sigue = typeof(ConductaDelUniverso).GetProperty("SigueAlDios", Banderas234)?.GetValue(muroNuevo, null) is bool s && s;
            C234("cada muro nace en su esquina y corre el lado entero (conducta sin seguir al dios, con la vena que arde)",
                !sigue && muroNuevo.Perfil.SinPuntas && ConductaCercoDelUniverso.SolapeDelMuro == 43f
                && ConductaCercoDelUniverso.AlfaDeLaVena == 0.70f && ConductaCercoDelUniverso.AlfaDeLaVenaArdiendo == 0.95f,
                "solape " + ConductaCercoDelUniverso.SolapeDelMuro + " px");
            object fraccion = typeof(AethonSellado).GetField("FRACCION_DE_LA_SALA", Banderas234)?.GetValue(null);
            C234("la sala ocupa el 84 % de la mitad de la pantalla (820×460 a 1000×560)",
                fraccion is float fraccionDePantalla && Math.Abs(fraccionDePantalla - 0.84f) < 0.0001f, fraccion + "");
            Type preso = typeof(JugadorPresoDelDefinitivo);
            C234("la ley de la sala: respiro 72 px · alcance 2600 px · tirón del 20 % entre 8 y 64 px por tick",
                ConstF234(preso, "RespiroDelCerco") == 72f && ConstF234(preso, "AlcanceDelCerco") == 2600f
                && ConstF234(preso, "TirónDelCerco") == 0.20f && ConstF234(preso, "SueloDelTirón") == 8f
                && ConstF234(preso, "TechoDelTirón") == 64f, "");

            // v6.236 — «solo deja un máximo de 11» sombras de la página en el
            // fondo del mundo interior (por reflexión: son privadas del cielo)
            Type cielo = typeof(global::AethonMod.Content.Effects.CieloInteriorEterno);
            object maximo = cielo.GetField("MAXIMO_DE_SOMBRAS", Banderas234)?.GetValue(null);
            MethodInfo despertar = cielo.GetMethod("SombrasDelDespertar", Banderas234);
            MethodInfo capa = cielo.GetMethod("CapaDeSombras", Banderas234);
            int vivas = despertar != null ? (int)despertar.Invoke(null, null) : -1;
            bool repartoBien = capa != null;
            string reparto = "";
            int anterior = 0;
            for (int total = 1; total <= 11 && capa != null; total++)
            {
                int lejos = (int)capa.Invoke(null, new object[] { "lejos", total });
                int medio = (int)capa.Invoke(null, new object[] { "medio", total });
                int cerca = (int)capa.Invoke(null, new object[] { "cerca", total });
                repartoBien &= lejos + medio + cerca == total && lejos <= 6 && medio <= 3 && cerca <= 2
                    && lejos + medio + cerca >= anterior;
                anterior = lejos + medio + cerca;
                reparto += (total > 1 ? " · " : "") + total + "→" + lejos + "," + medio + "," + cerca;
            }
            C234("«solo deja un máximo de 11» sombras de la página en el fondo del mundo interior",
                maximo is int m && m == 11 && vivas >= 1 && vivas <= 11, "máximo " + maximo + " · vivas con el mundo de ahora " + vivas);
            C234("el reparto de las sombras por capas (lejos,medio,cerca) suma la población y nunca pasa de 6·3·2", repartoBien, reparto);
            var ira = new HazDeLaSentenciaFinalProyectil();
            C234("la Ira final no puede herir (CanHitPlayer y Colliding cerrados)",
                !ira.CanHitPlayer(Main.player[0]) && ira.Colliding(new Rectangle(), new Rectangle()) == false, "");
            bool barridos = Estatica234("EntraElBarridoLargo", 3) == 70 && Estatica234("EntraElBarridoLargo", 4) == -1
                && Estatica234("EntraElBarridoLargo", 5) == 70 && Estatica234("EntraElBarridoCorto", 3) == 250
                && Estatica234("EntraElBarridoCorto", 4) == 70 && Estatica234("EntraElBarridoCorto", 5) == -1
                && Estatica234("EntraLaImplosion", 3) == 325 && Estatica234("EntraLaImplosion", 4) == 145
                && Estatica234("EntraLaImplosion", 5) == 250;
            C234("cada figura hace SU barrido (cubo: larga + corta · dodecaedro: solo la corta · icosaedro: la larga) y su implosión",
                barridos, "");
            var runa = new RunaOrbitanteDelSelloProyectil();
            C234("la lluvia es horaria: la runa orbitante gira en sentido horario y se aleja",
                runa.Vueltas > 0f && runa.Radio1 > runa.Radio0 && runa.Vida > 0,
                runa.Vueltas + " rad/t · radio " + runa.Radio0 + "→" + runa.Radio1 + " · vida " + runa.Vida + " t");
            C234("el jugador lleva la regla del preso del definitivo", Main.player[0].GetModPlayer<JugadorPresoDelDefinitivo>() != null, "");
            byte[] fases = typeof(AethonSellado).GetField("FasesDelDefinitivo", Banderas234)?.GetValue(null) as byte[];
            _v234Fases = fases;
            // el orden REAL lo manda la tabla: la atracción (10) va PRIMERA
            byte[] ordenBueno = { 10, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            bool enOrden = fases != null && fases.Length == 11;
            if (enOrden) for (byte f = 0; f < 11; f++) enOrden &= fases[f] == ordenBueno[f];
            C234("las once fases del definitivo, en orden (la atracción abre)", enOrden, fases == null ? "sin la tabla" : fases.Length + " fases");
        }

        /// <summary>La familia de un proyectil del mod: 1 cerco · 2 vuelta larga ·
        /// 3 vuelta corta · 4 estallido · 5 runa de la lluvia · 6 sombra de la
        /// página · 7 la Ira final · 8 una Ira suelta del jefe · 0 otra cosa.</summary>
        private static byte Clase234(Projectile pr)
        {
            if (!(pr.ModProjectile is ModProjectile mp)) return 0;
            if (mp is RunaOrbitanteDelSelloProyectil) return 5;
            if (mp is SombraDeLaPaginaJefeProyectil) return 6;
            if (mp is HazDeLaSentenciaFinalProyectil) return 7;
            if (mp is HazDeLaLibreria)
            {
                int modelo = (int)MathF.Floor(pr.ai[1]);
                if (modelo == _v234Cerco) return 1;
                if (modelo == _v234Largo) return 2;
                if (modelo == _v234Corto) return 3;
                if (modelo == _v234Estallido) return 4;
                if (modelo == _v234IraJefe) return 8;
            }
            return 0;
        }

        private static float Carga234(byte clase)
            => clase == 1 ? _v234Carga1 : clase == 2 ? _v234Carga2 : clase == 3 ? _v234Carga3 : _v234Carga4;

        private static float Laser234(byte clase)
            => clase == 1 ? _v234Laser1 : clase == 2 ? _v234Laser2 : clase == 3 ? _v234Laser3 : _v234Laser4;

        /// <summary>Los cuatro haces del cerco están vivos: desde que nacen (el
        /// primer tick del cerco) hasta que estalla el icosaedro.</summary>
        private static bool CercoVivo234(byte fase, int reloj)
            => (fase >= 1 && fase <= 5 && (fase > 1 || reloj >= 0)) || (fase == 6 && reloj >= 0 && reloj < 90);

        /// <summary>El ángulo de una runa vista desde el centro de la coreografía.</summary>
        private static float Angulo234(Projectile pr, Vector2 ancla) => (pr.Center - ancla).ToRotation();

        /// <summary>v6.236 — LA FORMA DEL CERCO al nacer: arriba, derecha,
        /// abajo e izquierda, cada muro con su rumbo y con la boca EN SU
        /// ESQUINA (el de arriba nace en la esquina superior izquierda y corre
        /// hacia la derecha, y así dando la vuelta), anclado al dios.</summary>
        private static bool FormaDelCerco234(Projectile pr, Vector2 ancla, Vector2 mitad, int whoAmI)
        {
            Vector2 c = pr.Center;
            float rot = pr.rotation;
            bool forma =
                (Math.Abs(MathHelper.WrapAngle(rot)) < 0.01f && Cerca234(c, ancla + new Vector2(-mitad.X, -mitad.Y)))
                || (Math.Abs(MathHelper.WrapAngle(rot - MathHelper.PiOver2)) < 0.01f && Cerca234(c, ancla + new Vector2(mitad.X, -mitad.Y)))
                || (Math.Abs(MathHelper.WrapAngle(rot - MathHelper.Pi)) < 0.01f && Cerca234(c, ancla + mitad))
                || (Math.Abs(MathHelper.WrapAngle(rot + MathHelper.PiOver2)) < 0.01f && Cerca234(c, ancla + new Vector2(-mitad.X, mitad.Y)));
            return forma && (int)pr.ai[2] == whoAmI;
        }

        /// <summary>Si un punto cae dentro de dos píxeles de otro.</summary>
        private static bool Cerca234(Vector2 a, Vector2 b) => Math.Abs(a.X - b.X) <= 2f && Math.Abs(a.Y - b.Y) <= 2f;

        /// <summary>La caja de un jugador (20 × 42) puesto con el centro en un punto.</summary>
        private static Rectangle Caja234(Vector2 centro)
            => new Rectangle((int)centro.X - 10, (int)centro.Y - 21, 20, 42);

        /// <summary>v6.236 — EL LARGO DE UN MURO: hiere en todo su lado (la
        /// boca, el centro del lado y la esquina opuesta) y NO más allá (300 px
        /// pasadas la esquina opuesta, 100 px detrás de la boca y el centro del
        /// lado empujado 200 px hacia fuera). La boca sigue clavada en su
        /// esquina.</summary>
        private static bool LargoDelMuro234(Projectile pr, Vector2 ancla, Vector2 mitad)
        {
            HazDeLaLibreria haz = pr.ModProjectile as HazDeLaLibreria;
            if (haz == null || haz.Conducta == null) return false;
            float rot = MathHelper.WrapAngle(pr.rotation);
            bool horizontal = MathF.Abs(MathF.Cos(rot)) > 0.5f;
            float semi = horizontal ? mitad.X : mitad.Y;
            Vector2 dir = rot.ToRotationVector2();
            Vector2 esquina = horizontal
                ? (MathF.Abs(rot) < 0.5f ? ancla + new Vector2(-mitad.X, -mitad.Y) : ancla + mitad)
                : (rot > 0f ? ancla + new Vector2(mitad.X, -mitad.Y) : ancla + new Vector2(-mitad.X, mitad.Y));
            if (!Cerca234(pr.Center, esquina)) return false;
            Vector2 afuera = new Vector2(dir.Y, -dir.X);   // el circuito es horario: fuera queda a la IZQUIERDA del rumbo
            bool hieren = haz.Colliding(pr.Hitbox, Caja234(pr.Center)) == true                 // la boca (la esquina)
                && haz.Colliding(pr.Hitbox, Caja234(pr.Center + dir * semi)) == true           // el centro del lado
                && haz.Colliding(pr.Hitbox, Caja234(pr.Center + dir * (semi * 2f))) == true;   // la esquina opuesta
            bool noHieren = haz.Colliding(pr.Hitbox, Caja234(pr.Center + dir * (semi * 2f + 300f))) != true   // pasada la esquina
                && haz.Colliding(pr.Hitbox, Caja234(pr.Center - dir * 100f)) != true                            // detrás de la boca
                && haz.Colliding(pr.Hitbox, Caja234(pr.Center + dir * semi + afuera * 200f)) != true;          // hacia fuera
            return hieren && noHieren;
        }

        /// <summary>v6.236 — La alfa de la vena de los muros vivos (o −1 si
        /// no hay cuatro).</summary>
        private static float VenaDeLosMuros234()
        {
            float alfa = -1f; int vivos = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                if (pr == null || !pr.active || Clase234(pr) != 1) continue;
                HazDeLaLibreria haz = pr.ModProjectile as HazDeLaLibreria;
                if (haz == null || haz.Conducta == null) continue;
                if (vivos == 0) alfa = haz.Conducta.Perfil.AlfaNucleo;
                else if (Math.Abs(alfa - haz.Conducta.Perfil.AlfaNucleo) > 0.001f) alfa = -2f;
                vivos++;
            }
            return vivos == 4 ? alfa : -1f;
        }

        /// <summary>Un paseo por todos los proyectiles: quién nace, quién vive y
        /// quién muere; y lo que la fase en curso exige de los vivos.</summary>
        private static void Pasear234(NPC jefe, Player p, bool activo, byte fase, int reloj)
        {
            Corrida234 c = _v234Corrida;
            bool muestrea = activo && c != null && _v234Etapa == 2;
            Vector2 ancla = muestrea ? Vec234(jefe.ModNPC, "_mDefAncla") : Vector2.Zero;
            int cercos = 0, estallidos = 0, runas = 0, sombras = 0, iras = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile pr = Main.projectile[i];
                bool vivo = pr != null && pr.active;
                byte clase = vivo ? Clase234(pr) : (byte)0;
                bool cambia = vivo && _v234Visto[i] && _v234Clase[i] != clase;
                if (_v234Visto[i] && (!vivo || cambia))
                {
                    Fin234(c, _v234Clase[i], _v234Giro[i]);
                    _v234Visto[i] = false;
                }
                if (!vivo || clase == 0) continue;
                float t = pr.ai[0] - 1f;   // la IA ya corrió con el reloj t
                if (cambia || !_v234Visto[i])
                {
                    _v234Visto[i] = true;
                    _v234Nacio[i] = false;
                    _v234Clase[i] = clase;
                    _v234Rot[i] = pr.rotation;
                    _v234Giro[i] = 0.0;
                    _v234Ang[i] = Angulo234(pr, ancla);
                }
                // el nacimiento se mide cuando la IA del haz ya corrió
                if (!_v234Nacio[i] && (t >= 0f || clase == 8))
                {
                    _v234Nacio[i] = true;
                    Nace234(jefe, pr, clase, muestrea ? c : null, activo);
                }
                // EL GIRO del haz: solo mientras está encendido (de su carga al fin de su láser)
                if (_v234Nacio[i] && clase >= 1 && clase <= 4 && t >= Carga234(clase) && t <= Carga234(clase) + Laser234(clase))
                    _v234Giro[i] += MathHelper.WrapAngle(pr.rotation - _v234Rot[i]);
                if (muestrea && clase == 5 && _v234Nacio[i])
                {
                    float nuevo = Angulo234(pr, ancla);   // el giro de la runa, tick a tick
                    c.AvanceAngular += MathHelper.WrapAngle(nuevo - _v234Ang[i]);
                    c.MuestrasDeAngulo++;
                    _v234Ang[i] = nuevo;
                }
                _v234Rot[i] = pr.rotation;
                if (clase == 1) cercos++;
                else if (clase == 4) estallidos++;
                else if (clase == 5) runas++;
                else if (clase == 6) sombras++;
                else if (clase == 7) iras++;
            }
            if (!muestrea) return;

            if (cercos > c.CercoMax) c.CercoMax = cercos;
            if (runas > c.RunasMax) c.RunasMax = runas;
            if (sombras > c.SombrasMax) c.SombrasMax = sombras;
            if (iras > 0) c.IraTicks++;

            // LO QUE LA FASE EXIGE DE LOS VIVOS
            if (CercoVivo234(fase, reloj) && cercos != 4) c.CercoVivoBien = false;
            if ((fase == 0 || fase == 10) && cercos != 0) c.CercoVivoBien = false;
            if (fase == 6 && reloj >= 0 && reloj < 90 && estallidos != 4) c.EstallidoVivoBien = false;
            if (fase == 6 && reloj >= 90 && c.ApagadosEn < 0 && estallidos == 0 && cercos == 0) c.ApagadosEn = reloj;
            if (fase >= 7 && (estallidos != 0 || cercos != 0)) c.ApagadosEn = -2;

            // LA FASE EN CURSO
            object m = jefe.ModNPC;
            bool cambioDeFase = fase != c.FaseAnterior;
            // el tick del cambio lleva el reloj en −1: es el ÚLTIMO de la fase que acaba
            byte faseEfectiva = reloj == -1 && c.FaseAnterior != 255 ? c.FaseAnterior : fase;
            if (cambioDeFase)
            {
                // v6.235 — el orden real lo manda la TABLA (la atracción, la 10, va
                // primera: 10 → 0 → 1 → … → 9)
                if (c.FaseAnterior != 255 && Array.IndexOf(_v234Fases, fase) != Array.IndexOf(_v234Fases, c.FaseAnterior) + 1) c.OrdenBien = false;
                if (c.FaseAnterior == 255 ? reloj != 0 : reloj != -1) c.RelojBien = false;
                c.EsperaCero = c.FaseAnterior != 255;
                // el tick del cambio (reloj en −1) pertenece a la fase que acaba
                if (c.FaseAnterior != 255) c.TicksDeFase[c.FaseAnterior]++;
                else c.TicksDeFase[fase]++;
                c.FaseAnterior = fase;
                Registrar("[v6.234] DEFINITIVO234 · fase " + fase + " (" + NombreDeFase234(fase) + ") en el tick " + _tick
                    + " · reloj " + reloj + " · vivos: cerco " + cercos + " · estallido " + estallidos + " · runas " + runas);
            }
            else c.TicksDeFase[fase]++;
            if (c.EsperaCero && !cambioDeFase)   // el tick SIGUIENTE al cambio debe ver el reloj en 0
            {
                if (reloj != 0) c.RelojBien = false;
                c.EsperaCero = false;
            }

            // EL CERCO ENCIERRA mientras sus haces viven, y solo entonces
            bool encierra = Bool234(m, "DefinitivoEncierra");
            bool fuera = fase == 0 || fase == 10 || fase >= 7 || (fase == 6 && reloj >= 90);
            if ((CercoVivo234(fase, reloj) && !encierra) || (fuera && encierra)) c.EncierraBien = false;

            // EL HIERRO: el dios no recibe daño mientras dura su golpe; aturdido, vuelve a sangrar
            if (faseEfectiva == 9)
            {
                if (jefe.dontTakeDamage || jefe.damage != _v234Daño0) c.HierroBien = false;
            }
            else if (!jefe.dontTakeDamage || jefe.damage != 0) c.HierroBien = false;

            // EL DIOS OCULTO, CLAVADO EN EL CENTRO Y CON LOS ONCE OJOS MIRANDO ABAJO
            if (Bool234(m, "DefinitivoOcultaAlDios") != (fase >= 3 && fase <= 6)) c.OcultoBien = false;
            if (faseEfectiva >= 3 && faseEfectiva <= 6 && Vector2.Distance(jefe.Center, ancla) > 1.5f) c.ClavadoBien = false;
            if (Bool234(m, "DefinitivoMiradaAbajo") != (fase == 2)) c.MiradaBien = false;
            if (fase == 1 && reloj == -1)
            {
                c.DistanciaAlCentro = Vector2.Distance(jefe.Center, ancla);   // la cámara se fija en el centro
                if (c.DistanciaAlCentro > 100f) c.CercaAlCentroBien = false;
            }

            // LOS RAYOS HIEREN DONDE CONVERGEN: el muñeco puesto en ese punto un tick antes del golpe
            if (fase == 2 && (reloj == 44 || reloj == 59 || reloj == 74 || reloj == 89) && !c.RayosProbados && !p.immune)
            {
                c.RayosProbados = true;
                p.statLife = p.statLifeMax2;   // el muñeco llega entero a la prueba (el juego lo deja en 100 de vida)
                c.VidaAntesDeLosRayos = p.statLife;
                _v234DondeEstaba = p.Center;
                p.Center = ancla + new Vector2(0f, 210f);
                p.velocity = Vector2.Zero;
                _v234RayosPendiente = true;
            }

            // EL MURO: el muñeco puesto fuera del cerco, con velocidad hacia fuera
            if (fase == 3 && reloj == 5 && !c.MuroProbado)
            {
                c.MuroProbado = true;
                Vector2 mitad = Vec234(m, "_mDefCerco");
                _v234DondeEstaba = p.Center;
                p.Center = ancla + new Vector2(mitad.X + 700f, 0f);
                p.velocity = new Vector2(16f, 0f);
                _v234MuroPuesto = true;
            }
            // v6.236 — LA VENA DE LOS MUROS: el tick después del tirón ARDE
            // (alguien estuvo fuera) y cinco ticks más tarde vuelve a su calma
            if (fase == 3 && reloj == 7 && !c.VenaProbada)
            {
                c.VenaProbada = true;
                float vena = VenaDeLosMuros234();
                c.VenaArdio = Math.Abs(vena - ConductaCercoDelUniverso.AlfaDeLaVenaArdiendo) < 0.001f;
                Registrar("[v6.236] DEFINITIVO234 · LA VENA DE LOS MUROS tras el tirón: " + vena);
            }
            if (fase == 3 && reloj == 13) c.VenaCalma = Math.Abs(VenaDeLosMuros234() - ConductaCercoDelUniverso.AlfaDeLaVena) < 0.001f;
            // v6.236 — EL ALCANCE DE LA SALA: a 3000 px del muro la ley no alcanza
            if (fase == 3 && reloj == 20 && !c.AlcanceProbado)
            {
                c.AlcanceProbado = true;
                Vector2 mitad = Vec234(m, "_mDefCerco");
                Vector2 donde = p.Center;
                Vector2 lejosDelMuro = ancla + new Vector2(mitad.X + 3000f, 0f);
                p.Center = lejosDelMuro;
                p.velocity = new Vector2(16f, 0f);
                p.GetModPlayer<JugadorPresoDelDefinitivo>().PreUpdateMovement();
                c.AlcanceBien = Vector2.Distance(p.Center, lejosDelMuro) < 0.01f && p.velocity.X == 16f;
                Registrar("[v6.236] DEFINITIVO234 · EL ALCANCE: el muñeco a 3000 px del muro (" + lejosDelMuro + ") queda en " + p.Center
                    + " con velocidad " + p.velocity);
                p.Center = donde;
                p.velocity = Vector2.Zero;
            }
            // v6.236 — EL LARGO DE LOS MUROS y LA MEDIDA DE LA SALA
            if (fase == 3 && reloj == 30 && !c.LargoProbado)
            {
                c.LargoProbado = true;
                Vector2 mitad = Vec234(m, "_mDefCerco");
                c.SalaMideBien = mitad == new Vector2(820f, 460f);   // en el servidor dedicado no hay pantalla
                int muros = 0;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile pr = Main.projectile[i];
                    if (pr == null || !pr.active || Clase234(pr) != 1) continue;
                    muros++;
                    if (!LargoDelMuro234(pr, ancla, mitad))
                    {
                        c.LargoBien = false;
                        Registrar("[v6.236] DEFINITIVO234 · EL LARGO: falla el muro " + pr.rotation + " nacido en " + pr.Center);
                    }
                }
                c.LargoBien &= muros == 4;
                Registrar("[v6.236] DEFINITIVO234 · EL LARGO DE LOS MUROS: " + muros + " muros · " + (c.LargoBien ? "BIEN" : "MAL"));
            }
            // v6.236 — EL MURO NO ALCANZA AL JUGADOR PEGADO: en su sitio de
            // reposo (el respiro por dentro del muro) ningún muro lo hiere,
            // ni cuando el muro respira (su ancho pulsa con el tiempo)
            if (fase == 3 && reloj >= 30 && reloj <= 150)
            {
                Vector2 mitad = Vec234(m, "_mDefCerco");
                float respiro = ConstF234(typeof(JugadorPresoDelDefinitivo), "RespiroDelCerco") + 2f;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile pr = Main.projectile[i];
                    if (pr == null || !pr.active || Clase234(pr) != 1) continue;
                    HazDeLaLibreria haz = pr.ModProjectile as HazDeLaLibreria;
                    if (haz == null) continue;
                    Vector2 dir = pr.rotation.ToRotationVector2();
                    Vector2 dentro = new Vector2(-dir.Y, dir.X);   // lo contrario de «afuera»
                    float semi = MathF.Abs(dir.X) > 0.5f ? mitad.X : mitad.Y;
                    if (haz.Colliding(pr.Hitbox, Caja234(pr.Center + dir * semi + dentro * respiro)) == true) c.MuroNoAlcanza = false;
                }
            }

            // FUERA DEL CERCO la regla del preso no toca al jugador
            if (fase == 0 && reloj == 5 && !c.LibreProbado)
            {
                c.LibreProbado = true;
                Vector2 mitad = Vec234(m, "_mDefCerco");
                Vector2 donde = p.Center;
                Vector2 fueraDeCerco = ancla + new Vector2(mitad.X + 80f, 0f);
                p.Center = fueraDeCerco;
                p.velocity = new Vector2(16f, 0f);
                p.GetModPlayer<JugadorPresoDelDefinitivo>().PreUpdateMovement();
                c.LibreBien = Vector2.Distance(p.Center, fueraDeCerco) < 0.01f && p.velocity.X == 16f;
                Registrar("[v6.234] DEFINITIVO234 · FUERA DEL CERCO (preparación): la regla del preso deja al muñeco en " + p.Center
                    + " con velocidad " + p.velocity);
                p.Center = donde;   // el muñeco vuelve a su sitio del óvalo
                p.velocity = Vector2.Zero;
            }

            // LA VIDA DEL JUGADOR
            if (p.statLife < c.VidaMinima) c.VidaMinima = p.statLife;
            if (p.statLife == 1) c.VioUnoDeVida = true;

            // EL GRIMORIO PERSIGUE Y APRISIONA
            bool aprisiona = Bool234(m, "DefinitivoAprisiona");
            bool ventana = fase == 8 && reloj >= 60 && reloj < 170;
            if (aprisiona != ventana) c.AprisionaBien = false;
            if (ventana)
            {
                c.AprisionaTicks++;
                if (sombras >= 1) c.AprisionaConSombras++;
                float d = Vector2.Distance(jefe.Center, p.Center + new Vector2(0f, -110f));
                if (d > c.DistanciaAlJugadorMax) c.DistanciaAlJugadorMax = d;
                if (d > 240f) c.CercaBien = false;
            }

            // v6.235 — LA ATRACCIÓN: las sombras de la página abrazan al muñeco
            // (el arnés lo tiene SUELTO del óvalo) y lo arrastran hasta debajo
            // del dios, donde luego convergen los rayos de los ojos.
            if (fase == 10)
            {
                if (sombras > c.AtraccionSombrasMax) c.AtraccionSombrasMax = sombras;
                bool atrae = Bool234(m, "DefinitivoAtrae");
                if (atrae != (reloj >= Const234("ATRACCION_ENREDA"))) c.AtraccionBien = false;
                if (reloj >= Const234("ATRACCION_ENREDA"))
                {
                    c.AtraccionTicks++;
                    if (sombras >= 1) c.AtraccionConSombras++;
                    float dMeta = Vector2.Distance(p.Center, Vec234(m, "MetaDeLaAtraccion"));
                    c.DistanciaALaMeta = dMeta;
                    if (dMeta > c.AtraccionDistanciaMax) c.AtraccionDistanciaMax = dMeta;
                    // en el último segundo del arrastre ya debe estar debajo del dios
                    if (reloj >= Const234("DURACION_ATRACCION") - 60 && dMeta > 80f) c.AtraccionBien = false;
                }
            }
        }

        private static void NaceUnDefinitivo234(NPC jefe, object m)
        {
            _v234Daño0 = Num234(m, "_mDefDanio");
            _v234Numero++;
            _v234Corrida = new Corrida234();
            _v234NacioSolo = _tick - _v234EsperaDesde;
            Registrar("[v6.235] DEFINITIVO234 · nace el definitivo " + _v234Numero + " en el tick " + _tick + " ("
                + _v234NacioSolo + " t después de bajar la vida al 33 %) · daño guardado " + _v234Daño0);
        }

        private static void Nace234(NPC jefe, Projectile pr, byte clase, Corrida234 c, bool durante)
        {
            if (clase == 8)
            {
                if (durante) _v234IrasDeHaz++;
                return;
            }
            if (c == null) return;
            Vector2 ancla = Vec234(jefe.ModNPC, "_mDefAncla");
            switch (clase)
            {
                case 1:
                    c.CercoNacidos++;
                    if (!FormaDelCerco234(pr, ancla, Vec234(jefe.ModNPC, "_mDefCerco"), jefe.whoAmI)) c.CercoFormaBien = false;
                    break;
                case 2:
                case 3:
                case 4:
                    if (Vector2.Distance(pr.Center, ancla) > 4f) c.BocaBien = false;   // nacen donde convergen los rayos
                    if (clase == 4) c.EstallidoNacidos++;
                    break;
                case 5:
                    c.RunasNacidas++;
                    break;
                case 7:
                    if (pr.ModProjectile.CanHitPlayer(Main.player[0])) c.IraNoHiere = false;
                    break;
            }
        }

        private static void Fin234(Corrida234 c, byte clase, double giro)
        {
            if (c == null) return;
            if (clase == 2)
            {
                c.Largos++;
                if (Math.Abs(giro - MathHelper.TwoPi) > 0.25) c.GirosBien = false;
            }
            else if (clase == 3)
            {
                c.Cortos++;
                if (Math.Abs(giro + MathHelper.PiOver2) > 0.2) c.GirosBien = false;
            }
            else if (clase == 4)
            {
                if (giro > 0) c.EstallidoPositivos++;
                else if (giro < 0) c.EstallidoNegativos++;
            }
        }

        /// <summary>El muñeco quedó fuera del cerco en el tick anterior (donde lo
        /// dejó el juego) y ahora la ley de la sala, llamada a mano: el tirón
        /// (una llamada: 64 px hacia dentro, el techo) y luego, llamada tras
        /// llamada, hasta que el muro lo clava.</summary>
        private static void ExaminarElMuro234(NPC jefe, Player p)
        {
            _v234MuroPuesto = false;
            Corrida234 c = _v234Corrida;
            if (c == null) return;
            object m = jefe.ModNPC;
            Vector2 ancla = Vec234(m, "_mDefAncla"), mitad = Vec234(m, "_mDefCerco");
            Vector2 tope = new Vector2(ancla.X + mitad.X - 74f, ancla.Y);
            Registrar("[v6.236] DEFINITIVO234 · EL MURO: tras un tick del juego el muñeco quedó en " + p.Center
                + " (el tope del cerco es x=" + tope.X + ")");
            // LA PRUEBA DIRECTA: el tirón
            p.Center = ancla + new Vector2(mitad.X + 700f, 0f);
            p.velocity = new Vector2(16f, 0f);
            p.GetModPlayer<JugadorPresoDelDefinitivo>().PreUpdateMovement();
            c.TironProbado = true;
            c.TironBien = Math.Abs(p.Center.X - (ancla.X + mitad.X + 636f)) < 0.01f && Math.Abs(p.Center.Y - ancla.Y) < 0.01f
                && p.velocity.X == 8f && AlguienFuera234();
            // y luego, hasta que el muro lo frene
            int llamadas = 1;
            while (llamadas < 80 && p.Center.X > ancla.X + mitad.X - 73.9f)
            {
                p.GetModPlayer<JugadorPresoDelDefinitivo>().PreUpdateMovement();
                llamadas++;
            }
            c.TironTicks = llamadas;
            c.MuroBien = Math.Abs(p.Center.X - tope.X) < 0.5f && Math.Abs(p.Center.Y - tope.Y) < 0.5f && p.velocity.X == 0f;
            Registrar("[v6.236] DEFINITIVO234 · EL MURO: el tirón lo deja en " + p.Center + " tras " + llamadas
                + " llamadas · velocidad " + p.velocity);
            p.velocity = Vector2.Zero;   // el muñeco no sale disparado hacia el óvalo
            p.Center = _v234DondeEstaba;
        }

        private static void CurarAlMuñeco234(Player p)
        {
            if (p.statLifeMax2 < 1000000) { p.statLifeMax = 1000000; p.statLifeMax2 = 1000000; }
            if (p.statLife < 1000000) p.statLife = 1000000;
        }

        private static string NombreDeFase234(byte fase)
        {
            if (fase == 10) return "ATRACCIÓN";   // v6.235 — la fase que abre el definitivo
            string[] nombres = { "PREPARACIÓN", "CERCO", "OJOS", "CUBO", "DODECAEDRO", "ICOSAEDRO", "EXPLOSIÓN", "CÁMARA", "GRIMORIO", "ATURDIDO" };
            return fase < 10 ? nombres[fase] : "?";
        }

        /// <summary>El cierre de un definitivo: todas sus comprobaciones.</summary>
        private static void TerminaLaCorrida234(NPC jefe, Player p)
        {
            Corrida234 c = _v234Corrida;
            if (c == null)
            {
                C234("el definitivo acabó con su corrida", false, "sin corrida en el tick " + _tick);
                return;
            }
            // lo que seguía vivo al acabar se cierra
            for (int i = 0; i < Main.maxProjectiles; i++)
                if (_v234Visto[i])
                {
                    Fin234(c, _v234Clase[i], _v234Giro[i]);
                    _v234Visto[i] = false;
                }

            string n = " (definitivo " + _v234Numero + ")";
            C234("las once fases, en orden (la atracción abre y el aturdido cierra)" + n, c.OrdenBien && c.FaseAnterior == 9, "última fase vista " + c.FaseAnterior);
            bool duraciones = true;
            string vistas = "";
            for (byte f = 0; f < 11; f++)
            {
                // la última fase del orden (la 9, el aturdido) pierde a la vista su
                // último tick: en ese mismo tick el definitivo se cierra
                int esperado = Estatica234("DuracionDeLaFaseDelDefinitivo", f) - (f == 9 ? 1 : 0);
                duraciones &= c.TicksDeFase[f] == esperado;
                vistas += (f > 0 ? "·" : "") + c.TicksDeFase[f];
            }
            C234("cada fase dura exactamente su constante" + n, duraciones, vistas);
            C234("cada fase empieza con el reloj en 0" + n, c.RelojBien, "");
            C234("las sombras de la página atraen al jugador hasta justo debajo del dios antes del cinematográfico" + n,
                // 89 = los ticks de arrastre visibles (el último tick de la fase
                // ya se lee como la siguiente, como siempre en este banco)
                c.AtraccionBien && c.AtraccionTicks == 89 && c.AtraccionConSombras == 89 && c.DistanciaALaMeta <= 80f,
                "ticks de arrastre " + c.AtraccionTicks + " · con sombras " + c.AtraccionConSombras + " · sombras máximas " + c.AtraccionSombrasMax
                + " · quedó a " + c.DistanciaALaMeta.ToString("0") + " px del punto bajo el dios (máximo visto " + c.AtraccionDistanciaMax.ToString("0") + " px)");
            C234("el cerco son cuatro muros nacidos EN SUS ESQUINAS, vivos desde su nacimiento hasta el estallido" + n,
                c.CercoNacidos == 4 && c.CercoVivoBien && c.CercoFormaBien, "nacidos " + c.CercoNacidos + " · máximo vivos " + c.CercoMax);
            C234("el cerco encierra al jugador mientras sus haces viven" + n, c.EncierraBien, "");
            C234("el tirón: quien quedó 700 px fuera del muro entra arrastrado (64 px en la primera llamada, el techo) y el muro lo frena dentro" + n,
                c.MuroProbado && c.TironProbado && c.TironBien && c.MuroBien && c.TironTicks >= 15 && c.TironTicks <= 19,
                "entró en " + c.TironTicks + " llamadas (medido antes: 17)");
            C234("la vena de los muros ARDE mientras alguien anda fuera y vuelve a su calma" + n,
                c.VenaProbada && c.VenaArdio && c.VenaCalma, "");
            C234("la sala tiene alcance: a 3000 px del muro la ley no toca al jugador" + n, c.AlcanceProbado && c.AlcanceBien, "");
            C234("cada muro hiere en todo su lado (de esquina a esquina) y no más allá; en el servidor la sala mide 820 × 460" + n,
                c.LargoProbado && c.LargoBien && c.SalaMideBien, "");
            C234("el jugador pegado al muro, dentro de la sala, no lo toca (ni cuando el muro respira)" + n, c.MuroNoAlcanza, "");
            C234("fuera del cerco la regla del preso no toca al jugador" + n, c.LibreProbado && c.LibreBien, "");
            C234("los once ojos miran abajo solo en su fase y sus rayos hieren donde convergen" + n,
                c.MiradaBien && c.RayosProbados && c.RayosHieren,
                c.RayosProbados ? "vida del muñeco " + c.VidaAntesDeLosRayos + " → " + c.VidaTrasLosRayos : "no se pudo probar (el muñeco estaba inmune)");
            C234("Aethon se oculta detrás de la figura y queda clavado en el centro" + n,
                c.OcultoBien && c.ClavadoBien && c.CercaAlCentroBien, "a " + c.DistanciaAlCentro.ToString("0") + " px del centro al empezar el cerco");
            string giroMedio = c.MuestrasDeAngulo > 0 ? (c.AvanceAngular / c.MuestrasDeAngulo).ToString("0.0000") : "—";
            C234("la lluvia horaria de runas" + n,
                c.RunasNacidas >= 380 && c.RunasMax >= 50 && c.MuestrasDeAngulo > 0 && c.AvanceAngular / Math.Max(1, c.MuestrasDeAngulo) > 0f,
                "nacidas " + c.RunasNacidas + " · máximo a la vez " + c.RunasMax + " · giro medio por tick " + giroMedio);
            C234("los barridos: dos vueltas largas horarias y dos cortas al revés, nacidas en el centro" + n,
                c.Largos == 2 && c.Cortos == 2 && c.GirosBien && c.BocaBien, "largas " + c.Largos + " · cortas " + c.Cortos);
            C234("la explosión: cuatro haces que giran dos a cada sentido, vivos hasta el estallido y apagados después" + n,
                c.EstallidoNacidos == 4 && c.EstallidoPositivos == 2 && c.EstallidoNegativos == 2 && c.EstallidoVivoBien
                && c.ApagadosEn >= 90 && c.ApagadosEn <= 120,
                "nacidos " + c.EstallidoNacidos + " · giros +" + c.EstallidoPositivos + "/−" + c.EstallidoNegativos + " · apagados en el reloj " + c.ApagadosEn);
            C234("la Ira final existe y no puede herir" + n, c.IraTicks >= 100 && c.IraNoHiere, "ticks viva " + c.IraTicks);
            C234("el jugador queda en 1 de vida y no muere" + n, c.VioUnoDeVida && !c.MurioElJugador && c.VidaMinima == 1, "vida mínima " + c.VidaMinima);
            C234("el dios es de hierro durante el definitivo, cede al aturdirse y devuelve su daño de contacto" + n,
                c.HierroBien && !jefe.dontTakeDamage && jefe.damage == _v234Daño0,
                "al acabar: hierro " + jefe.dontTakeDamage + " · daño " + jefe.damage + "/" + _v234Daño0);
            C234("el grimorio persigue al jugador y lo aprisiona con las sombras de la página" + n,
                c.AprisionaBien && c.AprisionaTicks == 110 && c.AprisionaConSombras == 110 && c.CercaBien,
                "ticks de aprisionamiento " + c.AprisionaTicks + " · con sombras " + c.AprisionaConSombras + " · sombras máximas " + c.SombrasMax
                + " · distancia máxima al jugador " + c.DistanciaAlJugadorMax.ToString("0") + " px");

            _v234FinReloj = Num234(jefe.ModNPC, "_mDefFinReloj");
            C234("el cruce del 33 % arranca el cinematográfico por sí solo (el banco no lo fuerza)", _v234NacioSolo > 0,
                "nació " + _v234NacioSolo + " t después de bajar la vida");
            C234("durante el definitivo no nace ninguna Ira suelta (ni siervos del ojo ni haces de la Ira del jefe)",
                _v234IrasDeSiervo == 0 && _v234IrasDeHaz == 0, "siervos " + _v234IrasDeSiervo + " · haces " + _v234IrasDeHaz);
            _v234Estados.Clear();
            _v234EsperaDesde = _tick;
            _v234Etapa = 3;
            Registrar("[v6.235] DEFINITIVO234 · el definitivo acabó con el reloj del dios en " + _v234FinReloj
                + ": el banco espera pasado el enfriamiento de 1500 t para comprobar que no nace un segundo");
        }

        private static void Cerrar234()
        {
            if (_v234Cerrado) return;
            _v234Cerrado = true;
            _muñecoSuelto = false;   // v6.235 — el muñeco vuelve al óvalo del arnés
            Registrar("v6.234 · DEFINITIVO234 · RESUMEN: " + (_v234Bien + _v234Mal) + " comprobaciones · BIEN "
                + _v234Bien + " · MAL " + _v234Mal + " · resultado: " + (_v234Mal == 0 ? "VERDE" : "ROJO"));
            try { Informe(null); } catch { }
            Terminar(_v234Mal == 0 ? 0 : 7);
        }
    }
}
