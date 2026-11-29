using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;
using AethonMod.Content.Effects.Bruma;

namespace AethonMod.Content.Projectiles.Definitivas
{
    // =====================================================================
    //  v6.59 — LA CEREMONIA DE LA IRA DE UN SER EXTERIOR (el despertar 50
    //  del grimorio — LO que consigue al final del camino).
    //
    //  LA LETRA, punto por punto:
    //  «independientemente de donde esten los minions ya sean sobre el
    //  jugador o sobre el grimorio, estos deben comenzar a girar en
    //  circulos, o sea el circulo que forman debe cerrarse en caso de
    //  que este en el jugador al inicio de la animacion, se deben elevar
    //  un poco si estan en el jugador, si estan en el libro no es
    //  necesario elevarse, entonces una vez que esten girando en circulos
    //  estos deben lanzar su ataque de rayos de perlin justo al centro
    //  del circulo, ahi se debe forma una bruma blanca y morada, se deben
    //  formas los circulos runicos, y es cuando el ataque comienza a
    //  cargar, en el momento de disparo los minion lanzan el haz hacia
    //  el enemigo al que estan apuntando en ese momento, si hay un jefe
    //  presente este siempre tendra prioridad por sobre todas las cosas»
    //
    //  LA LÍNEA DE TIEMPO (450 ticks — 7,5 segundos de ceremonia):
    //    0 ── 149  EL CÍRCULO SE CIERRA: los ojos (donde estén — el
    //              abanico del jugador SE CIERRA en corona completa,
    //              elevándose sobre el dueño; junto al libro ya giraban:
    //              el centro ES el libro) giran alrededor del centro del
    //              ritual con la VUELTA DEL RITUAL (ω 0,30→1,05 rad/s —
    //              arranca como la órbita del libro y ACELERA). La bruma
    //              blanca y morada respira y crece; los círculos rúnicos
    //              se encienden. TODO EN SILENCIO (v6.61: la creación
    //              del haz NO lleva sonidos de Terraria — ni el zap de
    //              los rayos rituales ni el compás: la ceremonia YA
    //              tiene su propia voz, la carga del RC2).
    //    12 ── 112  LOS RAYOS DE PERLIN (v6.71 — RESUCITADOS: la letra,
    //              «los minion no lanzan sus rayos perling hacia el
    //              centro para crear el haz, eso no lo debes eliminar,
    //              los minions son los responsables de la creacion del
    //              haz» — la v6.68 los mató por error creyendo que eran
    //              los rayitos de la parte inferior derecha, pero estos
    //              brazos ojo→centro viven DENTRO del disco del círculo
    //              y son LA CREACIÓN DEL HAZ): cada ojo del escuadrón,
    //              uno a uno (uno cada 10 ticks — el orden del
    //              escuadrón), dispara SU RAYO RITUAL (TruenoPerlin modo
    //              ritual: la boca SIGUE al ojo que gira, la punta
    //              clavada al centro — sostenido TODO el ritual, MUDO
    //              en la ira).
    //    · ── 450  LA ORACIÓN DEL ESCUADRÓN: los brazos de perlin
    //              alimentando el centro TODO el ritual (v6.71 — la
    //              creación del haz, INTACTA). LA BOLA DEL CORAZÓN
    //              (los chispazos al centro) MURIÓ en la v6.75 — el
    //              círculo queda limpio: bruma, soles y semilla.
    //  150 ── 449  LA CARGA: el sonido amado de la carga del RC2 suena
    //              entero (5,15 s), la implosión de soles rúnicos NACE
    //              LEJOS y cae al centro y TODO se CIÑE en los últimos
    //              45 ticks (la contracción de la casa — el parto se
    //              anuncia).
    //  450 ──────  EL DISPARO: la ceremonia MUERE y nace EL HAZ (el rayo
    //              de prueba C — EL SUEÑO, el ganador) YA EN el momento
    //              del disparo (Time = ChargeTime: la ceremonia FUE su
    //              carga), apuntando AL CURSOR del dueño y siguiéndolo
    //              TODO el lanzamiento (v6.60.2 — la letra nueva). El
    //              jugador queda LIBRE: la ira es del Ser Exterior. Y
    //              el círculo SIGUE: los ojos no vuelven a su puesto
    //              hasta que el haz MUERE (v6.60.2).
    //
    //  EL DAÑO (la letra, exacta): «el daño base del rayo que es 1000,
    //  mas el calculo correspondiente para el aumento de daño magico,
    //  mas el 50% del total del daño de invocacion» — lo calcula
    //  AtaquesCombinadosSistema.DanoDeLaIra (la cadena mágica EXACTA del
    //  clic izquierdo del Eterno sobre la base 1000 + el 50 % del rayo
    //  del ojo más despierto) y viaja en ai[1].
    //
    //  EL LORE: el grimorio ES un dios — pero no de este mundo. Es una
    //  entidad exterior, alguien que viene de fuera y puede ver otros
    //  mundos. Cuando el escuadrón entero cierra el círculo y reza al
    //  centro, lo que responde no es un arma: es la IRA de ese Alguien
    //  mirando hacia adentro — el rayo por el que el mundo entero es
    //  solo una página más.
    //
    //  SP-FIRST (el patrón de la casa): la IA completa corre en la
    //  máquina del dueño de los ojos (AtaquesCombinadosSistema.Tick solo
    //  corre en su pantalla); la ceremonia es netImportant — las demás
    //  pantallas ven el cine sincronizado.
    // =====================================================================
    public class IraSerExteriorCeremoniaProjectile : ModProjectile
    {
        /// <summary>LA TEXTURA DE CARGA (el patrón de la casa — el mismo
        /// SoftGlow del RC2): la ceremonia es 100 % procedimental (su
        /// PreDraw devuelve false: NUNCA dibuja esta textura) pero tML
        /// EXIGE una textura resuelta para cada ModProjectile al cargar
        /// — sin este override el mod entero muere en el cliente con
        /// «Recurso esperado no encontrado» (el headless no lo caza:
        /// los servers NO cargan texturas — la lección v6.60.1).</summary>
        public override string Texture =>
            "AethonMod/Content/Effects/Procedural/SoftGlow";

        /// <summary>LOS TIEMPOS: cerrar el círculo + rayos (150) · la
        /// carga (300 — la misma del RC2) · al cumplir, EL HAZ.</summary>
        private const int T_CEREMONIA = 150;
        private const int T_CARGA = 300;
        private const int T_TOTAL = T_CEREMONIA + T_CARGA;

        // v6.60.2 — LA PROPIEDAD Blanco MURIÓ con la mira al cursor:
        // ai[0] queda libre (nadie la escribe, nadie la lee).

        /// <summary>EL DAÑO DEL HAZ (ai[1] — calculado por el sistema: la
        /// base 1000 + la cadena mágica + el 50 % de invocación).</summary>
        public ref float Dano => ref Projectile.ai[1];

        /// <summary>LA EDAD del ritual (ai[2] — sincronizada: los demás
        /// cables dibujan la ceremonia con SU progreso real).</summary>
        public ref float Edad => ref Projectile.ai[2];

        // v6.60.2 — LA ÚLTIMA MIRADA MURIÓ (los campos también): el
        // rumbo de nacimiento es el CURSOR del dueño — siempre existe,
        // no hace falta recordar a nadie.

        // EL ESCUADRÓN: los whoAmI de los ojos vivos al nacer el ritual
        // (disparan sus rayos uno a uno, en orden de escuadrón).
        // v6.71 — RESUCITADOS: los minions son los responsables de la
        // CREACIÓN DEL HAZ — sus rayos de perlin al centro lo gestan.
        private readonly List<int> _ojos = new List<int>(12);
        private int _rayosLanzados = 0;

        // EL NÚCLEO BLANCO-VIOLETA de los soles del ritual (el mismo del haz).
        private static readonly Color CorazonRunico = new Color(240, 228, 255);

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.friendly = false;      // la ceremonia no daña: EL HAZ daña
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = T_TOTAL + 30;
            Projectile.netImportant = true;   // la ceremonia es de todos los cables
        }

        // ================================================================
        //  EL RITUAL VIVO — el punto que los ojos del escuadrón orbitan
        //  (la cache por frame de la casa, el patrón PosicionDelLibro).
        // ================================================================
        private static int _frameCache = -1;
        private static int _ownerCache = -1;
        private static Projectile _ritualCache = null;

        /// <summary>EL ANCLA VIVA del dueño (o null): los ojos orbitan en
        /// corona cerrada el punto que ella marca — es SU círculo.
        /// v6.60.2 — LA VUELTA SIGUE EN EL DISPARO (la letra: «estos
        /// deben seguir dando vueltas en circulos mientras el haz esta
        /// siendo lanzado y cuando termine el lanzamiento es que regresan
        /// a su posicion normal»): mientras vive, el ancla es LA
        /// CEREMONIA; muerta ella, el ancla es EL HAZ DE LA IRA mientras
        /// dispare (su boca ES el centro del círculo — el mismo punto que
        /// el escuadrón gestó). Cuando el haz muere, el ancla muere y los
        /// ojos vuelven a su formación de siempre.</summary>
        internal static Projectile RitualDe(int ownerWhoAmI)
        {
            if (_frameCache == (int)Main.GameUpdateCount && _ownerCache == ownerWhoAmI)
                return _ritualCache;
            _frameCache = (int)Main.GameUpdateCount;
            _ownerCache = ownerWhoAmI;
            _ritualCache = null;
            int tipo = ModContent.ProjectileType<IraSerExteriorCeremoniaProjectile>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.type == tipo && p.owner == ownerWhoAmI)
                {
                    _ritualCache = p;
                    break;
                }
            }
            // v6.60.2 — EL HAZ ES EL ANCLA EN EL DISPARO: la ceremonia
            // murió pero EL HAZ vive — el círculo NO se abre hasta que el
            // lanzamiento termine (la ceremonia nueva, si nace, manda: el
            // escaneo de arriba la encuentra PRIMERO).
            if (_ritualCache == null)
            {
                int tipoHaz = ModContent.ProjectileType<RayosPruebaProjectile>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p == null || !p.active || p.type != tipoHaz ||
                        p.owner != ownerWhoAmI) continue;
                    if (p.ModProjectile is RayosPruebaProjectile haz && haz.EsIra)
                    {
                        _ritualCache = p;
                        break;
                    }
                }
            }
            return _ritualCache;
        }

        // ================================================================
        //  LA IA
        // ================================================================
        public override void AI()
        {
            float edad = Edad;
            Projectile.velocity = Vector2.Zero;

            Player dueno = Main.player[Projectile.owner];
            bool duenoVivo = dueno != null && dueno.active && !dueno.dead;

            // === EL CENTRO DEL CÍRCULO (la letra): si el LIBRO está fuera
            //     cazando, el ritual vive EN el libro (los ojos ya giraban
            //     ahí — «si estan en el libro no es necesario elevarse»);
            //     si está en casa, el círculo se forma ELEVADO sobre el
            //     jugador (−100 px — «se deben elevar un poco si estan en
            //     el jugador») y el abanico trasero SE CIERRA en corona.
            //     El dueño caído: el ritual flota en su último punto — un
            //     hechizo empezado se cumple (v6.51.5).
            if (duenoVivo)
            {
                Vector2? libro = global::AethonMod.Content.Projectiles.OjoEternoMinion
                    .PosicionDelLibro(dueno);
                Vector2 objetivo = libro is Vector2 c
                    ? c
                    : dueno.MountedCenter + new Vector2(0f, -100f);
                Projectile.Center = Vector2.Lerp(Projectile.Center, objetivo, 0.18f);
            }

            // v6.60.2 — LA ÚLTIMA MIRADA MURIÓ: el rumbo del haz YA no
            // es el enemigo del escuadrón — es EL CURSOR del dueño (la
            // letra: «el haz debe apuntar a donde vaya el cursor y
            // siempre seguir el cursor»); no hay nada que recordar.

            // === EL ESCUADRÓN se reúne al nacer el ritual (los que estén
            //     — «independientemente de donde esten los minions»).
            if (edad < 2f)
            {
                _ojos.Clear();
                _rayosLanzados = 0;
                int tipoOjo = ModContent.ProjectileType
                    <global::AethonMod.Content.Projectiles.OjoEternoMinion>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p != null && p.active && p.type == tipoOjo &&
                        p.owner == Projectile.owner)
                        _ojos.Add(i);
                }
            }

            // === LOS RAYOS DE PERLIN, UNO A UNO (la letra: «una vez que
            //     esten girando en circulos estos deben lanzar su ataque
            //     de rayos de perlin justo al centro del circulo») —
            //     v6.71 RESUCITADOS: los minions son los RESPONSABLES DE
            //     LA CREACIÓN DEL HAZ, sus brazos ojo→centro lo gestan.
            //     Cada ojo dispara SU rayo ritual — la boca SIGUE al ojo
            //     que gira, la punta vive clavada al centro — sostenidos
            //     TODO el ritual (el ancla es ESTA ceremonia).
            if (Projectile.owner == Main.myPlayer && edad >= 12f && edad < 130f)
            {
                int tocados = (int)((edad - 12f) / 10f) + 1;
                while (_rayosLanzados < tocados && _rayosLanzados < _ojos.Count)
                {
                    DispararRayoRitual(_ojos[_rayosLanzados]);
                    _rayosLanzados++;
                }
            }

            float prog = MathHelper.Clamp(edad / (float)T_TOTAL, 0f, 1f);

            // === LA CARGA COMIENZA (edad 150): el SONIDO AMADO de la
            //     carga del RC2 suena ENTERO (5,15 s — calza con los 300
            //     ticks de la carga: la ceremonia SUENA como el haz que
            //     fue siempre).
            if (!Main.dedServ && edad == (float)T_CEREMONIA)
            {
                try
                {
                    Terraria.Audio.SoundEngine.PlaySound(
                        new Terraria.Audio.SoundStyle(
                            "AethonMod/Content/Sounds/RayoConcentradoCarga",
                            Terraria.Audio.SoundType.Sound)
                        { MaxInstances = 1, Volume = 1f },
                        Projectile.Center);
                }
                catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("IraSerExteriorCeremonia", exRegistro); }
            }

            // === LA LUZ: la bruma blanca y morada ALUMBRA (violeta
            //     incandescente creciendo con el ritual).
            if (!Main.dedServ)
                Lighting.AddLight(Projectile.Center,
                    (0.30f + 0.45f * prog) , (0.22f + 0.32f * prog), (0.55f + 0.45f * prog));

            // === EL MUNDO LE SOPA PARTÍCULAS (blancas y moradas
            //     convergentes — la carga del ritual de la casa).
            if (!Main.dedServ && Main.rand.NextBool(2))
            {
                float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                float lejos = Main.rand.NextFloat(90f, 260f);
                Vector2 posM = Projectile.Center +
                    new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * lejos;
                Vector2 hacia = Projectile.Center - posM;
                bool blanca = Main.rand.NextBool(3);
                Dust d = Dust.NewDustPerfect(posM,
                    blanca ? DustID.PurpleTorch : DustID.Shadowflame,
                    hacia.SafeNormalize(Vector2.Zero) * Main.rand.NextFloat(2.5f, 6f),
                    140, blanca ? new Color(230, 220, 255) : new Color(130, 70, 200), 0.9f);
                d.noGravity = true;
            }

            // v6.61 — EL COMPÁS DEL RITUAL MURIÓ (la letra: «la
            //     creacion del haz no necesita sonidos de terraria, ya
            //     tiene su propio sonido»): el tic-tac de Item122 era
            //     UN SONIDO DE TERRARIA sonando TODO el nacimiento del
            //     haz — calla entero. La ceremonia queda con SU voz
            //     propia: el SILENCIO del círculo que cierra (0-150) y
            //     LA CARGA DEL RC2 (150-450, 5,15 s — el sonido amado
            //     que calza exacto con los 300 ticks de la carga);
            //     después, el bucle del disparo. Nada de Terraria.

            // === LA EDAD SINCRONIZADA: cada medio segundo el ritual
            //     avisa SU edad (los demás cables dibujan el progreso).
            if (edad % 30f == 0f)
                Projectile.netUpdate = true;

            // === EL CUMPLIMIENTO: EL HAZ (la ceremonia FUE la carga — el
            //     haz nace YA DISPARANDO, apuntando AL CURSOR del dueño
            //     — v6.60.2, la letra nueva — y el círculo SIGUE hasta
            //     que el haz muera).
            if (edad >= (float)T_TOTAL)
            {
                LanzarElHaz();
                Projectile.Kill();
                return;
            }

            Edad = edad + 1f;
        }

        // v6.60.2 — BlancoVivo MURIÓ: nadie lee el blanco de la
        // ceremonia ya (el rumbo es del cursor — la letra nueva).

        /// <summary>EL RAYO RITUAL DE UN OJO (el modo ritual del
        /// TruenoPerlin — el patrón de LosCelebrantesRezan: la boca sigue
        /// al ojo vivo, la punta vive clavada al centro de ESTA
        /// ceremonia, sin golpe: es la oración, no el ataque). v6.71 —
        /// RESUCITADO: los rayos de perlin de los minions al centro son
        /// LA CREACIÓN DEL HAZ («los minions son los responsables de la
        /// creacion del haz por lo tanto deben lanzar sus rayos
        /// perlins»).</summary>
        private void DispararRayoRitual(int idxOjo)
        {
            Projectile ojo = Main.projectile[idxOjo];
            if (ojo == null || !ojo.active) return;
            try
            {
                Projectile.NewProjectile(ojo.GetSource_FromAI(),
                    Projectile.Center, Vector2.Zero,
                    ModContent.ProjectileType
                        <global::AethonMod.Content.Projectiles.Cosmic.TruenoPerlinProjectile>(),
                    0, 0f, Projectile.owner,
                    2f,                      // EL MODO: RITUAL (sostenido, sin golpe)
                    ojo.whoAmI * 1f,         // la boca: ESTE ojo
                    Projectile.whoAmI * 1f); // el ancla: ESTA ceremonia
            }
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("IraSerExteriorCeremonia", exRegistro); }
        }

        /// <summary>EL DISPARO — EL HAZ DE LA IRA: la ceremonia muere y
        /// nace EL RAYO DE PRUEBA C (EL SUEÑO — el ganador, intacto) YA EN
        /// el momento del disparo (Time = ChargeTime: su carga FUE la
        /// ceremonia), en el MODO IRA: boca fija en el centro del círculo,
        /// apuntando AL CURSOR del dueño (v6.60.2 — la letra nueva: «el
        /// haz debe apuntar a donde vaya el cursor y siempre seguir el
        /// cursor, creo que asi sera mejor») y el portador LIBRE. La ira
        /// se DISPARA cuando el escuadrón caza, pero se APUNTA con la
        /// mano del portador — y la persigue TODO el lanzamiento.
        /// «este ataque se considera ataque magico» — su tipo de daño es
        /// MÁGICO.</summary>
        private void LanzarElHaz()
        {
            // SOLO LA MÁQUINA DUEÑA resuelve el lanzamiento (el patrón de
            // la casa): el dueño engendra y NewProjectile sincroniza.
            if (Projectile.owner != Main.myPlayer) return;

            // v6.60.2 — EL RUMBO DE NACIMIENTO ES EL CURSOR (la letra:
            // «el haz debe apuntar a donde vaya el cursor y siempre
            // seguir el cursor, creo que asi sera mejor»): nace apuntando
            // a DONDE APUNTA EL JUGADOR y lo persigue TODO el lanzamiento
            // (el blanco-persa de la v6.59 murió con la letra nueva — la
            // ira se DISPARA cuando el escuadrón caza, pero se APUNTA con
            // la mano del portador). Esto corre SOLO en la máquina del
            // dueño (la guarda de arriba): el cursor es SU ratón.
            Vector2 rumbo = Main.MouseWorld - Projectile.Center;
            if (rumbo.LengthSquared() < 1f) rumbo = -Vector2.UnitY;
            rumbo.Normalize();

            int dano = Math.Max(1, (int)Dano);

            // EL HAZ — LA RECETA C (2 = EL SUEÑO) con Time YA EN el
            // disparo (ChargeTime): el estallido de soles MURIÓ con la
            // letra nueva (v6.60.2: nada de estrellitas en el disparo) —
            // la transición ceremonia→conducto se lee con LA IGNICIÓN del
            // segundo tick (el hitstop y el temblor: MOVIMIENTO, no luz).
            Projectile haz = Projectile.NewProjectileDirect(
                Projectile.GetSource_FromAI(),
                Projectile.Center, Vector2.Zero,
                ModContent.ProjectileType<RayosPruebaProjectile>(),
                dano, 4f, Projectile.owner,
                RayosPruebaProjectile.ChargeTime * 1f,  // Time = ChargeTime: YA DISPARA
                2f,                                      // ai[1] — legado del slot de receta (la C, la única)
                Projectile.owner * 1f);                  // el dueño

            // EL MODO IRA (viaja por SendExtraAI en el paquete del spawn):
            // boca fija en el centro del ritual + el blanco perseguido.
            if (haz.ModProjectile is RayosPruebaProjectile rp)
            {
                rp.EsIra = true;
                rp.CentroIra = Projectile.Center;
                rp.targetRotation = rumbo.ToRotation();
            }
            haz.rotation = rumbo.ToRotation();
            haz.DamageType = DamageClass.Magic;   // «se considera ataque magico»
            haz.netUpdate = true;

            // ============================================================
            //  v6.186 — EL DESTELLO DE LA IRA (la letra: «el brillo de la
            //  explosión debe sostenerse en el tiempo y debe nacer justo
            //  donde nace la ira de un ser exterior, que es en el centro
            //  del círculo que forman los minions, este destello de la
            //  explosión debe mantenerse hasta medio segundo después de que
            //  el ataque de la ira de un ser exterior acabe y además ese
            //  destello debe seguir siempre al centro del círculo de
            //  minions, debe moverse con el ataque»).
            //  Nace AQUÍ — en el centro del círculo (Projectile.Center de la
            //  ceremonia) — en el modo -4 del MiniEstallidoPet (sigue al haz
            //  de ESTA pantalla por localAI[0]: la ceremonia corre en todas
            //  las máquinas y el slot del haz es local), se sostiene en su
            //  auge mientras el haz viva y se apaga en 30 t (medio segundo)
            //  al morir el ataque. Decorativo (daño 0): el que daña es el haz.
            // ============================================================
            int destello = Projectile.NewProjectile(Projectile.GetSource_FromAI(),
                Projectile.Center, Vector2.Zero,
                ModContent.ProjectileType<global::AethonMod.Content.Projectiles.Cosmetic.MiniEstallidoPet>(),
                0, 0f, Projectile.owner, Main.rand.Next(1, 999999), -4f, 1.6f);
            if (destello >= 0 && destello < Main.maxProjectiles)
            {
                Main.projectile[destello].localAI[0] = haz.whoAmI;
                Main.projectile[destello].timeLeft = 30;   // lo refresca el modo -4 mientras el haz viva
                Main.projectile[destello].netUpdate = true;
            }
        }

        // ================================================================
        //  EL DIBUJO — vive en HazSobreElMundoSistema (encima de TODO el
        //  mundo, debajo de la interfaz): la bruma blanca y morada, los
        //  círculos rúnicos, los arcos del escuadrón, la implosión de
        //  soles y la semilla del haz que crece. El PreDraw NO dibuja
        //  nada.
        // ================================================================
        public override bool PreDraw(ref Color lightColor) => false;

        // ================================================================
        //  v6.63 — EL CÍRCULO SEGÚN LOS PROPIOS MINIONS: el centro y el
        //  radio del anillo NO los dicta el ancla — los dicta EL
        //  ESCUADRÓN (la letra: «debes usar los propios minions para
        //  saber como pocisionar los pequeños rayos electricos» y «toda
        //  la bruma solo puede estar dentro del circulo formado por los
        //  minions»): EL CENTROIDE de los ojos vivos (el centro del
        //  círculo que ellos ESTÁN formando — no el del ancla que
        //  persiguen) y su RADIO MEDIO. Con el jugador corriendo, el
        //  ancla va adelante y los ojos le siguen rezagados: el círculo
        //  VISIBLE es el de ELLOS — este es el que mandan los arcos y
        //  las brumas. (Cacheo por frame, el patrón de RitualDe: lo
        //  comparten arcos y brumas en el mismo frame de dibujado.)
        // ================================================================
        private static int _frameCirc = -1;
        private static int _ownerCirc = -1;
        private static Vector2 _centroCirc = Vector2.Zero;
        private static float _radioCirc = 0f;
        private static int _nCirc = 0;
        private static readonly Vector2[] _circPos = new Vector2[16];

        /// <summary>EL CÍRCULO DE LOS MINIONS — el centroide y el radio
        /// medio de los ojos vivos del dueño: LA VERDAD de dónde está el
        /// anillo que el escuadrón ESTÁ formando. Lo leen LOS ARCOS (sus
        /// rayitos cruzan ESE centro) y LAS BRUMAS (viven dentro de ESE
        /// anillo) — los propios minions posicionan su ceremonia.</summary>
        internal static bool CirculoDelEscuadron(int owner,
            out Vector2 centro, out float radio, out int n)
        {
            if (_frameCirc != (int)Main.GameUpdateCount || _ownerCirc != owner)
            {
                _frameCirc = (int)Main.GameUpdateCount;
                _ownerCirc = owner;
                _centroCirc = Vector2.Zero;
                _radioCirc = 0f;
                _nCirc = 0;
                int tipoOjo = ModContent.ProjectileType
                    <global::AethonMod.Content.Projectiles.OjoEternoMinion>();
                int m = 0;
                Vector2 suma = Vector2.Zero;
                for (int i = 0; i < Main.maxProjectiles && m < 16; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p == null || !p.active || p.type != tipoOjo) continue;
                    if (p.owner != owner) continue;
                    _circPos[m] = p.Center;
                    suma += p.Center;
                    m++;
                }
                if (m > 0)
                {
                    _centroCirc = suma / m;
                    float acc = 0f;
                    for (int i = 0; i < m; i++)
                        acc += Vector2.Distance(_circPos[i], _centroCirc);
                    _radioCirc = Math.Max(40f, acc / m);
                }
                _nCirc = m;
            }
            centro = _centroCirc;
            radio = _radioCirc;
            n = _nCirc;
            return n > 0;
        }

        // ================================================================
        //  v6.75 — LA BOLA DEL CORAZÓN, MUERTA (la letra: «ya puedes
        //  arreglar el código del Haz de los minions en el grimorio, ya
        //  sabes quitar esos rayitos»): el método RayitosDelCorazon
        //  (v6.66 — la bola de chispazos al centro del círculo, nacida
        //  de la letra «los pequeños rayos electricos deben
        //  concentrarce en el centro del circulo formado por los
        //  minions») MUERE ENTERO con esta versión — la sentencia que
        //  empezó con la boca del arma-C (v6.74) corona aquí: el HAZ DE
        //  LOS MINIONS queda LIMPIO de electricidad suelta. Lo que vive
        //  en el centro es LA CREACIÓN: los brazos de perlin del
        //  escuadrón (la oración que gesta el haz), la bruma del
        //  nacimiento, la implosión de soles y la semilla que crece.
        //  (El método murió con sus tres llamadas: la de ESTA ceremonia
        //  en DibujarRitual, la del haz de la Ira y la del arma-C
        //  durante la ceremonia — ambas en RayosPruebaProjectile.)
        // ================================================================

        /// <summary>EL DIBUJO COMPLETO DEL RITUAL — lo llama
        /// HazSobreElMundoSistema desde su capa de interfaz, ENCIMA de
        /// todo el mundo. Contrato de lote: entra con un lote de mundo
        /// ABIERTO y sale dejando el lote en estado vanilla válido.</summary>
        internal void DibujarRitual()
        {
            if (Main.dedServ) return;

            float edad = Edad;
            float prog = MathHelper.Clamp(edad / (float)T_TOTAL, 0f, 1f);
            // LA CONTRACCIÓN (la firma de la casa): los últimos 45 ticks
            // TODO se ciñe — el parto se anuncia, no estalla de golpe.
            float contraccion = Utils.GetLerpValue(T_TOTAL - 45f, T_TOTAL, edad, true);
            float time = Main.GlobalTimeWrappedHourly;
            int semilla = Projectile.whoAmI * 17 + 3;
            Vector2 centro = Projectile.Center;
            Vector2 posPantalla = centro - Main.screenPosition;

            // ============ LA BRUMA BLANCA Y MORADA (la letra) ============
            // BRUMAFX DE LA CASA (puffs fBm que se desgarran — jamás
            // discos lisos): una nube BLANCA (la luz del exterior) y su
            // sombra MORADA (el conjuro), creciendo con el ritual y
            // ciñéndose en la contracción.
            // v6.62 — EL TRIPLE DE BRUMA (la letra: «se crea bruma al
            //     cargar el haz, pero se crea 3 veces mas bruma que la
            //     que se crea ahora»): la nube blanca pasa de 4-10 puffs
            //     a 12-30 y la morada de 4 a 12 — LA MISMA geometría
            //     (radio, alfas, respiración) con EL TRIPLE de masa: la
            //     carga respira TRES veces más gruesa.
            // v6.63 — LA LEY DEL CÍRCULO TAMBIÉN PARA LA BRUMA (la letra:
            //     «toda la bruma solo puede estar dentro del circulo
            //     formado por los minions»): el TECHO del radio lo pone
            //     EL PROPIO ESCUADRÓN (CirculoDelEscuadron: su radio
            //     medio — la nube JAMÁS pasa del anillo: radio ≤ 0,72
            //     del círculo; los puffs de BrumaFX cubren ~1,3× su
            //     radio — así NADA asoma fuera). El TRIPLE de masa
            //     vive CONCENTRADO dentro.
            // v6.67 — LA CUNA VIVE EN EL NACIMIENTO (la letra: «tambien
            //     puedes tomar como posicion las mismas brumas del lugar
            //     de nacimiento»): el CENTRO de la nube YA NO es el
            //     centroide de los ojos (viajaba CON la manada mientras
            //     el círculo cerraba y quedaba DESCENTRADA del punto que
            //     la ceremonia gesta) — es EL PUNTO DE NACIMIENTO del
            //     haz: la MISMA posición de los rayitos, de los puestos
            //     del círculo y del haz que nacerá. BRUMAS = RAYITOS =
            //     NACIMIENTO: UN SOLO PUNTO, desde el tick 0.
            try
            {
                bool hayCirculo = CirculoDelEscuadron(Projectile.owner,
                    out Vector2 centroMin, out float radioMin, out int nMin);
                // v6.89 — LA BRUMA LLENA EL CÍRCULO (la letra: «esa bruma
                //     del centro debe ocupar todo el interior del circulo
                //     de minions, o mejor dicho, todo el interior del
                //     primer anillo runico interior del ataque del haz»):
                //     EL TECHO ya NO es el 0,72 del radio del escuadrón —
                //     lo pone EL ANILLO ÍNTIMO de la corona (AroIntimo =
                //     2,02 × rCorona): la nube crece hasta LLENAR su
                //     interior (margen del 6 % para que el aro respire
                //     por encima de la nube) y las TRES capas se
                //     reparten el disco (1,00 · 0,75 · 0,50) — el centro
                //     queda LLENO de bruma de borde a borde.
                float rCoronaTecho = MathHelper.Lerp(70f, 26f, MathF.Pow(prog, 0.8f));
                float techo = 0.94f * 2.02f * rCoronaTecho;   // el interior del anillo íntimo
                float radioCuna = MathHelper.Lerp(28f, techo, prog)
                    * (1f - 0.55f * contraccion);
                Vector2 nubeScr = posPantalla;   // EL PUNTO DE NACIMIENTO (dondel haz nacerá)
                // v6.89 — LA MASA DEL LLENADO: los puffs escalan con el
                //     radio (una nube de 130 px lleva el TRIPLE de masa
                //     que una de 40) — el interior HIERVE de bruma.
                int puffsBlanca = Math.Clamp((int)(radioCuna * 0.42f), 16, 80);
                int puffsMorada = Math.Max(10, puffsBlanca / 2);
                int puffsVientre = Math.Max(8, puffsBlanca / 4);
                VFXCore.CerrarLoteSiAbierto();
                BrumaFX.BeginMass();
                BrumaFX.Cloud(nubeScr, radioCuna, new Color(205, 195, 238),
                    semilla, time,
                    puffsBlanca,
                    alpha: 0.30f + 0.42f * prog + 0.14f * contraccion);
                BrumaFX.Cloud(nubeScr + new Vector2(0f, -radioCuna * 0.2f),
                    radioCuna * 0.75f, new Color(86, 44, 150),
                    semilla + 29, time * 0.85f, puffsMorada,
                    alpha: 0.26f + 0.34f * prog + 0.10f * contraccion);
                // v6.76 — EL VIENTRE DE LA BRUMA (v6.89: ahora ×0,50 —
                //     el DISCO entero cubierto): la capa interior MÁS
                //     BLANCA en el punto exacto dondel haz nacerá.
                BrumaFX.Cloud(nubeScr, radioCuna * 0.50f, new Color(226, 218, 250),
                    semilla + 57, time * 1.25f, puffsVientre,
                    alpha: 0.24f + 0.32f * prog + 0.12f * contraccion);
            }
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("IraSerExteriorCeremonia", exRegistro); }
            finally
            {
                try { Main.spriteBatch.End(); } catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("IraSerExteriorCeremonia", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }

            // ============ LOS CÍRCULOS RÚNICOS (la letra) ============
            // LA CORONA DEL HAZ (CoronaConjuro con la MISMA paleta del
            // conducto — la cura de la transparencia de la v6.59: nace al
            // 55 % y madura al 100 %, VISIBLE desde el primer tick).
            {
                float numP = MathF.Pow(prog, 0.8f);
                float breathe = 1f + 0.04f * MathF.Sin(time * 5.1f);
                float rCorona = MathHelper.Lerp(70f, 26f, numP) * breathe;
                try
                {
                    OrbitaLib.AbrirAdditive();
                    OrbitaLib.CoronaConjuro(posPantalla, rCorona, time,
                        alphaMul: 0.55f + 0.45f * prog, glyphMul: 1.8f,
                        blanco: Color.Lerp(
                            RayosPruebaProjectile.ColorConjuro(semilla + 6f),
                            new Color(255, 246, 255), 0.58f),
                        dorado: RayosPruebaProjectile.ColorConjuro(semilla + 18f),
                        violeta: RayosPruebaProjectile.ColorConjuro(semilla + 30f));
                    OrbitaLib.CerrarBatch();
                }
                catch
                {
                    VFXCore.CerrarLoteSiAbierto();
                }
                VFXCore.ReabrirLoteVanilla();
            }

            // ============ v6.75 — LA BOLA DEL CORAZÓN, MUERTA EN LA
            // ============ CEREMONIA (la letra: «ya puedes arreglar el
            // ============ código del Haz de los minions en el grimorio,
            // ============ ya sabes quitar esos rayitos»): la bola de
            // ============ chispazos al centro del círculo (la llamada
            // ============ de RayitosDelCorazon que vivía aquí TODO el
            // ============ ritual) MUERE — el círculo queda LIMPIO: la
            // ============ creación del haz la cuentan los brazos de
            // ============ perlin del escuadrón, la bruma, los soles y
            // ============ la semilla. NADA MÁS.

            // ============ LA IMPLOSIÓN DE SOLES DE LA CARGA ============
            // (desde que el círculo cerró: los soles rúnicos NACEN LEJOS y
            // caen al centro — LA CARGA AMADA del RC2, con el núcleo
            // blanco-violeta que aviva sin leerse amarillo.)
            VFXCore.CerrarLoteSiAbierto();
            VFXCore.Begin();
            try
            {
                if (edad > 100f)
                {
                    float progCarga = Utils.GetLerpValue(100f, T_TOTAL, edad, true);
                    HazConcentradoLib.SolesRunicosCarga(centro,
                        progCarga, time,
                        radioLejos: 320f, radioVar: 200f, corazon: 0.5f,
                        colorCorazon: CorazonRunico);
                }

                // === v6.76 — LA ESFERA DEL NACIMIENTO (la letra:
                //     «tambien quiero que en el punto del centro donde
                //     nace el haz pongas un brillo, una pequeña esfera
                //     de luz brillando con intensidad»): EL CORAZÓN
                //     LUMINOSO del ritual — núcleo blanco incandescente
                //     + manto cálido + halo blanco-violeta, LATIENDO
                //     (~1 Hz) — creciendo con la carga (6→15 px) en el
                //     punto EXACTO dondel haz nacerá: la fuente de
                //     luz que la ceremonia gesta. ===
                {
                    float lateE = 0.72f + 0.28f * MathF.Sin(time * 6.4f);
                    float rE = MathHelper.Lerp(6f, 15f, prog * prog);
                    float creceE = 0.30f + 0.70f * prog;
                    // === v6.77 — LA CURA DEL client.log (la letra:
                    //     «tambien parece que hubo algun error»): la esfera
                    //     dibujaba con Main.spriteBatch DIRECTO justo
                    //     después de CerrarLoteSiAbierto — con el lote
                    //     CERRADO el Draw lanzaba «Begin has not yet been
                    //     called» (la Excepción silenciosa del log, 4
                    //     veces en la partida) y la esfera JAMÁS se
                    //     dibujó. AHORA viaja en EL PIPELINE DE QUADS de
                    //     la casa: VFXCore.Quad la encola (coords de
                    //     mundo, escala en px finales — la MISMA
                    //     matemática) y el FlushAdditive de abajo la
                    //     vuelca ADITIVA junto a los soles y la semilla
                    //     — el corazón luminoso NACE de verdad,
                    //     brillando con intensidad. ===
                    VFXCore.Quad(centro,
                        new Color(214, 196, 255) * (0.30f * lateE * creceE),
                        new Vector2(rE * 3.2f, rE * 3.2f));
                    VFXCore.Quad(centro,
                        new Color(246, 238, 255) * (0.55f * lateE * creceE),
                        new Vector2(rE * 1.8f, rE * 1.8f));
                    VFXCore.Quad(centro,
                        new Color(255, 252, 255) * (0.85f * lateE * (0.25f + 0.75f * prog)),
                        new Vector2(rE, rE));
                }

                // === v6.89 — EL PUNTO DE LUZ (la letra: «y justo en el
                //     centro donde nace el haz debe de haber un punto de
                //     luz»): LA CHISPA EXACTA del nacimiento — un punto
                //     blanco de 2-4 px con SU micro-flare en cruz, latiendo
                //     al doble del compás de la esfera y AVIVÁNDOSE con la
                //     carga: la fuente puntual que la esfera viste (la
                //     esfera es el halo; ESTO es el punto). ===
                {
                    float lateP = 0.78f + 0.22f * MathF.Sin(time * 8.6f);
                    float rP = 2.2f + 1.8f * prog;
                    float creceP = 0.30f + 0.70f * prog;
                    VFXCore.Quad(centro,
                        new Color(236, 228, 255) * (0.60f * lateP * creceP),
                        new Vector2(rP * 8.0f, rP * 1.15f));
                    VFXCore.Quad(centro,
                        new Color(236, 228, 255) * (0.60f * lateP * creceP),
                        new Vector2(rP * 1.15f, rP * 8.0f));
                    VFXCore.Quad(centro,
                        new Color(255, 253, 255) * (0.95f * lateP * (0.25f + 0.75f * prog)),
                        new Vector2(rP, rP));
                }

                // LA SEMILLA DEL HAZ: la estrella de 4 puntas que CRECE en
                // el centro — lo que la ceremonia está gestando, lista
                // para el estallido del disparo.
                float progSemilla = Utils.GetLerpValue(30f, T_TOTAL, edad, true);
                if (progSemilla > 0.05f)
                {
                    float late = 0.60f + 0.40f * MathF.Sin(time * 9.3f);
                    HazConcentradoLib.SolRunico4Puntas(centro,
                        8f + 22f * progSemilla * progSemilla,
                        late * (0.35f + 0.65f * progSemilla),
                        corazon: 0.5f, colorCorazon: CorazonRunico);
                }
            }
            catch { VFXCore.CerrarLoteSiAbierto(); }
            VFXCore.FlushAdditive();
            VFXCore.ReabrirLoteVanilla();

            VFXCore.RestaurarLoteVanilla();
        }
    }
}
