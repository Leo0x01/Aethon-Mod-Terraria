using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using AethonModPrueba.Content.Systems;
using AethonModPrueba.Content.VFX;
using static Terraria.ModLoader.ModContent;

namespace AethonModPrueba.Content.Projectiles.Definitivas
{
    // ======================================================================
    //  DevoracionEterna — v6.118 — EL FESTÍN DEL PORTADOR.
    //
    //  LA LETRA DEL USUARIO: «La animación de la devoración esta mal
    //  hecha, la animacion correcta seria la misma que usa el grimorio
    //  para jefe, asi que borra esta animacion donde el libro se parte,
    //  esta mal, lo que debes hacer es usar la misma animacion que el
    //  grimorio usa para devorar a los jefes y solo enviar al jugador al
    //  nuevo mundo cuando el jugador entre a la boca del grimorio».
    //
    //  LA CURA v6.118 — EL CALCO DEL CINE DE LOS JEFES: LAS DOS TAPAS DE
    //  LA v6.117 MURIERON (el libro partido por el lomo, el disco del
    //  vacío con su aro dorado — todo el andamiaje borrado). La
    //  devoración del portador ES AHORA LA MISMA PELÍCULA DEL FESTÍN DE
    //  `PrimeraCenaProyectil` — la letra exacta del calco:
    //   · EL LIBRO DE VERDAD (DibujarElLibro del festín): el sprite REAL
    //     del Grimorio del Eterno que CRECE ×2,6, se inclina hacia su
    //     presa, abre EL PÁRPADO MEDIO mientras come — y SU IRIS DORADO
    //     MIRA FIJO AL PORTADOR con el recorte que respira al masticar
    //     (CicloMasticar) — al tragárselo, EL LIBRO SE CIERRA DE UN
    //     GOLPE (el párpado Cerrado + el chasquido + la onda).
    //   · LA SOMBRA DE LA PÁGINA (la cadena LibreriaDeSombras del festín):
    //     el charco bajo el libro, EL CUERPO VIVO (ColumnaViva + Masa
    //     fusiforme), DOS CAPAS de bruma de columna, LOS OJOS que se
    //     abren a lo largo del cuerpo y MIRAN a la presa, LA CABEZA DE
    //     BRUMA (la boca moderna) y EL DEVORADOR — la cobertura total
    //     (la elipse del CUERPO DEL JUGADOR, la nueva sobrecarga Player
    //     de LibreriaDeSombras) que lo envuelve y SE LO INHALA.
    //   · EL CERCO: LA TRIPLE CORONA DE CONJURO (LibreriaDeOrbitas) aprisiona al
    //     portador + LOS ANILLOS RÚNICOS DE LOS SOLES (LibreriaDeSigilos) — y al
    //     trago ENTEROS se deslizan DENTRO de la boca del libro.
    //   · LA CORRIENTE Y LAS ALMAS: la bruma corre del preso a la boca y
    //     las almas (ojos blancos) vuelan al libro.
    //
    //  LA PUERTA VIVE EN LA BOCA: el viaje YA NO lo dispara un
    //  temporizador — SOLO la COLISIÓN del jugador con el RECTÁNGULO DE
    //  LA BOCA del grimorio (el patrón Hitbox.Intersects de las sombras
    //  de página de la casa). El portador ES ARRASTRADO (controles
    //  congelados + el lerp espiral de siempre, hacia la BOCA) y al
    //  ENTRAR: el estallido de páginas, el rugido, EL MUNDO SE LLENA DE
    //  BRUMA (el faro de OnPostDraw tapa también la carga) y la puerta
    //  gira detrás de la inundación llena.
    //
    //  LO QUE SE CONSERVA (si funciona, no se toca): la red de
    //  seguridad del OnKill (nadie invisible ni atrapado), Tragado →
    //  hideEntirePlayer (JugadorDeFragmentos.ModifyDrawInfo), el faro
    //  (SubmundoGrimorio.BrumaFaro) y su retirada de 0,7 s al llegar.
    // ======================================================================
    public class DevoracionEterna : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        // === LOS TIEMPOS DE LA CASA (el festín del portador, ~4 s + LA
        //     MARCHA — v6.124: el grimorio SE VA AL MUNDO INTERIOR tras
        //     el trago: el iris se abre, el libro ESPIRALA dentro de SÍ
        //     MISMO y el iris se cierra — la puerta gira detrás del teatro) ===
        private const int TNace = 26;        // el libro despierta y CRECE
        private const int TSello = 30;       // el cerco cierra sobre la presa
        private const int TSombra = 40;      // la sombra de la página brota
        private const int TFestin = 60;      // la boca mastica desde la llegada
        private const int TDesiste = 300;    // la red: sin trago, se disuelve
        private const int TTrasTragoCierre = 10;   // tras ENTRAR: el libro se cierra
        private const int TTrasTragoIris = 26;     // el iris se abre (el ojo del libro)
        private const int TTrasTragoEspiral = 30;  // el libro espirala dentro de sí
        private const int TTrasTragoPuerta = 74;   // tras TODO el teatro: la puerta gira
        private const int TTrasTragoMuerte = 86;   // tras ENTRAR: el poso muere
        // v6.132 — EL AVALANZAMIENTO (la letra: «se avalanza al jugador,
        // tocandolo»): tras la emboscada de la sombra (26 ticks de
        // lectura — el charco que APRESA), el libro ROMPE su ancla y CAE
        // sobre su presa QUIETA. La cacería inversa v6.124 (el plan B de
        // los 2 s) muere: el avalanzamiento ES el acto central desde el
        // diseño.
        private const int TVueloLibro = 26;  // tras la emboscada → el libro SE AVALANZA

        /// <summary>
        /// ¿El portador ya está DENTRO de la boca? (la casa lo consulta en
        /// JugadorDeFragmentos.ModifyDrawInfo para ocultarlo del dibujado: la presa
        /// tragada no flota sobre el libro cerrado).
        /// </summary>
        public static bool Tragado;

        // v6.129 — LA VENTANA «Arrastrando» Y DevoracionCosmeticosSistema
        // MURIERON (la letra: «quita eso ya que no hace diferencias y todo
        // lo que el jugador usa está separado del jugador cuando es
        // devorado… la primera vez que se puso la mecanica de que el
        // grimorio del eterno devore al jugador esta animacion estaba
        // correcta, asi que investiga como funcionaba la primera vez»).
        // LA AUTOPSIA (leída contra la v6.117 — la primera versión que el
        // usuario aprobó): los halos cosméticos NUNCA se dibujan desde su
        // propia posición de proyectil — todos dibujan desde el CUERPO
        // VIVO del dueño en su PreDraw (AureolaAlasAurora llama a
        // LibreriaDeAlasAurora.Dibujar(val, …) que lee pl.MountedCenter y
        // pl.fullRotation EN EL MISMO dibujado): PEGAR pr.Center era
        // pegar NADA — por eso «no hace diferencias». Y lo que SEPARABA
        // las alas del cuerpo era EL PLEGADO v6.126-127: apenas empezaba
        // el arrastre, las alas se contraían (Spread→0 a toda prisa) y
        // DESAPARECÍAN mientras el cuerpo seguía viajando = «todo lo que
        // el jugador usa está separado del jugador».
        // LA PRIMERA VEZ (v6.117): el festín arrastraba al jugador con el
        // lerp suave + fullRotation de siempre y los cosméticos viajaban
        // TAL CUAL — las alas ABIERTAS girando CON el cuerpo (la librería
        // aplica la rotación del cuerpo) — y al trago TODO desaparecía
        // JUNTO (hideEntirePlayer + los halos apagados por el Tragado:
        // el mismo «en su conjunto» de la letra v6.126). ESO es lo que
        // vive: nada de pegamentos, nada de plegados — el arrastre de
        // siempre y TODO desapareciendo junto en el trago.
        public static bool Devorando(int whoAmI)
        {
            if (whoAmI < 0) return false;
            int tipo = ModContent.ProjectileType<DevoracionEterna>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.type == tipo && p.owner == whoAmI)
                    return true;
            }
            return false;
        }

        // ================================================================
        //  v6.131 — EL PEGUE DEL FESTÍN (la letra: «el jugador se mueve
        //  hacia arriba, pero todos sus items cosmeticos quedan en la
        //  misma posicion, es como que dentro del codigo estas tomando
        //  solo al jugador, pero no a lo que lleva equipado, debes tomar
        //  al jugador completo para la animacion de devorar»).
        //
        //  LA AUTOPSIA: el arrastre mueve al jugador con un lerp que
        //  ACELERA (k 0,045→0,12 — hasta ~12 px/t cerca de la boca), pero
        //  el SÉQUITO lo sigue con leyes suaves que se VEN arrastradas:
        //  · LOS OJOS Y LAS CUCHILLAS: la ley del planeo (tope 9-13 px/t
        //    + lerp 0,18-0,35) persigue el PUESTO móvil — con el ancla a
        //    12 px/t el círculo entero se queda ATRÁS (la misma queja de
        //    la v6.77 de los ojos con el haz, ahora en el festín).
        //  · EL BRILLO SOLAR: dibuja desde SU Projectile.Center (pegado
        //    al dueño en SU tick de AI — un tick de retraso constante).
        //  · EL ANILLO DORSAL: usa la espalda del dueño SIN la rotación
        //    del festín — el cuerpo GIRA (fullRotation) y el anillo no.
        //  LA CURA es la ley v6.77 de los ojos (EL PEGUE AL ANCLA),
        //  generalizada: TODO lo que sigue al portador HEREDA el
        //  movimiento del CUERPO COMPLETO durante el festín — los ojos y
        //  cuchillas saltan el tope (pegue rígido), el brillo y el
        //  anillo leen el delta de ESTE frame. El festín es del jugador
        //  ENTERO: cuerpo, alas, séquito y joyas suben JUNTOS a la boca.
        // ================================================================

        /// <summary>El movimiento del portador en ESTE tick del festín
        /// (el delta que TODO su séquito hereda — el pegue v6.77 de los
        /// ojos, generalizado al festín entero).</summary>
        public static Vector2 DeltaDelFestin = Vector2.Zero;

        /// <summary>¿El festín está ARRASTRANDO a ESTE jugador? (el
        /// séquito lo consulta para pegarse al cuerpo completo).</summary>
        public static bool ArrastrandoA(int whoAmI) => Devorando(whoAmI) && !Tragado;

        /// <summary>EL PEGUE: aplica el delta del festín a un proyectil
        /// del séquito (posición += delta — el cuerpo completo viaja
        /// RÍGIDO). Devuelve true si aplicó.</summary>
        public static bool PegarAlFestin(Projectile pr, int owner)
        {
            if (pr == null || !pr.active || !ArrastrandoA(owner)) return false;
            Vector2 d = DeltaDelFestin;
            if (d == Vector2.Zero) return true;   // arrastre aún quieto: nada que heredar
            pr.position += d;
            return true;
        }

        // === LAS TEXTURAS DEL FESTÍN (la familia del ojo — las mismas del
        //     cine de jefes, NADA de libros partidos) ===
        private static Texture2D _texLibro;     // el cuerpo: el ítem Grimorio del Eterno
        private static Texture2D _texMedio;     // el párpado MEDIO (comiendo)
        private static Texture2D _texCerrado;   // el párpado CERRADO (el portazo)
        private static Texture2D _texIris;      // el iris dorado (la mirada)
        private static bool _texturasProbadas;

        private bool _entregado;
        private bool _estallo;          // EL TRAGO ya ocurrió
        private float _tTrago;          // el tick exacto del trago
        private float _disuelve;        // la red de despedida (sin trago)

        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = 1;
        }

        public override void SetDefaults()
        {
            Projectile.width = 120;
            Projectile.height = 200;
            Projectile.friendly = false;      // SIN DAÑO — la letra
            Projectile.damage = 0;
            Projectile.penetrate = -1;
            Projectile.timeLeft = TDesiste + TTrasTragoMuerte + 10;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
        }

        public override bool? CanDamage() => false;
        public override bool ShouldUpdatePosition() => false;

        /// <summary>EL LIBRO: anclado sobre el punto del uso, meciéndose.</summary>
        private Vector2 PosLibro => Projectile.Center + new Vector2(0f, -140f) +
            new Vector2(0f, MathF.Sin(Main.GlobalTimeWrappedHourly * 1.6f) * 5f);

        /// <summary>
        /// LA BOCA DEL GRIMORIO (la fórmula del festín de jefes): el punto
        /// a 14 px del libro, ENFRENTE de la presa — ahí vuelan las almas
        /// y ahí espera EL RECTÁNGULO que traga.
        /// </summary>
        private Vector2 BocaDelLibro(Vector2 presa)
        {
            Vector2 d = presa - PosLibro;
            return PosLibro + (d.LengthSquared() > 4f ? Vector2.Normalize(d) : Vector2.UnitY) * 14f;
        }

        /// <summary>EL RECTÁNGULO DE LA BOCA (el gatillo del viaje): generoso
        /// a la escala del libro crecido (~×2,2) — la presa ENTRA, no roza.</summary>
        private Rectangle RectBoca(Vector2 boca, float esc)
        {
            float lado = MathHelper.Clamp(64f * (esc / 2.2f), 52f, 84f);
            return new Rectangle((int)(boca.X - lado * 0.5f), (int)(boca.Y - lado * 0.5f),
                (int)lado, (int)lado);
        }

        public override void AI()
        {
            float t = Projectile.ai[0];
            Projectile.ai[0] = t + 1f;
            Projectile.velocity = Vector2.Zero;
            DeltaDelFestin = Vector2.Zero;   // v6.131 — el delta nace limpio cada tick

            Player p = Main.player[Projectile.owner];
            bool dueñoVivo = p != null && p.active && !p.dead;
            Vector2 libro = PosLibro;

            // === LA RED DEL DESISTIMIENTO: sin trago a los TDesiste, el
            //     grimorio SE DISUELVE (nadie viaja sin ENTRAR a la boca —
            //     la letra) y el OnKill devuelve controles y limpieza ===
            if (_disuelve > 0f)
            {
                _disuelve += 1f / 30f;
                if (_disuelve >= 1f)
                {
                    Projectile.Kill();
                    return;
                }
            }
            else if (t >= TDesiste)
            {
                _disuelve = 0.01f;
            }

            // ==================================================================
            //  v6.132 — LA COREOGRAFÍA NUEVA, DESDE CERO (la letra: «la
            //  animacion debes rehacerla desde 0, y ya que para que vaya
            //  al mundo interior necesita tocar el grimorio, haz
            //  simplemente que sea el grimorio quien toque al jugador, al
            //  jugador no lo muevas de donde estar, el grimorio lo
            //  atrapa con la sombra de la pagina, y se avalanza al
            //  jugador, tocandolo de esa forma»):
            //    · EL JUGADOR NO SE MUEVE — ni lerp, ni espiral, ni
            //      fullRotation: SOLO los controles congelados (la presa
            //      QUIETA — y sus cosméticos con él: cero separación
            //      posible, la queja v6.131 muere de raíz).
            //    · LA SOMBRA DE LA PÁGINA LO APRESA (TSombra→): el
            //      charco bajo sus pies SUBE por su cuerpo — la sombra
            //      VIVA lo envuelve hasta el pecho (el atrapado se lee).
            //    · EL GRIMORIO SE AVALANZA: tras la emboscada de la
            //      sombra (TVueloLibro), el libro ROMPE su ancla y CAE
            //      sobre su presa — la boca llega hasta el jugador y LO
            //      TOCA (el rectángulo de la boca contra su hitbox — el
            //      contacto ES el trago).
            // ==================================================================
            if (dueñoVivo && p.whoAmI == Main.myPlayer && _disuelve <= 0f)
            {
                // LA PRESA QUIETA: solo los controles mueren (el cuerpo y
                // TODO lo que lleva quedan DONDE ESTÁN — la letra).
                p.controlLeft = false;
                p.controlRight = false;
                p.controlUp = false;
                p.controlDown = false;
                p.controlJump = false;
                p.controlUseItem = false;
                p.controlUseTile = false;
                if (Projectile.ai[0] >= TSombra)
                {
                    p.velocity.X *= 0.60f;         // derrapa apenas: la sombra lo frena
                    if (Projectile.ai[0] > TSombra + 14) p.velocity = Vector2.Zero;
                    p.gravDir = 1f;
                    p.maxFallSpeed = 0f;
                }
            }

            // === EL GRIMORIO SE AVALANZA (v6.132 — el acto central): tras
            //     la emboscada de la sombra, el libro ABANDONA su ancla y
            //     CAE sobre su presa — cada vez más decidido, con el
            //     aleteo del despegue y su estela de páginas ===
            if (dueñoVivo && Projectile.ai[0] >= TSombra + TVueloLibro && !_estallo && _disuelve <= 0f)
            {
                Vector2 posLibro = PosLibro;
                Vector2 hacia = p.Center - posLibro;
                float dist = hacia.Length();
                Vector2 dirLibro = dist > 0.01f ? hacia / dist : Vector2.UnitY;

                // EL OBJETIVO DEL CENTRO: la BOCA del libro PUESTA EN el
                // jugador (la boca a 14 px del libro hacia la presa).
                Vector2 centroObjetivo = p.Center - dirLibro * 14f + new Vector2(0f, 140f);

                // EL VUELO: arranca suave y se decide (0.05 → 0.24 en ~40 t
                // — el libro se AVALANZA: cae sobre su presa de golpe).
                float v = MathHelper.Clamp(
                    (Projectile.ai[0] - (TSombra + TVueloLibro)) / 40f, 0f, 1f);
                float kv = 0.05f + 0.19f * v * v;
                Projectile.Center = Vector2.Lerp(Projectile.Center, centroObjetivo, kv);

                // EL DESPEGUE: el aleteo del libro que rompe su ancla (UNA
                // sola vez) + la onda del conjuro.
                if (Projectile.ai[0] == TSombra + TVueloLibro && !Main.dedServ)
                {
                    Terraria.Audio.SoundEngine.PlaySound(
                        Terraria.ID.SoundID.Item113.WithPitchOffset(-0.4f), posLibro);
                    LibreriaDeOndas.Kick(3f, 10);
                }
                // LA ESTELA DEL AVALANZAMIENTO: páginas doradas del libro a
                // la presa (la caída del ave de rapiña).
                if (!Main.dedServ && Main.netMode != 2 && Main.rand.NextBool(2))
                {
                    Dust d = Dust.NewDustPerfect(posLibro + Main.rand.NextVector2Circular(30f, 22f),
                        Terraria.ID.DustID.Enchanted_Gold,
                        -dirLibro * Main.rand.NextFloat(1.5f, 4f) +
                        new Vector2(0f, Main.rand.NextFloat(-0.6f, 0.6f)),
                        180, new Color(255, 226, 150), Main.rand.NextFloat(0.7f, 1.2f));
                    d.noGravity = true;
                    d.fadeIn = 0f;
                }
            }

            // === LA PUERTA ES EL TOQUE (v6.132 — la letra: «que sea el
            //     grimorio quien toque al jugador»): la boca del libro
            //     AVALANZADO contra el hitbox de la presa quieta — el
            //     CONTACTO ES el trago ===
            if (dueñoVivo && !_estallo && _disuelve <= 0f && Projectile.ai[0] >= TSombra + 6)
            {
                float esc = EscalaDelLibro(Projectile.ai[0], 0f);
                Vector2 boca = BocaDelLibro(p.Center);
                Rectangle rectBoca = RectBoca(boca, esc);
                if (rectBoca.Intersects(p.Hitbox))
                {
                    _estallo = true;
                    _tTrago = Projectile.ai[0];
                    // LA PRESA YA NO SE MUEVE: queda DONDE ESTÁ (la boca del
                    // libro la cubre — el libro la tragó AL TOCARLA).
                    try
                    {
                        p.velocity = Vector2.Zero;
                    }
                    catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("DevoracionEterna", exRegistro); }
                    Tragado = true;            // la presa desaparece DENTRO
                    if (Main.netMode != 2)
                    {
                        for (int i = 0; i < 36; i++)
                        {
                            float ang = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                            Dust d = Dust.NewDustPerfect(boca,
                                i % 3 == 0 ? DustID.Enchanted_Pink : DustID.GoldFlame,
                                new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * Main.rand.NextFloat(2.0f, 6.5f),
                                180, i % 3 == 0 ? new Color(190, 150, 240) : new Color(255, 230, 160), 1.1f);
                            d.noGravity = true;
                            d.fadeIn = 0f;
                        }
                        LibreriaDeOndas.Kick(9);
                        Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, boca);
                    }
                }
            }

            // === EL POLVO DE ORO DEL SUELO (el descenso del libro) ===
            if (Projectile.ai[0] < TNace + 12 && !Main.dedServ && Main.netMode != 2)
            {
                if (Main.rand.NextBool(2))
                {
                    Vector2 pos = Projectile.Center + new Vector2(
                        Main.rand.NextFloat(-44f, 44f), Main.rand.NextFloat(-4f, 10f));
                    Dust d = Dust.NewDustPerfect(pos, DustID.Enchanted_Gold,
                        new Vector2(Main.rand.NextFloat(-0.5f, 0.5f), -Main.rand.NextFloat(1.4f, 3.2f)),
                        160, new Color(255, 214, 130), 0.9f);
                    d.noGravity = true;
                    d.fadeIn = 0f;
                }
            }

            // === LA ESPIRAL DE LA DEVORACIÓN: la corriente de páginas
            //     rodea a la presa quieta y corre a la boca del libro
            //     que cae (v6.132: la presa no viaja — la corriente SÍ) ===
            if (Projectile.ai[0] >= TSombra && !_estallo && !Main.dedServ && Main.netMode != 2 &&
                dueñoVivo && _disuelve <= 0f)
            {
                if (Main.rand.NextBool(2))
                {
                    Vector2 boca = BocaDelLibro(p.Center);
                    Vector2 desde = p.Center + Main.rand.NextVector2Circular(26f, 34f);
                    Vector2 tang = new Vector2(-(boca - desde).Y, (boca - desde).X);
                    Vector2 vel = (boca - desde) * 0.045f + tang * 0.016f;
                    Dust d = Dust.NewDustPerfect(desde,
                        Main.rand.NextBool(3) ? DustID.Enchanted_Pink : DustID.GoldFlame,
                        vel, 170,
                        Main.rand.NextBool(3) ? new Color(190, 150, 240) : new Color(255, 230, 160),
                        Main.rand.NextFloat(0.8f, 1.3f));
                    d.noGravity = true;
                    d.fadeIn = 0f;
                }
                // el temblor del conjuro crece con la cercanía.
                if (Main.rand.NextBool(5))
                {
                    float f = MathHelper.Clamp((Projectile.ai[0] - TSombra) / 110f, 0f, 1f);
                    LibreriaDeOndas.Kick(2 + (int)(5f * f));
                }
            }

            // === LA MARCHA AL MUNDO INTERIOR (v6.124 — la letra: «con el
            //     detalle de que el grimorio vuelva siempre se va al mundo
            //     interior»): tras el trago el grimorio NO se queda
            //     posando — ABRE SU PROPIO OJO (el iris negro de borde
            //     dorado — la puerta SOY YO), ESPIRALA dentro de sí mismo
            //     (el inspiral de la casa) y el iris se CIERRA detrás:
            //     el libro vuelve a su mundo interior CON el portador
            //     dentro. La puerta gira detrás del teatro completo ===
            if (_estallo)
            {
                float f = MathHelper.Clamp((Projectile.ai[0] - _tTrago) / (float)TTrasTragoPuerta, 0f, 1f);
                SubmundoGrimorio.BrumaFaro = Math.Max(SubmundoGrimorio.BrumaFaro, f * f * (3f - 2f * f));
            }
            else if (dueñoVivo && Projectile.ai[0] >= TSombra)
            {
                // la inundación se anuncia mientras la presa se acerca
                Vector2 boca = BocaDelLibro(p.Center);
                float dist = Vector2.Distance(p.Center, boca);
                float cercania = MathHelper.Clamp(1f - dist / 260f, 0f, 1f);
                SubmundoGrimorio.BrumaFaro = Math.Max(SubmundoGrimorio.BrumaFaro, cercania * 0.42f);
            }

            // === LA PUERTA GIRA (detrás de la bruma llena) — SOLO tras el
            //     trago (la colisión con la boca ya ocurrió) ===
            if (_estallo && !_entregado && Projectile.ai[0] >= _tTrago + TTrasTragoPuerta)
            {
                _entregado = true;
                if (dueñoVivo)
                    SubmundoGrimorio.Entrar(p);
            }

            if (Projectile.ai[0] >= _tTrago + TTrasTragoMuerte && _estallo)
                Projectile.Kill();
        }

        /// <summary>
        /// v6.117 — LA RED DE SEGURIDAD DEL TRAGO: si el proyectil muere
        /// SIN entregar la puerta (otro mod lo mató, el mundo se cayó,
        /// lo que sea), la inundación y la presa-oculta se liberan —
        /// nadie queda invisible ni atrapado en la bruma.
        /// </summary>
        public override void OnKill(int timeLeft)
        {
            DeltaDelFestin = Vector2.Zero;   // v6.131 — el pegue muere con el festín
            if (!_entregado)
            {
                Tragado = false;
                SubmundoGrimorio.BrumaFaro = 0f;
                try
                {
                    if (Main.myPlayer >= 0 && Main.player[Main.myPlayer] != null)
                        Main.player[Main.myPlayer].fullRotation = 0f;
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("DevoracionEterna", exRegistro); }
            }
        }

        // ==================================================================
        //  EL DIBUJO — LA PELÍCULA DEL FESTÍN (el calco de PrimeraCena)
        // ==================================================================
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ || Main.netMode == 2) return false;
            try
            {
                if (!AsegurarTexturas()) return false;
                VFXCore.CerrarLoteSiAbierto();
                // v6.196 (T5b) — EL CATCH YA NO CIERRA: una excepción dentro
                // del festín dejaba una ruta «reabrir → cerrar» (el catch
                // apagaba el lote de vanilla que el finally de abajo acababa
                // de reabrir). El lote SIEMPRE queda como estaba al salir:
                // lo reabre el flujo normal (y el catch externo también).
                DrawFestin();
                VFXCore.ReabrirLoteVanilla();
            }
            catch (System.Exception exRegistro)
            {
                VFXCore.ReabrirLoteVanilla();
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("DevoracionEterna", exRegistro);
            }
            return false;
        }

        /// <summary>La escala del libro (el crecimiento del festín: 1,0 → 2,6).</summary>
        private static float EscalaDelLibro(float t, float muerde)
        {
            float crece = MathHelper.Clamp((t - TNace * 0.5f) / 55f, 0f, 1f);
            float esc = MathHelper.Lerp(1.1f, 2.6f, MathHelper.SmoothStep(0f, 1f, crece));
            esc *= 1f + 0.05f * muerde;       // el bocado
            return esc;
        }

        private void DrawFestin()
        {
            float tiempo = Main.GlobalTimeWrappedHourly;
            float t = Projectile.ai[0];
            Player p = Main.player[Projectile.owner];
            bool vivo = p != null && p.active && !p.dead;
            Vector2 centroPresa = vivo ? p.Center : Projectile.Center;
            int semilla = 911 + Projectile.owner * 13 + Projectile.whoAmI * 7;  // única por festín

            // === LA DESPEDIDA (la red): el disolverse sin trago ===
            float vivoF = _disuelve > 0f ? 1f - _disuelve : 1f;
            float presencia = MathHelper.Clamp(t / 24f, 0f, 1f) * vivoF;

            // === LA SALA DE CINE: el velo de los bordes ===
            LibreriaDeSombras.Vignette(0.42f * presencia);

            // === LAS FASES (el calendario del festín) ===
            float manifiesta = LibreriaDeSombras.DeGolpe(MathHelper.Clamp(t / TSello, 0f, 1f)) * presencia;
            float ciñe = MathHelper.Clamp((t - TSello) / 22f, 0f, 1f);
            float muerde = t >= TFestin ? CicloMasticar(t) : 0.35f;
            float inhala = _estallo
                ? MathHelper.Clamp((t - _tTrago) / 26f, 0f, 1f)
                : 0f;
            float poso = _estallo
                ? MathHelper.Clamp((t - _tTrago - 26f) / 48f, 0f, 1f)
                : 0f;
            vivoF = _estallo ? (1f - 0.7f * poso) * presencia : vivoF;

            float radioPresa = 64f;   // la corona del hombre: menuda como él

            // ================================================================
            //  ACTO 1 — EL CERCO: LA TRIPLE CORONA DE CONJURO + LOS ANILLOS
            //  DE LOS SOLES, aprisionando al PORTADOR (la presa del festín)
            // ================================================================
            if (presencia > 0.02f && t < _tTrago + 20f + 1f)
            {
                float latido = 1f + 0.06f * MathF.Sin(tiempo * (4f + 4f * ciñe));
                float rBase = MathHelper.Lerp(1.35f, 0.52f, ciñe);
                rBase = MathHelper.Lerp(rBase, 0.10f, inhala);
                float rCorona = radioPresa * rBase * latido;

                // durante EL TRAGO el cerco ENTERO se desliza a la boca y muere ahí
                Vector2 bocaCer = BocaDelLibro(centroPresa);
                Vector2 centroAros = Vector2.Lerp(centroPresa, bocaCer, inhala);
                float alfaAros = presencia * (1f - 0.9f * inhala * inhala);
                Vector2 posPantalla = centroAros - Main.screenPosition;

                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);
                try
                {
                    // EL ABRILLANTADO: el resplandor DORADO + VIOLETA pulsando
                    // DETRÁS de la corona — ARDE al comer y al tragar
                    float brillo = 0.15f + 0.09f * MathF.Sin(tiempo * 3.1f) + 0.30f * ciñe + 0.25f * inhala;
                    float g = rCorona * 3.4f;
                    if (g > 12f)
                    {
                        Main.spriteBatch.Draw(VFXCore.SoftGlow, posPantalla, null,
                            new Color(255, 186, 92, 255) * (0.55f * brillo * alfaAros), 0f,
                            VFXCore.SoftGlow.Size() * 0.5f, new Vector2(g / 64f, g / 64f),
                            SpriteEffects.None, 0f);
                        Main.spriteBatch.Draw(VFXCore.SoftGlow, posPantalla, null,
                            new Color(150, 110, 255, 255) * (0.38f * brillo * alfaAros), 0f,
                            VFXCore.SoftGlow.Size() * 0.5f, new Vector2(g * 1.15f / 64f, g * 1.15f / 64f),
                            SpriteEffects.None, 0f);
                    }

                    // LA TRIPLE CORONA DE CONJURO (los anillos rúnicos de los
                    // agujeros negros: dorado de 8 + violeta de 6 + blanco de 6)
                    if (rCorona > 4f && alfaAros > 0.04f)
                    {
                        float giro = 1f + 0.9f * ciñe;    // la rueda corre al comer
                        LibreriaDeOrbitas.CoronaConjuro(posPantalla, rCorona, tiempo * giro,
                            alfaAros * 1.10f, 2.1f);
                    }

                    // LA PLATAFORMA — el aro horizontal BAJO la presa
                    float anchoDisco = radioPresa * MathHelper.Lerp(2.0f, 1.30f, ciñe) * (1f - 0.85f * ciñe);
                    if (anchoDisco > 12f)
                    {
                        Vector2 posDisco = posPantalla + new Vector2(0f, p.height * 0.55f + 12f);
                        float ySquash = 0.26f + 0.05f * MathF.Sin(tiempo * 2.2f);
                        Main.spriteBatch.Draw(VFXCore.SoftGlow, posDisco, null,
                            new Color(150, 80, 235, 255) * (0.30f * manifiesta * alfaAros), 0f,
                            VFXCore.SoftGlow.Size() * 0.5f, new Vector2(anchoDisco / 64f, anchoDisco * ySquash / 64f),
                            SpriteEffects.None, 0f);
                    }
                }
                finally { Main.spriteBatch.End(); }

                // LOS ANILLOS RÚNICOS DE LOS SOLES (el emisor compartido)
                float rRunico = radioPresa * MathHelper.Lerp(2.3f, MathHelper.Lerp(1.4f, 0.15f, inhala), ciñe);
                if (rRunico > 4f && alfaAros > 0.04f)
                {
                    float spinUp = 1f + 1.6f * ciñe;
                    VFXCore.Begin();
                    LibreriaDeSigilos.SistemaAnillos(centroAros, rRunico, tiempo * spinUp, semilla,
                        3, 0f, 0f, alfaAros * (1f - inhala * 0.6f));
                    VFXCore.FlushAdditive(null, false);
                }
            }

            // ================================================================
            //  ACTO 2 — EL LIBRO DE VERDAD (el DibujarElLibro del festín):
            //  crece, se inclina hacia su presa, MIRA FIJO con su iris
            //  recortado, mastica — y al trago SE CIERRA DE UN GOLPE
            //  (y con LA MARCHA v6.124: espirala dentro de SU PROPIO IRIS
            //  — el libro se va al mundo interior por su propio ojo)
            // ================================================================
            DibujarElLibro(centroPresa, tiempo, t, muerde, inhala, poso, presencia, vivoF);

            // ================================================================
            //  ACTO 2b — LA SOMBRA DE LA PÁGINA: LA CADENA LibreriaDeSombras DEL
            //  FESTÍN, brotando DEL LIBRO hacia el portador
            // ================================================================
            if (t >= TSombra - 12f && presencia > 0.02f)
            {
                float sale = LibreriaDeSombras.DeGolpe(MathHelper.Clamp((t - (TSombra - 12f)) / 30f, 0f, 1f));
                float festin = MathHelper.Clamp((t - TSombra) / 80f, 0f, 1f);   // la cobertura crece

                // LA RAÍZ: EL LIBRO (la sombra brota de sus páginas)
                Vector2 haciaPresa = centroPresa - PosLibro;
                Vector2 rumboRaiz = haciaPresa.LengthSquared() > 4f
                    ? Vector2.Normalize(haciaPresa) : Vector2.UnitY;
                Vector2 raiz = PosLibro + rumboRaiz * 16f;

                // EL CHARCO bajo el libro
                LibreriaDeSombras.Charco(PosLibro + new Vector2(0f, 30f), 46f * sale, 0.7f * vivoF, tiempo, semilla);

                // v6.132 — EL APRESAMIENTO (la letra: «el grimorio lo
                // atrapa con la sombra de la pagina»): el charco propio
                // nace BAJO LOS PIES del jugador QUIETO y CRECE hasta
                // cubrirlo hasta el pecho — la sombra de la página que
                // APRESA a la presa en su sitio (se lee en los primeros
                // ticks del avalanzamiento: la presa ya NO puede huir).
                if (vivo)
                {
                    float apresa = MathHelper.Clamp((t - TSombra) / 26f, 0f, 1f);
                    if (apresa > 0f)
                    {
                        Vector2 pies = p.Center + new Vector2(0f, p.height * 0.5f - 4f);
                        LibreriaDeSombras.Charco(pies, (30f + 22f * apresa) * sale, (0.55f + 0.35f * apresa) * vivoF,
                            tiempo, semilla + 911);
                        // LOS BRAZOS DE SOMBRA que suben por el cuerpo (dos
                        // columnas finas a los costados de la presa)
                        Vector2[] brazoIzq = LibreriaDeSombras.ColumnaViva(
                            pies + new Vector2(-12f, -2f), pies + new Vector2(-14f, -30f * apresa),
                            tiempo, semilla + 17, 8, 0.30f, gancho: 0.2f);
                        LibreriaDeSombras.Masa(brazoIzq, 7f, 11f, 0.75f * apresa * vivoF, semilla, tiempo, grosorCentro: 16f);
                        Vector2[] brazoDer = LibreriaDeSombras.ColumnaViva(
                            pies + new Vector2(12f, -2f), pies + new Vector2(14f, -30f * apresa),
                            tiempo, semilla + 29, 8, 0.30f, gancho: 0.2f);
                        LibreriaDeSombras.Masa(brazoDer, 7f, 11f, 0.75f * apresa * vivoF, semilla, tiempo, grosorCentro: 16f);
                    }
                }

                // EL CUERPO GIGANTE: libro → presa (y al trago, VUELVE cargando)
                float alcance = sale * 0.35f + festin * 0.65f;
                Vector2 destino = Vector2.Lerp(raiz + rumboRaiz * 34f, centroPresa, alcance);
                destino = Vector2.Lerp(destino, raiz + rumboRaiz * 16f, inhala * 0.85f);
                Vector2[] col = LibreriaDeSombras.ColumnaViva(raiz, destino, tiempo, semilla, 22, 0.20f, gancho: 0.45f);
                // v6.162 — LA SOMBRA ACTUAL (lisa: la tinta estilizada —
                // la misma pinta en TODAS las sombras del grimorio).
                LibreriaDeSombras.Masa(col, 11f, 18f, 0.95f * vivoF, semilla, tiempo, grosorCentro: 48f, lisa: true);

                // LA BRUMA DEL CUERPO (dos capas — la firma del festín)
                LibreriaDeSombras.BrumaColumna(col, 44f, 0.50f * vivoF, tiempo, semilla, 13);
                LibreriaDeSombras.BrumaColumna(col, 30f, 0.40f * vivoF, tiempo, semilla + 53, 10);

                // v6.154 — LOS OJOS MURIERON EN TODAS LAS SOMBRAS DEL
                // GRIMORIO (la letra: «todas las veces que el grimorio
                // use la sombra de la pagina que sea con la nueva
                // version mas estilizada»): la sombra nueva es TINTA
                // LISA (v6.152) — sin ojos ni colmillos en NINGÚN uso.
                // En su lugar: la bruma MÁS DENSA respirando por el
                // cuerpo (la página exhala sobre su presa).
                LibreriaDeSombras.BrumaColumna(col, 38f, 0.52f * vivoF, tiempo, semilla + 73, 9);

                // LA CABEZA ES BRUMA (la boca de la casa)
                Vector2 punta = col[col.Length - 1];
                Vector2 rumbo = (centroPresa - punta).SafeNormalize(Vector2.UnitX);
                float vigor = MathHelper.Clamp(0.55f + 0.45f * muerde + 0.25f * inhala, 0f, 1f) * vivoF;
                LibreriaDeSombras.CabezaDeBruma(punta, rumbo, vigor, vivoF, tiempo, semilla);

                // EL DEVORADOR — LA CUBIERTA TOTAL DEL JUGADOR (la nueva
                // sobrecarga Player: la elipse del CUERPO del portador)
                if (vivo)
                {
                    float intensidad = MathHelper.Clamp(festin * 0.5f + MathHelper.Clamp((t - TSombra - 80f) / 80f, 0f, 1f) * 0.5f, 0f, 1f);
                    LibreriaDeSombras.Devorador(punta, p, intensidad, vivoF, tiempo, semilla, col, trago: inhala);

                    // LA HERIDA: donde la punta ENTERRÓ brilla rojo (digestión)
                    VFXCore.Begin();
                    VFXCore.Quad(punta, LibreriaDeSombras.Alfa(LibreriaDeSombras.Rojo, (0.42f + 0.20f * inhala) * vivoF),
                        new Vector2(100f, 100f), rumbo.ToRotation());
                    VFXCore.FlushAdditive();
                }

                // LA CORRIENTE DEL TRAGO — la bruma vuelve por el CUERPO
                if (inhala > 0.05f)
                {
                    for (int k = 0; k < 5; k++)
                    {
                        float prog = LibreriaDeSombras.Frac(tiempo * 0.8f + k * 0.2f);
                        float idxF = (1f - prog) * (col.Length - 1);
                        int idx = Math.Min((int)idxF, col.Length - 2);
                        if (idx < 0) idx = 0;
                        Vector2 pos = Vector2.Lerp(col[idx], col[idx + 1], LibreriaDeSombras.Frac(idxF))
                            + new Vector2(MathF.Sin(k * 2.1f + tiempo * 3f) * 14f, -8f);
                        LibreriaDeSombras.Bruma(pos, 24f + 14f * LibreriaDeSombras.Frac(k * 0.73f),
                            0.50f * inhala * vivoF, tiempo, semilla + k * 7,
                            new Vector2(0f, -26f * inhala));
                    }
                }
            }

            // ================================================================
            //  LA CORRIENTE Y LAS ALMAS: la vida del preso baja a la BOCA
            //  del libro (las almas SON ojos que miran a la boca)
            // ================================================================
            if (t >= TFestin && presencia > 0.02f)
            {
                float flujo = _estallo ? 1f - 0.6f * poso : 1f;
                Vector2 boca = BocaDelLibro(centroPresa);

                // LA BRUMA DE LA CORRIENTE: puffs que nacen alrededor del
                // preso y se deslizan hacia la boca abierta
                for (int k = 0; k < 5; k++)
                {
                    float prog = LibreriaDeSombras.Frac(tiempo * 0.55f + k * 0.2f);
                    Vector2 pos = Vector2.Lerp(
                        centroPresa + new Vector2(MathF.Sin(k * 2.4f + tiempo) * 30f,
                                                 MathF.Cos(k * 1.7f + tiempo * 1.3f) * 16f),
                        boca, prog * prog);
                    LibreriaDeSombras.Bruma(pos, 24f + 12f * LibreriaDeSombras.Frac(k * 0.73f),
                        0.50f * flujo * presencia, tiempo, semilla + k * 7,
                        new Vector2(0f, 20f * flujo));
                }

                // LAS ALMAS: el río que entra por la boca
                VFXCore.Begin();
                int nAlmas = _estallo ? 9 : 6;
                float radio = 96f;
                for (int k = 0; k < nAlmas; k++)
                {
                    float prog = LibreriaDeSombras.Frac(t * (0.016f + 0.014f * inhala) + k * (1f / nAlmas));
                    Vector2 a = centroPresa + new Vector2(MathF.Cos(k * 2.7f + tiempo * 0.7f), MathF.Sin(k * 3.1f + tiempo)) * radio * 0.4f;
                    Vector2 b = boca;
                    Vector2 ctrl = (a + b) * 0.5f + new Vector2(MathF.Sin(k * 2.3f) * 80f, -28f);
                    float u = 1f - prog;
                    Vector2 pos = u * u * a + 2f * u * prog * ctrl + prog * prog * b;
                    LibreriaDeSombras.Ojo(pos, 7f, b - pos, 1f);  // el alma mira a la boca
                }
                VFXCore.FlushAdditive();
            }

            // === EL POSO: el último velo y el pulso final de la onda ===
            if (_estallo && poso < 1f)
            {
                float fade = 1f - poso;
                LibreriaDeSombras.Bruma(PosLibro, 110f * (0.6f + 0.4f * fade), 0.6f * fade, tiempo, semilla,
                    new Vector2(MathF.Sin(tiempo * 0.7f) * 22f, -12f));
            }

            // ================================================================
            //  ACTO 3 — LA MARCHA AL MUNDO INTERIOR (v6.124): el iris se
            //  ABRE sobre el libro cerrado (el ojo negro de borde dorado —
            //  LA PUERTA SOY YO), el libro ESPIRALA dentro de sí mismo
            //  (en DibujarElLibro — el inspiral de la casa) y el iris SE
            //  CIERRA detrás con su destello. El libro NO posa: vuelve a
            //  su mundo interior CON el portador dentro (la letra: «el
            //  grimorio vuelva siempre se va al mundo interior»).
            // ================================================================
            DibujarLaMarcha(tiempo, t, presencia);
        }

        // ==================================================================
        //  EL LIBRO DE VERDAD — el calco de DibujarElLibro del festín de
        //  jefes: el sprite REAL del Eterno, GRANDE, INCLINADO hacia su
        //  presa, ABIERTO comiendo (el párpado MEDIO + el iris recortado
        //  MIRÁNDOLO FIJO) — y al trago SE CIERRA DE UN GOLPE (Cerrado)
        // ==================================================================
        private void DibujarElLibro(Vector2 centroPresa, float tiempo, float t,
            float muerde, float inhala, float poso, float presencia, float vivoF)
        {
            // LA ESCALA: crece al nacer (1,1 → 2,6), mastica y TRAGA
            float esc = EscalaDelLibro(t, muerde);
            esc *= 1f + 0.10f * inhala;                       // el trago hincha
            esc *= 1f - 0.25f * poso;                         // y exhala al poso
            float alfaLibro = MathHelper.Clamp(t / 14f, 0f, 1f) * presencia;

            // v6.124 — LA MARCHA: tras el trago el libro ESPIRALA dentro
            // de su propio iris (PosLibro) y su escala muere en cero —
            // el libro se va al mundo interior POR SU PROPIO OJO.
            (Vector2 posLibroMar, float escMar, float rotMar) = MarchaDelLibro(t, esc);
            if (escMar < 0.02f) return;                       // ya se entró: no se dibuja

            Rectangle frame = new Rectangle(0, 0, _texLibro.Width, _texLibro.Height);
            Vector2 origen = frame.Size() * 0.5f;
            Vector2 pos = posLibroMar - Main.screenPosition;
            Color luz = Lighting.GetColor(posLibroMar.ToTileCoordinates());
            // EL LIBRO MIRA A SU PRESA SIN GIRAR (la letra v6.149: «el
            // grimorio no debe girar, solo debe acercarce y devorar»):
            // el vaivén de la v6.124 murió — queda SOLO el sesgo sutil
            // de la rendición al tragar (−0.10, un cabeceo, no un giro)
            // y rotMar que ahora es SIEMPRE 0.
            float rot = -0.10f * inhala + rotMar;

            // EL PÁRPADO: ABIERTO comiendo (Medio) — y al trago SE CIERRA
            // de golpe (Cerrado): el chasquido del festín
            bool cerrado = _estallo;
            bool comiendo = t >= TFestin && !cerrado;

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullCounterClockwise,
                null, Main.GameViewMatrix.TransformationMatrix);
            try
            {
                Main.spriteBatch.Draw(_texLibro, pos, frame, luz * alfaLibro, rot, origen, escMar,
                    SpriteEffects.None, 0f);

                if (comiendo)
                {
                    // la boca: el párpado MEDIO — la página abierta hacia su comida
                    Main.spriteBatch.Draw(_texMedio, pos, frame, luz * alfaLibro, rot, origen, escMar,
                        SpriteEffects.None, 0f);

                    // LA MIRADA: el iris CLAVADO en el portador, con el
                    // RECORTES que respira al masticar (la cura v6.50.116:
                    // el iris nunca asoma por encima del párpado medio)
                    Vector2 d = centroPresa - PosLibro;
                    Vector2 mirada = d.LengthSquared() > 4f
                        ? Vector2.Normalize(d) * new Vector2(3.5f, 2.8f) * 0.9f
                        : Vector2.Zero;
                    Vector2 alOjo = (Weapons.GrimorioHambrientoNervioso.OjoTexel + mirada - origen) * escMar;
                    Vector2 posOjo = pos + alOjo.RotatedBy(rot);

                    float apertura = 0.45f + 0.50f * muerde;   // 0,45 mordida → 0,95 bocado
                    int corte = (int)(_texIris.Height * (1f - apertura));
                    var recorte = new Rectangle(0, corte, _texIris.Width, _texIris.Height - corte);
                    var origenIris = new Vector2(_texIris.Width * 0.5f,
                        _texIris.Height * 0.5f - corte);
                    Main.spriteBatch.Draw(_texIris, posOjo, recorte, luz * alfaLibro, rot,
                        origenIris, escMar * Weapons.GrimorioHambrientoNervioso.IrisEscala,
                        SpriteEffects.None, 0f);
                }
                else if (cerrado)
                {
                    // CERRADO: el libro sellado con el festín DENTRO
                    Main.spriteBatch.Draw(_texCerrado, pos, frame, luz * alfaLibro, rot, origen, escMar,
                        SpriteEffects.None, 0f);
                }
                else
                {
                    // aún despierta: el iris abierto mira a su comida
                    Vector2 d = centroPresa - PosLibro;
                    Vector2 mirada = d.LengthSquared() > 4f
                        ? Vector2.Normalize(d) * new Vector2(3.5f, 2.8f) * 0.9f
                        : Vector2.Zero;
                    Vector2 alOjo = (Weapons.GrimorioHambrientoNervioso.OjoTexel + mirada - origen) * escMar;
                    Vector2 posOjo = pos + alOjo.RotatedBy(rot);
                    Main.spriteBatch.Draw(_texIris, posOjo, null, luz * alfaLibro, rot,
                        _texIris.Size() * 0.5f, escMar * Weapons.GrimorioHambrientoNervioso.IrisEscala,
                        SpriteEffects.None, 0f);
                }
            }
            finally { Main.spriteBatch.End(); }

            // === EL HALO DEL LIBRO (lote VFX, mundo): la presencia violeta
            //     que se ENCIENDE al comer y ARDE al tragar + EL CHASQUIDO
            //     del cierre (el destello + la onda que lo sella) ===
            VFXCore.Begin();
            try
            {
                float pulso = 0.14f + 0.06f * MathF.Sin(tiempo * 2.6f) + 0.22f * ciñeLibro(t) + 0.30f * inhala;
                VFXCore.Quad(posLibroMar, LibreriaDeSombras.Alfa(LibreriaDeSombras.Violeta, pulso * presencia * (escMar / Math.Max(esc, 0.01f))),
                    new Vector2(150f * escMar, 150f * escMar));

                // LA HERIDA: la boca abierta brilla ROJA mientras come
                if (comiendo)
                {
                    Vector2 hacia = centroPresa - PosLibro;
                    Vector2 dir = hacia.LengthSquared() > 4f ? Vector2.Normalize(hacia) : -Vector2.UnitY;
                    VFXCore.Quad(PosLibro + dir * 24f * esc,
                        LibreriaDeSombras.Alfa(LibreriaDeSombras.Rojo, (0.35f + 0.25f * muerde) * presencia),
                        new Vector2(90f * esc, 60f * esc));
                }
                // EL CHASQUIDO al cerrarse (la onda que lo sella)
                if (_estallo && t < _tTrago + 14f)
                {
                    float snap = 1f - (t - _tTrago) / 14f;
                    VFXCore.Quad(PosLibro, LibreriaDeSombras.Alfa(new Color(255, 240, 200), 0.8f * snap),
                        new Vector2(220f * (1f + 1.2f * (1f - snap)), 220f * (1f + 1.2f * (1f - snap))));
                    if (t < _tTrago + 10f)
                        LibreriaDeSombras.OndaChoque(PosLibro, 40f + 260f * (t - _tTrago) / 10f, 0.55f * snap);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("DevoracionEterna", exRegistro); }
            VFXCore.FlushAdditive();
        }

        /// <summary>El apretón del cerco leído en el halo (la fase del festín).</summary>
        private static float ciñeLibro(float t)
        {
            return MathHelper.Clamp((t - TSello) / 22f, 0f, 1f);
        }

        // ==================================================================
        //  v6.124 — LA MARCHA AL MUNDO INTERIOR: EL IRIS Y LA ESPIRAL.
        //
        //  Tras el trago (la letra: «aunque ahora con el detalle de que el
        //  grimorio vuelva siempre se va al mundo interior») el libro
        //  cerrado NO se queda posando: ABRE SU PROPIO OJO — un iris
        //  NEGRO de borde DORADO ardiendo que crece sobre él (LA PUERTA
        //  SOY YO: el libro vuelve a su interior POR SU PROPIO OJO) — y
        //  el libro cerrado ESPIRALA dentro de sí mismo (el inspiral de
        //  la casa: la órbita se aprieta y ACELERA) dejando una lluvia de
        //  páginas doradas. El iris SE CIERRA detrás con su destello y
        //  su onda: el mundo interior se lo tragó CON el portador dentro.
        // ==================================================================
        private void DibujarLaMarcha(float tiempo, float t, float presencia)
        {
            if (!_estallo) return;
            float dt = t - _tTrago;

            // EL CALENDARIO DE LA MARCHA
            float abre = MathHelper.Clamp((dt - TTrasTragoCierre) / (float)TTrasTragoIris, 0f, 1f);
            float espiral = MathHelper.Clamp((dt - TTrasTragoCierre - TTrasTragoIris) / (float)TTrasTragoEspiral, 0f, 1f);
            float cierra = MathHelper.Clamp((dt - TTrasTragoCierre - TTrasTragoIris - TTrasTragoEspiral) / 12f, 0f, 1f);
            if (abre <= 0f) return;

            Vector2 pos = PosLibro - Main.screenPosition;
            float radioIris = MathHelper.Lerp(6f, 58f, LibreriaDeSombras.DeGolpe(abre)) * (1f - 0.92f * LibreriaDeSombras.DeGolpe(cierra));

            // === EL IRIS: el ojo negro de borde dorado (LA PUERTA) — el
            //     disco NEGRO vive en el pase alfa, el borde ARDE en el
            //     aditivo (la ley de la casa para todo lo negro) ===
            if (radioIris > 1.5f)
            {
                VFXCore.AbrirAlpha();
                try
                {
                    if (VFXCore.SoftGlow != null)
                        Main.spriteBatch.Draw(VFXCore.SoftGlow, pos, null,
                            new Color(6, 3, 12, 255), 0f, VFXCore.SoftGlow.Size() * 0.5f,
                            radioIris * 2f / VFXCore.SoftGlow.Width, SpriteEffects.None, 0f);
                }
                finally { LibreriaDeOrbitas.CerrarBatch(); }
            }

            LibreriaDeOrbitas.AbrirAdditive();
            try
            {
                // EL BORDE ARDIENDO (el aro dorado que hace existir la puerta)
                float arde = 0.55f + 0.25f * MathF.Sin(tiempo * 6f) + 0.2f * espiral;
                LibreriaDeOrbitas.AnilloFino(pos, radioIris, tiempo * 0.6f,
                    LibreriaDeOrbitas.Tint(new Color(255, 214, 130), 0.85f * arde * presencia));
                LibreriaDeOrbitas.AnilloFino(pos, radioIris * 1.35f, -tiempo * 0.4f,
                    LibreriaDeOrbitas.Tint(new Color(150, 84, 235), 0.40f * arde * presencia));
                // EL VÓRTICE de la puerta (las motas cayendo al iris)
                for (int k = 0; k < 7; k++)
                {
                    float prog = LibreriaDeSombras.Frac(tiempo * 0.5f + k * 0.143f);
                    float ang = (k * 2.399f + tiempo * 1.5f + prog * 5.2f);
                    float rr = radioIris * (1.9f - 1.2f * prog);
                    Vector2 mota = pos + ang.ToRotationVector2() * rr;
                    if (VFXCore.SoftGlow != null)
                        Main.spriteBatch.Draw(VFXCore.SoftGlow, mota, null,
                            new Color(220, 190, 255) * (0.30f * prog * (1f - cierra) * presencia),
                            0f, VFXCore.SoftGlow.Size() * 0.5f, 0.10f + 0.06f * prog,
                            SpriteEffects.None, 0f);
                }
                // EL CIERRE detrás del libro (el destello de la puerta)
                if (cierra > 0f && cierra < 1f)
                {
                    float snap = 1f - cierra;
                    if (VFXCore.SoftGlow != null)
                        Main.spriteBatch.Draw(VFXCore.SoftGlow, pos, null,
                            new Color(255, 240, 200) * (0.7f * snap * presencia), 0f,
                            VFXCore.SoftGlow.Size() * 0.5f,
                            (radioIris * 2.4f / VFXCore.SoftGlow.Width) * (1f + 0.6f * cierra),
                            SpriteEffects.None, 0f);
                    LibreriaDeOrbitas.AnilloFino(pos, radioIris + 90f * cierra, 0f,
                        LibreriaDeOrbitas.Tint(new Color(255, 232, 170), 0.55f * snap * presencia));
                }
            }
            finally { LibreriaDeOrbitas.CerrarBatch(); }
        }

        /// <summary>v6.149 — LA MARCHA SIN GIRO (la letra: «mejora la
        /// animacion de devorar al jugador para ir al mundo interior, el
        /// grimorio no debe girar, solo debe acercarce y devorar al
        /// jugador»): la espiral de la v6.124 MURIÓ COMPLETA — la órbita
        /// que se apretaba, la vuelta que aceleraba, la rotación
        /// acumulada del sprite. El libro cerrado ahora se ACERCA en
        /// LÍNEA RECTA a su iris (PosLibro), crece apenas al llegar (el
        /// trago final) y su escala muere en cero ALIÑADA a la
        /// cercanía: se entra por su ojo SIN girar ni una vez. La rotación
        /// devuelta es SIEMPRE 0 — el sprite del grimorio vive derecho.</summary>
        private (Vector2 pos, float esc, float rot) MarchaDelLibro(float t, float escBase)
        {
            float dt = t - _tTrago;
            float marcha = MathHelper.Clamp((dt - TTrasTragoCierre - TTrasTragoIris) / (float)TTrasTragoEspiral, 0f, 1f);
            if (marcha <= 0f) return (PosLibro, escBase, 0f);
            float e = marcha * marcha * (3f - 2f * marcha);
            // EL ACERCAMIENTO RECTO: el libro nace 34 px bajo su iris y
            // sube EN LÍNEA hasta él (nada de órbitas: solo acercarse).
            Vector2 pos = PosLibro + new Vector2(0f, 34f * (1f - e));
            // LA ESCALA MUERE (el libro se entra por su ojo) — con un
            // pequeño crecimiento al 30 % (la boca que se traga el trago)
            float esc = escBase * (1f + 0.10f * MathF.Sin(e * MathHelper.Pi)) * (1f - 0.99f * e);
            return (pos, esc, 0f);
        }

        /// <summary>El masticar del festín: abre… ¡CIERRA de golpe! …mastica… abre.</summary>
        private static float CicloMasticar(float t)
        {
            float m = (t - TFestin) % 32f;
            if (m < 10f) return MathHelper.Lerp(0.2f, 1f, m / 10f);                          // abre
            if (m < 16f) return MathHelper.Lerp(1f, 0.03f, LibreriaDeSombras.DeGolpe((m - 10f) / 6f)); // ¡CIERRA!
            if (m < 26f) return 0.15f + 0.1f * MathF.Sin(m * 1.4f);                          // mastica
            return MathHelper.Lerp(0.15f, 0.85f, (m - 26f) / 6f);                            // reabre
        }

        // ==================================================================
        //  LAS TEXTURAS DEL FESTÍN (la familia del ojo — nula el ala de las
        //  dos tapas: el libro YA NO SE PARTE)
        // ==================================================================
        private static bool AsegurarTexturas()
        {
            if (_texturasProbadas && _texLibro == null) return false;
            if (_texLibro != null && _texMedio != null && _texCerrado != null && _texIris != null) return true;
            try
            {
                _texLibro = Terraria.GameContent.TextureAssets.Item[
                    ModContent.ItemType<Weapons.GrimorioEterno>()].Value;
                _texMedio = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Weapons/GrimorioHambriento_Medio", (AssetRequestMode)1).Value;
                _texCerrado = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Weapons/GrimorioHambriento_Cerrado", (AssetRequestMode)1).Value;
                _texIris = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Weapons/GrimorioHambriento_Iris", (AssetRequestMode)1).Value;
                return _texLibro != null && _texMedio != null && _texCerrado != null && _texIris != null;
            }
            catch
            {
                _texturasProbadas = true;
                return false;
            }
        }
    }

    // ======================================================================
    //  v6.129 — DevoracionCosmeticosSistema MURIÓ (la letra: «quita eso
    //  ya que no hace diferencias y todo lo que el jugador usa está
    //  separado del jugador cuando es devorado»). LA AUTOPSIA de su
    //  inutilidad: los halos cosméticos NUNCA se dibujan desde su propia
    //  posición de proyectil — el aura, el anillo dorsal, el brillo solar,
    //  los sellos y LAS ALAS dibujan desde el CUERPO VIVO del dueño en su
    //  PreDraw (con pl.fullRotation aplicada, en el MISMO dibujado): pegar
    //  pr.Center tras todas las IA era pegar NADA. Y lo que de verdad
    //  SEPARABA las alas del cuerpo era EL PLEGADO v6.126-127 (el bloque
    //  del AureolaAlasAurora — también muerto en esta versión): las alas se
    //  contraían y desaparecían apenas empezaba el arrastre, mientras el
    //  cuerpo seguía viajando. LA PRIMERA VEZ (v6.117) NO EXISTÍA NINGUNO
    //  de los dos y la animación estaba CORRECTA: el arrastre de siempre
    //  (lerp suave + fullRotation), los cosméticos viajando TAL CUAL con
    //  el cuerpo — y al trago TODO desapareciendo JUNTO (hideEntirePlayer
    //  + los halos apagados por Tragado: «en su conjunto»). ESO es lo que
    //  vive: sin pegamento, sin plegado, sin ventanas.
    // ======================================================================
}
