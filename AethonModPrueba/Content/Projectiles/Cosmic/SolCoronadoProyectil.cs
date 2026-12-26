using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Effects.Bruma;
using AethonModPrueba.Content.Systems;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Cosmic
{
    /// <summary>
    /// SolCoronadoProyectil — v6.191 — EL SOL DE VERDAD, GRANDE Y QUIETO.
    ///
    /// LA LETRA (v6.191, punto 8): «mejora la animacion del sol coronado,
    /// investiga como se ve el sol en internet para poder hacer un buen sol
    /// coronado, ademas que sea mas grande y que no se mueva para poder verlo
    /// ademas de que su tiempo de vida sea al menos 10 segundos».
    ///
    /// LA INVESTIGACIÓN (11 fuentes abiertas el 2026-12-02, citadas con su
    /// URL en respaldo/INVESTIGACION-SOL-v6191.md; la tabla de escala y de
    /// tiempos vive en tools/sim_solcoronado_v6191.py). El Sol de las fotos
    /// NO es un disco liso: es (1) un disco con el LIMBO OSCURO (NASA MSFC
    /// «The Photosphere»; Wikipedia «Limb darkening»: al borde queda el 30 %
    /// del brillo del centro), (2) hirviendo en GRÁNULOS —células de centro
    /// brillante y calles oscuras, como «una olla de agua hirviendo» (Wikipedia
    /// «Granule»: 8–20 min de vida; UCAR «The Surface of the Sun»)—, (3) con
    /// MANCHAS en pares de polaridad opuesta dentro de regiones activas,
    /// rodeadas de FÁCULAS y FULGURACIONES (Wikipedia «Sunspot»; UCAR), (4)
    /// atado por LAZOS CORONALES finísimos con los pies en las manchas (NASA
    /// GSFC, eclipse 2017: «líneas muy finas», solo el 10 % del tubo emite,
    /// los pies se encienden por turnos con las inyecciones) que al final
    /// ESTALLAN hacia fuera (NASA «An Eruptive Solar Prominence»), (5) con
    /// ESPÍCULAS —pelillos parabólicos de la cromosfera— clavados en el limbo
    /// (Wikipedia «Spicule») y (6) la CORONA: chorros blancos puntiagudos del
    /// cinturón ecuatorial que sueltan bolsas de plasma de las puntas
    /// (Wikipedia «Helmet streamer»; UCAR «The Corona»).
    ///
    /// LA TRADUCCIÓN A CAPAS (en orden de dibujo; el sim reproduce cada una):
    ///  · (0) LOS CHORROS DE CORONA: <see cref="Chorros"/> tallos blancos que
    ///    nacen del limbo y llegan a 1,6–2,6 R, TODOS dentro del cinturón de
    ///    ±60° del ecuador del sol (ninguno sobre los polos), que respiran, se
    ///    mecen y sueltan una bolsa de plasma por la punta.
    ///  · (a) LA CORONA DE BRUMA de v6.189/v6.190 (las 10 nubes y las 4
    ///    intermedias, con su turbulencia inconmensurable) — sin cambio.
    ///  · (b) EL CUERPO: el plasma de la casa (RenderizadorDeSolRunico.DrawSunBody,
    ///    que NO se toca: todas las estrellas del mod lo comparten) con el
    ///    disco midiendo <see cref="Radio"/> de verdad (v6.190 medía 0,72 de
    ///    su Radio: 24,5 px), girando lentísimo, y ENCIMA: en pase ALFA el
    ///    LIMBO OSCURO (anillos negros apilados de 0,76 R al borde), las
    ///    MANCHAS (umbra y penumbra, en pares) y las CALLES OSCURAS de los
    ///    gránulos; en pase aditivo los NÚCLEOS de los gránulos (arden
    ///    2,5–6 s y se apagan), las FÁCULAS, la FULGURACIÓN cada 3,5–5 s, el
    ///    anillo rúnico y las estrellitas de la firma.
    ///  · (c) LA CROMOSFERA VIVA: <see cref="Lazos"/> lazos de 3 hebras rojas
    ///    (H-alfa) —los dos primeros con los pies en el par de manchas de cada
    ///    región activa—, los pies que arden por turnos, el plasma que los
    ///    recorre y la ERUPCIÓN al final del ciclo; <see cref="Espiculas"/>
    ///    espículas parabólicas en el limbo.
    ///
    /// LO QUE CAMBIA DE JUEGO: el sol NACE EN LA MIRA y se queda QUIETO
    /// (velocidad 0, sin chocar con los tiles), vive 600 ticks (10,0 s) y
    /// hay un tope de <see cref="MaximoSoles"/> por jugador (el arma apaga al
    /// más viejo en silencio: la nova es solo la muerte natural).
    ///
    /// TODO el dibujo sigue siendo determinista: la semilla (ai[0]) y el reloj
    /// propio (localAI[0]) deciden cada píxel — cero Main.rand y cero `new` en
    /// Draw (R5/R22; los búferes son estáticos y se llenan y se vuelcan
    /// dentro del mismo PreDraw, en el hilo del dibujo).
    /// </summary>
    public class SolCoronadoProyectil : ModProjectile
    {
        // ══════════════════════════════════════════════════════════════════════
        //  LAS CONSTANTES — PÚBLICAS: el sim lee ESTE archivo
        //  (tools/sim_solcoronado_v6191.py) y comprueba la geometría antes de
        //  que el sol llegue al juego.
        // ══════════════════════════════════════════════════════════════════════

        // ── v6.191 — EL TAMAÑO, LA QUIETUD Y LA VIDA ─────────────────────────
        /// <summary>Radio del DISCO visible, en px. v6.190: 34 — y el disco de
        /// SunShader solo medía 0,72 de eso (24,5 px reales). Ahora el disco
        /// mide lo que dice: 52 px de radio, 104 de diámetro — lo mismo que la
        /// hitbox.</summary>
        public const float Radio = 52f;
        /// <summary>Vida: 600 ticks = 10,0 s (v6.190: 300 = 5 s). La letra:
        /// «su tiempo de vida sea al menos 10 segundos».</summary>
        public const int Vida = 600;
        /// <summary>El sol nace en la mira, a lo sumo a esto del jugador (px).</summary>
        public const float AlcanceMira = 900f;
        /// <summary>EL TOPE por jugador. Con 600 ticks de vida y 34 de uso
        /// cabían 17 soles a la vez — la pantalla entera. Con 3 el sol se
        /// puede MIRAR («para poder verlo»); el cuarto apaga al más viejo en
        /// silencio (OnKill: la nova es solo la muerte natural).</summary>
        public const int MaximoSoles = 3;
        /// <summary>El disco de SunShader mide 0,72 de la R que se le pasa
        /// (SunShader.fx: opacidad = saturate((0,5 − distSqr)·12,5) con
        /// distSqr = 2·|2uv−1|² sobre un quad de 3R → el alfa cae a la mitad
        /// en 0,72 R). Se le pasa Radio/DiscoSobreR: el disco mide Radio.</summary>
        public const float DiscoSobreR = 0.72f;

        // ── LA CORONA DE BRUMA — v6.192 (T2): el aura genérica murió y LA
        //    CORONA PROPIA ES LA REINA de la zona exterior: más nubes (14),
        //    más gruesas, más presentes (alfa 0,14–0,30) y MÁS CERCA del
        //    limbo (1,02–1,34 R — abrazando el disco, sin dejar el hueco
        //    donde antes vivía la esfera) ──────────────────────────────
        public const int NubesCorona = 14;
        public const float NubeRadioMin = 0.38f;
        public const float NubeRadioMax = 0.52f;
        public const float NubeDistMin = 1.02f;
        public const float NubeDistMax = 1.34f;
        public const float NubeAlfaMin = 0.14f;
        public const float NubeAlfaMax = 0.30f;
        public const float NubePeriodoMin = 1.5f;
        public const float NubePeriodoMax = 3f;
        public const float NubeGiroMin = 0.08f;
        public const float NubeGiroMax = 0.14f;

        // ── v6.190 (la corona que hierve, las estrellitas, el nacimiento) ────
        public const int NubesExtra = 6;
        public const float NubeExtraRadioMax = 0.34f;
        public const float NubeExtraAlfaMax = 0.16f;
        public const float TurbDist = 0.09f;
        public const float TurbRadio = 0.14f;
        /// <summary>El cuerpo RESPIRA: v6.191 lo baja a ±1,5 % a 0,4 Hz — el
        /// sol está quieto para mirarlo y un latido de ±3 % a 0,8 Hz lo
        /// hacía «bombear». Lo rígido del anillo rúnico sigue sin latir.</summary>
        public const float LatidoAmplitud = 0.015f;
        public const float LatidoHz = 0.4f;
        // v6.192 (T2): 5 estrellitas (eran 7 — el presupuesto de quads se
        // lo quedó la corona, que es la reina de la zona exterior ahora)
        public const int Estrellitas = 5;
        public const float EstrellitaPxMin = 3.5f;
        public const float EstrellitaPxMax = 6f;
        public const int NacimientoTicks = 20;
        public const int NacimientoTrazos = 6;
        public const float NacimientoDesde = 2.6f;
        public const int NovaMicroArcos = 8;
        public const int GolpeCooldown = 24;

        // ── v6.191 — LAS CAPAS DEL SOL DE VERDAD ──────────────────────────────
        /// <summary>EL LIMBO OSCURO (NASA MSFC; Wikipedia «Limb darkening»):
        /// anillos negros de Ring apilados desde <see cref="LimboDesde"/> R
        /// hasta el borde, con el alfa creciendo con la curva
        /// <see cref="LimboCurva"/>. OJO: el trazo del Ring tiene colas anchas
        /// y 24 anillos a 0,54 px se SOLAPAN — lo que manda es el perfil
        /// MEDIDO (tools/sim_solcoronado_v6191.py, G3), no el alfa de cada
        /// anillo. Estas constantes son el ajuste (scripts/afina_limbo) al
        /// limbo del Sol real I = 1 − 0,6·(1 − cos θ): D(0,85 R) = 0,29 (real
        /// 0,28), D(0,9 R) = 0,38 (real 0,34), media 0,35 (real 0,33), y
        /// ~50 % al borde.</summary>
        public const int LimboAnillos = 24;
        public const float LimboDesde = 0.76f;
        public const float LimboAlfaMin = 0.06f;
        public const float LimboAlfaMax = 0.20f;
        public const float LimboCurva = 2f;
        /// <summary>LA GRANULACIÓN (Wikipedia «Granule»; UCAR): un retículo
        /// HEXAGONAL de células —31 en el disco de 52 px— con el NÚCLEO
        /// brillante (el plasma que sube) y las CALLES oscuras entre células
        /// (el plasma frío que baja). Paso entre centros: 0,33 R (17 px; el
        /// gránulo real mide 0,11 px en este disco: se exagera a propósito
        /// para que se lea). Cada célula nace, arde y se apaga en
        /// <see cref="GranuloVidaMin"/>–<see cref="GranuloVidaMax"/> s (real:
        /// 8–20 min), atenuada cerca del limbo por la misma ley del limbo, y
        /// todo el retículo deriva con la rotación diferencial (más rápido en
        /// el ecuador: <see cref="GranuloDeriva"/> rad/s).</summary>
        public const float GranuloPaso = 0.33f;
        public const float GranuloVidaMin = 2.5f;
        public const float GranuloVidaMax = 6f;
        public const float GranuloAlfaNucleo = 0.30f;
        public const float GranuloAlfaCalle = 0.32f;
        public const float GranuloDeriva = 0.02f;
        public const float GranuloJitter = 0.30f;      // en pasos: el desorden del retículo
        /// <summary>LAS REGIONES ACTIVAS (Wikipedia «Sunspot»): 2 grupos, cada
        /// uno con un PAR de manchas (umbra oscura + penumbra) separadas
        /// <see cref="ParSeparacion"/> R, a 0,45–0,60 R del centro, y
        /// <see cref="Faculas"/> fáculas brillantes alrededor.</summary>
        public const int RegionesActivas = 2;
        public const float RegionRadioMin = 0.45f;
        public const float RegionRadioMax = 0.60f;
        public const float ParSeparacion = 0.09f;
        /// <summary>Semieje del cuadro SoftGlow de la UMBRA, en px (el núcleo
        /// oscuro visible mide ~0,4 de esto).</summary>
        public const float ManchaRadioMin = 5f;
        public const float ManchaRadioMax = 8f;
        public const float UmbraAlfa = 0.62f;
        public const float PenumbraAlfa = 0.28f;
        public const int Faculas = 6;

        // v6.192 (T2) — EL ANILLO DE FÁCULAS DEL LIMBO: 8 destellos
        // tangentes al borde del disco (la transición luminosa disco→corona)
        public const int FaculasLimbo = 8;
        public const float FaculaPx = 4.5f;
        public const float FaculaAlfa = 0.38f;
        /// <summary>LA FULGURACIÓN (UCAR: «explosiones de radiación»): un
        /// destello blanco de 4 puntas sobre una región activa cada
        /// 3,5–5 s; sube en 0,06 s y baja en 0,6 s.</summary>
        public const float FulguracionPeriodoMin = 3.5f;
        public const float FulguracionPeriodoMax = 5f;
        public const float FulguracionSube = 0.06f;
        public const float FulguracionBaja = 0.6f;
        public const float FulguracionAlfa = 0.85f;
        /// <summary>LOS LAZOS CORONALES Y PROMINENCIAS (Wikipedia «Coronal
        /// loop»; NASA GSFC 2017; NASA «Eruptive Prominence»): lazos de
        /// <see cref="LazoHebras"/> HEBRAS finísimas rojas (H-alfa). Los dos
        /// primeros nacen del PAR DE MANCHAS de cada región activa y coronan
        /// el limbo a <see cref="LazoApogeoMin"/>–<see cref="LazoApogeoMax"/>
        /// R; los demás nacen del limbo y suben
        /// <see cref="LazoAlturaMin"/>–<see cref="LazoAlturaMax"/> R. Cada uno
        /// vive <see cref="LazoVidaMin"/>–<see cref="LazoVidaMax"/> s: crece,
        /// arde, y al final ESTALLA (se estira <see cref="LazoErupcion"/>× y
        /// se apaga). Los pies se encienden por turnos (las inyecciones) y un
        /// plasma recorre el lazo.</summary>
        public const int Lazos = 5;
        public const int LazoHebras = 3;
        public const float LazoAlturaMin = 0.30f;
        public const float LazoAlturaMax = 0.60f;
        public const float LazoApogeoMin = 1.30f;
        public const float LazoApogeoMax = 1.60f;
        public const float LazoVidaMin = 4f;
        public const float LazoVidaMax = 9f;
        public const float LazoErupcion = 1.7f;
        public const float LazoAncho = 1.3f;         // px de la cápsula: el hilo visible mide ~0,7 px
        public const float LazoAlfa = 0.6f;
        /// <summary>LAS ESPÍCULAS (Wikipedia «Spicule»): pelillos del limbo que
        /// suben rápido (apogeo al 35 % del ciclo), frenan y caen; alto
        /// 0,10–0,16 R (5–8 px; el real 0,2–0,7 px), ciclo 1,2–2,5 s.</summary>
        // v6.192 (T2): 40 espículas (eran 48 — el presupuesto de quads se
        // lo quedó la corona; 40 sigue leyéndose PELUDO en el limbo)
        public const int Espiculas = 40;
        public const float EspiculaPeriodoMin = 1.2f;
        public const float EspiculaPeriodoMax = 2.5f;
        public const float EspiculaAltoMin = 0.10f;
        public const float EspiculaAltoMax = 0.16f;
        public const float EspiculaApogeo = 0.35f;
        public const float EspiculaAlfa = 0.55f;
        /// <summary>LOS CHORROS DE CORONA (Wikipedia «Helmet streamer»; UCAR
        /// «The Corona»): tallos blancos puntiagudos hasta 1,6–2,6 R,
        /// repartidos en el CINTURÓN de <see cref="ChorroCinturon"/>° (±60°
        /// del ecuador — ninguno sobre los polos), que respiran, se mecen y
        /// sueltan una bolsa de plasma de la punta.</summary>
        public const int Chorros = 9;
        public const float ChorroAltoMin = 1.6f;
        public const float ChorroAltoMax = 2.6f;
        public const float ChorroCinturon = 120f;
        public const float ChorroAlfa = 0.16f;
        public const float ChorroAncho = 0.40f;      // en radios: la cápsula de la base (lo visible: ~0,43 de esto)

        private const float RotacionPropia = 0.0015f;     // rad/tick — 52° en toda su vida: el disco casi quieto
        private const float EjeCorona = -0.55f;           // el ecuador del sol: el plano del anillo rúnico
        private const int PuntosLazo = 22;                // los puntos de cada hebra
        private const int PuntosChorro = 14;              // los puntos de cada tallo
        private const int BrumaPuffs = 2;                 // v6.192: 2 puffs por nube (eran 3 — más nubes, menos puffs cada una)

        /// <summary>v6.190 — LA FRECUENCIA IRRACIONAL por nube (i → 1+√2·i,
        /// truncado): la clave de la turbulencia inconmensurable. Dos senos
        /// cuyas frecuencias NO comparten período jamás repiten fase — el
        /// batido entre ellos no se sincroniza nunca y la corona hierve sin
        /// bucle visible. El Hash01 de cada nube rota la fase para que dos
        /// nubes vecinas no laten al unísono.</summary>
        private static float FrecuenciaIrreducible(int i, float salto)
        {
            // √2 es EL irracional canónico: 1,41421… jamás cae en una fracción
            // exacta de π, así que sin(ω1·t)·sin(ω2·t) con ω2/ω1 = 1+√2·i no
            // repite. Inline (sin alocaciones): la sucesión de Silverster no
            // hace falta, basta el múltiplo.
            return 1f + 1.4142136f * i + salto;
        }

        /// <summary>EL RADIO QUE RESPIRA del cuerpo: ±1,5 % a 0,4 Hz. Un solo
        /// punto de verdad: el cuerpo, los pies de los lazos, las espículas y
        /// las estrellitas del limbo leen ESTE radio (el anillo rúnico NO —
        /// lo rígido contra lo vivo).</summary>
        private float RadioLatente => Radio * (1f + LatidoAmplitud * MathF.Sin(Reloj * MathHelper.TwoPi * LatidoHz));

        /// <summary>El sol no tiene sprite: toma la textura del ítem (asset que
        /// YA vive en el .tmod — R38); PreDraw devuelve false y la pinta el código.</summary>
        public override string Texture => "AethonModPrueba/Content/Weapons/Cosmic/SolCoronado";

        /// <summary>El cooldown de golpe por enemigo (whoAmI → tick en que vuelve a poder golpearse).</summary>
        private readonly Dictionary<int, uint> _proximoGolpe = new Dictionary<int, uint>();

        /// <summary>La semilla de ESTE sol: la echa el disparo (ai[0]); si el
        /// cable la trajo vacía, nace del identity — nunca del azar del dibujo.</summary>
        private int Semilla => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : Projectile.identity % 9973 + 1;

        /// <summary>EL RELOJ PROPIO: segundos de vida contados en localAI[0].</summary>
        private float Reloj => Projectile.localAI[0] / 60f;

        // ── LOS BÚFERES DEL DIBUJO (estáticos, preasignados: cero `new` por frame) ──
        private static readonly Vector2[] _lazoPieA = new Vector2[Lazos];
        private static readonly Vector2[] _lazoPieB = new Vector2[Lazos];
        private static readonly float[] _lazoArde = new float[Lazos];          // 0: apagado · >0: el encendido del ciclo
        private static readonly float[] _lazoFase = new float[Lazos];         // la fase del parpadeo de los pies
        private static readonly Vector2[] _lazoPlasma = new Vector2[Lazos];   // offset del plasma que recorre el lazo
        private static readonly float[] _lazoPlasmaArde = new float[Lazos];
        private static readonly Vector2[] _chorroBase = new Vector2[Chorros];
        private static readonly Vector2[] _chorroPunta = new Vector2[Chorros];
        private static readonly float[] _chorroArde = new float[Chorros];
        private static readonly Vector2[] _chorroBolsa = new Vector2[Chorros];
        private static readonly float[] _chorroBolsaArde = new float[Chorros];

        // EL RETÍCULO DE LOS GRÁNULOS: se calcula UNA vez (no depende de la
        // semilla: células en coordenadas axiales hexagonales de vértice arriba
        // dentro de 0,95 R, paso GranuloPaso). Los desórdenes y la vida de cada
        // célula sí salen de la semilla.
        private const int CelMax = 64;
        private const int CelRango = 3;
        private static readonly Vector2[] _celBase = new Vector2[CelMax];     // en RADIOS (R = 1)
        private static readonly int[] _celQ = new int[CelMax];
        private static readonly int[] _celR = new int[CelMax];
        private static readonly int[,] _celIdx = new int[CelRango * 2 + 1, CelRango * 2 + 1];   // (q,r) → índice, −1 si no existe
        private static readonly Vector2[] _celPos = new Vector2[CelMax];      // offset del centro, en px, por frame
        private static readonly float[] _celArde = new float[CelMax];
        private static readonly float[] _celLimbo = new float[CelMax];
        private static int _celN;

        private static readonly Vector2[] _regionN = new Vector2[RegionesActivas];
        private static readonly Vector2[] _regionU = new Vector2[RegionesActivas];
        private static readonly Vector2[] _regionCentro = new Vector2[RegionesActivas];
        private static readonly float[] _regionDist = new float[RegionesActivas];

        /// <summary>El constructor estático levanta el retículo hexagonal (una
        /// vez por proceso). Coordenadas axiales (q, r) de vértice arriba:
        /// x = tam·(√3·q + √3/2·r) · y = tam·3/2·r, con tam = paso/√3.</summary>
        static SolCoronadoProyectil()
        {
            float tam = GranuloPaso / MathF.Sqrt(3f);
            float raiz3 = MathF.Sqrt(3f);
            for (int q = -CelRango; q <= CelRango; q++)
                for (int r = -CelRango; r <= CelRango; r++)
                    _celIdx[q + CelRango, r + CelRango] = -1;
            for (int q = -CelRango; q <= CelRango; q++)
            {
                for (int r = -CelRango; r <= CelRango; r++)
                {
                    if (_celN >= CelMax) break;
                    Vector2 p = new Vector2(tam * (raiz3 * q + raiz3 * 0.5f * r), tam * 1.5f * r);
                    if (p.Length() > 0.95f) continue;                       // en radios: fuera del disco, no
                    _celBase[_celN] = p;
                    _celQ[_celN] = q;
                    _celR[_celN] = r;
                    _celIdx[q + CelRango, r + CelRango] = _celN;
                    _celN++;
                }
            }
        }

        public override void SetStaticDefaults() { Main.projFrames[Type] = 1; }

        public override void SetDefaults()
        {
            Projectile.width = (int)(Radio * 2f);
            Projectile.height = (int)(Radio * 2f);
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Generic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Vida;                 // R23: nace sabiendo morir (10 s)
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;             // v6.191 — QUIETO: no choca con nada
            Projectile.light = 1.2f;
        }

        public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
        {
            Projectile.timeLeft = Vida;
            Projectile.velocity = Vector2.Zero;         // v6.191 — quieto desde el primer tick
        }

        /// <summary>El pase de vanilla queda EN SILENCIO (el patrón de SakugaDelCielo):
        /// el contacto lo resuelve GolpeMotor con su cooldown por enemigo. Mientras
        /// dura el golpe del motor la puerta se abre SOLO para el blanco exacto —
        /// el motor llama a p.Damage() y necesita la colisión.</summary>
        public override bool? CanHitNPC(NPC target)
            => GolpeMotor.EnCurso(Projectile.whoAmI) && GolpeMotor.EsObjetivo(target.whoAmI);

        public override void AI()
        {
            // EL RELOJ: cada sol cuenta sus ticks desde que nace — la corona, los
            // lazos y el giro leen ESTE reloj (nada de azar en el dibujo: R5/R22).
            Projectile.localAI[0] += 1f;
            Projectile.rotation += RotacionPropia;
            // v6.191 — QUIETO: «que no se mueva para poder verlo». La velocidad se
            // fuerza a cero cada tick (si el cable o un empujón la movió).
            Projectile.velocity = Vector2.Zero;
            if (Main.netMode != NetmodeID.Server)
                Lighting.AddLight(Projectile.Center, 1.3f, 1.0f, 0.5f);

            // EL CONTACTO: por el cauce del motor, con cooldown propio por enemigo.
            uint ahora = Main.GameUpdateCount;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!VFXCore.EsObjetivo(npc)) continue;
                int id = npc.whoAmI;
                if (_proximoGolpe.TryGetValue(id, out uint hasta) && ahora < hasta) continue;
                if (!Projectile.Hitbox.Intersects(npc.Hitbox)) continue;
                GolpeMotor.Golpear(Projectile, npc, Projectile.damage, 4f, true);
                _proximoGolpe[id] = ahora + (uint)GolpeCooldown;
            }
            // la higiene del diccionario: sin enemigos que limpiar, no crece
            if (_proximoGolpe.Count > 64) _proximoGolpe.Clear();
        }

        public override void OnKill(int timeLeft)
        {
            // v6.191 — LA NOVA ES SOLO LA MUERTE NATURAL. Cuando ya hay
            // MaximoSoles, el arma apaga al más viejo con Kill() — y ese sol
            // muere con tiempo por delante (timeLeft > 2): sin nova, sin daño,
            // sin sonido y sin sacudida. La MISMA regla vale en todas las
            // máquinas sin sincronizar bandera alguna: una muerte natural
            // llega con timeLeft 0 en todas (el 2 absorbe el desfase del cable).
            if (timeLeft > 2) return;

            Vector2 centro = Projectile.Center;
            // === LA NOVA: el daño del estallido en UNA pasada por el motor (como
            //     la familia: SolRunicoProyectil.OnKill) — el radio entero de la bruma.
            try
            {
                foreach (NPC npc in Main.ActiveNPCs)
                {
                    if (!VFXCore.EsObjetivo(npc)) continue;
                    if ((npc.Center - centro).Length() < SolCoronadoNovaProyectil.Radio)
                    {
                        GolpeMotor.Golpear(Projectile, npc, Projectile.damage, 5f, true);
                        if (Main.netMode != NetmodeID.MultiplayerClient)
                            npc.AddBuff(BuffID.OnFire, 180);
                    }
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Nova", exRegistro); }

            if (Main.netMode == NetmodeID.Server) return;

            // === EL NACIMIENTO DE LA NOVA: SOLO EL DUEÑO (R44 — el patrón de la
            //     casa `owner == Main.myPlayer`): si el sol muere por tiempo en
            //     un cliente, la nova la pare UNO y el alambre la lleva al resto.
            //     La onda de choque vive dentro de la nova (LibreriaDeOndas.Shock). ===
            try
            {
                if (Projectile.owner == Main.myPlayer)
                {
                    Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), centro, Vector2.Zero,
                        ModContent.ProjectileType<SolCoronadoNovaProyectil>(), 0, 0f, Projectile.owner,
                        SolCoronadoNovaProyectil.Radio, 0f, Semilla);
                }
                LibreriaDeOndas.Kick(3f, 8);
                Terraria.Audio.SoundEngine.PlaySound(new SoundStyle("AethonModPrueba/Content/Sounds/SolCoronadoNova", SoundType.Sound)
                {
                    Volume = 0.9f,
                    PitchVariance = 0.04f,
                    MaxInstances = 2,
                }, centro);
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Nova.Visual", exRegistro); }
        }

        // ================================================================
        //  EL DIBUJO — chorros → corona (bruma) → cuerpo → piel (alfa +
        //  aditivo) → anillo y fulguración → lazos y espículas → chispas
        // ================================================================
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ || Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                DibujarChorros();
                DibujarCorona();
                DibujarCuerpoYAnillo();
                DibujarPiel();
                DibujarCromosfera();
            }
            catch (System.Exception exRegistro)
            {
                VFXCore.CerrarLoteSiAbierto();
                RegistroSistema.Fallo("SolCoronado.Dibujo", exRegistro);
            }
            // R21/R49: TODO PreDraw sale con el lote de vanilla ABIERTO y válido
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        /// <summary>El fundido de vida: nace encendiéndose (20 ticks) y muere
        /// apagándose (los últimos 30 ticks); si lo apaga un sol nuevo, no
        /// funde: desaparece (su OnKill no hace nova).</summary>
        private float AlphaDeAhora
        {
            get
            {
                float nace = MathHelper.Clamp(Projectile.localAI[0] / 20f, 0f, 1f);
                float muere = MathHelper.Clamp(Projectile.timeLeft / 30f, 0f, 1f);
                return MathHelper.Lerp(0.6f, 1f, nace) * MathHelper.Lerp(0.5f, 1f, muere);
            }
        }

        private static float Suave(float x)
        {
            x = MathHelper.Clamp(x, 0f, 1f);
            return x * x * (3f - 2f * x);
        }

        /// <summary>Gira un vector (sin Matrix: sin alocaciones).</summary>
        private static Vector2 Girar(Vector2 v, float ang)
        {
            float c = MathF.Cos(ang), s = MathF.Sin(ang);
            return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
        }

        // ── (0) LOS CHORROS DE CORONA — lo más lejano, tras la bruma ───────────
        // Tallos al lote directo (Capsule: SoftGlow estirado); la base y la bolsa
        // al búfer aditivo, que se vuelca en DibujarCromosfera (lo aditivo suma:
        // el orden entre capas aditivas no importa).
        private void DibujarChorros()
        {
            Vector2 centro = Projectile.Center - Main.screenPosition;
            float t = Reloj;
            int semilla = Semilla;
            float fade = AlphaDeAhora;
            float R = RadioLatente;
            Color blanco = new Color(255, 250, 240);
            VFXCore.AbrirAdditive();
            try
            {
                for (int k = 0; k < Chorros; k++)
                {
                    bool oeste = (k & 1) == 1;
                    int puesto = k >> 1;                                     // este: 0..4 · oeste: 0..3
                    int puestos = oeste ? Chorros / 2 : (Chorros + 1) / 2;    // 4 : 5
                    // EL CINTURÓN: reparto simétrico en ±ChorroCinturon/2 (este:
                    // −60 −30 0 30 60; oeste: −60 −20 20 60) + SU desvío de ±6°.
                    float desvio = (puesto - (puestos - 1) * 0.5f) * (ChorroCinturon / MathF.Max(1f, puestos - 1f))
                        + (-6f + 12f * VFXCore.Hash01(semilla, 500 + k, 61));
                    float ang = EjeCorona + (oeste ? MathHelper.Pi : 0f) + MathHelper.ToRadians(desvio);
                    float periodo = MathHelper.Lerp(5f, 9f, VFXCore.Hash01(semilla, 500 + k, 62));
                    float fase = VFXCore.Hash01(semilla, 500 + k, 63) * MathHelper.TwoPi;
                    float alto = MathHelper.Lerp(ChorroAltoMin, ChorroAltoMax, VFXCore.Hash01(semilla, 500 + k, 64)) * R;
                    // RESPIRA (±8 %) y se MECE (±4°, más la punta)
                    float respira = 1f + 0.08f * MathF.Sin(MathHelper.TwoPi * t / periodo + fase);
                    float mece = MathHelper.ToRadians(4f) * MathF.Sin(MathHelper.TwoPi * t / periodo * 0.7f + fase * 1.3f);
                    float r0 = R * 0.98f;
                    float r1 = alto * respira;
                    Vector2 anterior = Vector2.Zero;
                    bool hayAnterior = false;
                    for (int j = 0; j <= PuntosChorro; j++)
                    {
                        float s = j / (float)PuntosChorro;
                        float a = ang + mece * s * s;
                        Vector2 p = centro + new Vector2(MathF.Cos(a), MathF.Sin(a)) * MathHelper.Lerp(r0, r1, s);
                        if (hayAnterior)
                        {
                            Vector2 seg = p - anterior;
                            float len = seg.Length();
                            if (len > 0.05f)
                            {
                                // PUNTIAGUDO: ancho ChorroAncho·R en la base → 1,5 px en la punta
                                float ancho = MathHelper.Lerp(ChorroAncho * R, 1.5f, MathF.Pow(s, 0.8f));
                                float alfa = ChorroAlfa * fade * (1f - 0.6f * s);
                                VFXCore.Capsule((p + anterior) * 0.5f, len, ancho, MathF.Atan2(seg.Y, seg.X),
                                    VFXCore.Tint(blanco, alfa));
                            }
                        }
                        anterior = p;
                        hayAnterior = true;
                    }
                    // lo que el vuelco aditivo necesita luego: offsets respecto al
                    // centro (valen igual en pantalla que en mundo)
                    Vector2 dirPunta = new Vector2(MathF.Cos(ang + mece), MathF.Sin(ang + mece));
                    Vector2 dirBase = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                    _chorroBase[k] = dirBase * r0;
                    _chorroPunta[k] = dirPunta * r1;
                    _chorroArde[k] = fade;
                    // LA BOLSA: plasma que se suelta de la punta y se deshace
                    float periodoBolsa = MathHelper.Lerp(3f, 5f, VFXCore.Hash01(semilla, 500 + k, 65));
                    float sBolsa = (t / periodoBolsa + VFXCore.Hash01(semilla, 500 + k, 66)) % 1f;
                    _chorroBolsa[k] = dirPunta * MathHelper.Lerp(r1 * 0.92f, r1 * 1.25f, sBolsa);
                    _chorroBolsaArde[k] = MathF.Sin(MathF.PI * sBolsa) * fade;
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Chorros", exRegistro); }
            VFXCore.CerrarLoteSiAbierto();
        }

        // ── (a) LA CORONA DE BRUMA — en PANTALLA, DETRÁS del cuerpo ─────────────
        // La secuencia de lotes de BrumaNovaGiganteProyectil: cerrar el lote
        // ajeno → abrir el lote de bruma → las nubes → End → cerrar por si acaso.
        private void DibujarCorona()
        {
            Vector2 centro = Projectile.Center - Main.screenPosition;
            float t = Reloj;
            int semilla = Semilla;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                EfectoDeBruma.BeginGlow();
                for (int i = 0; i < NubesCorona; i++)
                {
                    float giro = MathHelper.Lerp(NubeGiroMin, NubeGiroMax, VFXCore.Hash01(semilla, i, 4));
                    float periodo = MathHelper.Lerp(NubePeriodoMin, NubePeriodoMax, VFXCore.Hash01(semilla, i, 5));
                    float fase = VFXCore.Hash01(semilla, i, 1) * MathHelper.TwoPi;
                    // v6.190 — LA TURBULENCIA REAL: DOS senos de frecuencias
                    // IRRACIONALES por nube (1+√2·i y su sucesor) — inconmensurables,
                    // el batido entre ellos JAMÁS repite. La distancia y el radio
                    // laten cada uno por su cuenta: la nube se acerca, se hincha,
                    // se aleja encogida… sin período detectable. La corona deja de
                    // ser un anillo giratorio y se lee PLASMA HIRVIENDO.
                    float w1 = FrecuenciaIrreducible(i, VFXCore.Hash01(semilla, i, 21) * 0.7f) * 1.9f;
                    float w2 = FrecuenciaIrreducible(i + 3, VFXCore.Hash01(semilla, i, 22) * 0.7f) * 1.9f;
                    float fase1 = VFXCore.Hash01(semilla, i, 23) * MathHelper.TwoPi;
                    float fase2 = VFXCore.Hash01(semilla, i, 24) * MathHelper.TwoPi;
                    float latidoDist = TurbDist * (MathF.Sin(w1 * t + fase1) + 0.6f * MathF.Sin(w2 * t + fase2));
                    float latidoRadio = 1f + TurbRadio * (MathF.Sin(w1 * 1.13f * t + fase2) + 0.6f * MathF.Sin(w2 * 0.87f * t + fase1));
                    // el ángulo: su puesto en la corona + el giro lento + la turbulencia suave (0,25 rad)
                    float ang = i / (float)NubesCorona * MathHelper.TwoPi + giro * t
                        + 0.25f * MathF.Sin(MathHelper.TwoPi * t / periodo + fase);
                    float dist = MathHelper.Lerp(NubeDistMin, NubeDistMax, VFXCore.Hash01(semilla, i, 2)) * Radio
                        + latidoDist * Radio;
                    float radio = MathHelper.Lerp(NubeRadioMin, NubeRadioMax, VFXCore.Hash01(semilla, i, 3)) * Radio * latidoRadio;
                    // aparece y se disuelve: el alfa respira en SU período, desfasado
                    float alfa = MathHelper.Lerp(NubeAlfaMin, NubeAlfaMax,
                        0.5f + 0.5f * MathF.Sin(MathHelper.TwoPi * t / periodo + fase));
                    Color color = Color.Lerp(new Color(255, 160, 60), new Color(255, 200, 110), VFXCore.Hash01(semilla, i, 6));
                    EfectoDeBruma.Cloud(centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist, radio, color,
                        semilla + i * 31, t, BrumaPuffs, alpha: alfa);
                }
                // v6.190 — LAS NUBES INTERMEDIAS: 4 más, DIMINUTAS Y TENUES,
                // en los huecos entre los puestos de las 10 (ángulo intermedio
                // + SU Hash01). La corona gana densidad sin opacar: radio
                // ≤ 0,3 R y alfa ≤ 0,12 — el sim comprueba que el brillo
                // integrado SIGUE bajo el 45 % del cuerpo.
                for (int j = 0; j < NubesExtra; j++)
                {
                    // el puesto intermedio: entre la nube j y la j+1 (reparto
                    // uniforme de los 4 huecos elegidos por SU hash)
                    int hueco = (int)(VFXCore.Hash01(semilla, 100 + j, 25) * NubesCorona) % NubesCorona;
                    float angMedio = (hueco + 0.5f) / NubesCorona * MathHelper.TwoPi;
                    float giro = MathHelper.Lerp(NubeGiroMin, NubeGiroMax, VFXCore.Hash01(semilla, 200 + j, 26));
                    float periodo = MathHelper.Lerp(NubePeriodoMin, NubePeriodoMax, VFXCore.Hash01(semilla, 200 + j, 27));
                    float fase = VFXCore.Hash01(semilla, 200 + j, 28) * MathHelper.TwoPi;
                    // la MISMA turbulencia inconmensurable (sucesión distinta — no
                    // heredan el latido de las grandes: cada una hierve a su aire)
                    float w1 = FrecuenciaIrreducible(j + 5, VFXCore.Hash01(semilla, j, 29) * 0.7f) * 1.9f;
                    float w2 = FrecuenciaIrreducible(j + 9, VFXCore.Hash01(semilla, j, 30) * 0.7f) * 1.9f;
                    float latidoDist = TurbDist * (MathF.Sin(w1 * t + fase) + 0.6f * MathF.Sin(w2 * t + fase * 1.7f));
                    float latidoRadio = 1f + TurbRadio * (MathF.Sin(w1 * 1.13f * t + fase * 1.7f) + 0.6f * MathF.Sin(w2 * 0.87f * t + fase));
                    float ang = angMedio + giro * t
                        + 0.25f * MathF.Sin(MathHelper.TwoPi * t / periodo + fase);
                    float dist = MathHelper.Lerp(NubeDistMin, NubeDistMax, VFXCore.Hash01(semilla, 200 + j, 31)) * Radio
                        + latidoDist * Radio;
                    float radio = NubeExtraRadioMax * Radio * (0.55f + 0.45f * VFXCore.Hash01(semilla, 200 + j, 32)) * latidoRadio;
                    float alfa = NubeExtraAlfaMax * (0.55f + 0.45f * VFXCore.Hash01(semilla, 200 + j, 33));
                    Color color = Color.Lerp(new Color(255, 160, 60), new Color(255, 200, 110), VFXCore.Hash01(semilla, 200 + j, 34));
                    EfectoDeBruma.Cloud(centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist, radio, color,
                        semilla + 977 + j * 31, t, BrumaPuffs, alpha: alfa);
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Corona", exRegistro); }
            finally
            {
                try { Main.spriteBatch.End(); } catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Corona", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }
        }

        // ── (b) EL CUERPO: el plasma de la casa + el anillo rúnico ─────────────
        private void DibujarCuerpoYAnillo()
        {
            float t = Reloj;
            float alphaMul = AlphaDeAhora;
            // v6.191 — EL DISCO MIDE RADIO DE VERDAD: DrawSunBody dibuja su disco
            // a 0,72 de la R que recibe (SunShader.fx) — se le pasa Radio/0,72.
            // El giro del plasma baja a 0,45 (el sol está quieto para mirarlo:
            // el plasma sigue vivo, pero no «corre»), y el resplandor de energía
            // se atenúa porque el disco es 2,1× más ancho que en v6.190.
            // v6.192 (T2) — SIN EL AURA GENÉRICA (la letra: «tiene como una
            //     esfera azul que lo rodea, no deberia tener una esfera azul
            //     rodeandolo»): el pase 2 de DrawSunBody (el ruido de energía
            //     a 2,72× el cuerpo con RadialShineShader) era la envolvente
            //     esférica alrededor del sol — sobre el fondo del mundo
            //     interior esa capa tenue aditiva se lee AZUL. El Sol Coronado
            //     tiene SU corona de bruma y SU anillo rúnico: el aura
            //     genérica muere aquí (los demás soles no cambian) y la
            //     CORONA PROPIA gana la presencia que queda libre.
            float radioLatente = RadioLatente;
            RenderizadorDeSolRunico.DrawSunBody(Projectile.Center - Main.screenPosition, radioLatente / DiscoSobreR, Projectile.rotation, t,
                new Color(255, 214, 110), new Color(255, 140, 40), new Color(255, 100, 30),
                new Color(255, 210, 120), new Color(255, 120, 50), new Color(150, 136, 95),
                0.45f, alphaMul, conAura: false, conBackglow: false);

            // EL ANILLO RÚNICO — el lote aditivo de la casa (Begin/FlushAdditive),
            // centro en MUNDO como las estrellas hijas (AnillosSolaresHijos).
            // SIGUE RÍGIDO (Radio fijo): el sello no late — el cuerpo respira
            // DENTRO del sello, lo rígido enmarca lo vivo.
            float a = Radio * 1.18f;
            VFXCore.Begin();
            LibreriaDeSigilos.AnilloRunico(Projectile.Center, a, a * 0.38f, -0.55f, t * 0.45f, 8, 0.8f, t, 0,
                LibreriaDeSigilos.CuerpoOro, LibreriaDeSigilos.PuntaOro, alphaMul);

            // v6.190 — LAS ESTRELLITAS DE LA CORONA: 7 destellos diminutos de
            // 4 PUNTAS (la firma de la casa — el mismo pincel del sello) que
            // parpadean en el limbo a radios 1,1–1,3 R, cada uno con SU tempo
            // Hash01. El sol CORONADO lleva su corona de estrellitas: chispas
            // fijas de firmamento alrededor del plasma. Van al MISMO lote
            // aditivo del anillo (coords de MUNDO, cero lotes extra).
            int semilla = Semilla;
            for (int e = 0; e < Estrellitas; e++)
            {
                // SU tempo: período 0,6–1,6 s y desfase propio — nunca al unísono
                float tempo = MathHelper.Lerp(0.6f, 1.6f, VFXCore.Hash01(semilla, 300 + e, 41));
                float fase = VFXCore.Hash01(semilla, 300 + e, 42) * MathHelper.TwoPi;
                float brillo = 0.35f + 0.65f * MathF.Pow(MathF.Abs(MathF.Sin(MathHelper.TwoPi * t / tempo + fase)), 3f);
                // su puesto: deriva lenta alrededor del limbo (distinta por estrella)
                float ang = VFXCore.Hash01(semilla, 300 + e, 43) * MathHelper.TwoPi
                    + (0.05f + 0.09f * VFXCore.Hash01(semilla, 300 + e, 44)) * t;
                float dist = MathHelper.Lerp(1.1f, 1.3f, VFXCore.Hash01(semilla, 300 + e, 45)) * Radio;
                float px = MathHelper.Lerp(EstrellitaPxMin, EstrellitaPxMax, VFXCore.Hash01(semilla, 300 + e, 46));
                Vector2 pos = Projectile.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist;
                // la cruz de 4 puntas: DOS quads finos cruzados (el pincel de
                // SolRunico4Puntas, a escala diminuta) + el corazón central
                Color blanco = new Color(255, 248, 225);
                Color dorado = new Color(255, 214, 120);
                float fino = MathF.Max(1.2f, 0.10f * px);
                VFXCore.Quad(pos, blanco * (0.85f * brillo * alphaMul), new Vector2(px * 2.2f, fino));
                VFXCore.Quad(pos, blanco * (0.85f * brillo * alphaMul), new Vector2(fino, px * 2.2f));
                VFXCore.Quad(pos, dorado * (0.45f * brillo * alphaMul), new Vector2(px, px));
            }
            VFXCore.FlushAdditive();
        }

        // ── (b2) LA PIEL: el retículo, las regiones y el pase ALFA (limbo,
        //      manchas, calles) — luego el pase ADITIVO (núcleos, fáculas) ──
        private void DibujarPiel()
        {
            float t = Reloj;
            int semilla = Semilla;
            float fade = AlphaDeAhora;
            float R = RadioLatente;
            Vector2 centro = Projectile.Center;
            CalcularGranos(R, t, semilla);
            CalcularRegiones(R, semilla);
            float paso = GranuloPaso * R;
            Color calle = new Color(120, 40, 10);
            Color penumbra = new Color(70, 22, 10);

            // ═══ EL PASE ALFA: lo que OSCURECE ═══
            // v6.197 — LA ESFERA «AZUL» ERA EL LIMBO NEGRO (la letra:
            //     «el sol coronado sigue teniando una esfera azul, esa
            //     esfera debe ser del mismo color que el sol coronado»):
            //     los 24 anillos del limbo y las calles usaban NEGRO crudo
            //     — sobre el cielo del mundo real ese velo oscuro esférico
            //     se lee como una ESFERA AZUL que envuelve al sol. La cura:
            //     lo que oscurece lleva el TONO DEL SOL (el naranja profundo
            //     del cuerpo), no negro — el limbo sigue oscureciendo como
            //     el Sol real, pero con SU color.
            VFXCore.Begin();
            Color negro = new Color(60, 22, 4);   // el «negro» del sol: naranja quemado
            try
            {
                // 1. EL LIMBO OSCURO: 24 anillos de Ring desde 0,76 R al borde
                for (int k = 0; k < LimboAnillos; k++)
                {
                    float f = k / (float)(LimboAnillos - 1);
                    float alfa = MathHelper.Lerp(LimboAlfaMin, LimboAlfaMax, MathF.Pow(f, LimboCurva)) * fade;
                    VFXCore.Quad(centro, VFXCore.Tint(negro, alfa),
                        VFXCore.RingQuadSize(MathHelper.Lerp(LimboDesde, 1f, f) * R), 0f, VFXCore.Ring);
                }
                // 2. LAS CALLES OSCURAS entre los gránulos (el plasma frío que baja)
                for (int c = 0; c < _celN; c++)
                {
                    // los tres vecinos «positivos» — este (1,0), noreste (1,−1) y
                    // noroeste (0,−1) —: cada calle se dibuja UNA sola vez
                    for (int v = 0; v < 3; v++)
                    {
                        int dq = (v == 2) ? 0 : 1;
                        int dr = (v == 0) ? 0 : -1;
                        int nq = _celQ[c] + dq, nr = _celR[c] + dr;
                        if (nq < -CelRango || nq > CelRango || nr < -CelRango || nr > CelRango) continue;
                        int vecino = _celIdx[nq + CelRango, nr + CelRango];
                        if (vecino < 0) continue;
                        Vector2 aP = centro + _celPos[c], bP = centro + _celPos[vecino];
                        Vector2 dir = bP - aP;
                        float len = dir.Length();
                        if (len < 1f) continue;
                        dir /= len;
                        // la calle vive mientras viven LAS DOS células que separa
                        float arde = MathF.Min(_celArde[c], _celArde[vecino]);
                        float limbo = 0.5f * (_celLimbo[c] + _celLimbo[vecino]);
                        float alfa = GranuloAlfaCalle * arde * limbo * fade;
                        if (alfa <= 0.01f) continue;
                        // va de célula a célula, metida 18 % en cada punta para no
                        // tapar el núcleo, con 3 px de solape en los nudos (los
                        // nudos, donde se juntan tres calles, son lo más oscuro)
                        float inset = len * 0.18f;
                        VFXCore.Line(aP + dir * (inset - 3f), bP - dir * (inset - 3f),
                            VFXCore.Tint(calle, alfa), paso * 0.62f);
                    }
                }
                // 3. LAS MANCHAS: en cada región activa, el PAR (umbra + penumbra)
                for (int i = 0; i < RegionesActivas; i++)
                {
                    float tam = MathHelper.Lerp(ManchaRadioMin, ManchaRadioMax, VFXCore.Hash01(semilla, 710 + i, 77)) * (R / Radio);
                    for (int lado = -1; lado <= 1; lado += 2)
                    {
                        Vector2 pos = centro + _regionCentro[i] + _regionU[i] * (lado * ParSeparacion * R * 0.5f);
                        float tamLado = tam * (lado < 0 ? 1f : 0.8f);      // la mancha precedente manda
                        // la penumbra: más ancha, rojiza, tenue; la umbra: negra y dura
                        VFXCore.Quad(pos, VFXCore.Tint(penumbra, PenumbraAlfa * fade), new Vector2(tamLado * 4.2f, tamLado * 3.8f), Projectile.rotation, VFXCore.SoftGlow);
                        VFXCore.Quad(pos, VFXCore.Tint(negro, UmbraAlfa * fade), new Vector2(tamLado * 2f, tamLado * 2f));
                    }
                }
                VFXCore.FlushAlpha();
            }
            catch (System.Exception exRegistro)
            {
                VFXCore.CerrarLoteSiAbierto();
                RegistroSistema.Fallo("SolCoronado.PielAlfa", exRegistro);
            }

            // ═══ EL PASE ADITIVO: los núcleos y las fáculas ═══
            try
            {
                VFXCore.Begin();
                Color nucleo = new Color(255, 232, 160);
                Color facula = new Color(255, 244, 210);
                for (int c = 0; c < _celN; c++)
                {
                    if (_celArde[c] <= 0.02f) continue;
                    // el núcleo llena la mitad de la célula (quad de 1,1 pasos: el
                    // brillo visible llega a ~0,5 paso)
                    VFXCore.Quad(centro + _celPos[c],
                        VFXCore.Tint(nucleo, GranuloAlfaNucleo * _celArde[c] * _celLimbo[c] * fade),
                        new Vector2(paso * 1.1f, paso * 1.1f));
                }
                for (int i = 0; i < RegionesActivas; i++)
                {
                    for (int f = 0; f < Faculas; f++)
                    {
                        // SU puesto alrededor del par, SU tamaño y SU parpadeo
                        float ang = VFXCore.Hash01(semilla, 720 + i, 80 + f) * MathHelper.TwoPi + Projectile.rotation;
                        float dist = MathHelper.Lerp(0.14f, 0.26f, VFXCore.Hash01(semilla, 720 + i, 90 + f)) * R;
                        float px = FaculaPx * (0.6f + 0.8f * VFXCore.Hash01(semilla, 720 + i, 100 + f));
                        float late = 0.55f + 0.45f * MathF.Sin(MathHelper.TwoPi * t / MathHelper.Lerp(0.8f, 2.2f, VFXCore.Hash01(semilla, 720 + i, 110 + f))
                            + VFXCore.Hash01(semilla, 720 + i, 120 + f) * MathHelper.TwoPi);
                        Vector2 pos = centro + _regionCentro[i] + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist;
                        VFXCore.Quad(pos, VFXCore.Tint(facula, FaculaAlfa * late * fade), new Vector2(px, px));
                    }
                }

                // v6.192 (T2) — EL ANILLO DE FÁCULAS DEL LIMBO (la mejora
                //     visual de la letra: «investiga mas para mejorar aun mas
                //     el aspecto visual»): 8 destellos ALARGADOS y TANGENTES
                //     al borde del disco (la firma de las fotos NASA del
                //     limbo solar — granos brillantes justo donde el disco
                //     se apaga). Es la transición LUMINOSA entre el disco y
                //     la corona: el borde deja de ser un corte duro y ARDE
                //     por puntos. Cada fácula: SU ángulo (reparto sesgado
                //     por hash, no uniforme — el limbo real no es una
                //     pulsera), SU largo (0,16–0,34 R), SU latido lento y su
                //     respiración de alfa. Con el aura genérica muerta, ESTE
                //     es el borde que mira el jugador.
                for (int f = 0; f < FaculasLimbo; f++)
                {
                    float ang = VFXCore.Hash01(semilla, 810, 130 + f) * MathHelper.TwoPi
                        + Projectile.rotation * 0.6f;
                    float largo = MathHelper.Lerp(0.16f, 0.34f, VFXCore.Hash01(semilla, 810, 140 + f)) * R;
                    float per = MathHelper.Lerp(1.6f, 3.4f, VFXCore.Hash01(semilla, 810, 150 + f));
                    float late = 0.5f + 0.5f * MathF.Sin(MathHelper.TwoPi * t / per
                        + VFXCore.Hash01(semilla, 810, 160 + f) * MathHelper.TwoPi);
                    // EL DESTECHO TANGENTE: un quad FINO girado al ángulo+90°
                    // (pegado al borde, mirando de largo a lo largo del limbo)
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * (R * 0.985f);
                    float rot = ang + MathHelper.PiOver2;
                    VFXCore.Quad(pos, VFXCore.Tint(facula, 0.42f * late * fade),
                        new Vector2(largo, MathF.Max(2.5f, R * 0.055f)), rot);
                    // su corazón: un punto brillante en el CENTRO del destello
                    VFXCore.Quad(pos, VFXCore.Tint(facula, 0.30f * late * fade), R * 0.07f);
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            {
                VFXCore.CerrarLoteSiAbierto();
                RegistroSistema.Fallo("SolCoronado.PielAditivo", exRegistro);
            }
        }

        /// <summary>El retículo de los gránulos, por frame: el desorden de cada
        /// célula (semilla), su vida (nace, arde, se apaga) y la ley del limbo.
        /// Las posiciones llevan la ROTACIÓN DIFERENCIAL (más rápida en el
        /// ecuador): la deriva de cada célula depende de su latitud.</summary>
        private void CalcularGranos(float R, float t, int semilla)
        {
            float paso = GranuloPaso * R;
            for (int c = 0; c < _celN; c++)
            {
                int q = _celQ[c], r = _celR[c];
                Vector2 baseP = _celBase[c];
                // EL DESORDEN del retículo: ±GranuloJitter·paso/2 en cada eje
                float jx = (VFXCore.Hash01(semilla, q, r * 7 + 1) - 0.5f) * GranuloJitter * paso;
                float jy = (VFXCore.Hash01(semilla, q, r * 7 + 2) - 0.5f) * GranuloJitter * paso;
                // LA ROTACIÓN DIFERENCIAL: la latitud manda (ecuador 1,25×; polo 0,75×)
                float latitud = MathF.Abs(baseP.Y);
                float deriva = Projectile.rotation + GranuloDeriva * t * (1.25f - 0.5f * MathF.Min(1f, latitud / 0.95f));
                Vector2 p = Girar(baseP * R, deriva) + Girar(new Vector2(jx, jy), deriva);
                _celPos[c] = p;
                // SU VIDA: 2,5–6 s, nace y muere en cero (seno continuo en los extremos)
                float vida = MathHelper.Lerp(GranuloVidaMin, GranuloVidaMax, VFXCore.Hash01(semilla, q, r * 7 + 3));
                float ciclo = (t / vida + VFXCore.Hash01(semilla, q, r * 7 + 4)) % 1f;
                float arde = MathF.Sin(MathF.PI * ciclo);
                // LA LEY DEL LIMBO: la célula se atenúa de 0,6 R al borde (−50 %)
                _celArde[c] = arde;
                _celLimbo[c] = 1f - 0.5f * Suave((baseP.Length() - 0.6f) / 0.4f);
            }
        }

        /// <summary>Las dos regiones activas: su ángulo, su par de manchas.</summary>
        private void CalcularRegiones(float R, int semilla)
        {
            for (int i = 0; i < RegionesActivas; i++)
            {
                float ang = VFXCore.Hash01(semilla, 700 + i, 75) * MathHelper.TwoPi + Projectile.rotation;
                _regionN[i] = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                _regionU[i] = new Vector2(-_regionN[i].Y, _regionN[i].X);
                _regionDist[i] = MathHelper.Lerp(RegionRadioMin, RegionRadioMax, VFXCore.Hash01(semilla, 700 + i, 76)) * R;
                _regionCentro[i] = _regionN[i] * _regionDist[i];
            }
        }

        // ── (c) LA CROMOSFERA VIVA: lazos de hebras, prominencias, espículas ──
        private void DibujarCromosfera()
        {
            Vector2 centro = Projectile.Center - Main.screenPosition;
            Vector2 centroMundo = Projectile.Center;
            float t = Reloj;
            int semilla = Semilla;
            float fade = AlphaDeAhora;
            float R = RadioLatente;
            Color rojo = new Color(255, 62, 50);
            Color caliente = new Color(255, 150, 120);

            // LOS HILOS van al lote directo (Capsule: los segmentos se tocan
            // borde a borde — jamás «cuentas»)
            VFXCore.AbrirAdditive();
            try
            {
                for (int i = 0; i < Lazos; i++)
                {
                    float vida = MathHelper.Lerp(LazoVidaMin, LazoVidaMax, VFXCore.Hash01(semilla, i, 7));
                    float fase = VFXCore.Hash01(semilla, i, 72);
                    float ciclo = (t / vida + fase) % 1f;
                    // EL CICLO: crece 0–0,22 · entero 0,22–0,68 · ERUPCIÓN
                    // 0,68–0,86 (se estira LazoErupcion× y se apaga) · nada 0,86–1
                    float e, estira = 1f;
                    if (ciclo < 0.22f) e = Suave(ciclo / 0.22f);
                    else if (ciclo < 0.68f) e = 1f;
                    else if (ciclo < 0.86f)
                    {
                        float er = (ciclo - 0.68f) / 0.18f;
                        e = 1f - er;
                        estira = 1f + (LazoErupcion - 1f) * er;
                    }
                    else e = 0f;
                    _lazoArde[i] = 0f;
                    if (e <= 0.01f) continue;

                    Vector2 n, u;
                    float c, d, altura;
                    if (i < RegionesActivas)
                    {
                        // el lazo nace del PAR DE MANCHAS de la región activa i
                        n = _regionN[i];
                        u = _regionU[i];
                        c = _regionDist[i];
                        d = ParSeparacion * R * 0.5f;
                        altura = MathHelper.Lerp(LazoApogeoMin, LazoApogeoMax, VFXCore.Hash01(semilla, i, 73)) * R - c;
                    }
                    else
                    {
                        int j = i - RegionesActivas;
                        int resto = Lazos - RegionesActivas;
                        float angBase = j / (float)resto * MathHelper.TwoPi
                            + VFXCore.Hash01(semilla, i, 11) * (MathHelper.TwoPi / resto) * 0.5f
                            + Projectile.rotation * 0.3f;
                        float separacion = MathHelper.Lerp(MathHelper.ToRadians(22f), MathHelper.ToRadians(40f), VFXCore.Hash01(semilla, i, 9));
                        n = new Vector2(MathF.Cos(angBase), MathF.Sin(angBase));
                        u = new Vector2(-n.Y, n.X);
                        c = R * MathF.Cos(separacion * 0.5f);
                        d = R * MathF.Sin(separacion * 0.5f);
                        altura = MathHelper.Lerp(LazoAlturaMin, LazoAlturaMax, VFXCore.Hash01(semilla, i, 8)) * R;
                    }
                    // el lazo nace a media altura y se yergue
                    float semiMenor = altura * (0.55f + 0.45f * MathF.Min(1f, e * 1.6f)) * estira;
                    Vector2 medio = centro + n * c;                            // el punto medio entre los pies
                    _lazoPieA[i] = n * c - u * d;
                    _lazoPieB[i] = n * c + u * d;

                    // LOS PIES SE ENCIENDEN POR TURNOS (las inyecciones de NASA GSFC)
                    float alterna = MathF.Sin(MathHelper.TwoPi * t * 1.3f + fase * MathHelper.TwoPi);
                    _lazoFase[i] = alterna;
                    _lazoArde[i] = e * fade;
                    // EL PLASMA QUE RECORRE el lazo (dos pasadas por ciclo, pie→ápice→pie)
                    float sFuego = (ciclo * 2f + VFXCore.Hash01(semilla, i, 74)) % 1f;
                    float phiFuego = MathF.PI * sFuego;
                    _lazoPlasma[i] = n * (MathF.Sin(phiFuego) * semiMenor) + u * (MathF.Cos(phiFuego) * d);
                    _lazoPlasmaArde[i] = MathF.Sin(phiFuego) * e * fade;

                    // LAS TRES HEBRAS: se juntan en los pies y se abren en el ápice
                    Color color = Color.Lerp(rojo, caliente, 0.3f);
                    for (int h = 0; h < LazoHebras; h++)
                    {
                        float alturaH = semiMenor * (1f - 0.10f * h);
                        float lado = (h - (LazoHebras - 1) * 0.5f) * 2.2f;
                        float sesgo = (VFXCore.Hash01(semilla, i * 10 + h, 78) - 0.5f) * 0.16f * d;
                        Vector2 anterior = Vector2.Zero;
                        bool hayAnterior = false;
                        for (int k = 0; k <= PuntosLazo; k++)
                        {
                            float s = k / (float)PuntosLazo;
                            float phi = MathF.PI * s;
                            Vector2 p = medio + u * (MathF.Cos(phi) * d + (lado + sesgo) * MathF.Sin(phi))
                                + n * (MathF.Sin(phi) * alturaH);
                            if (hayAnterior)
                            {
                                Vector2 seg = p - anterior;
                                float len = seg.Length();
                                if (len > 0.05f)
                                {
                                    // fino en los pies, grueso en el ápice; una onda de brillo corre
                                    float ancho = LazoAncho * (0.7f + 0.5f * MathF.Sin(phi));
                                    float flujo = 0.75f + 0.25f * MathF.Sin(MathHelper.TwoPi * (s * 2f - t * 0.8f) + h * 2.1f);
                                    VFXCore.Capsule((p + anterior) * 0.5f, len, ancho, MathF.Atan2(seg.Y, seg.X),
                                        VFXCore.Tint(color, LazoAlfa * e * fade * flujo));
                                }
                            }
                            anterior = p;
                            hayAnterior = true;
                        }
                    }
                }
                // LAS ESPÍCULAS: pelillos parabólicos del limbo
                Color croma = new Color(255, 150, 90);
                for (int i = 0; i < Espiculas; i++)
                {
                    float ang = (i + 0.5f * VFXCore.Hash01(semilla, 800 + i, 81)) / Espiculas * MathHelper.TwoPi + Projectile.rotation * 0.3f;
                    float periodo = MathHelper.Lerp(EspiculaPeriodoMin, EspiculaPeriodoMax, VFXCore.Hash01(semilla, 800 + i, 82));
                    float fase = VFXCore.Hash01(semilla, 800 + i, 83);
                    float alto = MathHelper.Lerp(EspiculaAltoMin, EspiculaAltoMax, VFXCore.Hash01(semilla, 800 + i, 84)) * R;
                    float s = (t / periodo + fase) % 1f;
                    // LA PARÁBOLA ASIMÉTRICA (S9): sube rápido (apogeo al 35 %), frena, cae
                    float h = s < EspiculaApogeo
                        ? MathF.Sin(MathHelper.PiOver2 * s / EspiculaApogeo)
                        : MathF.Cos(MathHelper.PiOver2 * (s - EspiculaApogeo) / (1f - EspiculaApogeo));
                    float alfa = EspiculaAlfa * MathF.Sin(MathF.PI * s) * fade;
                    if (alto <= 0.5f || alfa <= 0.02f) continue;
                    Vector2 n = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                    Vector2 pie = centro + n * (R * 0.985f);
                    float largo = alto * h;
                    if (largo < 1f) continue;
                    VFXCore.Capsule(pie + n * (largo * 0.5f), largo, 1.4f, ang, VFXCore.Tint(croma, alfa));
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronado.Cromosfera", exRegistro); }
            VFXCore.CerrarLoteSiAbierto();

            // ═══ EL VUELCO ADITIVO: los pies, el plasma, las bolsas de los chorros,
            //     la fulguración, las chispas de los arcos y la implosión del
            //     nacimiento (coords de MUNDO, el búfer de la casa) ═══
            try
            {
                VFXCore.Begin();
                Color blancoCalor = new Color(255, 245, 210);
                Color fuego = new Color(255, 170, 70);
                for (int i = 0; i < Lazos; i++)
                {
                    if (_lazoArde[i] <= 0.03f) continue;
                    float arde = _lazoArde[i];
                    float alterna = _lazoFase[i];
                    // LOS PIES: dos puntos brillantes que se encienden por turnos
                    Vector2 pieA = centroMundo + _lazoPieA[i];
                    Vector2 pieB = centroMundo + _lazoPieB[i];
                    float ardeA = 0.35f + 0.65f * (0.5f + 0.5f * alterna);
                    float ardeB = 0.35f + 0.65f * (0.5f - 0.5f * alterna);     // el pie B arde cuando calla el A
                    VFXCore.Quad(pieA, blancoCalor * (0.55f * arde * ardeA), new Vector2(9f, 9f));
                    VFXCore.Quad(pieB, blancoCalor * (0.55f * arde * ardeB), new Vector2(9f, 9f));
                    VFXCore.Quad(pieA, fuego * (0.40f * arde * ardeA), new Vector2(18f, 18f));
                    VFXCore.Quad(pieB, fuego * (0.40f * arde * ardeB), new Vector2(18f, 18f));
                    // EL PLASMA que corre por el lazo
                    if (_lazoPlasmaArde[i] > 0.03f)
                    {
                        Vector2 pos = centroMundo + _lazoPlasma[i];
                        VFXCore.Quad(pos, blancoCalor * (0.50f * _lazoPlasmaArde[i]), new Vector2(6f, 6f));
                        VFXCore.Quad(pos, fuego * (0.35f * _lazoPlasmaArde[i]), new Vector2(13f, 13f));
                    }
                }
                for (int k = 0; k < Chorros; k++)
                {
                    // LA BASE del chorro: un resplandor suave en el limbo
                    float alfaBase = 0.12f * _chorroArde[k];
                    if (alfaBase > 0.01f)
                        VFXCore.Quad(centroMundo + _chorroBase[k], blancoCalor * alfaBase, new Vector2(R * 0.9f, R * 0.9f));
                    // LA BOLSA que se suelta de la punta
                    if (_chorroBolsaArde[k] > 0.03f)
                    {
                        float tam = MathHelper.Lerp(5f, 9f, _chorroBolsaArde[k]);
                        VFXCore.Quad(centroMundo + _chorroBolsa[k], blancoCalor * (0.25f * _chorroBolsaArde[k]), new Vector2(tam, tam));
                    }
                }

                // v6.191 — LA FULGURACIÓN (UCAR): cada 3,5–5 s, sobre UNA región
                // activa (por turnos), un destello blanco de 4 puntas que sube en
                // 0,06 s y baja en 0,6 s; el primer destello espera a que el sol
                // haya nacido del todo (nF ≥ 1: nunca en t = 0).
                float periodoF = MathHelper.Lerp(FulguracionPeriodoMin, FulguracionPeriodoMax, VFXCore.Hash01(semilla, 1, 71));
                float nF = MathF.Floor(t / periodoF);
                float tF = t - nF * periodoF;                                  // segundos desde el destello
                float fl = tF < FulguracionSube
                    ? tF / FulguracionSube
                    : 1f - (tF - FulguracionSube) / FulguracionBaja;
                if (nF >= 1f && fl > 0.02f)
                {
                    fl = Suave(fl) * FulguracionAlfa * fade;
                    int regionI = (int)(nF % RegionesActivas);
                    Vector2 pos = centroMundo + _regionCentro[regionI];
                    float largo = R * 1.1f;
                    float fino = MathF.Max(1.6f, R * 0.05f);
                    Color destello = new Color(255, 252, 240);
                    VFXCore.Quad(pos, destello * (0.9f * fl), new Vector2(largo * 2f, fino));
                    VFXCore.Quad(pos, destello * (0.9f * fl), new Vector2(fino, largo * 2f));
                    VFXCore.Quad(pos, fuego * (0.55f * fl), new Vector2(R * 1.6f, R * 1.6f));
                    VFXCore.Quad(pos, blancoCalor * (0.7f * fl), new Vector2(R * 0.5f, R * 0.5f));
                }

                // v6.190 — EL NACIMIENTO POR IMPLOSIÓN: en los primeros
                // NacimientoTicks ticks, 6 trazos cortos caen hacia el centro
                // desde fuera (2,6 R) con ease-in vida² — LA RECETA DE LA CASA
                // (Efectos.Soles.SolesRunicosCarga). El sol NACE contrayéndose.
                if (Projectile.localAI[0] < NacimientoTicks)
                {
                    float prog = Projectile.localAI[0] / (float)NacimientoTicks;   // 0→1
                    for (int i = 0; i < NacimientoTrazos; i++)
                    {
                        // SU ángulo fijo de nacimiento (Hash01 — determinista)
                        float ang = VFXCore.Hash01(semilla, 400 + i, 48) * MathHelper.TwoPi;
                        // LA CONTRACCIÓN: lejos → cerca con ease-in (vida²): el tirón
                        float caida = prog * prog;
                        float desde = NacimientoDesde * Radio * (0.85f + 0.3f * VFXCore.Hash01(semilla, 400 + i, 49));
                        float dist = MathHelper.Lerp(desde, Radio * 0.9f, caida);
                        // el trazo CORTO: 12–20 px apuntando AL centro (VFXCore.Line)
                        Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                        Vector2 punta = centroMundo + dir * dist;
                        Vector2 cola = punta + dir * (12f + 8f * VFXCore.Hash01(semilla, 400 + i, 50));
                        // arde con la implosión y muere al encenderse el disco
                        float arde = (1f - prog) * (0.5f + 0.5f * MathF.Sin(MathHelper.Pi * prog));
                        VFXCore.Line(cola, punta, VFXCore.Tint(new Color(255, 210, 120), 0.8f * arde * fade),
                            2.5f + 1.5f * arde);
                    }
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro) { VFXCore.CerrarLoteSiAbierto(); RegistroSistema.Fallo("SolCoronado.Chispas", exRegistro); }
        }
    }

    /// <summary>
    /// SolCoronadoNovaProyectil — v6.190 — LA NOVA DE BRUMA DORADA del Sol Coronado.
    /// La receta de BrumaNovaGiganteProyectil a escala pequeña: la nube MADRE
    /// (el cuerpo disolviéndose) + DIEZ cúmulos que corren al borde, crecen y
    /// derivan; encima el aliento aditivo y el fogonazo; y la onda de choque con
    /// aberración cromática (LibreriaDeOndas.Shock). Radio 260 px, 40 ticks. Es
    /// cosmética: el daño lo resolvió el sol en su OnKill.
    /// v6.190 — LA LETRA: «mejora la animacion y los efectos visuales del El Sol
    /// Coronado»: (a) un ANILLO RÚNICO EXPANSIVO que crece con la onda y se
    /// desvanece con el apagón; (b) 8 MICRO-ARCOS (30–60 px) que saltan del
    /// centro hacia fuera en los primeros 12 ticks, deterministas (semilla +
    /// índice) — el estallido CHISPEA. La física del daño NO se toca (OnKill
    /// del padre ya lo resolvió).
    /// ai[0] = radio en px · ai[2] = semilla.
    /// </summary>
    public class SolCoronadoNovaProyectil : ModProjectile
    {
        public const int Radio = 260;
        public const int Vida = 40;
        private const int T_ONDA = 16;
        private const int CUMULOS = 10;

        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private float RadioNova => MathHelper.Clamp(Projectile.ai[0], 60f, 600f);

        public override void SetStaticDefaults() { Main.projFrames[Type] = 1; }

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = Vida;
            Projectile.netImportant = true;        // la pare el dueño: el alambre la lleva a todos
        }

        public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
        {
            Projectile.timeLeft = Vida;
            Projectile.velocity = Vector2.Zero;
        }

        public override void AI()
        {
            if (Main.netMode == NetmodeID.Server) return;
            float f = MathHelper.Clamp((Vida - Projectile.timeLeft) / (float)Vida, 0f, 1f);
            float arde = (1f - f) * (f < 0.15f ? f / 0.15f : 1f);
            Lighting.AddLight(Projectile.Center, 0.95f * arde, 0.70f * arde, 0.30f * arde);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ || Main.netMode == NetmodeID.Server) return false;
            try
            {
                DibujarNova();
            }
            catch (System.Exception exRegistro)
            {
                RegistroSistema.Fallo("SolCoronadoNova", exRegistro);
            }
            VFXCore.ReabrirLoteVanilla();
            return false;
        }

        private void DibujarNova()
        {
            float t = Main.GlobalTimeWrappedHourly;
            float edad = Vida - Projectile.timeLeft;
            float vida = MathHelper.Clamp(edad / Vida, 0f, 1f);
            float fadeIn = MathHelper.Clamp(vida * 5f, 0f, 1f);
            float apagon = 1f - vida;                            // se muere disolviéndose
            if (apagon <= 0.03f) return;

            float abre = 1f - (1f - vida) * (1f - vida) * (1f - vida);   // easeOutCubic
            float radioNova = MathHelper.Lerp(0.14f, 1f, abre) * RadioNova;
            float esc = RadioNova / 260f;
            int semilla = (int)Projectile.ai[2] % 97 + 11;

            Vector2 centro = Projectile.Center - Main.screenPosition;
            Color masaOro = new Color(150, 85, 20);        // el humo DORADO (oscuro: la luz la pone el estallido)
            Color masaClara = new Color(210, 140, 50);     // el ámbar del interior

            VFXCore.CerrarLoteSiAbierto();
            try
            {
                EfectoDeBruma.BeginMass();
                // LA NUBE MADRE: el cuerpo del sol disolviéndose en humo dorado.
                if (vida < 0.35f)
                {
                    float corazon = 1f - vida / 0.35f;
                    EfectoDeBruma.Cloud(centro, 110f * esc * (0.6f + 0.4f * corazon), masaOro,
                        semilla, t, 5, alpha: 0.55f * apagon * corazon);
                }
                // EL CÍRCULO EXTERIOR: diez cúmulos que corren al borde, crecen y derivan
                for (int k = 0; k < CUMULOS; k++)
                {
                    float ang = k / (float)CUMULOS * MathHelper.TwoPi + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float tamano = (70f + 60f * vida) * esc;
                    EfectoDeBruma.Cloud(pos, tamano, masaOro, semilla + 17 + k * 31, t + k * 0.53f, 3,
                        alpha: 0.58f * apagon * fadeIn);
                    EfectoDeBruma.Cloud(pos, tamano * 0.55f, masaClara, semilla + 53 + k * 31, t * 0.8f + k * 0.4f, 2,
                        alpha: 0.34f * apagon * fadeIn);
                }
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronadoNova", exRegistro); }
            finally
            {
                try { Main.spriteBatch.End(); } catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronadoNova", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }

            // EL ALIENTO dorado (la lectura nocturna: toda bruma oscura necesita
            // aliento aditivo) + el fogonazo inicial
            try
            {
                VFXCore.Begin();
                Color aliento = new Color(255, 200, 110);
                for (int k = 0; k < CUMULOS; k++)
                {
                    float ang = k / (float)CUMULOS * MathHelper.TwoPi + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = Projectile.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float late = 0.65f + 0.35f * MathF.Sin(t * 2.1f + k * 1.31f);
                    VFXCore.Quad(pos, aliento * (0.13f * apagon * fadeIn * late),
                        new Vector2(70f * esc, 70f * esc));
                }
                if (edad < 10f)
                {
                    float fogonazo = 1f - edad / 10f;
                    VFXCore.Quad(Projectile.Center,
                        new Color(255, 240, 200) * (0.65f * fogonazo * fogonazo),
                        new Vector2(200f * fogonazo * esc + 40f, 200f * fogonazo * esc + 40f));
                }

                // v6.190 — (a) EL ANILLO RÚNICO EXPANSIVO: el sello del sol se
                // abre con la onda — el MISMO AnilloRunico del padre (LibreriaDeSigilos,
                // coords de MUNDO, al MISMO buffer aditivo), con semiejes que
                // crecen con radioNova y se desvanecen con el apagón. El
                // estallido lleva la FIRMA del sello que lo parió.
                if (apagon > 0.05f && radioNova > 30f)
                {
                    float anchoA = radioNova * 0.92f;
                    LibreriaDeSigilos.AnilloRunico(Projectile.Center, anchoA, anchoA * 0.38f, -0.55f,
                        t * 0.45f + vida * 1.2f, 8, 0.8f, t, 0,
                        LibreriaDeSigilos.CuerpoOro, LibreriaDeSigilos.PuntaOro, 0.85f * apagon * fadeIn);
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro) { VFXCore.CerrarLoteSiAbierto(); RegistroSistema.Fallo("SolCoronadoNova.Aliento", exRegistro); }

            // v6.190 — (b) LOS 8 MICRO-ARCOS: chispas de plasma (VFXCore.Capsule,
            // 30–60 px) que saltan del centro hacia fuera en los PRIMEROS 12
            // ticks — deterministas (semilla + índice, Hash01: SU ángulo, SU
            // longitud, SU retardo). El estallido CHISPEA antes de disolverse
            // en bruma. Van al lote aditivo directo (AbrirAdditive), como la
            // onda de choque que los sigue.
            if (edad < 12f)
            {
                VFXCore.AbrirAdditive();
                try
                {
                    for (int i = 0; i < SolCoronadoProyectil.NovaMicroArcos; i++)
                    {
                        // SU ángulo de salto, separado del de los cúmulos (la
                        // chispa no hereda el orden del humo)
                        float ang = VFXCore.Hash01(semilla, 600 + i, 51) * MathHelper.TwoPi;
                        // SU retardo 0–5 ticks: no saltan todas a la vez
                        float retardo = VFXCore.Hash01(semilla, 600 + i, 52) * 5f;
                        if (edad < retardo) continue;
                        float s = (edad - retardo) / (12f - retardo);          // 0→1 SU vida
                        // la chispa SALTA: ease-out (rápida al salir, frena al
                        // apagarse) y arde muriendo
                        float salto = 1f - (1f - s) * (1f - s);
                        float arde = (1f - s) * (1f - s);
                        float len = MathHelper.Lerp(30f, 60f, VFXCore.Hash01(semilla, 600 + i, 53)) * esc;
                        float distPie = MathHelper.Lerp(18f, 0.55f * radioNova, salto);
                        Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                        Vector2 pie = centro + dir * distPie;
                        // la chispa se ESTIRA un poco en dirección del salto
                        Vector2 punta = pie + dir * len;
                        Color chispa = Color.Lerp(new Color(255, 240, 200), new Color(255, 180, 90),
                            VFXCore.Hash01(semilla, 600 + i, 54));
                        VFXCore.Capsule((pie + punta) * 0.5f, len, 2.2f + 1.6f * arde,
                            ang, VFXCore.Tint(chispa, 0.75f * arde * fadeIn));
                    }
                }
                catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronadoNova.MicroArcos", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }

            // LA ONDA DE CHOQUE CON ABERRACIÓN CROMÁTICA (la firma de la casa)
            float frente = edad / (T_ONDA + 6f);
            if (frente < 1f)
            {
                VFXCore.AbrirAdditive();
                try
                {
                    LibreriaDeOndas.Shock(Main.spriteBatch, centro, frente, RadioNova, new Color(255, 200, 150),
                        0.6f * (1f - frente), semilla, 10f, CaidaDeOnda.Quadratic, chromatic: true);
                }
                catch (System.Exception exRegistro) { RegistroSistema.Fallo("SolCoronadoNova.Onda", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }
        }
    }
}
