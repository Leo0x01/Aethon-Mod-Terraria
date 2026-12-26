using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Players;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Cosmetic
{
    /// <summary>
    /// AureolaAuraPortador — v6.48 — EL PORTADOR DEL AURA DEL JUGADOR.
    ///
    /// LA MEJORA DE AURALIB que cierra el huecho del camino del jugador:
    /// los NPCs dibujan su aura ADITIVA (neón) desde PreDraw; el jugador
    /// iba por DrawData (AlphaBlend) y las auras de color vivo salían
    /// PLANAS (la lección v6.40). Este proyectil cosmético pegado a su
    /// dueño dibuja la CAPA TRASERA del aura por el CAMINO ADITIVO:
    /// vanilla dibuja los proyectiles ANTES que los jugadores → la capa
    /// queda DETRÁS del cuerpo (la profundidad del look, igual que los
    /// NPCs) y con el brillo de neón de verdad.
    ///
    /// LOS TRES PORTADORES (ai[0] = modo):
    ///   0 — LA CENIZA DEL HAMBRE: el aura gris del grimorio hambriento
    ///       (la lee de JugadorDeFragmentos, el jugador local la viste).
    ///   2 — LA FORMA ASCENDIDA: el aura dorada-violeta de la Luz
    ///       Primordial (el drop cumplido de Aethon; v6.50.44 — LA
    ///       CORONA RÚNICA murió fusionada en ella: «los item La forma
    ///       Ascendida y la corona runica de aura son lo mismo, dejar
    ///       solo La Forma Ascendida»).
    ///   3 — v6.50.23 — LA BRASA DEL ECLIPSE: el cuarto tipo de aura —
    ///       el patrón BRUMA (humo negro en los bordes por ALFA-blend,
    ///       oro en el medio y núcleo rojo aditivos, con luz de mundo
    ///       cálida que LATE con el corazón de la brasa).
    ///
    /// El VELO FRONTAL (el 6% que pisa el cuerpo) sigue por DrawData
    /// (AuraJugadorFrontal): a esa transparencia no necesita neón y la
    /// capa frontal debe pisar el sprite — los proyectiles dibujan antes.
    ///
    /// Patrón probado de AureolaAnilloRunicoDorsal (v6.37): PreDraw cierra
    /// el lote del pase, LibreriaDeAuras vuelca el SUYO aditivo y el lote del
    /// pase se reabre TAL CUAL. SIN hide (la lección v6.35).
    ///
    /// v6.49 (auditoría AUD-C) — EL CONTRATO DE VERDAD: el End manual del
    /// patrón v6.10 peleaba con el bool de DibujarJugadorAditivo (doble
    /// End → excepción tragada cada frame + estado a ciegas). Ahora es el
    /// contrato de OleadaNPC: el BOOL decide, ReabrirLoteVanilla reabre.
    /// Y los perfiles se creaban NUEVOS en cada llamada (2 por tick:
    /// AI + PreDraw) — ahora son cache estático (son inmutables en la
    /// práctica; el modo hambre ya usaba el cache de JugadorDeFragmentos).
    /// </summary>
    public class AureolaAuraPortador : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Projectiles/Cosmetic/AureolaDeAnillosSingulares";

        // v6.49 — EL CACHE DE LOS PERFILES INMUTABLES (cero GC por frame).
        private static AuraPerfil _perfilAscendida;
        private static AuraPerfil _perfilAscendidaDos;
        private static AuraPerfil _perfilAscendidaTres;
        private static AuraPerfil _perfilAscendidaCuatro;
        private static AuraPerfil _perfilAscendidaOcho;
        private static AuraPerfil _perfilBrasa;
        private static AuraPerfil _perfilHaloArcoiris;

        /// <summary>El perfil de la forma ascendida, creado UNA vez.</summary>
        private static AuraPerfil PerfilAscendida =>
            _perfilAscendida ??= AuraPerfil.FormaAscendida();

        /// <summary>v6.50.48 — El perfil de LA FORMA ASCENDIDA 2 (la
        /// apoteosis absoluta: las once capas de la .47 elevadas + la
        /// mandorla, la corona de doce estrellas, los siete candeleros,
        /// el río de luz y el DOBLE de plumas en las alas), creado UNA vez.</summary>
        private static AuraPerfil PerfilAscendidaDos =>
            _perfilAscendidaDos ??= AuraPerfil.FormaAscendidaDos();

        /// <summary>v6.50.49 — El perfil de LA FORMA ASCENDIDA 3 (EL
        /// TRONO: la iconografía del Apocalipsis — el arcoíris alrededor
        /// del trono, el mar de vidrio, las siete lámparas de fuego, las
        /// ruedas de ofanim y la cruz de luz), creado UNA vez.</summary>
        private static AuraPerfil PerfilAscendidaTres =>
            _perfilAscendidaTres ??= AuraPerfil.FormaAscendidaTres();

        /// <summary>v6.50.53 — El perfil de LA FORMA ASCENDIDA 4 (EL
        /// SERAFÍN: la iconografía de Isaías 6 — las seis alas, el
        /// cuerpo que arde, el halo triple con el trisagión, la corona
        /// del Rey de Gloria, los rayos de Dios y la bruma santa),
        /// creado UNA vez.</summary>
        private static AuraPerfil PerfilAscendidaCuatro =>
            _perfilAscendidaCuatro ??= AuraPerfil.FormaAscendidaCuatro();

        // v6.112 — LAS LUCES 5, 6, 7, 9 Y 10 MURIERON por la letra del
        // usuario («las otras formas 5, 6, 7, 9, 10 pueden ser borradas»)
        // — sus perfiles y modos (8, 9, 10, 12, 13) también.

        /// <summary>v6.110 — El perfil de LA FORMA ASCENDIDA 8 (v6.111
        /// LAS OFANIM: las ruedas dentro de ruedas de Ezequiel con sus
        /// ojos de luz — la octava luz que el usuario conservó), creado
        /// UNA vez.</summary>
        private static AuraPerfil PerfilAscendidaOcho =>
            _perfilAscendidaOcho ??= AuraPerfil.FormaAscendidaOcho();

        /// <summary>v6.50.54 — El perfil de EL HALO ARCOÍRIS (el arcoíris
        /// de la Forma 3 destilado: SOLO la banda pequeña alrededor de la
        /// cabeza), creado UNA vez.</summary>
        private static AuraPerfil PerfilHaloArcoiris =>
            _perfilHaloArcoiris ??= AuraPerfil.HaloArcoiris();

        /// <summary>v6.50.23 — El perfil de la brasa del eclipse, creado UNA vez.</summary>
        private static AuraPerfil PerfilBrasa =>
            _perfilBrasa ??= AuraPerfil.BrasaDelEclipse();

        public override void SetStaticDefaults()
        {
            Main.projFrames[Type] = 1;
        }

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = false;      // cosmético: no toca nada
            Projectile.penetrate = -1;
            Projectile.timeLeft = 6;          // el dueño lo refresca
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
        }

        /// <summary>El modo del portador (0 hambre · 2 ascendida · 3 brasa ·
        /// 4 ascendida 2 · 5 ascendida 3 · 6 ascendida 4 · 7 halo arcoíris ·
        /// 11 ascendida 8 — el 1 era la corona rúnica, muerta en la
        /// v6.50.44; los modos 8, 9, 10, 12 y 13 murieron en la v6.112
        /// con las luces 5, 6, 7, 9 y 10).</summary>
        private int Modo => (int)Projectile.ai[0];

        /// <summary>¿El dueño sigue VISTIENDO el aura de este modo?</summary>
        private bool SigueViva(Player duenio)
        {
            switch (Modo)
            {
                case 0:
                    return duenio.whoAmI == Main.myPlayer &&
                           duenio.GetModPlayer<JugadorDeFragmentos>().MomentosHambre > 0;
                case 2:
                    // v6.118 — el aura vive con la bandera REAL o la VISUAL
                    // de la Forma Eterna (la visual viste sin volar).
                    return duenio.GetModPlayer<JugadorCosmetico>().FormaAscendida ||
                           duenio.GetModPlayer<JugadorCosmetico>().FormaAscendidaVisual;
                case 3:
                    return duenio.GetModPlayer<JugadorCosmetico>().BrasaDelEclipse;
                case 4:
                    return duenio.GetModPlayer<JugadorCosmetico>().FormaAscendidaDos;
                case 5:
                    return duenio.GetModPlayer<JugadorCosmetico>().FormaAscendidaTres;
                case 6:
                    return duenio.GetModPlayer<JugadorCosmetico>().FormaAscendidaCuatro;
                // v6.110 - la octava luz (el modo 11): LAS OFANIM.
                case 11:
                    return duenio.GetModPlayer<JugadorCosmetico>().FormaAscendidaOcho ||
                           duenio.GetModPlayer<JugadorCosmetico>().FormaAscendidaOchoVisual;
                case 7:
                    return duenio.GetModPlayer<JugadorCosmetico>().HaloArcoiris;
            }
            return false;
        }

        /// <summary>El PERFIL del aura de este modo.</summary>
        private AuraPerfil Perfil(Player duenio)
        {
            switch (Modo)
            {
                case 0: return duenio.GetModPlayer<JugadorDeFragmentos>().AuraHambrePublica();
                case 2: return PerfilAscendida;
                case 3: return PerfilBrasa;
                case 4: return PerfilAscendidaDos;
                case 5: return PerfilAscendidaTres;
                case 6: return PerfilAscendidaCuatro;
                case 11: return PerfilAscendidaOcho;    // v6.110 - la octava luz (Las Ofanim)
                case 7: return PerfilHaloArcoiris;
            }
            return null;
        }

        public override void AI()
        {
            Player duenio = Main.player[Projectile.owner];

            if (duenio == null || !duenio.active || duenio.dead || !SigueViva(duenio))
            {
                Projectile.Kill();
                return;
            }

            // Pegado al dueño, siempre.
            Projectile.Center = duenio.Center;
            Projectile.velocity = Vector2.Zero;
            Projectile.timeLeft = 6;

            // LAS PARTÍCULAS corren en la AI (el contrato de la casa —
            // nunca en el render).
            AuraPerfil p = Perfil(duenio);
            if (p != null)
                LibreriaDeAuras.ActualizarJugador(duenio, p);

            // La luz suave del modo (la corona ilumina, el hambre oscurece).
            // v6.50.44 — LA LUZ DIVINA del ascendido: más cálida, más
            // ancha y RESPIRANDO (el pulso lento de un dios).
            else if (Modo == 2)
            {
                float alba = 0.85f + 0.15f * MathF.Sin(Main.GlobalTimeWrappedHourly * 1.6f);
                Lighting.AddLight(Projectile.Center, 0.30f * alba, 0.24f * alba, 0.11f * alba);
            }
            // v6.50.23 — LA BRASA: la LUZ de la petición — cálida (oro
            // con rojo) y LATE con el corazón de la brasa (el doble
            // golpe de 84 bpm del perfil, la misma curva de LibreriaDeAuras).
            else if (Modo == 3)
            {
                float b = FracLatido(Main.GlobalTimeWrappedHourly * 1.4f);
                float golpe = MathF.Pow(MathF.Sin(MathHelper.Pi * b), 14f);
                float eco = MathF.Pow(MathF.Sin(MathHelper.Pi * FracLatido(b + 0.18f)), 14f);
                float lat = 1f + 0.45f * (golpe + 0.55f * eco);
                Lighting.AddLight(Projectile.Center, 0.30f * lat, 0.13f * lat, 0.02f * lat);
            }
            // v6.50.54 — EL HALO ARCOÍRIS: la luz blanca del prisma (suave,
            // constante — el aro no molesta: ADORNA).
            else if (Modo == 7)
            {
                Lighting.AddLight(Projectile.Center - new Vector2(0f, 18f),
                    new Vector3(0.26f, 0.24f, 0.20f));
            }
        }

        /// <summary>La parte fraccionaria (siempre positiva).</summary>
        private static float FracLatido(float x) => x - MathF.Floor(x);

        public override bool PreDraw(ref Color lightColor)
        {
            // v6.127 — LA PRESA TRAGADA: el portador está DENTRO del libro
            // (hideEntirePlayer lo oculta TODO) — el cosmético se apaga CON
            // él (la letra: «el grimorio debe devorar al jugador en su
            // conjunto… con todo lo que tiene es devorado» — nada flota
            // solo junto al festín). Renace cuando la puerta gira.
            if (global::AethonModPrueba.Content.Projectiles.Definitivas.DevoracionEterna.Tragado &&
                Projectile.owner == Main.myPlayer)
                return false;
            if (Main.dedServ) return false;

            Player duenio = Main.player[Projectile.owner];
            if (duenio == null || !duenio.active || duenio.dead) return false;

            AuraPerfil p = Perfil(duenio);
            if (p == null) return false;

            // v6.49 — EL CONTRATO DEL BOOL (el de OleadaNPC):
            // DibujarJugadorAditivo cierra el lote del pase, vuelva SU
            // aditivo y DEVUELVE true; aquí se reabre TAL CUAL. El End
            // manual del patrón v6.10 moría con el End interno del
            // FlushAdditive (excepción tragada + reapertura a ciegas).
            try
            {
                if (LibreriaDeAuras.DibujarJugadorAditivo(duenio, p))
                    LibreriaDeAuras.ReabrirLoteVanilla();
            }
            catch { try { LibreriaDeAuras.ReabrirLoteVanilla(); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AureolaAuraPortador", exRegistro); } }

            return false; // el halo SE dibuja solo (el vuelco fue el dibujo)
        }
    }
}
