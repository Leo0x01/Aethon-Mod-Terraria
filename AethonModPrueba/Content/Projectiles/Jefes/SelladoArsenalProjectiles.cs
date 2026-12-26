using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Effects.Bruma;

namespace AethonModPrueba.Content.Projectiles.Jefes
{
    // ======================================================================
    //  SELLADOARSENALPROJECTILES — v6.189 — LA COREOGRAFÍA COMPLETA DEL
    //  ARSENAL DEL DIOS SELLADO.
    //
    //  LA LETRA DEL DUEÑO (literal): «regenera la coreografia para el jefe
    //  de Aethon Sellado usando ahora todo el arcenal que tiene el grimorio
    //  asi como nuevos ataques que puedas crear usando nuestras librerias
    //  y herramientas, y ataques usandos las armas que existen en el mod
    //  que no seran activadas para el jugador, se creativo con el proceso».
    //
    //  Por eso este archivo es el arsenal ENTERO del sello: cada ataque es
    //  un proyectil HOSTIL de la casa (la lógica del jefe separada del
    //  grimorio — la regla de la v6.184: sus ataques jamás golpean al
    //  propio dios), dibujado con los pinceles del motor (VFXCore, LibreriaDeSigilos,
    //  LibreriaDeLumen, LibreriaDeOndas, EfectoDeBruma, LibreriaDeSombras, RenderizadorDeSolRunico) y con las
    //  firmas de las armas del mod que el jugador NUNCA podrá activar.
    //
    //  ── v6.241 — LA VERDAD DEL CONTRATO: ESTOS PROYECTILES NO SE USAN EN LA
    //  PELEA. La cabecera decía «AethonSellado.cs SOLO llama a estos Spawn»:
    //  desde la v6.195 nada los llama. Los quince proyectiles de este archivo
    //  (y los dos de SelladoProjectiles.cs) existen y compilan, pero ningún
    //  archivo del dios lanza ninguno. La pelea real usa la familia de runas
    //  de ProyectilesDelSello.cs (el motor las pare con Parir<T>), la sombra
    //  de la página (SombraDeLaPaginaJefeProyectil) y el ojo soldado
    //  (SirvienteDeOjoSellado). De este archivo solo vive el ayudante
    //  SelladoArsenalComun, que sí usa ArsenalDivinoProjectiles.cs.
    //  La lista de abajo describe cómo se comporta CADA Spawn si se le
    //  llama; no describe la pelea de hoy.
    //  ── EL CONTRATO DE CADA SPAWN ──
    //  Cada Spawn lanza Projectile.NewProjectile(jefe.GetSource_FromAI(),
    //  origen, velocidad, Tipo, (int)daño, 4f, Main.myPlayer, ai0, ai1, ai2)
    //  con hostile = true / friendly = false en SetDefaults (R39: dueño
    //  Main.myPlayer + netUpdate al nacer). El «daño» llega YA multiplicado
    //  por el npc.damage del jefe — AQUÍ solo fracciones, jamás números
    //  absolutos (la regla de la casa).
    //
    //    · GiganteEsclavaSelladaProyectil.Spawn(NPC jefe, Vector2 origen, float daño)
    //        La esclava solar: nace 20 px → 120 px en 45 t, caza a 4 px/t
    //        (extraUpdates = 1: 2 px por actualización × 2) durante 6 s y
    //        luego IMPLOSIONA en una nova de bruma (radio 180, 1 pulso de
    //        zona) copiando la receta de BrumaNovaGiganteProyectil.
    //    · ChispaSelladaProyectil.Spawn(NPC jefe, Vector2 origen, float daño
    //        [, Vector2 vel, bool padre])
    //        La chispa suelta (66 t, 2 rebotes). Con «padre = true» es la
    //        LLUVIA: el PADRE (no el NPC) dirige las 22 chispas en 66 t.
    //    · EstrellaHijaSelladaProyectil.Spawn(NPC jefe, Vector2 origen, float daño)
    //        Estrella que orbita al jugador (130→70 px en 5 s) y le dispara
    //        3 chispas escalonadas con retícula previa.
    //    · TormentaSolarSelladoProyectil.Spawn(NPC jefe, Vector2 origen, float daño)
    //        El director de la tormenta: 7 columnas nebulares (telegrafo de
    //        36 t en el suelo + sol que cae desde arriba + onda de impacto).
    //    · DimensionNegraSelladaProyectil.Spawn(NPC jefe, Vector2 origen, float daño)
    //        Punto de bruma negra que ATRAE al jugador (vel += dir·0,35,
    //        tope suave, 2 s) y luego lo perfora con un rayo sostenido 20 t.
    //    · CometaEclipseSelladoProyectil.Spawn(NPC jefe, Vector2 origen, float daño
    //        [, Vector2 rumbo])
    //        Cometa de cola cuádruple que cruza en diagonal a 14 px/t dos
    //        veces (ida y vuelta).
    //    · AnilloPruebasSelladoProyectil.Spawn(NPC jefe, Vector2 origen, float daño)
    //        16 estrellas en círculo de 230 px que se cierra hasta 36 px
    //        sobre el jugador (inspirado en el arma de pruebas AnilloMagicoDePrueba).
    //    · MiradaSelladaProyectil.Spawn(NPC jefe, Vector2 origen, float daño)
    //        El ojo que carga 0,6 s con retícula giratoria y dispara un
    //        rayo sostenido 20 t (inspirado en ElOjoQueMira).
    //    · OchoSelladoProyectil.Spawn(NPC jefe, Vector2 origen, float daño)
    //        8 ojos alrededor del jugador (radio 210): retícula 36 t y luego
    //        rayos simultáneos hacia dentro.
    //    · SelloInvertidoSelladoProyectil.Spawn(NPC jefe, Vector2 origen, float daño)
    //        Anillo rúnico gigante (radio 170) que gira acelerando y lanza
    //        runas en espiral en ráfagas 5-3-2.
    //    · PaginaArrancadaSelladaProyectil.Spawn(NPC jefe, Vector2 origen, float daño)
    //        La sombra de página arrancada: aparece en el jugador y lo
    //        persigue en cadenas de 3 (cada 40 t se re-ancla más cerca).
    //    · TelegrafoSelladoProyectil.Spawn(NPC jefe, Vector2 origen, int ticks, int estilo)
    //        El AVISO sin daño (damage = 0): anillo rúnico (0), onda de
    //        choque convergente (1) o bruma (2). Muere solo.
    //    (Columna/Sol/Runa espiral son HIJOS internos con Spawn público por
    //     si el jefe quiere llamarlos directo, pero la coreografía normal
    //     los lanza su director.)
    //
    //  ── DAÑO: CONTACTO vs ZONA ──
    //  El contacto lo hace VANILLA (hostile = true + Projectile.damage; el
    //  patrón de SelladoProjectiles.cs — GolpeMotor.Golpear es para
    //  proyectiles AMIGOS golpeando NPC, aquí no aplica). El daño de ZONA
    //  (nova, impacto del sol, rayos) va por Player.Hurt con el guardián
    //  Main.netMode != MultiplayerClient (servidor/juego solo) y los
    //  i-frames de vanilla deduplican los rayos sostenidos.
    //
    //  ── REGLAS DE LA CASA (vivas en GiganteRoja/BrumaNova) ──
    //  nubes SOLO con EfectoDeBruma en coords de PANTALLA; los rayos jamás con
    //  sprites (LibreriaDeLumen.Ray / VFXCore.Quad / Capsule); VFXCore.Hash01
    //  determinista en Draw (Main.rand SOLO en AI, nunca en Draw); todo
    //  PreDraw termina VFXCore.RestaurarLoteVanilla(); return false; y sin
    //  catch { } vacíos (RegistroSistema.Fallo con contexto del ataque).
    // ======================================================================

    // ======================================================================
    //  SELLADOARSENALCOMUN — los helpers que comparte TODO el arsenal: el
    //  lanzador del contrato (dueño Main.myPlayer + netUpdate — R39), la
    //  presa del jefe, el daño de zona/rayo al JUGADOR (Player.Hurt — el
    //  patrón hostil de la casa) y la búsqueda de suelo para la tormenta.
    // ======================================================================
    public static class SelladoArsenalComun
    {
        // LA PALETA DEL SELLO: dorado y violeta (los tonos de la pareja del
        // dios) más la tinta oscura de las páginas.
        public static readonly Color OroSello = new(255, 206, 96);
        public static readonly Color PuntaOro = new(255, 240, 185);
        public static readonly Color VioletaSello = new(186, 108, 255);
        public static readonly Color CarminSello = new(255, 70, 90);
        public static readonly Color TintaNegra = new(24, 10, 30);

        // EL LANZADOR DEL CONTRATO: el jefe es la fuente (GetSource_FromAI),
        // el dueño es Main.myPlayer (R39) y el netUpdate viaja al nacer.
        public static int Lanzar(NPC jefe, Vector2 origen, Vector2 velocidad, int tipo, float daño,
            float ai0 = 0f, float ai1 = 0f, float ai2 = 0f)
        {
            if (jefe == null || Main.netMode == NetmodeID.MultiplayerClient) return -1;
            int idx = Projectile.NewProjectile(jefe.GetSource_FromAI(), origen, velocidad, tipo,
                (int)daño, 4f, Main.myPlayer, ai0, ai1, ai2);
            if (idx >= 0 && Main.projectile[idx].active) Main.projectile[idx].netUpdate = true;
            return idx;
        }

        // EL LANZADOR DE HIJOS: un proyectil del arsenal engendra otro. El
        // guardián de dueño evita el doble parto en red (el patrón de
        // GiganteRoja: solo el dueño Main.myPlayer reproduce).
        public static int LanzarHijo(Projectile padre, Vector2 origen, Vector2 velocidad, int tipo, float daño,
            float ai0 = 0f, float ai1 = 0f, float ai2 = 0f)
        {
            if (padre == null || padre.owner != Main.myPlayer || Main.netMode == NetmodeID.MultiplayerClient) return -1;
            int idx = Projectile.NewProjectile(padre.GetSource_FromAI(), origen, velocidad, tipo,
                (int)daño, 4f, Main.myPlayer, ai0, ai1, ai2);
            if (idx >= 0 && Main.projectile[idx].active) Main.projectile[idx].netUpdate = true;
            return idx;
        }

        // LA PRESA DEL JEFE: primero su target oficial, luego el más cercano.
        public static Player Presa(NPC jefe)
        {
            if (jefe == null) return null;
            int t = jefe.target;
            if (t >= 0 && t < Main.maxPlayers)
            {
                Player p = Main.player[t];
                if (p != null && p.active && !p.dead) return p;
            }
            return JugadorCercano(jefe.Center);
        }

        // EL JUGADOR MÁS CERCANO A UN PUNTO (los proyectiles no conocen al
        // NPC padre: buscan su propia presa).
        public static Player JugadorCercano(Vector2 pos, float maxDist = 2400f)
        {
            Player mejor = null;
            float mejorD = maxDist * maxDist;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (p == null || !p.active || p.dead) continue;
                float d = Vector2.DistanceSquared(p.Center, pos);
                if (d < mejorD) { mejorD = d; mejor = p; }
            }
            return mejor;
        }

        // EL DAÑO DE ZONA (un pulso): la nova, el impacto del sol. Solo en
        // servidor o juego individual — Player.Hurt se sincroniza solo.
        public static void GolpeZona(Projectile p, Vector2 centro, float radio, float daño)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || p == null) return;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player jug = Main.player[i];
                if (jug == null || !jug.active || jug.dead) continue;
                if (Vector2.Distance(jug.Center, centro) > radio) continue;
                int dir = Math.Sign(jug.Center.X - centro.X);
                if (dir == 0) dir = 1;
                jug.Hurt(PlayerDeathReason.ByProjectile(i, p.whoAmI), (int)MathF.Max(1f, daño), dir);
            }
        }

        // EL DAÑO DEL RAYO (línea sostenida): distancia punto-segmento contra
        // el haz; los i-frames de vanilla evitan el ametrallado.
        public static void GolpeRayo(Projectile p, Vector2 origen, Vector2 dir, float largo, float ancho, float daño)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || p == null) return;
            if (dir.LengthSquared() < 0.0001f) return;
            Vector2 d = Vector2.Normalize(dir);
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player jug = Main.player[i];
                if (jug == null || !jug.active || jug.dead) continue;
                Vector2 rel = jug.Center - origen;
                float proy = Vector2.Dot(rel, d);
                if (proy < -ancho || proy > largo + ancho) continue;
                float dist = MathF.Sqrt(MathF.Max(0f, rel.LengthSquared() - proy * proy));
                if (dist > ancho) continue;
                int golpe = Math.Sign(jug.velocity.X);
                if (golpe == 0) golpe = Math.Sign(d.X);
                if (golpe == 0) golpe = 1;
                jug.Hurt(PlayerDeathReason.ByProjectile(i, p.whoAmI), (int)MathF.Max(1f, daño), golpe);
            }
        }

        // EL SUELO BAJO UN PUNTO: la tormenta solar ancla sus telegrafos en
        // la tierra de verdad, no en el aire.
        public static Vector2 SueloBajo(Vector2 desde, int maxTiles = 70)
        {
            int tx = (int)(desde.X / 16f);
            int ty = (int)(desde.Y / 16f);
            if (tx < 40) tx = 40;
            if (tx > Main.maxTilesX - 40) tx = Main.maxTilesX - 40;
            if (ty < 40) ty = 40;
            for (int y = ty; y < ty + maxTiles && y < Main.maxTilesY - 40; y++)
            {
                Tile tile = Main.tile[tx, y];
                if (tile != null && tile.HasTile && Main.tileSolid[tile.TileType])
                    return new Vector2(tx * 16f + 8f, y * 16f);
            }
            return new Vector2(tx * 16f + 8f, (ty + maxTiles) * 16f);
        }

        // LOS BORDES DEL MUNDO SE LO TRAGAN (la guardia de la pareja v6.184).
        public static bool FueraDelMundo(Vector2 c)
        {
            return c.X < 60f || c.X > (Main.maxTilesX - 4) * 16f ||
                   c.Y < 60f || c.Y > (Main.maxTilesY - 4) * 16f;
        }

        // SEMILLA determinista por proyectil (para Hash01 en Draw).
        public static int Semilla(Projectile p) => p != null ? p.whoAmI * 31 + 7 : 11;

        // EL SUAVIZADO de las aperturas y cierres (smoothstep).
        public static float Suavizado(float k)
        {
            k = MathHelper.Clamp(k, 0f, 1f);
            return k * k * (3f - 2f * k);
        }

        // ==================================================================
        //  v6.189 — EL OJO-VIVO (N7): las animaciones de CRIATURA que
        //  comparten la Mirada y los Ocho. LA LETRA del dueño: «en
        //  cualquier ataque donde aparecen un ojo de aethon sellado
        //  este ojo debe ser un minion completamente animado». Todo
        //  determinista por Hash01 (R5/R22: Main.rand JAMÁS en Draw) y
        //  TODO por quads del búfer de la casa (mundo → FlushAdditive).
        // ==================================================================

        /// <summary>EL PARPADEO (a): el párpado de bruma cierra 8 t cada
        /// ~2,4 s. Devuelve la APERTURA 0..1 (1 = del todo abierto). El
        /// tempo nace del whoAmI: dos ojos jamás parpadean a la vez.</summary>
        public static float ParpadeoOjo(int semilla, float tiempo)
        {
            float ciclo = 2.4f;                       // un parpadeo cada 2,4 s
            float fase = VFXCore.Hash01(semilla, 11, 3) * ciclo;   // el tempo propio
            float t = (tiempo + fase) % ciclo;
            if (t < 0f) t += ciclo;
            if (t < 0.133f) return 1f - t / 0.133f;       // 8 t bajando (cierra)
            if (t < 0.266f) return 0f;                     // 8 t cerrado
            if (t < 0.40f) return (t - 0.266f) / 0.133f;   // 8 t subiendo (abre)
            return 1f;                                  // el resto: abierto
        }

        /// <summary>LA MIRADA VIVA (c): la sacada la resuelve el AI de
        /// cada ojo con SU estado en localAI (el rumbo FIJADO salta cada
        /// 20-40 t — nada de lerp continuo: los ojos no deslizan, FIJAN;
        /// en la fase del rayo las sacadas se avivan a 4 t). El refijo
        /// lleva su temblor propio (±0,15 rad por Hash01 — el micro-
        /// movimiento del ojo que acaba de saltar).</summary>

        /// <summary>LA ESTRELLA DE 7 PUNTAS (d): el iris ENOJADO de la
        /// casa — la pupila se vuelve la estrella del sello (7 puntas,
        /// quads del búfer, girando). Dibuja EN el búfer aditivo abierto
        /// por el llamador (mundo). Copia la receta de la corona del
        /// sello: 14 rayos alternos oro/violeta desde el centro.</summary>
        public static void EstrellaSietePuntas(Vector2 centro, float radio, float giro,
            float alfa, float tiempo)
        {
            if (alfa <= 0.02f || radio < 1f) return;
            // LAS 7 PUNTAS: triángulos finos (quads estirados) — 7 largos
            // + 7 cortos entre ellos (la silueta de la estrella de la casa)
            for (int p = 0; p < 7; p++)
            {
                float ang = giro + p * (MathHelper.TwoPi / 7f);
                Vector2 punta = centro + ang.ToRotationVector2() * radio;
                VFXCore.Line(centro, punta, PuntaOro * (0.85f * alfa), radio * 0.16f);
                // el valle entre puntas: el rayo corto que cierra la silueta
                float angV = ang + MathHelper.Pi / 7f;
                Vector2 valle = centro + angV.ToRotationVector2() * (radio * 0.45f);
                VFXCore.Line(centro, valle, VioletaSello * (0.45f * alfa), radio * 0.10f);
            }
            // EL CORAZÓN de la estrella: late (1±0,08 a 1,1 Hz — respira con
            // el iris, la firma del sello vivo)
            float late = 1f + 0.08f * MathF.Sin(tiempo * MathHelper.TwoPi * 1.1f);
            VFXCore.Quad(centro, PuntaOro * (0.9f * alfa), radio * 0.42f * late);
        }

        /// <summary>LOS TRENZAS DE BRUMA (e): las 3 colitas de niebla que
        /// ondean DETRÁS del ojo (deterministas — la bruma de PANTALLA de
        /// la casa: EfectoDeBruma.Cloud dentro de SU lote BeginMass/End).</summary>
        public static void TrenzasDeBruma(Vector2 centroMundo, float radio, Vector2 rumbo,
            float alfa, float tiempo, int semilla)
        {
            if (alfa <= 0.02f) return;
            EfectoDeBruma.BeginMass();
            try
            {
                Vector2 cs = centroMundo - Main.screenPosition;
                Vector2 atras = -rumbo;
                for (int k = 0; k < 3; k++)
                {
                    float lado = (k - 1) * 0.4f;   // las tres: una al centro, dos a los lados
                    float ondula = MathF.Sin(tiempo * (1.7f + 0.4f * k) + VFXCore.Hash01(semilla, k, 13) * 6.28f);
                    Vector2 dir = (atras + rumbo.RotatedBy(MathHelper.PiOver2) * (lado + 0.12f * ondula)).SafeNormalize(atras);
                    Vector2 pos = cs + dir * (radio * (0.8f + 0.35f * k));
                    float tam = radio * (0.8f - 0.16f * k) * (1f + 0.1f * ondula);
                    EfectoDeBruma.Cloud(pos, tam, new Color(52, 24, 84), semilla + k * 53,
                        tiempo + k * 0.7f, 4, alpha: 0.5f * alfa);
                }
            }
            finally
            {
                try { Main.spriteBatch.End(); }
                catch (System.Exception exRegistro)
                { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.Trenzas", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }
        }

        /// <summary>EL RAYO CONCENTRADO DEL SELLO (N7b — la firma de la
        /// casa, nacida del antiguo Rayo Concentrado 2): núcleo blanco + halo
        /// dorado + bordes que CHISPEAN con quads jitterados a lo largo
        /// de la línea (Hash01 determinista), ancho que PULSA
        /// (anchoNominal ± 8 px). Origen y fin EXACTOS. Dibuja directo
        /// al lote aditivo ABIERTO por el llamador (coords de PANTALLA —
        /// el contrato de LibreriaDeLumen.Ray). La receta: (1) LA FUNDA — el
        /// velo ancho violeta (×1,7 del ancho, tenue); (2) EL CUERPO —
        /// halo dorado (el LibreriaDeLumen.Ray de la casa); (3) LAS CHISPAS del
        /// borde — cápsulas cortas a lo largo con jitter perpendicular
        /// Hash01 (los «bordes que chispean» de la letra); (4) EL NÚCLEO
        /// blanco (×0,32) + LA BOCA cegadora en el origen.</summary>
        public static void RayoConcentradoSellado(SpriteBatch batch, Vector2 origenPantalla,
            Vector2 dir, float largo, float anchoNominal, float intensidad, float pulso,
            int semilla, float tiempo)
        {
            if (batch == null || intensidad <= 0.02f || largo < 4f) return;
            if (dir.LengthSquared() < 0.001f) dir = -Vector2.UnitY;
            dir.Normalize();

            // EL ANCHO QUE PULSA (26±8 px — la respiración del conducto):
            // 0,7..1,15 del nominal, la fase la pone el llamador.
            float thick = 0.7f + 0.45f * MathHelper.Clamp(pulso, 0f, 1f);
            float ancho = anchoNominal * thick;

            // (1) LA FUNDA — velo violeta ancho (×1,7 — la atmósfera del haz)
            LibreriaDeLumen.Ray(batch, origenPantalla, dir, largo, ancho * 1.7f,
                VioletaSello, 0.28f * intensidad, pulso);

            // (2) EL CUERPO — el rayo dorado de la casa (velo+cuerpo+núcleo
            //     + la boca cegadora: TODO el paquete LibreriaDeLumen.Ray)
            LibreriaDeLumen.Ray(batch, origenPantalla, dir, largo, ancho,
                OroSello, 0.85f * intensidad, pulso);

            // (3) LAS CHISPAS DEL BORDE — cápsulas cortas a lo largo de la
            //     línea con JITTER perpendicular determinista (Hash01 por
            //     segmento y por tick-4): el borde VIVO que chispea.
            int flick = (int)(tiempo * 15f) & 0x3FF;
            int chispas = (int)(largo / 46f);
            if (chispas > 2)
            {
                for (int i = 0; i < chispas; i++)
                {
                    if (VFXCore.Hash01(semilla, i, flick) < 0.55f) continue;  // viva o muerta
                    float f = (i + 0.5f) / chispas;
                    Vector2 p = origenPantalla + dir * (largo * f);
                    float lado = VFXCore.Hash01(semilla, i, flick + 7) < 0.5f ? -1f : 1f;
                    float off = ancho * (0.5f + 0.35f * VFXCore.Hash01(semilla, i, flick + 13));
                    Vector2 normal = new(-dir.Y, dir.X);
                    float ang = (float)Math.Atan2(dir.Y, dir.X) + MathHelper.PiOver2;
                    Vector2 c = p + normal * (lado * off);
                    float len = 14f + 18f * VFXCore.Hash01(semilla, i, flick + 29);
                    VFXCore.Capsule(c, len, 4.5f, ang,
                        PuntaOro * (0.5f * intensidad * (1f - f * 0.5f)));
                }
            }

            // (4) EL NÚCLEO BLANCO — la vena caliente de punta a punta (la
            //     proporción ×0,32 del LibreriaDeLumen.Ray, más larga: concentra)
            LibreriaDeLumen.Ray(batch, origenPantalla + dir * 2f, dir, largo * 0.98f,
                ancho * 0.32f, PuntaOro, 0.95f * intensidad, pulso);
        }

        /// <summary>EL PUNTO DE IMPACTO del rayo (N7b): traza el haz
        /// contra los tiles desde el origen (pasos de 16 px, tope el
        /// largo) y devuelve dónde TERMINA de verdad el rayo (el primer
        /// tile sólido) — para la onda LibreriaDeOndas.Shock en el suelo.</summary>
        public static Vector2 FinDelRayo(Vector2 origen, Vector2 dir, float largo)
        {
            if (dir.LengthSquared() < 0.001f) return origen;
            dir.Normalize();
            int pasos = (int)(largo / 16f);
            for (int i = 1; i <= pasos; i++)
            {
                Vector2 p = origen + dir * (16f * i);
                int tx = (int)(p.X / 16f), ty = (int)(p.Y / 16f);
                if (tx < 20 || tx > Main.maxTilesX - 20 || ty < 20 || ty > Main.maxTilesY - 20)
                    return p;
                Tile tile = Main.tile[tx, ty];
                if (tile != null && tile.HasTile && Main.tileSolid[tile.TileType]) return p;
            }
            return origen + dir * largo;
        }
    }

    // ======================================================================
    //  TELEGRAFOSELLADOPROJECTILE — EL AVISO DE LA CASA.
    //
    //  LA LETRA: el arsenal entero avisa antes de golpear («se creativo
    //  con el proceso» — la coreografía se LEE antes de doler). Este
    //  proyectil es SOLO el aviso: damage = 0 (el contacto no existe),
    //  dibuja y muere solo. estilo 0 = anillo rúnico (LibreriaDeSigilos.AnilloRunico),
    //  1 = onda convergente (LibreriaDeOndas.Shock al revés), 2 = bruma (EfectoDeBruma).
    //  ai[0] = ticks de vida · ai[1] = estilo.
    // ======================================================================
    public class TelegrafoSelladoProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;          // la lógica del jefe… pero:
            Projectile.damage = 0;              // SIN daño: es puro aviso
            Projectile.penetrate = -1;
            Projectile.netImportant = true;
        }

        public override void OnSpawn(IEntitySource source)
        {
            // el aviso vive EXACTAMENTE los ticks pedidos (y el daño 0 del
            // NewProjectile lo refuerza — la letra del contrato)
            Projectile.timeLeft = Math.Max(6, (int)Projectile.ai[0]);
            Projectile.velocity = Vector2.Zero;
        }

        public static int Spawn(NPC jefe, Vector2 origen, int ticks, int estilo, float rumbo = 0f)
        {
            int idx = SelladoArsenalComun.Lanzar(jefe, origen, Vector2.Zero,
                ModContent.ProjectileType<TelegrafoSelladoProyectil>(), 0f, ticks, estilo);
            if (idx >= 0 && idx < Main.maxProjectiles)
            {
                Main.projectile[idx].localAI[0] = rumbo;   // v6.194 (T3): la LÍNEA de visión
                Main.projectile[idx].netUpdate = true;
            }
            return idx;
        }

        public override void AI()
        {
            try
            {
                if (Projectile.timeLeft <= 2 && !Main.dedServ)
                    Lighting.AddLight(Projectile.Center, 0.55f, 0.35f, 0.15f);
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.Telegrafo", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { Dibujar(); }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.Telegrafo.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        private void Dibujar()
        {
            float t = Main.GlobalTimeWrappedHourly;
            int total = Math.Max(6, (int)Projectile.ai[0]);
            float progreso = MathHelper.Clamp(1f - Projectile.timeLeft / (float)total, 0f, 1f);
            int estilo = (int)Projectile.ai[1];
            // EL CHILLIDO: el aviso late rápido justo antes del golpe (la
            // firma de LibreriaDeOndas.Telegrafo, aplicada al alpha general)
            float late = progreso > 0.75f
                ? 0.6f + 0.4f * MathF.Sin(t * 18f * MathF.PI) * ((progreso - 0.75f) / 0.25f)
                : 1f;
            float fade = (1f - progreso) * 0.2f + 0.8f;

            if (estilo == 5)
            {
                // v6.194 (T3) — LA LÍNEA DE VISIÓN (la letra: «sin aviso o
                //     linea de vision»): el RAYO que viene se DIBUJA ANTES
                //     de nacer — el haz completo, del jefe a la presa, con
                //     la intensidad creciendo hasta el golpe. Tres fundas
                //     (la ancha tenue, la media y el núcleo) + el latido
                //     final del chillido: el jugador VE por dónde vendrá
                //     la sentencia y la esquiva ANTES de que exista.
                //     v6.195 — EL ARREGLO DEL LOTE: en la v6.194 estas tres
                //     fundas y el ojo se dibujaban con Main.spriteBatch.Draw
                //     DIRECTO tras VFXCore.Begin() — pero Begin() solo vacía
                //     el BÚFER de cuadros (no abre ningún SpriteBatch) y el
                //     PreDraw entra con el lote CERRADO: el mismo «Draw was
                //     called, but Begin has not yet been called» del Sol
                //     Coronado. Ahora son cuadros del búfer (coords de MUNDO)
                //     y FlushAdditive abre, dibuja y cierra SU lote.
                float rumbo = Projectile.localAI[0];
                Vector2 desde = Projectile.Center - Main.screenPosition;
                Vector2 hasta = desde + rumbo.ToRotationVector2() * 900f;
                VFXCore.Begin();
                try
                {
                    for (int capa = 0; capa < 3; capa++)
                    {
                        float ancho = capa == 0 ? 40f : capa == 1 ? 22f : 9f;
                        Color c = capa == 0 ? new Color(108, 56, 184)
                            : capa == 1 ? new Color(176, 118, 255)
                            : new Color(248, 240, 255);
                        float alfa = (capa == 0 ? 0.20f : capa == 1 ? 0.34f : 0.55f)
                            * fade * late * (0.35f + 0.65f * progreso);
                        Vector2 centro = (desde + hasta) * 0.5f;
                        float largo = Vector2.Distance(desde, hasta);
                        // la funda: SoftGlow estirado a (largo × ancho) px, girado
                        VFXCore.Quad(centro + Main.screenPosition, c * alfa,
                            new Vector2(largo, ancho), rumbo);
                    }
                    // y EL OJO QUE LO LANZA (la fuente del rayo, ardiendo)
                    var glow2 = VFXCore.SoftGlow;
                    if (glow2 != null)
                        VFXCore.Quad(desde + Main.screenPosition,
                            new Color(200, 150, 255) * (0.5f * fade * late),
                            glow2.Size() * 0.5f);
                }
                finally { VFXCore.FlushAdditive(); }
                // el anillo rúnico del estilo 0 también (el sello que cuenta)
                VFXCore.Begin();
                float aR = MathHelper.Lerp(96f, 40f, SelladoArsenalComun.Suavizado(progreso));
                LibreriaDeSigilos.AnilloRunico(Projectile.Center, aR, aR * 0.4f, -0.45f, t * 0.9f,
                    6, 0.8f, t, 0, SelladoArsenalComun.OroSello, SelladoArsenalComun.PuntaOro,
                    0.9f * fade * late);
                VFXCore.FlushAdditive();
            }
            else if (estilo == 0)
            {
                // EL ANILLO RÚNICO que se cierra sobre el aviso (búfer: mundo)
                VFXCore.Begin();
                float a = MathHelper.Lerp(96f, 40f, SelladoArsenalComun.Suavizado(progreso));
                LibreriaDeSigilos.AnilloRunico(Projectile.Center, a, a * 0.4f, -0.45f, t * 0.9f,
                    6, 0.8f, t, 0, SelladoArsenalComun.OroSello, SelladoArsenalComun.PuntaOro,
                    0.9f * fade * late);
                VFXCore.FlushAdditive();
            }
            else if (estilo == 1)
            {
                // LA ONDA CONVERGENTE: el frente corre HACIA DENTRA (el Shock
                // al revés — lo que va a nacer ya se siente)
                VFXCore.AbrirAdditive();
                try
                {
                    LibreriaDeOndas.Shock(Main.spriteBatch, Projectile.Center - Main.screenPosition,
                        1f - progreso, 110f, SelladoArsenalComun.VioletaSello,
                        0.65f * fade * late, SelladoArsenalComun.Semilla(Projectile), 7f,
                        CaidaDeOnda.Quadratic, chromatic: true);
                }
                finally { VFXCore.CerrarLoteSiAbierto(); }
            }
            else if (estilo == 2)
            {
                // v6.194 (T3) — LA FRANJA DE LA LLUVIA: los ataques que
                //     caen del cielo avisan SOBRE la presa — la franja
                //     vertical (170 px de ancho, del cielo al suelo) con
                //     sus gotas de tinta cayendo DENTRO: se ve DÓNDE va
                //     a llover la tormenta y el jugador sale de la franja.
                //     v6.195 — EL ARREGLO DEL LOTE (dos fallos de la v6.194):
                //     la franja y las gotas iban con Main.spriteBatch.Draw
                //     directo sobre el lote CERRADO (Begin() solo vacía el
                //     búfer), y la bruma llamaba RestaurarLoteVanilla() ANTES
                //     de EfectoDeBruma.BeginMass() — un Begin sobre otro Begin. Ahora
                //     son cuadros del búfer y la bruma abre su lote ella sola.
                VFXCore.Begin();
                try
                {
                    float rumbo = Projectile.localAI[0];
                    Vector2 base_ = Projectile.Center - Main.screenPosition;
                    // la franja: sobre la PRESA (el rumbo apunta a ella) —
                    // 400 px por delante del jefe, 130 de ancho, 480 de alto
                    Vector2 centro = base_ + rumbo.ToRotationVector2() * 400f;
                    VFXCore.Quad(centro + Main.screenPosition,
                        new Color(120, 60, 200) * (0.16f * fade * late), new Vector2(130f, 480f));
                    // LAS GOTAS de tinta cayendo (deterministas: 7 gotas)
                    int sem = SelladoArsenalComun.Semilla(Projectile);
                    var glow = VFXCore.SoftGlow;
                    if (glow != null)
                    {
                        Vector2 gota = glow.Size() * new Vector2(0.08f, 0.30f);
                        for (int g = 0; g < 7; g++)
                        {
                            float gx = centro.X - 60f + VFXCore.Hash01(sem, g, 1) * 120f;
                            float caida = ((t * (2.2f + VFXCore.Hash01(sem, g, 2) * 2.0f)
                                + VFXCore.Hash01(sem, g, 3) * 480f) % 480f);
                            float gy = centro.Y - 240f + caida;
                            VFXCore.Quad(new Vector2(gx, gy) + Main.screenPosition,
                                new Color(196, 140, 255) * (0.5f * fade * late), gota);
                        }
                    }
                }
                finally { VFXCore.FlushAdditive(); }
                // y la bruma de siempre engordando en el jefe (el clima que se arma)
                EfectoDeBruma.BeginMass();
                try
                {
                    Vector2 c = Projectile.Center - Main.screenPosition;
                    EfectoDeBruma.Cloud(c, 30f + 50f * progreso, new Color(52, 24, 84),
                        SelladoArsenalComun.Semilla(Projectile), t, 4, alpha: 0.5f * fade * late);
                }
                finally
                {
                    try { Main.spriteBatch.End(); }
                    catch (System.Exception exRegistro)
                    { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.Telegrafo.Bruma", exRegistro); }
                    VFXCore.CerrarLoteSiAbierto();
                }
            }
            else
            {
                // LA BRUMA que engorda (EfectoDeBruma — coords de PANTALLA)
                EfectoDeBruma.BeginMass();
                try
                {
                    Vector2 c = Projectile.Center - Main.screenPosition;
                    EfectoDeBruma.Cloud(c, 30f + 50f * progreso, new Color(52, 24, 84),
                        SelladoArsenalComun.Semilla(Projectile), t, 4, alpha: 0.5f * fade * late);
                }
                finally
                {
                    try { Main.spriteBatch.End(); }
                    catch (System.Exception exRegistro)
                    { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.Telegrafo.Bruma", exRegistro); }
                    VFXCore.CerrarLoteSiAbierto();
                }
            }
        }
    }

    // ======================================================================
    //  GIGANTEESCLAVASELLADAPROJECTILE — LA ESCLAVA SOLAR DEL SELLO.
    //
    //  LA LETRA: «todo el arcenal que tiene el grimorio» — esta es la
    //  hermana SELLADA de la gigante roja del arma (GiganteRojaProyectil):
    //  nace pequeña (20 px), crece a 120 px en 45 t, caza al jugador a
    //  4 px/t durante 6 s (extraUpdates = 1 CONTROLADO: 2 px por
    //  actualización × 2, y la implosión corre a tick REAL con 0) y luego
    //  IMPLOSIONA: nova de bruma 1 s (radio 180, UN pulso de daño de zona)
    //  copiando la receta de BrumaNovaGiganteProyectil — cero texturas
    //  de anillo: la secuencia de lotes CerrarLoteSiAbierto → EfectoDeBruma.
    //  BeginMass → nubes → End → aliento → LibreriaDeOndas.Shock. El cuerpo es un
    //  sol rúnico ROJO SINIESTRO (RenderizadorDeSolRunico.DrawSunBody).
    //  ai[1] = edad en ticks reales · ai[2] = fase (0 nace/1 caza/2 nova).
    // ======================================================================
    public class GiganteEsclavaSelladaProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const float R_NACE = 20f;
        private const float R_PLENA = 120f;
        private const float T_NACE = 45f;
        private const float T_CAZA = 360f;      // 6 s de caza
        private const float T_NOVA = 60f;       // 1 s de implosión
        private const float VEL_UPDATE = 2f;    // × (extraUpdates+1) = 4 px/t
        private const float R_NOVA = 180f;

        private float Tick => Projectile.ai[1];
        private float TickNova => Projectile.ai[1] - T_NACE - T_CAZA;

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.tileCollide = false;
            Projectile.friendly = false;        // HOSTIL: la lógica del JEFE
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 1200;         // colchón: muere la máquina, no el reloj
            Projectile.extraUpdates = 1;        // 4 px/t (controlado: la nova lo baja a 0)
            Projectile.netImportant = true;
        }

        public override void OnSpawn(IEntitySource source)
        {
            Projectile.velocity *= 0.2f;
            if (!Main.dedServ)
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.4f), Projectile.Center);
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño)
        {
            Player presa = SelladoArsenalComun.Presa(jefe);
            Vector2 vel = Vector2.Zero;
            if (presa != null)
            {
                vel = presa.Center - origen;
                if (vel.Length() > 1f) vel = Vector2.Normalize(vel) * VEL_UPDATE;
            }
            return SelladoArsenalComun.Lanzar(jefe, origen, vel,
                ModContent.ProjectileType<GiganteEsclavaSelladaProyectil>(), daño);
        }

        public override void AI()
        {
            try
            {
                // LA EDAD EN TICKS REALES: con extraUpdates = 1 la IA corre
                // dos veces por tick — el contador fraccionario no miente.
                Projectile.ai[1] += 1f / (Projectile.extraUpdates + 1f);
                switch ((int)Projectile.ai[2])
                {
                    case 0: AINace(); break;
                    case 1: AICaza(); break;
                    default: AINova(); break;
                }
                AjustarCaja();
                if (SelladoArsenalComun.FueraDelMundo(Projectile.Center)) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.GiganteEsclava", exRegistro); }
        }

        private void IrAFase(int fase)
        {
            Projectile.ai[2] = fase;
            Projectile.ai[1] = fase == 1 ? T_NACE : T_NACE + T_CAZA;
            Projectile.netUpdate = true;
        }

        private void AINace()
        {
            Projectile.velocity *= 0.94f;
            if (Tick >= T_NACE) IrAFase(1);
        }

        private void AICaza()
        {
            Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);
            if (presa != null)
            {
                Vector2 hacia = presa.Center - Projectile.Center;
                float l = hacia.Length();
                if (l > 1f)
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity,
                        hacia / l * VEL_UPDATE, 0.16f);
            }
            if (!Main.dedServ && Projectile.ai[1] % 3f < 0.5f && Main.rand.NextBool(3))
            {
                var d = Dust.NewDustPerfect(Projectile.Center, DustID.Shadowflame,
                    new Vector2(0f, -0.25f), 130, new Color(168, 40, 70), 0.8f);
                d.noGravity = true;
            }
            if (Tick >= T_NACE + T_CAZA)
            {
                // LA IMPLOSIÓN: la caza termina, el mundo se calla un instante
                IrAFase(2);
                Projectile.extraUpdates = 0;        // CONTROLADO: la nova respira a tick real
                Projectile.velocity = Vector2.Zero;
                Projectile.netUpdate = true;
                if (!Main.dedServ)
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item88.WithPitchOffset(-0.5f), Projectile.Center);
            }
        }

        private void AINova()
        {
            // EL PULSO ÚNICO de zona: la nova golpea UNA vez al nacer (el
            // guardián localAI[0] vive en el servidor — el daño es suyo)
            if (Projectile.localAI[0] < 0.5f)
            {
                Projectile.localAI[0] = 1f;
                SelladoArsenalComun.GolpeZona(Projectile, Projectile.Center, R_NOVA, Projectile.damage);
                Projectile.netUpdate = true;
            }
            if (TickNova >= T_NOVA) Projectile.Kill();
        }

        private void AjustarCaja()
        {
            float r = RadioDeAhora();
            Vector2 centro = Projectile.Center;
            int lado = Math.Max(16, (int)MathF.Round(r));
            Projectile.width = lado;
            Projectile.height = lado;
            Projectile.Center = centro;
            if (!Main.dedServ)
                Lighting.AddLight(Projectile.Center, 0.75f, 0.25f, 0.3f);
        }

        private float RadioDeAhora()
        {
            switch ((int)Projectile.ai[2])
            {
                case 0:
                    {
                        float n = MathHelper.Clamp(Tick / T_NACE, 0f, 1f);
                        float ease = 1f - (1f - n) * (1f - n) * (1f - n);
                        return MathHelper.Lerp(R_NACE, R_PLENA, ease);
                    }
                case 1:
                    return R_PLENA + MathF.Sin(Main.GlobalTimeWrappedHourly * 2.2f) * 3f;
                default:
                    {
                        float k = MathHelper.Clamp(TickNova / T_NOVA, 0f, 1f);
                        return MathHelper.Lerp(R_PLENA, 10f, k * k);
                    }
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                if (Projectile.ai[2] < 2f) DibujarCuerpo();
                else DibujarNova();
            }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.GiganteEsclava.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        private void DibujarCuerpo()
        {
            float time = Main.GlobalTimeWrappedHourly;
            float R = RadioDeAhora();
            // LA PALETA ROJA SINIESTRA (la esclava del sello arde en carmesí
            // con el corazón violeta del vacío — lo invertido del oro)
            Color main = new Color(255, 60, 55);
            Color darker = new Color(120, 12, 26);
            Color accent = new Color(150, 0, 60);
            Color backHot = new Color(255, 25, 60);
            Color backRed = new Color(170, 0, 50);
            Color shine = new Color(255, 120, 130);
            float alphaMul = Projectile.ai[2] < 0.5f
                ? MathHelper.Lerp(0.55f, 1f, MathHelper.Clamp(Tick / T_NACE, 0f, 1f))
                : 1f;
            RenderizadorDeSolRunico.DrawSunBody(Projectile.Center - Main.screenPosition, R,
                Projectile.rotation + time * 0.15f, time,
                main, darker, accent, backHot, backRed, shine, 0.35f, alphaMul);

            // EL COLLAR DE SIRVIENTE: un aro rúnico fino que la marca como
            // esclava del sello (búfer: coords de mundo)
            VFXCore.Begin();
            LibreriaDeSigilos.AnilloRunico(Projectile.Center, R * 0.8f, R * 0.3f, -0.5f, time * 0.6f,
                6, MathF.Max(R / 120f, 0.4f), time, 1,
                SelladoArsenalComun.VioletaSello, SelladoArsenalComun.PuntaOro, 0.55f * alphaMul);
            VFXCore.FlushAdditive();
        }

        // LA NOVA: LA MISMA RECETA de BrumaNovaGiganteProyectil, a escala
        // de esclava (radio 180 → esc = 180/920). Círculo exterior carmesí,
        // círculo interior violeta, aliento aditivo, fogonazo y onda.
        private void DibujarNova()
        {
            float t = Main.GlobalTimeWrappedHourly;
            float vida = MathHelper.Clamp(TickNova / T_NOVA, 0f, 1f);
            float fadeIn = MathHelper.Clamp(vida * 5f, 0f, 1f);
            float apagon = 1f - vida;
            if (apagon <= 0.03f) return;

            float abre = 1f - (1f - vida) * (1f - vida) * (1f - vida);
            float radioNova = MathHelper.Lerp(0.14f, 1f, abre) * R_NOVA;
            float esc = R_NOVA / 920f;
            int semilla = SelladoArsenalComun.Semilla(Projectile);
            Vector2 centro = Projectile.Center - Main.screenPosition;
            Color masaRoja = new Color(112, 26, 30);
            Color masaClara = new Color(170, 60, 40);
            Color masaVioleta = new Color(52, 20, 84);

            VFXCore.CerrarLoteSiAbierto();
            EfectoDeBruma.BeginMass();
            try
            {
                if (vida < 0.35f)
                {
                    float corazon = 1f - vida / 0.35f;
                    EfectoDeBruma.Cloud(centro, 300f * esc * (0.6f + 0.4f * corazon), masaRoja,
                        semilla, t, 5, alpha: 0.55f * apagon * corazon);
                    EfectoDeBruma.Cloud(centro, 170f * esc * (0.6f + 0.4f * corazon), masaVioleta,
                        semilla + 7, t * 0.9f, 4, alpha: 0.40f * apagon * corazon);
                }
                for (int k = 0; k < 12; k++)
                {
                    float ang = k / 12f * MathHelper.TwoPi + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float tamano = (150f + 130f * vida) * esc;
                    EfectoDeBruma.Cloud(pos, tamano, masaRoja,
                        semilla + 17 + k * 31, t + k * 0.53f, 3, alpha: 0.58f * apagon * fadeIn);
                    EfectoDeBruma.Cloud(pos, tamano * 0.55f, masaClara,
                        semilla + 53 + k * 31, t * 0.8f + k * 0.4f, 2, alpha: 0.34f * apagon * fadeIn);
                }
                for (int k = 0; k < 8; k++)
                {
                    float ang = k / 8f * MathHelper.TwoPi + semilla * 0.31f - vida * 0.6f;
                    Vector2 pos = centro + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova * 0.55f;
                    EfectoDeBruma.Cloud(pos, (110f + 80f * vida) * esc, masaVioleta,
                        semilla + 101 + k * 37, t + k * 0.61f, 3, alpha: 0.46f * apagon * fadeIn);
                }
            }
            finally
            {
                try { Main.spriteBatch.End(); }
                catch (System.Exception exRegistro)
                { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.GiganteEsclava.Nova", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }

            // EL ALIENTO aditivo de la nova (la lectura nocturna)
            try
            {
                VFXCore.Begin();
                Color aliento = new Color(255, 120, 110);
                Color alientoVacio = new Color(170, 110, 255);
                for (int k = 0; k < 12; k++)
                {
                    float ang = k / 12f * MathHelper.TwoPi + semilla * 0.13f + vida * 0.45f;
                    Vector2 pos = Projectile.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.96f) * radioNova;
                    float late = 0.65f + 0.35f * MathF.Sin(t * 2.1f + k * 1.31f);
                    VFXCore.Quad(pos, aliento * (0.13f * apagon * fadeIn * late),
                        new Vector2(150f * esc, 150f * esc));
                }
                if (TickNova < 12f)
                {
                    float fogonazo = 1f - TickNova / 12f;
                    VFXCore.Quad(Projectile.Center,
                        new Color(255, 240, 225) * (0.65f * fogonazo * fogonazo),
                        new Vector2(360f * fogonazo * esc + 40f, 360f * fogonazo * esc + 40f));
                }
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.GiganteEsclava.Aliento", exRegistro); }

            // LA ONDA DE CHOQUE con aberración cromática
            float frente = TickNova / 24f;
            if (frente < 1f)
            {
                VFXCore.AbrirAdditive();
                try
                {
                    LibreriaDeOndas.Shock(Main.spriteBatch, centro, frente, R_NOVA,
                        new Color(255, 140, 120), 0.7f * (1f - frente), semilla, 12f,
                        CaidaDeOnda.Quadratic, chromatic: true);
                }
                catch (System.Exception exRegistro)
                { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.GiganteEsclava.Onda", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }
        }
    }

    // ======================================================================
    //  CHISPASELLADAPROJECTILE — LA CHISPA SUELTA Y LA LLUVIA.
    //
    //  LA LETRA: «ataques usando las armas que existen en el mod» — la
    //  chispa de cola de quads del arma de PRUEBAS (DestelloDePrueba), aquí
    //  morada y hostil. Dos modos: ai[0] = 0 es la chispa SUELTA (vuela,
    //  rebota 2 veces o 66 t); ai[0] = 1 es el PADRE de la lluvia: ¿quién
    //  dirige las 22 chispas en 66 t? LO DIRIGE EL PADRE (documentado —
    //  el NPC solo pare UN padre y se desentiende: menos acoplamiento con
    //  la IA del jefe; el padre guarda el daño en ai[2] y las hijas salen
    //  al 40 % — fracción del contrato, jamás número absoluto).
    // ======================================================================
    public class ChispaSelladaProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.tileCollide = true;       // la suelta REBOTA
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 72;            // el padre vive la lluvia entera
            Projectile.netImportant = true;
        }

        public override void OnSpawn(IEntitySource source)
        {
            if (Projectile.ai[0] < 0.5f) Projectile.timeLeft = 66;   // la hija muere joven
            else Projectile.tileCollide = false;                     // el padre flota sobre el suelo
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño, Vector2 vel = default, bool padre = false)
        {
            // sin rumbo explícito: se apunta sola a la presa (el NPC la tira
            // y se desentiende — el rumbo que viaja es el del contrato)
            if (vel == Vector2.Zero)
            {
                Player presa = SelladoArsenalComun.Presa(jefe);
                if (presa != null)
                {
                    vel = presa.Center - origen;
                    if (vel.Length() > 1f) vel = Vector2.Normalize(vel) * 9.5f;
                }
                else vel = -Vector2.UnitY * 9.5f;
            }
            return SelladoArsenalComun.Lanzar(jefe, origen, vel,
                ModContent.ProjectileType<ChispaSelladaProyectil>(),
                padre ? 0f : daño,                 // el padre NO golpea por contacto
                padre ? 1f : 0f, 0f,               // ai[0] = el modo
                padre ? daño : 0f);                // ai[2] = el daño que heredan las hijas
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                if (Projectile.ai[0] < 0.5f)
                {
                    Projectile.rotation += 0.22f;
                    return;
                }

                // EL PADRE: frena en el aire y dirige la lluvia (una chispa
                // cada 3 t hasta 22 — determinista por Hash01, jamás Main.rand)
                Projectile.velocity *= 0.88f;
                int nacidas = (int)Projectile.localAI[1];
                if (nacidas < 22 && Projectile.ai[1] % 3f == 0f &&
                    Projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center, 1800f);
                    Vector2 rumbo = -Vector2.UnitY;
                    if (presa != null)
                    {
                        rumbo = presa.Center - Projectile.Center;
                        if (rumbo.Length() > 1f) rumbo = Vector2.Normalize(rumbo);
                    }
                    float giro = (VFXCore.Hash01(Projectile.whoAmI, nacidas, 5) - 0.5f) * 0.6f;
                    Vector2 vel = rumbo.RotatedBy(giro) * 9.5f;
                    if (SelladoArsenalComun.LanzarHijo(Projectile, Projectile.Center, vel,
                        ModContent.ProjectileType<ChispaSelladaProyectil>(),
                        MathF.Max(1f, Projectile.ai[2] * 0.4f)) >= 0)
                        Projectile.localAI[1] = nacidas + 1;
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.Chispa", exRegistro); }
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            // LA HIJA rebota DOS veces y muere (la letra del diseño)
            if (Projectile.ai[0] < 0.5f && Projectile.localAI[0] < 2f)
            {
                Projectile.localAI[0] += 1f;
                if (MathF.Abs(oldVelocity.X) > MathF.Abs(oldVelocity.Y))
                    Projectile.velocity = new Vector2(-oldVelocity.X, oldVelocity.Y);
                else
                    Projectile.velocity = new Vector2(oldVelocity.X, -oldVelocity.Y);
                return false;
            }
            return true;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { Dibujar(); }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.Chispa.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        private void Dibujar()
        {
            float t = Main.GlobalTimeWrappedHourly;
            Vector2 c = Projectile.Center;
            bool padre = Projectile.ai[0] >= 0.5f;
            Vector2 rumbo = Projectile.velocity.LengthSquared() > 0.01f
                ? Vector2.Normalize(Projectile.velocity) : -Vector2.UnitY;

            // LA COLA DE QUADS (la firma del DestelloDePrueba): cápsulas que se
            // apagan tras el rumbo (lote directo: coords de PANTALLA)
            VFXCore.AbrirAdditive();
            try
            {
                int cola = padre ? 3 : 5;
                for (int i = 1; i <= cola; i++)
                {
                    float alfa = (1f - i / (float)(cola + 1)) * 0.5f;
                    Vector2 p = (c - rumbo * (i * 10f)) - Main.screenPosition;
                    VFXCore.Capsule(p, 8f, 15f - i * 2f,
                        rumbo.ToRotation() + MathHelper.PiOver2,
                        SelladoArsenalComun.VioletaSello * alfa);
                }
                VFXCore.Capsule(c - Main.screenPosition, 10f, 13f, Projectile.rotation,
                    Color.White * 0.7f);
            }
            finally { VFXCore.CerrarLoteSiAbierto(); }

            // EL CORAZÓN y, en el padre, el PEINE de la lluvia (búfer: mundo)
            VFXCore.Begin();
            VFXCore.Quad(c, SelladoArsenalComun.VioletaSello * 0.9f, padre ? 30f : 24f);
            VFXCore.Quad(c, Color.White * 0.8f, 10f);
            if (padre)
                LibreriaDeSigilos.AnilloRunico(c, 46f, 16f, -0.4f, t * 1.1f, 8, 0.7f, t, 1,
                    SelladoArsenalComun.VioletaSello, SelladoArsenalComun.PuntaOro, 0.6f);
            VFXCore.FlushAdditive();
        }
    }

    // ======================================================================
    //  ESTRELLAHIJASELLADAPROJECTILE — LA ESTRELLA HIJA DEL SELLO.
    //
    //  LA LETRA: «todo el arcenal del grimorio» — la estrella hija de los
    //  anillos solares (AnillosSolaresHijosGlobalProjectile), versión
    //  hostil: orbita al jugador (radio 130→70 en 5 s) y le dispara TRES
    //  chispas escalonadas (t = 58/104/150), cada una con su retícula de
    //  24 t dibujada SOBRE el jugador. El cuerpo es un sol rúnico pequeño
    //  (DrawSunBody) con su aro rúnico (LibreriaDeSigilos.AnilloRunico).
    //  ai[0] = ángulo base · ai[1] = edad · ai[2] = disparos hechos.
    // ======================================================================
    public class EstrellaHijaSelladaProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 210;
            Projectile.netImportant = true;
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño)
        {
            Player presa = SelladoArsenalComun.Presa(jefe);
            Vector2 vel = Vector2.Zero;
            float ang0 = 0f;
            if (presa != null)
            {
                ang0 = (origen - presa.Center).ToRotation();   // nace del lado del jugador que la vio
                vel = ang0.ToRotationVector2() * 2.5f;
            }
            return SelladoArsenalComun.Lanzar(jefe, origen, vel,
                ModContent.ProjectileType<EstrellaHijaSelladaProyectil>(), daño, ang0);
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                Projectile.rotation += 0.15f;
                Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);
                if (presa != null)
                {
                    // LA ÓRBITA QUE SE CIERRA: 130 → 70 px en 300 t (5 s)
                    float radio = MathHelper.Lerp(130f, 70f,
                        MathHelper.Clamp(Projectile.ai[1] / 300f, 0f, 1f));
                    float ang = Projectile.ai[0] + Projectile.ai[1] * 0.055f;
                    Vector2 objetivo = presa.Center + ang.ToRotationVector2() * radio;
                    Projectile.velocity = objetivo - Projectile.Center;
                }
                else Projectile.velocity *= 0.9f;

                // LAS TRES CHISPAS escalonadas (cada 46 t tras la primera)
                if (Projectile.ai[2] < 3f && Projectile.ai[1] >= 58f + Projectile.ai[2] * 46f)
                {
                    Projectile.ai[2]++;
                    Projectile.netUpdate = true;
                    if (presa != null && Projectile.owner == Main.myPlayer &&
                        Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        Vector2 rumbo = presa.Center - Projectile.Center;
                        if (rumbo.Length() < 1f) rumbo = -Vector2.UnitY;
                        rumbo = Vector2.Normalize(rumbo) * 9.5f;
                        float giro = (VFXCore.Hash01(Projectile.whoAmI, (int)Projectile.ai[2], 5) - 0.5f) * 0.36f;
                        SelladoArsenalComun.LanzarHijo(Projectile, Projectile.Center,
                            rumbo.RotatedBy(giro), ModContent.ProjectileType<ChispaSelladaProyectil>(),
                            MathF.Max(1f, Projectile.damage * 0.4f));
                    }
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.EstrellaHija", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { Dibujar(); }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.EstrellaHija.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        private void Dibujar()
        {
            float time = Main.GlobalTimeWrappedHourly;
            // EL CUERPO: sol rúnico dorado pequeño + su aro
            Color main = new Color(255, 206, 96);
            Color darker = new Color(148, 96, 20);
            Color accent = new Color(120, 70, 0);
            Color backHot = new Color(255, 190, 80);
            Color backRed = new Color(200, 120, 30);
            Color shine = new Color(255, 240, 185);
            RenderizadorDeSolRunico.DrawSunBody(Projectile.Center - Main.screenPosition, 17f,
                Projectile.rotation + time * 0.2f, time,
                main, darker, accent, backHot, backRed, shine, 0.5f, 1f);

            VFXCore.Begin();
            LibreriaDeSigilos.AnilloRunico(Projectile.Center, 30f, 11f, -0.5f, time * 0.8f,
                4, 0.6f, time, 0, main, SelladoArsenalComun.PuntaOro, 0.8f);

            // LA RETÍCULA: 24 t antes de cada chispa, un aro que se cierra
            // SOBRE el jugador (el aviso de la casa — leíble antes de doler)
            Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);
            if (presa != null)
            {
                float proxima = 34f + Projectile.ai[2] * 46f;   // 24 t antes de cada disparo
                float k = Projectile.ai[1] - proxima;
                if (k >= 0f && k <= 24f)
                {
                    float cierra = k / 24f;
                    float late = 0.6f + 0.4f * MathF.Sin(time * 18f * MathF.PI);
                    float a = MathHelper.Lerp(70f, 26f, SelladoArsenalComun.Suavizado(cierra));
                    LibreriaDeSigilos.AnilloRunico(presa.Center, a, a * 0.4f, -0.45f, time * 2.2f,
                        6, 0.8f, time, 2, SelladoArsenalComun.VioletaSello,
                        SelladoArsenalComun.PuntaOro, 0.85f * late);
                }
            }
            VFXCore.FlushAdditive();
        }
    }

    // ======================================================================
    //  TORMENTASOLARSELLADOPROJECTILE — EL DIRECTOR DE LA TORMENTA.
    //
    //  LA LETRA: el grimorio tiene soles y columnas (los soles rúnicos de
    //  SolRunicoProyectil); el sello los pone a llover SIETE veces. Este
    //  proyectil es SOLO el director (damage = 0, invisible): cada 10 t
    //  planta una columna en el suelo cerca del jugador y se muere al
    //  terminar. El daño lo llevan los soles que caen — el director lo
    //  guarda en ai[0] (la letra del contrato viaja en los ai, jamás en
    //  el contacto del director).
    //  ai[0] = daño de los soles · ai[1] = edad · localAI[0] = columnas.
    // ======================================================================
    public class TormentaSolarSelladoProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private static readonly float[] Offsets = { -420f, -280f, -140f, 0f, 140f, 280f, 420f };

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.damage = 0;              // el director no golpea: dirige
            Projectile.penetrate = -1;
            Projectile.timeLeft = 100;
            Projectile.netImportant = true;
        }

        public override void OnSpawn(IEntitySource source)
        {
            Projectile.velocity = Vector2.Zero;
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño)
        {
            return SelladoArsenalComun.Lanzar(jefe, origen, Vector2.Zero,
                ModContent.ProjectileType<TormentaSolarSelladoProyectil>(), 0f, daño);
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                int plantadas = (int)Projectile.localAI[0];
                if (plantadas < 7 && Projectile.ai[1] % 10f == 0f &&
                    Projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);
                    if (presa != null)
                    {
                        float off = Offsets[plantadas % Offsets.Length];
                        Vector2 suelo = SelladoArsenalComun.SueloBajo(presa.Center + new Vector2(off, 0f));
                        if (SelladoArsenalComun.LanzarHijo(Projectile, suelo, Vector2.Zero,
                            ModContent.ProjectileType<ColumnaNebularSelladoProyectil>(), 0f,
                            plantadas, 0f, MathF.Max(1f, Projectile.ai[0] * 0.85f)) >= 0)
                            Projectile.localAI[0] = plantadas + 1;
                    }
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.TormentaSolar", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                // EL PULSO DEL DIRECTOR: un aro tenue sobre el jugador que
                // respira mientras siembran las columnas (búfer: mundo)
                float time = Main.GlobalTimeWrappedHourly;
                Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);
                if (presa != null)
                {
                    VFXCore.Begin();
                    LibreriaDeSigilos.AnilloRunico(presa.Center, 250f, 90f, -0.5f, time * 0.3f,
                        12, 1.1f, time, 1, SelladoArsenalComun.OroSello,
                        SelladoArsenalComun.VioletaSello, 0.22f);
                    VFXCore.FlushAdditive();
                }
            }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.TormentaSolar.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  COLUMNANEBULARSELLADOPROJECTILE — EL ANILLO DE TELEGRAFO EN EL SUELO.
    //
    //  El aviso de la tormenta: 36 t con un anillo rúnico aplastado contra
    //  la tierra (la perspectiva del suelo: b pequeño y tilt pronunciado).
    //  Al cumplir los 36 t PARE UN SOL nebular 640 px más arriba y muere.
    //  ai[0] = índice (semilla) · ai[1] = edad · ai[2] = daño del sol.
    // ======================================================================
    public class ColumnaNebularSelladoProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const int T_TELEGRAFO = 36;

        public override void SetDefaults()
        {
            Projectile.width = 10;
            Projectile.height = 10;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.damage = 0;              // puro aviso: el daño es del sol
            Projectile.penetrate = -1;
            Projectile.timeLeft = T_TELEGRAFO + 2;
            Projectile.netImportant = true;
        }

        public override void OnSpawn(IEntitySource source)
        {
            Projectile.velocity = Vector2.Zero;
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño)
        {
            return SelladoArsenalComun.Lanzar(jefe, origen, Vector2.Zero,
                ModContent.ProjectileType<ColumnaNebularSelladoProyectil>(), 0f, 0f, 0f, daño);
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                if (!Main.dedServ)
                    Lighting.AddLight(Projectile.Center, 0.45f, 0.3f, 0.6f);
                if (Projectile.ai[1] >= T_TELEGRAFO)
                {
                    // EL SOL NACE ARRIBA: la columna lo llama desde el cielo
                    if (Projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.MultiplayerClient)
                        SelladoArsenalComun.LanzarHijo(Projectile,
                            new Vector2(Projectile.Center.X, Projectile.Center.Y - 640f),
                            new Vector2(0f, 13f),
                            ModContent.ProjectileType<SolNebularSelladoProyectil>(),
                            MathF.Max(1f, Projectile.ai[2]));
                    Projectile.Kill();
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.ColumnaNebular", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { Dibujar(); }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.ColumnaNebular.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        private void Dibujar()
        {
            float time = Main.GlobalTimeWrappedHourly;
            float progreso = MathHelper.Clamp(Projectile.ai[1] / T_TELEGRAFO, 0f, 1f);
            // EL CHILLIDO final del aviso
            float late = progreso > 0.75f
                ? 0.6f + 0.4f * MathF.Sin(time * 18f * MathF.PI)
                : 1f;
            float fade = 0.35f + 0.65f * progreso;
            int semilla = SelladoArsenalComun.Semilla(Projectile) + (int)Projectile.ai[0] * 37;

            // EL ANILLO CONTRA EL SUELO: aro elíptico aplastado (búfer: mundo)
            VFXCore.Begin();
            float a = 84f;
            LibreriaDeSigilos.AnilloRunico(Projectile.Center, a, a * 0.36f, -0.95f, time * 0.5f,
                6, 0.9f, time, 0, SelladoArsenalComun.OroSello,
                SelladoArsenalComun.VioletaSello, 0.85f * fade * late);
            // LAS CHISPAS que suben del anillo (Hash01 — determinista)
            for (int i = 0; i < 10; i++)
            {
                float h1 = VFXCore.Hash01(semilla, i, 3);
                float h2 = VFXCore.Hash01(semilla, i, 5);
                float ang = h1 * MathHelper.TwoPi + time * (0.6f + h2);
                float sube = ((time * (0.8f + h2) + h1) % 1f) * 70f;
                Vector2 p = Projectile.Center + new Vector2(MathF.Cos(ang) * a * 0.9f, -sube + MathF.Sin(ang) * a * 0.3f);
                VFXCore.Quad(p, SelladoArsenalComun.VioletaSello * (0.45f * fade * (1f - sube / 70f)), 9f);
            }
            VFXCore.FlushAdditive();

            // LA BRUMA que espera en el suelo (EfectoDeBruma — coords de PANTALLA)
            EfectoDeBruma.BeginMass();
            try
            {
                Vector2 c = Projectile.Center - Main.screenPosition;
                EfectoDeBruma.Cloud(c + new Vector2(0f, -10f), 54f, new Color(56, 30, 92),
                    semilla, time, 4, alpha: 0.4f * fade);
            }
            finally
            {
                try { Main.spriteBatch.End(); }
                catch (System.Exception exRegistro)
                { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.ColumnaNebular.Bruma", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }
        }
    }

    // ======================================================================
    //  SOLNEBULARSELLADOPROJECTILE — EL SOL QUE CAE EN LA COLUMNA.
    //
    //  LA LETRA: «todo el arcenal del grimorio» — el sol rúnico del arma,
    //  violeta de sello. Cae desde el cielo a 13 px/t (tileCollide: la
    //  tierra lo detiene), y al IMPACTAR suelta la onda de choque de la
    //  casa (LibreriaDeOndas.Shock) y UN pulso de daño de zona (radio 130).
    //  ai[0] = fase (0 cae / 1 impacto) · ai[1] = edad.
    // ======================================================================
    public class SolNebularSelladoProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const float R_SOL = 34f;
        private const float R_IMPACTO = 130f;

        public override void SetDefaults()
        {
            Projectile.width = 54;
            Projectile.height = 54;
            Projectile.tileCollide = true;      // la tierra lo detiene: ahí impacta
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 300;          // colchón: si no hay suelo, impacta al acabarse
            Projectile.netImportant = true;
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño)
        {
            return SelladoArsenalComun.Lanzar(jefe, origen, new Vector2(0f, 13f),
                ModContent.ProjectileType<SolNebularSelladoProyectil>(), daño);
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                if (Projectile.ai[0] < 0.5f)
                {
                    // LA CAÍDA: acelera apenas hasta su peso final
                    if (Projectile.velocity.Y < 15f) Projectile.velocity.Y += 0.08f;
                    if (Projectile.timeLeft <= 2) Impacto();
                    if (!Main.dedServ)
                        Lighting.AddLight(Projectile.Center, 0.6f, 0.35f, 0.85f);
                }
                else if (Projectile.timeLeft <= 1) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.SolNebular", exRegistro); }
        }

        private void Impacto()
        {
            if (Projectile.ai[0] >= 0.5f) return;   // el sol detona UNA sola vez
            Projectile.ai[0] = 1f;
            Projectile.tileCollide = false;
            Projectile.velocity = Vector2.Zero;
            Projectile.timeLeft = 16;           // el desenlace dura 16 t
            Projectile.netUpdate = true;
            SelladoArsenalComun.GolpeZona(Projectile, Projectile.Center, R_IMPACTO, Projectile.damage);
            if (!Main.dedServ)
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item88.WithPitchOffset(-0.3f), Projectile.Center);
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            Impacto();                            // el sol NUNCA rebota: detona
            return false;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { Dibujar(); }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.SolNebular.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        private void Dibujar()
        {
            float time = Main.GlobalTimeWrappedHourly;
            bool impacto = Projectile.ai[0] >= 0.5f;
            float apaga = impacto ? MathHelper.Clamp(Projectile.timeLeft / 16f, 0f, 1f) : 1f;

            // EL CUERPO: sol rúnico VIOLETA DE SELLO con corazón dorado
            Color main = new Color(196, 130, 255);
            Color darker = new Color(70, 30, 120);
            Color accent = new Color(40, 10, 80);
            Color backHot = new Color(150, 80, 255);
            Color backRed = new Color(90, 40, 200);
            Color shine = new Color(235, 215, 255);
            RenderizadorDeSolRunico.DrawSunBody(Projectile.Center - Main.screenPosition,
                R_SOL * (impacto ? MathHelper.Lerp(0.2f, 1.6f, apaga) : 1f),
                time * 0.2f, time,
                main, darker, accent, backHot, backRed, shine, 0.4f, apaga);

            if (!impacto)
            {
                // LA COLA DE LA CAÍDA: estelas verticales que apagan (lote
                // directo: coords de PANTALLA)
                VFXCore.AbrirAdditive();
                try
                {
                    Vector2 c = Projectile.Center - Main.screenPosition;
                    for (int i = 1; i <= 3; i++)
                        VFXCore.Capsule(c - new Vector2(0f, 20f + i * 26f), 6f, 26f - i * 6f,
                            MathHelper.PiOver2, main * (0.4f * (1f - i / 4f)));
                }
                finally { VFXCore.CerrarLoteSiAbierto(); }
            }
            else
            {
                // LA ONDA DEL IMPACTO (la firma de la casa, con aberración)
                float progreso = 1f - MathHelper.Clamp(Projectile.timeLeft / 16f, 0f, 1f);
                VFXCore.AbrirAdditive();
                try
                {
                    LibreriaDeOndas.Shock(Main.spriteBatch, Projectile.Center - Main.screenPosition,
                        progreso, R_IMPACTO + 30f, new Color(210, 150, 255),
                        0.8f * (1f - progreso), SelladoArsenalComun.Semilla(Projectile), 11f,
                        CaidaDeOnda.Quadratic, chromatic: true);
                }
                finally { VFXCore.CerrarLoteSiAbierto(); }
            }
        }
    }

    // ======================================================================
    //  ANILLOPRUEBASSELLADOPROJECTILE — EL ANILLO DE PRUEBAS, HOSTIL.
    //
    //  LA LETRA: «ataques usando las armas que existen en el mod que no
    //  serán activadas para el jugador» — inspirado DIRECTO en el arma de
    //  pruebas AnilloMagicoDePrueba (Content/Weapons/TestAdvanced.cs): 16
    //  estrellas de 4 puntas en círculo de 230 px que SE CIERRA hasta
    //  36 px sobre el jugador. El director (ai[0] = 0, damage 0 tras
    //  repartir) dibuja la guía y pare las 16 estrellas (ai[0] = 1, índice
    //  en ai[1]) ya en su sitio de la órbita: cada estrella es su propio
    //  proyectil hostil — el contacto lo hace vanilla. La edad de las
    //  estrellas se lee del timeLeft común (100).
    // ======================================================================
    public class AnilloPruebasSelladoProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const float R_INICIO = 230f;
        private const float R_FINAL = 36f;
        private const float T_CIERRE = 85f;
        private const int ESTRELLAS = 16;

        private float RadioCierre(float edad) =>
            MathHelper.Lerp(R_INICIO, R_FINAL, SelladoArsenalComun.Suavizado(edad / T_CIERRE));

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 104;
            Projectile.netImportant = true;
        }

        public override void OnSpawn(IEntitySource source)
        {
            Projectile.velocity = Vector2.Zero;
            if (Projectile.ai[0] >= 0.5f) Projectile.timeLeft = 100;  // las estrellas mueren antes
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño)
        {
            return SelladoArsenalComun.Lanzar(jefe, origen, Vector2.Zero,
                ModContent.ProjectileType<AnilloPruebasSelladoProyectil>(), daño);
        }

        public override void AI()
        {
            try
            {
                if (Projectile.ai[0] < 0.5f)
                {
                    // EL DIRECTOR: reparte el daño a sus 16 estrellas (al 55 %
                    // — fracción del contrato) y se queda sin contacto él mismo
                    if (Projectile.ai[1] < 0.5f)
                    {
                        Projectile.ai[1] = 1f;
                        if (Projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.MultiplayerClient)
                        {
                            Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);
                            if (presa != null)
                            {
                                float dEstrella = MathF.Max(1f, Projectile.damage * 0.55f);
                                for (int i = 0; i < ESTRELLAS; i++)
                                {
                                    Vector2 ang0 = (i / (float)ESTRELLAS * MathHelper.TwoPi).ToRotationVector2();
                                    SelladoArsenalComun.LanzarHijo(Projectile,
                                        presa.Center + ang0 * R_INICIO, Vector2.Zero,
                                        ModContent.ProjectileType<AnilloPruebasSelladoProyectil>(),
                                        dEstrella, 1f, i);
                                }
                            }
                        }
                        Projectile.damage = 0;      // el director dirige: jamás golpea
                        Projectile.netUpdate = true;
                    }
                }
                else
                {
                    // LA ESTRELLA: cabalga el círculo que se cierra
                    Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);
                    if (presa != null)
                    {
                        float edad = 100 - Projectile.timeLeft;
                        float ang = Projectile.ai[1] / ESTRELLAS * MathHelper.TwoPi + edad * 0.03f;
                        Vector2 objetivo = presa.Center + ang.ToRotationVector2() * RadioCierre(edad);
                        Projectile.velocity = objetivo - Projectile.Center;
                        Projectile.rotation = ang + MathHelper.PiOver4;
                    }
                    else Projectile.velocity *= 0.9f;
                }
                if (SelladoArsenalComun.FueraDelMundo(Projectile.Center)) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.AnilloPruebas", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { Dibujar(); }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.AnilloPruebas.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        private void Dibujar()
        {
            float time = Main.GlobalTimeWrappedHourly;
            Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);

            if (Projectile.ai[0] < 0.5f)
            {
                // LA GUÍA del director: el aro que se cierra alrededor del
                // jugador (búfer: mundo) — la estampa del AnilloMagicoDePrueba
                if (presa != null)
                {
                    float edad = 104 - Projectile.timeLeft;
                    VFXCore.Begin();
                    float r = RadioCierre(edad);
                    LibreriaDeSigilos.AnilloRunico(presa.Center, r, r * 0.4f, -0.45f, time * 0.7f,
                        ESTRELLAS, 0.75f, time, 0, SelladoArsenalComun.OroSello,
                        SelladoArsenalComun.VioletaSello, 0.4f);
                    VFXCore.FlushAdditive();
                }
                return;
            }

            // LA ESTRELLA de 4 puntas (el filo de la pareja v6.184 en
            // miniatura — quads, jamás sprites)
            VFXCore.Begin();
            Vector2 c = Projectile.Center;
            Vector2[] pts = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                float ang = Projectile.rotation + i * MathHelper.PiOver2;
                float largo = 15f + 3f * MathF.Sin(time * 9f + i);
                pts[i] = c + ang.ToRotationVector2() * largo;
            }
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % 4];
                VFXCore.Line(a, b, SelladoArsenalComun.VioletaSello * 0.75f, 3.2f);
                VFXCore.Line(a, b, SelladoArsenalComun.OroSello * 0.35f, 6.4f);
            }
            VFXCore.Quad(c, Color.White * 0.85f, 9f);
            VFXCore.FlushAdditive();
        }
    }

    // ======================================================================
    //  DIMENSIONNEGRASELLADAPROJECTILE — LA DIMENSIÓN NEGRA.
    //
    //  LA LETRA: «armas que existen en el mod que no serán activadas» —
    //  las varitas *BlackHole* del arma cósmica (Content/Weapons/Cosmic/):
    //  un punto de bruma negra que DOBLA el espacio. Aquí hostil: ATRAE
    //  al jugador (velocidad += dirección·0,35 durante 2 s, con tope
    //  suave de 11 px/t) mientras lo marca con retícula, y luego lo
    //  perfora con un rayo sostenido 20 t (LibreriaDeLumen.Ray).
    //  ai[1] = edad · ai[2] = fase (0 atrae / 1 rayo).
    // ======================================================================
    public class DimensionNegraSelladaProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const float T_ATRAE = 120f;     // 2 s de atracción
        private const float T_RAYO = 20f;

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 160;
            Projectile.netImportant = true;
        }

        public override void OnSpawn(IEntitySource source)
        {
            Projectile.velocity *= 0.3f;
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño)
        {
            return SelladoArsenalComun.Lanzar(jefe, origen, Vector2.Zero,
                ModContent.ProjectileType<DimensionNegraSelladaProyectil>(), daño);
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center, 950f);

                if (Projectile.ai[2] < 0.5f)
                {
                    Projectile.velocity *= 0.96f;
                    // LA ATRACCIÓN: el jugador resbala HACIA el punto. Solo
                    // en servidor/SP (la física del jugador es del servidor —
                    // el patrón hostil de la casa)
                    if (presa != null && Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        Vector2 hacia = Projectile.Center - presa.Center;
                        float l = hacia.Length();
                        if (l > 40f && presa.velocity.Length() < 11f)
                            presa.velocity += (hacia / l) * 0.35f;
                    }
                    if (Projectile.ai[1] >= T_ATRAE)
                    {
                        Projectile.ai[2] = 1f;
                        Projectile.netUpdate = true;
                        if (!Main.dedServ)
                            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item13.WithPitchOffset(-0.4f), Projectile.Center);
                    }
                }
                else
                {
                    // EL RAYO SOSTENIDO (20 t): daña por línea cada tick —
                    // los i-frames de vanilla lo convierten en UN golpe
                    if (presa != null)
                    {
                        Vector2 dir = presa.Center - Projectile.Center;
                        float largo = dir.Length() + 60f;
                        if (largo > 60f)
                            SelladoArsenalComun.GolpeRayo(Projectile, Projectile.Center,
                                dir, largo, 26f, Projectile.damage);
                    }
                    if (Projectile.ai[1] >= T_ATRAE + T_RAYO) Projectile.Kill();
                }
                if (SelladoArsenalComun.FueraDelMundo(Projectile.Center)) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.DimensionNegra", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { Dibujar(); }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.DimensionNegra.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        private void Dibujar()
        {
            float time = Main.GlobalTimeWrappedHourly;
            int semilla = SelladoArsenalComun.Semilla(Projectile);
            Vector2 c = Projectile.Center;
            Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center, 950f);
            bool rayo = Projectile.ai[2] >= 0.5f;

            // LA BRUMA NEGRA del agujero (EfectoDeBruma — coords de PANTALLA)
            EfectoDeBruma.BeginMass();
            try
            {
                Vector2 cs = c - Main.screenPosition;
                EfectoDeBruma.Cloud(cs, 52f, LibreriaDeSombras.HumoNegro, semilla, time, 5,
                    alpha: rayo ? 0.5f : 0.62f);
                EfectoDeBruma.Cloud(cs, 30f, LibreriaDeSombras.HumoVioleta, semilla + 9, time * 1.2f, 4,
                    alpha: 0.5f);
            }
            finally
            {
                try { Main.spriteBatch.End(); }
                catch (System.Exception exRegistro)
                { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.DimensionNegra.Bruma", exRegistro); }
                VFXCore.CerrarLoteSiAbierto();
            }

            // EL CORAZÓN NEGRO (pase alfa: la tinta se come la luz)
            VFXCore.AbrirAlpha();
            try
            {
                Texture2D glow = VFXCore.SoftGlow;
                if (glow != null)
                    Main.spriteBatch.Draw(glow, c - Main.screenPosition, null,
                        SelladoArsenalComun.TintaNegra * 0.85f, time * 0.6f,
                        glow.Size() * 0.5f, new Vector2(0.5f, 0.5f),
                        SpriteEffects.None, 0f);
            }
            finally { VFXCore.CerrarLoteSiAbierto(); }

            VFXCore.AbrirAdditive();
            try
            {
                VFXCore.RingQuad(c - Main.screenPosition, 34f, time * 0.8f,
                    LibreriaDeSombras.Violeta * 0.8f);
                // LA RETÍCULA: las líneas cardinales que giran
                for (int i = 0; i < 4; i++)
                {
                    float ang = time * (rayo ? 2.4f : 1.2f) + i * MathHelper.PiOver2;
                    Vector2 dir = ang.ToRotationVector2();
                    VFXCore.Capsule((c - Main.screenPosition) + dir * 40f, 12f, 3f,
                        ang + MathHelper.PiOver2, SelladoArsenalComun.VioletaSello * 0.8f);
                }
                // EL AVISO DE LÍNEA: los últimos 40 t de la atracción marcan
                // al jugador con el telegrafo de la casa
                if (!rayo && presa != null && Projectile.ai[1] > T_ATRAE - 40f)
                {
                    float prog = (Projectile.ai[1] - (T_ATRAE - 40f)) / 40f;
                    LibreriaDeOndas.Telegrafo(Main.spriteBatch, c - Main.screenPosition,
                        presa.Center - Main.screenPosition, prog,
                        SelladoArsenalComun.VioletaSello, 2.5f);
                }
                // EL RAYO SOSTENIDO (LibreriaDeLumen.Ray — jamás sprites)
                if (rayo && presa != null)
                {
                    Vector2 dir = presa.Center - c;
                    float largo = dir.Length() + 60f;
                    if (dir.LengthSquared() > 1f)
                    {
                        dir = Vector2.Normalize(dir);
                        float pulso = 0.5f + 0.5f * MathF.Sin(time * 9f);
                        LibreriaDeLumen.Ray(Main.spriteBatch, c - Main.screenPosition, dir, largo,
                            30f, LibreriaDeSombras.Violeta, 0.95f, pulso);
                    }
                }
            }
            finally { VFXCore.CerrarLoteSiAbierto(); }
        }
    }

    // ======================================================================
    //  COMETAECLIPSESELLADOPROJECTILE — EL COMETA DEL ECLIPSE.
    //
    //  LA LETRA: «armas que no serán activadas» — el CometaErrante del
    //  grimorio, tomado por el sello: un cometa de cola CUÁDRUPLE que
    //  cruza en DIAGONAL a 14 px/t DOS veces (ida y vuelta — la vuelta
    //  apunta de nuevo al jugador). Contacto puro de vanilla: el cuerpo
    //  entero es la navaja. ai[0] = pierna (0 ida / 1 vuelta) · ai[1] = edad.
    // ======================================================================
    public class CometaEclipseSelladoProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const float VEL = 14f;
        private const float T_PIERNA = 75f;     // 75 t × 14 px/t ≈ 1050 px de cruce

        public override void SetDefaults()
        {
            Projectile.width = 28;
            Projectile.height = 28;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 160;
            Projectile.netImportant = true;
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño, Vector2 rumbo = default)
        {
            if (rumbo == Vector2.Zero)
            {
                Player presa = SelladoArsenalComun.Presa(jefe);
                float dx = presa != null ? MathF.Sign(presa.Center.X - origen.X) : 1f;
                if (dx == 0f) dx = 1f;
                rumbo = Vector2.Normalize(new Vector2(dx * 0.8f, 0.6f)) * VEL;   // la IDA: diagonal descendente
            }
            return SelladoArsenalComun.Lanzar(jefe, origen, rumbo,
                ModContent.ProjectileType<CometaEclipseSelladoProyectil>(), daño);
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                if (Projectile.ai[0] < 0.5f && Projectile.ai[1] >= T_PIERNA)
                {
                    // LA VUELTA: gira y apunta OTRA VEZ al jugador (ascendente)
                    Projectile.ai[0] = 1f;
                    Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);
                    float dx = presa != null ? MathF.Sign(presa.Center.X - Projectile.Center.X) : -1f;
                    if (dx == 0f) dx = -1f;
                    Projectile.velocity = Vector2.Normalize(new Vector2(dx * 0.8f, -0.6f)) * VEL;
                    Projectile.netUpdate = true;
                }
                if (Projectile.ai[0] >= 0.5f && Projectile.ai[1] >= T_PIERNA + 70f)
                    Projectile.Kill();
                if (!Main.dedServ && Main.rand.NextBool(4))
                {
                    var d = Dust.NewDustPerfect(Projectile.Center, DustID.Shadowflame,
                        -Projectile.velocity * 0.1f, 130, new Color(255, 140, 60), 0.65f);
                    d.noGravity = true;
                }
                if (SelladoArsenalComun.FueraDelMundo(Projectile.Center)) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.CometaEclipse", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { Dibujar(); }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.CometaEclipse.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        private void Dibujar()
        {
            float time = Main.GlobalTimeWrappedHourly;
            Vector2 c = Projectile.Center;
            Vector2 rumbo = Projectile.velocity.LengthSquared() > 0.01f
                ? Vector2.Normalize(Projectile.velocity) : Vector2.UnitX;
            float baseRot = rumbo.ToRotation();
            Color[] paleta = PaletasDeLumen.EclipseFire;

            // LA COLA CUÁDRUPLE: cuatro cintas en abanico detrás del núcleo —
            // el fuego de eclipse del LibreriaDeLumen (lote directo: PANTALLA)
            VFXCore.AbrirAdditive();
            try
            {
                for (int i = 0; i < 4; i++)
                {
                    float abanico = (i - 1.5f) * 0.13f;
                    Vector2 dirCola = (baseRot + MathHelper.Pi + abanico).ToRotationVector2();
                    Color col = paleta[i % paleta.Length];
                    float largo = 78f - i * 12f;
                    Vector2 p = (c - Main.screenPosition) + dirCola * (26f + i * 8f);
                    VFXCore.Capsule(p, largo, 20f - i * 3f, baseRot + MathHelper.Pi + abanico,
                        col * (0.55f - i * 0.09f));
                }
                // EL NÚCLEO (la cabeza candente)
                VFXCore.Capsule(c - Main.screenPosition, 26f, 30f, baseRot,
                    Color.White * 0.8f);
            }
            finally { VFXCore.CerrarLoteSiAbierto(); }

            // EL DESTELLO que parpadea por hash (determinista — JAMÁS
            // Main.rand en Draw)
            VFXCore.Begin();
            float brillo = 0.5f + 0.5f * VFXCore.Hash01(Projectile.whoAmI, (int)(time * 14f), 9);
            VFXCore.Quad(c, new Color(255, 170, 90) * (0.55f * brillo), 46f);
            VFXCore.Quad(c, Color.White * (0.5f * brillo), 18f);
            VFXCore.FlushAdditive();
        }
    }

    // ======================================================================
    //  MIRADASELLADAPROJECTILE — EL OJO QUE MIRA, SELLADO.
    //
    //  LA LETRA: «armas que no serán activadas» — el arma ElOjoQueMira
    //  (Content/Weapons/Ojos/), vuelta contra el jugador: un ojo (círculo
    //  + iris, TODO con quads — jamás sprites) que carga 0,6 s (36 t) con
    //  RETÍCULA GIRATORIA acelerando (LibreriaDeSigilos) y dispara un RAYO
    //  SOSTENIDO 20 t (LibreriaDeLumen.Ray) que persigue al jugador.
    //  ai[1] = edad · ai[2] = fase (0 carga / 1 rayo / 2 disipa).
    //
    //  v6.189 — N7: EL OJO ES UN MINION COMPLETAMENTE ANIMADO (la letra:
    //  «en cualquier ataque donde aparecen un ojo de aethon sellado este
    //  ojo debe ser un minion completamente animado») y su rayo es EL
    //  RAYO CONCENTRADO DE VERDAD (la letra: «parece intentar lanzar
    //  algo asi como un rayo concentrado, pero no lo hace (…) es como un
    //  intento de rayo concentrado y es patetico»). EL OJO-VIVO: párpado
    //  que PARPADEA (8 t cada ~2,4 s por Hash01), iris que RESPIRA
    //  (1±0,08 a 1,1 Hz — el iris-sol de RenderizadorDeSolRunico.DrawSunBody),
    //  pupila que SIGUE con SACADAS (20-40 t por Hash01, no lerp), iris
    //  DE 7 PUNTAS en la fase del rayo (la estrella del sello, quads),
    //  3 TRENZAS de bruma detrás (EfectoDeBruma, deterministas) y al MORIR se
    //  cierra y se deshace en bruma. EL RAYO (la receta del arma de
    //  verdad — el PerfilDeHaz de la librería de haces): FASE CARGA 36 t (la
    //  retícula + el PUNTO DE CONVERGENCIA que crece en la pupila —
    //  quads que se acortan hacia el centro, sonido Sellado_Rayo), FASE
    //  RAYO 20 t (RayoConcentradoSellado: núcleo blanco + halo dorado +
    //  chispas en el borde, ancho 26±8 PULSANDO, origen en la PUPILA y
    //  fin con LibreriaDeOndas.Shock en el suelo si toca tiles), FASE APAGADO
    //  (el quad se CONSUME desde el ojo — punta a punta). El daño por
    //  línea (GolpeRayo) queda INTACTO.
    // ======================================================================
    public class MiradaSelladaProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const float T_CARGA = 36f;      // 0,6 s
        private const float T_RAYO = 20f;
        private const float ANCHO_RAYO = 26f;   // ±8 de pulso (la letra de la casa)

        public override void SetDefaults()
        {
            Projectile.width = 44;
            Projectile.height = 44;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 80;
            Projectile.netImportant = true;
        }

        public override void OnSpawn(IEntitySource source)
        {
            Projectile.velocity *= 0.25f;
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño)
        {
            return SelladoArsenalComun.Lanzar(jefe, origen, Vector2.Zero,
                ModContent.ProjectileType<MiradaSelladaProyectil>(), daño);
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                Projectile.velocity *= 0.94f;   // flota: el ojo se queda mirando
                Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);

                // === LA MIRADA VIVA (c): la SACADA — cada 20-40 t la pupila
                //     SALTA al rumbo de la presa (localAI[0] = ticks desde la
                //     última sacada · localAI[1] = el período de ESTA sacada;
                //     en fase rayo se avivan a cada 4 t: el ojo ENOJADO no
                //     deja de mirar) ===
                if (presa != null)
                {
                    Vector2 hacia = presa.Center - Projectile.Center;
                    if (hacia.LengthSquared() > 1f) hacia.Normalize(); else hacia = -Vector2.UnitY;
                    int semilla = SelladoArsenalComun.Semilla(Projectile);
                    float perSacada = Projectile.ai[2] >= 0.5f && Projectile.ai[2] < 1.5f
                        ? 4f   // en el rayo: refijos continuos (la ira)
                        : 20f + 20f * VFXCore.Hash01(semilla, 21, 5);
                    Projectile.localAI[0]++;
                    if (Projectile.localAI[0] >= Projectile.localAI[1] + perSacada ||
                        Projectile.localAI[1] <= 0f)
                    {
                        Projectile.localAI[0] = 0f;
                        Projectile.localAI[1] = perSacada;
                        Projectile.localAI[2] = hacia.ToRotation();   // EL SALTO (fijado)
                    }
                }

                if (Projectile.ai[2] < 0.5f)
                {
                    if (Projectile.ai[1] >= T_CARGA)
                    {
                        Projectile.ai[2] = 1f;
                        Projectile.netUpdate = true;
                        // v6.189 — EL RAYO CONCENTRADO SUENA como el arma de
                        //     verdad: el Sellado_Rayo del FSM del jefe, AQUÍ en
                        //     la boca del ojo (antes solo un Item12 apagado)
                        if (!Main.dedServ)
                        {
                            Terraria.Audio.SoundEngine.PlaySound(
                                new Terraria.Audio.SoundStyle("AethonModPrueba/Content/Sounds/Sellado_Rayo")
                                { Volume = 0.85f, MaxInstances = 2 }, Projectile.Center);
                        }
                    }
                }
                else if (Projectile.ai[2] < 1.5f)
                {
                    // EL RAYO: daña por línea cada tick (los i-frames mandan) —
                    // v6.189: origen en la PUPILA (donde nace de verdad) y fin
                    // en el punto de impacto REAL (la traza de tiles)
                    if (presa != null)
                    {
                        Vector2 dir = presa.Center - Projectile.Center;
                        if (dir.LengthSquared() > 1f)
                        {
                            dir.Normalize();
                            float largo = Vector2.Distance(Projectile.Center, presa.Center) + 50f;
                            Vector2 desdePupila = Projectile.Center + dir * 14f;
                            Vector2 fin = SelladoArsenalComun.FinDelRayo(desdePupila, dir, largo);
                            SelladoArsenalComun.GolpeRayo(Projectile, desdePupila, dir,
                                Vector2.Distance(desdePupila, fin) + 24f, 26f, Projectile.damage);
                        }
                    }
                    if (Projectile.ai[1] >= T_CARGA + T_RAYO)
                    {
                        Projectile.ai[2] = 2f;
                        Projectile.timeLeft = 14;
                        Projectile.netUpdate = true;
                    }
                }
                if (SelladoArsenalComun.FueraDelMundo(Projectile.Center)) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.Mirada", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { Dibujar(); }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.Mirada.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        private void Dibujar()
        {
            float time = Main.GlobalTimeWrappedHourly;
            Vector2 c = Projectile.Center;
            Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);
            int semilla = SelladoArsenalComun.Semilla(Projectile);
            int fase = (int)Projectile.ai[2];
            // LA MIRADA FIJADA por la sacada del AI (c) — con su temblor en
            // los 3 t tras el salto (el micro-temblor del ojo vivo)
            float rumboFijo = Projectile.localAI[2];
            float temblor = Projectile.localAI[0] < 3f && Projectile.localAI[1] > 0f
                ? (1f - Projectile.localAI[0] / 3f) * 0.12f : 0f;
            float rumboSacada = rumboFijo + temblor * MathF.Sin(time * 40f + semilla);
            Vector2 mirada = rumboSacada.ToRotationVector2();
            if (mirada.LengthSquared() < 0.01f) mirada = -Vector2.UnitY;

            // EL PÁRPADO (a): la apertura del ojo — se ABRE durante la carga,
            // PARPADEA vivo mientras mira (Hash01: cada ~2,4 s, 8 t de cierre)
            // y se CIERRA al morir; en el rayo el párpado es OJO ENOJADO:
            // abierto del todo y sin un parpadeo (la ira no parpadea)
            float abierto = fase == 0
                ? SelladoArsenalComun.Suavizado(Projectile.ai[1] / T_CARGA)
                : fase == 1 ? 1f
                : MathHelper.Clamp(Projectile.timeLeft / 14f, 0f, 1f);
            if (fase == 0)
                abierto *= SelladoArsenalComun.ParpadeoOjo(semilla, time);
            if (abierto <= 0.03f) return;

            // === 1. LA RETÍCULA GIRATORIA (la carga) + EL PUNTO DE
            //     CONVERGENCIA: las líneas de carga SE ACORTAN hacia el
            //     centro a medida que carga (quads que convergen — la
            //     firma del antiguo Rayo Concentrado 2) ===
            VFXCore.Begin();
            if (fase == 0)
            {
                float giro = time * (1.2f + 2.5f * (Projectile.ai[1] / T_CARGA));
                LibreriaDeSigilos.AnilloRunico(c, 62f, 24f, -0.5f, giro, 6, 0.8f, time, 2,
                    SelladoArsenalComun.OroSello, SelladoArsenalComun.PuntaOro, 0.9f * abierto);
                // EL PUNTO DE CONVERGENCIA: 8 líneas radiales que nacen en el
                // aro (62 px) y SE ACORTAN hasta la pupila con la carga
                float prog = Projectile.ai[1] / T_CARGA;
                float desde = 62f, hasta = 6f;
                for (int i = 0; i < 8; i++)
                {
                    float ang = giro * 1.6f + i * (MathHelper.TwoPi / 8f);
                    float r0 = MathHelper.Lerp(desde, hasta, SelladoArsenalComun.Suavizado(prog));
                    float r1 = MathHelper.Lerp(desde + 14f, hasta + 4f, SelladoArsenalComun.Suavizado(prog));
                    Vector2 p0 = c + ang.ToRotationVector2() * r0;
                    Vector2 p1 = c + ang.ToRotationVector2() * r1;
                    VFXCore.Line(p0, p1, SelladoArsenalComun.PuntaOro * (0.65f * abierto), 2.5f);
                }
                // EL DESTELLO que CRECE en la pupila: el punto de convergencia
                float brillo = 0.3f + 0.7f * SelladoArsenalComun.Suavizado(prog);
                VFXCore.Quad(c + mirada * 12f, SelladoArsenalComun.PuntaOro * (brillo * abierto), 10f + 26f * prog);
            }
            VFXCore.FlushAdditive();

            // === 2. LAS TRENZAS DE BRUMA (e): 3 colitas que ondean DETRÁS —
            //     la criatura tiene cola de niebla (pantalla, determinista) ===
            SelladoArsenalComun.TrenzasDeBruma(c, 22f, mirada, abierto, time, semilla);

            // === 3. EL OJO (círculo + iris — quads, como manda la casa) ===
            //     EL IRIS RESPIRA (b): 1±0,08 a 1,1 Hz (el late del ojo vivo)
            float lateIris = 1f + 0.08f * MathF.Sin(time * MathHelper.TwoPi * 1.1f);
            VFXCore.AbrirAdditive();
            try
            {
                Vector2 cs = c - Main.screenPosition;
                // LA ESCLERÓTICA: disco pálido (la cápsula vertical de la casa)
                VFXCore.Capsule(cs, 6f, 44f, MathHelper.PiOver2, new Color(250, 244, 230) * (0.35f * abierto));
                // EL IRIS-SOL (b+d): el cuerpo del sol de la casa EN la pupila —
                //     DrawSunBody pinta el disco de plasma (iris violeta, dorado
                //     el limbo); en la fase del rayo SE VUELVE LA ESTRELLA DE
                //     7 PUNTAS (la pupila del dios ENOJADO — quads del búfer)
                Vector2 posPupila = cs + mirada * 12f;
                if (fase == 1)
                {
                    // el corazón de la pupila enojada: el blanco que TALADRA
                    // (directo al lote — la ESTRELLA va por el búfer, en 3b)
                    VFXCore.Capsule(posPupila, 3f, 14f * lateIris, 0f,
                        Color.White * (0.9f * abierto));
                }
                else
                {
                    // el iris normal: sigue la mirada (violeta de sello) y RESPIRA
                    VFXCore.Capsule(cs + mirada * (8f * lateIris), 8f, 15f * lateIris,
                        mirada.ToRotation() + MathHelper.PiOver2,
                        SelladoArsenalComun.VioletaSello * (0.95f * abierto));
                    // la pupila: el punto oscuro que taladra
                    VFXCore.Capsule(cs + mirada * 12f, 3f, 6f, mirada.ToRotation() + MathHelper.PiOver2,
                        new Color(30, 8, 40) * abierto);
                }
                // EL ARO DORADO: el párpado del sello (gira lento, siempre)
                VFXCore.RingQuad(cs, 26f, time * 0.4f, SelladoArsenalComun.OroSello * (0.7f * abierto));
                // EL PÁRPADO DE BRUMA (a): la lámina que CUBRE según la
                // apertura — dos medios-discos violetas desde arriba y abajo
                float cierre = 1f - abierto;
                if (cierre > 0.02f)
                {
                    float alto = 24f * cierre;
                    VFXCore.Capsule(cs + new Vector2(0f, -22f + alto * 0.5f), alto, 46f, 0f,
                        new Color(52, 24, 84) * (0.55f * cierre));
                    VFXCore.Capsule(cs + new Vector2(0f, 22f - alto * 0.5f), alto, 46f, 0f,
                        new Color(52, 24, 84) * (0.55f * cierre));
                }
            }
            finally { VFXCore.CerrarLoteSiAbierto(); }

            // === 3b. LA ESTRELLA DE 7 PUNTAS (d): la pupila ENOJADA va por
            //     el BÚFER de la casa (mundo → FlushAdditive — el contrato
            //     de VFXCore.Line/Quad: jamás dentro del lote directo) ===
            if (fase == 1)
            {
                VFXCore.Begin();
                SelladoArsenalComun.EstrellaSietePuntas(c + mirada * 12f, 16f * lateIris,
                    time * 1.4f, abierto, time);
                VFXCore.FlushAdditive();
            }

            // === 4. EL RAYO CONCENTRADO DE VERDAD (la receta del arma) ===
            if (fase >= 1 && presa != null)
            {
                Vector2 dir = presa.Center - c;
                if (dir.LengthSquared() > 1f)
                {
                    dir.Normalize();
                    // EL ORIGEN ES LA PUPILA (la boca del ojo de verdad)
                    Vector2 origenPupila = c + mirada * 12f;
                    // v6.189 — FASE APAGADO (fase 2): el rayo se CONSUME desde
                    //     el ojo — el quad se acorta punta a punta (el frente de
                    //     apagado CORRE hacia el impacto)
                    float consumido = 0f;
                    if (fase == 2)
                    {
                        float k = 1f - MathHelper.Clamp(Projectile.timeLeft / 14f, 0f, 1f);
                        consumido = SelladoArsenalComun.Suavizado(k);
                    }
                    float largoTotal = Vector2.Distance(origenPupila, presa.Center) + 50f;
                    Vector2 finReal = SelladoArsenalComun.FinDelRayo(origenPupila, dir, largoTotal);
                    float largoReal = Vector2.Distance(origenPupila, finReal) * (1f - consumido);
                    if (largoReal > 6f)
                    {
                        Vector2 origenRayo = origenPupila + dir * (Vector2.Distance(origenPupila, finReal) * consumido);
                        float pulso = 0.5f + 0.5f * MathF.Sin(time * 11f);
                        VFXCore.AbrirAdditive();
                        try
                        {
                            SelladoArsenalComun.RayoConcentradoSellado(Main.spriteBatch,
                                origenRayo - Main.screenPosition, dir, largoReal, ANCHO_RAYO,
                                0.95f, pulso, semilla, time);
                        }
                        finally { VFXCore.CerrarLoteSiAbierto(); }

                        // LA ONDA DE IMPACTO: en el punto donde el rayo TOCA
                        //     los tiles — el Shock de la casa en el suelo (solo
                        //     mientras arde, no en el apagado)
                        if (fase == 1)
                        {
                            VFXCore.AbrirAdditive();
                            try
                            {
                                float prog = (Projectile.ai[1] - T_CARGA) / T_RAYO;
                                LibreriaDeOndas.Shock(Main.spriteBatch, finReal - Main.screenPosition,
                                    prog, 120f, SelladoArsenalComun.CarminSello, 0.5f, semilla, 8f,
                                    CaidaDeOnda.Quadratic, chromatic: true);
                            }
                            finally { VFXCore.CerrarLoteSiAbierto(); }
                        }
                    }
                }
            }
        }
    }

    // ======================================================================
    //  OCHOSELLADOPROJECTILE — LOS OCHO OJOS DEL SELLO.
    //
    //  LA LETRA: «se creativo con el proceso» — el coro: el director
    //  (ai[0] = 0, damage 0 tras repartir, invisible) pare 8 ojos (ai[0]
    //  = 1, índice en ai[1]) ya en su sitio del círculo de radio 210
    //  alrededor del jugador. Cada ojo orbita lento, marca con RETÍCULA
    //  36 t (el telegrafo de línea de LibreriaDeOndas apuntando al jugador) y a
    //  los 36 t los OCHO sueltan sus rayos (LibreriaDeLumen.Ray) SIMULTÁNEOS
    //  hacia dentro, 20 t. La edad de los ojos se lee del timeLeft común
    //  (84) — todos disparan a la vez.
    //
    //  v6.189 — N7: CADA OJO DEL CORO es un ojo-vivo completo (la misma
    //  cura de la Mirada): parpadeo propio (Hash01(whoAmI+i)), iris que
    //  respira, mirada con sacadas, la estrella de 7 puntas en la fase
    //  del rayo y sus trenzas de bruma — y sus rayos son EL RAYO
    //  CONCENTRADO nuevo (RayoConcentradoSellado: núcleo + halo +
    //  chispas), con el punto de impacto real contra tiles.
    // ======================================================================
    public class OchoSelladoProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const int OJOS = 8;
        private const float RADIO = 210f;
        private const float T_RETICULA = 36f;
        private const float T_RAYOS = 20f;
        private const float ANCHO_RAYO = 18f;   // la proporción del coro (más fino)

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 90;
            Projectile.netImportant = true;
        }

        public override void OnSpawn(IEntitySource source)
        {
            Projectile.velocity = Vector2.Zero;
            if (Projectile.ai[0] >= 0.5f) Projectile.timeLeft = 84;
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño)
        {
            return SelladoArsenalComun.Lanzar(jefe, origen, Vector2.Zero,
                ModContent.ProjectileType<OchoSelladoProyectil>(), daño);
        }

        public override void AI()
        {
            try
            {
                if (Projectile.ai[0] < 0.5f)
                {
                    // EL DIRECTOR: reparte el daño a sus 8 ojos (al 75 %)
                    // y se queda sin contacto él mismo
                    if (Projectile.ai[1] < 0.5f)
                    {
                        Projectile.ai[1] = 1f;
                        if (Projectile.owner == Main.myPlayer && Main.netMode != NetmodeID.MultiplayerClient)
                        {
                            Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);
                            if (presa != null)
                            {
                                float dOjo = MathF.Max(1f, Projectile.damage * 0.75f);
                                for (int i = 0; i < OJOS; i++)
                                {
                                    Vector2 ang0 = (i / (float)OJOS * MathHelper.TwoPi).ToRotationVector2();
                                    SelladoArsenalComun.LanzarHijo(Projectile,
                                        presa.Center + ang0 * RADIO, Vector2.Zero,
                                        ModContent.ProjectileType<OchoSelladoProyectil>(),
                                        dOjo, 1f, i);
                                }
                            }
                        }
                        Projectile.damage = 0;      // el director dirige: jamás golpea
                        Projectile.netUpdate = true;
                    }
                }
                else
                {
                    // EL OJO: orbita al jugador en el coro
                    Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);
                    if (presa != null)
                    {
                        float edad = 84 - Projectile.timeLeft;
                        float ang = Projectile.ai[1] / OJOS * MathHelper.TwoPi + edad * 0.018f;
                        Vector2 objetivo = presa.Center + ang.ToRotationVector2() * RADIO;
                        Projectile.velocity = objetivo - Projectile.Center;

                        // v6.189 — LA MIRADA VIVA del coro: la SACADA propia
                        //     (localAI[2] = rumbo fijado · localAI[0]/[1] = el
                        //     reloj de la sacada; en el rayo, refijos de 4 t)
                        Vector2 hacia = presa.Center - Projectile.Center;
                        if (hacia.LengthSquared() > 1f) hacia.Normalize(); else hacia = -Vector2.UnitY;
                        int semilla = SelladoArsenalComun.Semilla(Projectile) + (int)Projectile.ai[1];
                        bool enRayo = edad >= T_RETICULA && edad < T_RETICULA + T_RAYOS;
                        float perSacada = enRayo ? 4f : 20f + 20f * VFXCore.Hash01(semilla, 21, 5);
                        Projectile.localAI[0]++;
                        if (Projectile.localAI[0] >= Projectile.localAI[1] + perSacada ||
                            Projectile.localAI[1] <= 0f)
                        {
                            Projectile.localAI[0] = 0f;
                            Projectile.localAI[1] = perSacada;
                            Projectile.localAI[2] = hacia.ToRotation();
                        }

                        // LOS RAYOS (36 t → 56 t): daño por línea, cada ojo el
                        //     suyo — v6.189: origen en la PUPILA y fin real
                        //     (traza contra tiles) como en la Mirada
                        if (enRayo)
                        {
                            Vector2 dir = presa.Center - Projectile.Center;
                            if (dir.LengthSquared() > 400f)
                            {
                                dir.Normalize();
                                Vector2 desdePupila = Projectile.Center + dir * 8f;
                                Vector2 fin = SelladoArsenalComun.FinDelRayo(desdePupila, dir, RADIO);
                                SelladoArsenalComun.GolpeRayo(Projectile, desdePupila, dir,
                                    Vector2.Distance(desdePupila, fin) + 18f, 18f, Projectile.damage);
                            }
                        }
                    }
                    else Projectile.velocity *= 0.9f;
                }
                if (SelladoArsenalComun.FueraDelMundo(Projectile.Center)) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.Ocho", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { Dibujar(); }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.Ocho.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        private void Dibujar()
        {
            float time = Main.GlobalTimeWrappedHourly;
            Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);

            if (Projectile.ai[0] < 0.5f)
            {
                // EL DIRECTOR traza el coro: un aro rúnico tenue de radio 210
                if (presa != null)
                {
                    VFXCore.Begin();
                    LibreriaDeSigilos.AnilloRunico(presa.Center, RADIO, RADIO * 0.42f, -0.45f, time * 0.25f,
                        OJOS, 0.9f, time, 1, SelladoArsenalComun.VioletaSello,
                        SelladoArsenalComun.OroSello, 0.3f);
                    VFXCore.FlushAdditive();
                }
                return;
            }

            // EL OJO-VIVO DEL CORO: miniatura COMPLETA de la Mirada (quads)
            float edad = 84 - Projectile.timeLeft;
            Vector2 c = Projectile.Center;
            int semilla = SelladoArsenalComun.Semilla(Projectile) + (int)Projectile.ai[1];
            bool enRayo = edad >= T_RETICULA && edad < T_RETICULA + T_RAYOS;
            // LA MIRADA FIJADA por la sacada (con su temblor de 3 t)
            float rumboSacada = Projectile.localAI[2];
            if (Projectile.localAI[0] < 3f && Projectile.localAI[1] > 0f)
                rumboSacada += (1f - Projectile.localAI[0] / 3f) * 0.12f * MathF.Sin(time * 40f + semilla);
            Vector2 mirada = rumboSacada.ToRotationVector2();
            if (mirada.LengthSquared() < 0.01f) mirada = -Vector2.UnitY;
            float fade = edad < T_RETICULA + T_RAYOS ? 1f
                : MathHelper.Clamp((84 - edad) / 14f, 0f, 1f);

            // EL PARPADEO PROPIO (Hash01(whoAmI+i) — la letra del coro)
            float abierto = fade * SelladoArsenalComun.ParpadeoOjo(semilla, time);
            if (enRayo) abierto = fade;    // el coro ENOJADO no parpadea
            if (abierto <= 0.03f) return;

            // LAS TRENZAS (e): las mini-colitas del coro (más cortas)
            SelladoArsenalComun.TrenzasDeBruma(c, 12f, mirada, abierto, time, semilla);

            VFXCore.AbrirAdditive();
            try
            {
                Vector2 cs = c - Main.screenPosition;
                float lateIris = 1f + 0.08f * MathF.Sin(time * MathHelper.TwoPi * 1.1f);
                VFXCore.Capsule(cs, 4f, 22f, MathHelper.PiOver2, new Color(250, 244, 230) * (0.3f * abierto));
                if (enRayo)
                {
                    // el corazón de la pupila enojada (directo al lote — la
                    // ESTRELLA va por el búfer, tras este bloque)
                    VFXCore.Capsule(cs + mirada * 5f, 2f, 8f * lateIris, 0f,
                        Color.White * (0.9f * abierto));
                }
                else
                {
                    VFXCore.Capsule(cs + mirada * (5f * lateIris), 5f, 9f * lateIris,
                        mirada.ToRotation() + MathHelper.PiOver2,
                        SelladoArsenalComun.VioletaSello * (0.9f * abierto));
                    VFXCore.Capsule(cs + mirada * 7f, 2.5f, 5f, mirada.ToRotation() + MathHelper.PiOver2,
                        new Color(30, 8, 40) * abierto);
                }
                VFXCore.RingQuad(cs, 14f, time * 0.5f, SelladoArsenalComun.OroSello * (0.7f * abierto));
                // EL PÁRPADO DE BRUMA (a): los medios-discos del cierre
                float cierre = 1f - abierto;
                if (cierre > 0.02f)
                {
                    float alto = 12f * cierre;
                    VFXCore.Capsule(cs + new Vector2(0f, -11f + alto * 0.5f), alto, 24f, 0f,
                        new Color(52, 24, 84) * (0.55f * cierre));
                    VFXCore.Capsule(cs + new Vector2(0f, 11f - alto * 0.5f), alto, 24f, 0f,
                        new Color(52, 24, 84) * (0.55f * cierre));
                }

                // LA RETÍCULA (36 t): la línea de aviso de la casa hacia el
                // jugador — el chillido antes del coro
                if (edad < T_RETICULA && presa != null)
                {
                    LibreriaDeOndas.Telegrafo(Main.spriteBatch, cs,
                        presa.Center - Main.screenPosition, edad / T_RETICULA,
                        SelladoArsenalComun.CarminSello, 2.2f);
                }
            }
            finally { VFXCore.CerrarLoteSiAbierto(); }

            // LA ESTRELLA DE 7 PUNTAS del coro (la pupila enojada — por el
            // BÚFER de la casa: mundo → FlushAdditive, su propio vuelco)
            if (enRayo)
            {
                float lateEstrella = 1f + 0.08f * MathF.Sin(time * MathHelper.TwoPi * 1.1f);
                VFXCore.Begin();
                SelladoArsenalComun.EstrellaSietePuntas(c + mirada * 5f, 9f * lateEstrella,
                    time * 1.4f + Projectile.ai[1], abierto, time);
                VFXCore.FlushAdditive();
            }

            // EL RAYO DEL CORO — LA RECETA NUEVA (núcleo + halo + chispas):
            //     origen en la PUPILA y fin real contra tiles
            if (enRayo && presa != null)
            {
                Vector2 dir = presa.Center - c;
                if (dir.LengthSquared() > 400f)
                {
                    dir.Normalize();
                    Vector2 origenPupila = c + mirada * 5f;
                    Vector2 finReal = SelladoArsenalComun.FinDelRayo(origenPupila, dir, RADIO);
                    float largoReal = Vector2.Distance(origenPupila, finReal);
                    if (largoReal > 6f)
                    {
                        float pulso = 0.5f + 0.5f * MathF.Sin(time * 10f + Projectile.ai[1]);
                        VFXCore.AbrirAdditive();
                        try
                        {
                            SelladoArsenalComun.RayoConcentradoSellado(Main.spriteBatch,
                                origenPupila - Main.screenPosition, dir, largoReal, ANCHO_RAYO,
                                0.9f * fade, pulso, semilla, time);
                        }
                        finally { VFXCore.CerrarLoteSiAbierto(); }
                    }
                }
            }
        }
    }

    // ======================================================================
    //  SELLOINVERTIDOPROJECTILE — EL SELLO INVERTIDO.
    //
    //  LA LETRA: «nuevos ataques que puedas crear usando nuestras
    //  librerías» — el sello de Aethon VUELTO DEL REVÉS (lo dorado se
    //  vuelve violeta y lo violeta dorado): un anillo rúnico GIGANTE
    //  (radio 170) plantado sobre el jugador que GIRA ACELERANDO y lanza
    //  runas en espiral en ráfagas 5-3-2 (t = 45/75/105). Las runas son
    //  glifos de LibreriaDeSigilos (RunasCorona) que cabalgan una espiral que se
    //  abre — clase pública RunaEspiralSelladaProyectil (la casa la
    //  lista como hija del Sello Invertido).
    //  ai[0] = daño de las runas · ai[1] = edad · ai[2] = velocidad de giro.
    // ======================================================================
    public class SelloInvertidoSelladoProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const int VIDA = 170;

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.damage = 0;              // el aro no golpea: las RUNAS golpean
            Projectile.penetrate = -1;
            Projectile.timeLeft = VIDA;
            Projectile.netImportant = true;
        }

        public override void OnSpawn(IEntitySource source)
        {
            Projectile.velocity = Vector2.Zero;
            if (Projectile.ai[2] <= 0f) Projectile.ai[2] = 0.012f;   // el giro arranca lento
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño)
        {
            // el daño del contrato viaja en ai[0] para las runas (el aro es
            // puro espectáculo — cero contacto)
            return SelladoArsenalComun.Lanzar(jefe, origen, Vector2.Zero,
                ModContent.ProjectileType<SelloInvertidoSelladoProyectil>(), 0f, daño, 0f, 0.012f);
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                // EL GIRO ACELERANDO: la velocidad crece geométricamente con
                // tope (viaja en ai — todas las pantallas lo ven igual)
                Projectile.ai[2] = MathF.Min(Projectile.ai[2] * 1.016f + 0.0002f, 0.16f);

                // LAS RÁFAGAS 5-3-2 (la letra del diseño)
                float daño = Projectile.ai[0];
                if (Projectile.ai[1] == 45f) LanzarRunas(5, daño);
                if (Projectile.ai[1] == 75f) LanzarRunas(3, daño);
                if (Projectile.ai[1] == 105f) LanzarRunas(2, daño);
                if (Projectile.ai[1] == VIDA - 6f && !Main.dedServ)
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item4.WithPitchOffset(0.4f), Projectile.Center);
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.SelloInvertido", exRegistro); }
        }

        private void LanzarRunas(int n, float daño)
        {
            if (Projectile.owner != Main.myPlayer || Main.netMode == NetmodeID.MultiplayerClient) return;
            // el ángulo de salida es el giro ACTUAL del aro (las runas salen
            // de donde están los glifos — la coreografía cuadra sola)
            float ang = Projectile.ai[1] * Projectile.ai[2] * 60f;
            for (int i = 0; i < n; i++)
            {
                float a0 = ang + i / (float)n * MathHelper.TwoPi;
                SelladoArsenalComun.LanzarHijo(Projectile,
                    Projectile.Center + a0.ToRotationVector2() * 34f,
                    a0.ToRotationVector2() * 2.6f,
                    ModContent.ProjectileType<RunaEspiralSelladaProyectil>(),
                    MathF.Max(1f, daño * 0.7f), a0);
            }
            Projectile.netUpdate = true;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { Dibujar(); }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.SelloInvertido.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        private void Dibujar()
        {
            float time = Main.GlobalTimeWrappedHourly;
            float ang = Projectile.ai[1] * Projectile.ai[2] * 60f;   // el giro acumulado
            float fade = Projectile.timeLeft < 20f
                ? MathHelper.Clamp(Projectile.timeLeft / 20f, 0f, 1f) : 1f;

            // EL SELLO INVERTIDO: tres aros concéntricos con los colores
            // CAMBIADOS (violeta el cuerpo, dorada la punta — al revés del
            // sello dorado de la casa)
            VFXCore.Begin();
            LibreriaDeSigilos.AnilloRunico(Projectile.Center, 170f, 64f, -0.55f, ang, 10, 1.5f, time, 0,
                SelladoArsenalComun.VioletaSello, SelladoArsenalComun.OroSello, 0.9f * fade);
            LibreriaDeSigilos.AnilloRunico(Projectile.Center, 118f, 50f, 0.35f, -ang * 1.3f, 8, 1.1f, time, 2,
                SelladoArsenalComun.OroSello, SelladoArsenalComun.VioletaSello, 0.75f * fade);
            LibreriaDeSigilos.AnilloRunico(Projectile.Center, 66f, 33f, -1.05f, ang * 1.8f, 6, 0.8f, time, 4,
                SelladoArsenalComun.VioletaSello, SelladoArsenalComun.PuntaOro, 0.8f * fade);
            // EL CORAZÓN: el glifo del sello (Runa de la corona)
            int glifo = (int)(Projectile.ai[1] / 30f) % LibreriaDeSigilos.RunasCorona.Length;
            LibreriaDeSigilos.Runa(Projectile.Center, ang * 0.5f, LibreriaDeSigilos.RunasCorona, glifo,
                1.4f, time, 0f, SelladoArsenalComun.OroSello, SelladoArsenalComun.VioletaSello,
                0.9f * fade);
            VFXCore.FlushAdditive();

            // EL COLAPSO FINAL: el fogonazo cuando el sello se cierra
            if (Projectile.timeLeft < 10f)
            {
                float k = 1f - Projectile.timeLeft / 10f;
                VFXCore.Begin();
                VFXCore.Quad(Projectile.Center, Color.White * (0.5f * (1f - k)), 240f * k + 60f);
                VFXCore.FlushAdditive();
            }
        }
    }

    // ======================================================================
    //  RUNASPIRALSELLADAPROJECTILE — LA RUNA DE LA ESPIRAL.
    //
    //  La hija del Sello Invertido: un glifo rúnico pequeño (LibreriaDeSigilos.
    //  RunasCorona — quads rúnicos de la casa) que cabalga una ESPIRAL
    //  que se abre y acelera. Contacto puro de vanilla (hitbox 16).
    //  ai[0] = ángulo de nacimiento · ai[1] = edad.
    // ======================================================================
    public class RunaEspiralSelladaProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const int VIDA = 74;

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = VIDA;
            Projectile.netImportant = true;
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño)
        {
            return SelladoArsenalComun.Lanzar(jefe, origen, -Vector2.UnitY * 2.6f,
                ModContent.ProjectileType<RunaEspiralSelladaProyectil>(), daño, -MathHelper.PiOver2);
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                // LA ESPIRAL: el ángulo AVANZA mientras la velocidad crece —
                // la runa se abre del sello en curva, no en línea recta
                float ang = Projectile.ai[0] + Projectile.ai[1] * 0.05f;
                float vel = 2.2f + Projectile.ai[1] * 0.13f;
                Projectile.velocity = ang.ToRotationVector2() * vel;
                Projectile.rotation = ang + MathHelper.PiOver2;
                if (SelladoArsenalComun.FueraDelMundo(Projectile.Center)) Projectile.Kill();
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.RunaSpiral", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                float time = Main.GlobalTimeWrappedHourly;
                float fade = Projectile.timeLeft < 12f
                    ? MathHelper.Clamp(Projectile.timeLeft / 12f, 0f, 1f) : 1f;
                VFXCore.Begin();
                int glifo = Math.Abs((int)(Projectile.ai[0] * 57f)) % LibreriaDeSigilos.RunasCorona.Length;
                LibreriaDeSigilos.Runa(Projectile.Center, Projectile.rotation, LibreriaDeSigilos.RunasCorona,
                    glifo, 0.85f, time, Projectile.ai[0] * 3f,
                    SelladoArsenalComun.VioletaSello, SelladoArsenalComun.OroSello, fade);
                VFXCore.Quad(Projectile.Center, SelladoArsenalComun.OroSello * (0.3f * fade), 18f);
                VFXCore.FlushAdditive();
            }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.RunaSpiral.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }
    }

    // ======================================================================
    //  PAGINAARRANCADAPROJECTILE — LA PÁGINA ARRANCADA.
    //
    //  LA LETRA: «armas que existen en el mod que no serán activadas» —
    //  la sombra de la página del arma (SombraPaginaProyectil), robada
    //  por el sello y vuelta contra el jugador: una sombra de página que
    //  APARECE en el jugador y lo PERSIGUE EN CADENAS DE 3 — cada 40 t se
    //  RE-ANCLA más cerca (teleporta a 150 px de la presa y embiste). El
    //  dibujo llama a LibreriaDeSombras ANTES de encolar los cuadros propios
    //  (la lib abre y cierra SUS lotes: Begin/FlushAlpha) y después la
    //  hoja se dibuja con cápsulas alfa propias estilo tinta.
    //  ai[1] = edad · ai[2] = re-anclajes hechos.
    // ======================================================================
    public class PaginaArrancadaSelladaProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        private const float T_CADENA = 40f;     // cada 40 t se re-ancla
        private const int CADENAS = 3;

        public override void SetDefaults()
        {
            Projectile.width = 26;
            Projectile.height = 26;
            Projectile.tileCollide = false;
            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 138;          // 3 cadenas de 40 + disipación
            Projectile.netImportant = true;
        }

        public static int Spawn(NPC jefe, Vector2 origen, float daño)
        {
            Player presa = SelladoArsenalComun.Presa(jefe);
            Vector2 vel = Vector2.Zero;
            if (presa != null)
            {
                vel = presa.Center - origen;
                if (vel.Length() > 1f) vel = Vector2.Normalize(vel) * 7f;   // el primer embate
            }
            return SelladoArsenalComun.Lanzar(jefe, origen, vel,
                ModContent.ProjectileType<PaginaArrancadaSelladaProyectil>(), daño);
        }

        public override void AI()
        {
            try
            {
                Projectile.ai[1]++;
                Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center);
                if (presa != null)
                {
                    // LA CADENA: cada 40 t la página se RE-ANCLA más cerca de
                    // la presa (teleporta a 150 px por el lado que ya estaba)
                    if (Projectile.ai[2] < CADENAS &&
                        Projectile.ai[1] >= (Projectile.ai[2] + 1f) * T_CADENA)
                    {
                        Projectile.ai[2]++;
                        Vector2 lado = Projectile.Center - presa.Center;
                        if (lado.LengthSquared() < 1f) lado = -Vector2.UnitY;
                        lado = Vector2.Normalize(lado);
                        Vector2 ancla = presa.Center + lado * 150f;
                        Projectile.Center = ancla;
                        Projectile.velocity = Vector2.Normalize(presa.Center - ancla) * 8f;
                        Projectile.netUpdate = true;
                        if (!Main.dedServ)
                            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item1.WithPitchOffset(-0.6f), ancla);
                    }
                    else
                    {
                        // LA CACERÍA entre cadenas: deriva hacia la presa
                        Vector2 hacia = presa.Center - Projectile.Center;
                        if (hacia.Length() > 1f)
                            Projectile.velocity = Vector2.Lerp(Projectile.velocity,
                                Vector2.Normalize(hacia) * 6.5f, 0.07f);
                    }
                }
                if (Projectile.ai[1] >= T_CADENA * CADENAS + 12f) Projectile.Kill();
                if (!Main.dedServ && Main.rand.NextBool(5))
                {
                    var d = Dust.NewDustPerfect(Projectile.Center, DustID.Shadowflame,
                        Vector2.Zero, 130, new Color(80, 30, 120), 0.6f);
                    d.noGravity = true;
                }
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.PaginaArrancada", exRegistro); }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { Dibujar(); }
            catch (System.Exception exRegistro)
            { VFXCore.CerrarLoteSiAbierto(); global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoArsenal.PaginaArrancada.Dibujo", exRegistro); }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        private void Dibujar()
        {
            float time = Main.GlobalTimeWrappedHourly;
            int semilla = SelladoArsenalComun.Semilla(Projectile);
            float disipa = Projectile.timeLeft < 30f
                ? MathHelper.Clamp(Projectile.timeLeft / 30f, 0f, 1f) : 1f;
            Vector2 c = Projectile.Center;
            Vector2 rumbo = Projectile.velocity.LengthSquared() > 0.5f
                ? Vector2.Normalize(Projectile.velocity) : -Vector2.UnitY;
            // LA RAÍZ: nace DEL RUMBO sincronizado (la velocidad viaja por
            // red; la localAI NO — por eso la cola se deriva del rumbo)
            Vector2 raiz = c - rumbo * 86f;

            // === 1. LA LIB PRIMERO (la regla de la casa): la columna viva de
            //     tinta, su masa negra, su bruma y el charco del suelo —
            //     LibreriaDeSombras abre y cierra SUS lotes solo
            Vector2[] col = LibreriaDeSombras.ColumnaViva(raiz, c, time, semilla, 14, 0.3f, gancho: 0.45f);
            LibreriaDeSombras.Masa(col, 9f, 15f, 0.85f * disipa, semilla, time);
            LibreriaDeSombras.BrumaColumna(col, 38f, 0.5f * disipa, time, semilla + 53, 10);
            LibreriaDeSombras.Charco(SelladoArsenalComun.SueloBajo(c) - new Vector2(0f, 4f),
                44f, 0.4f * disipa, time, semilla + 7);

            // === 2. LA HOJA (los cuadros propios, DESPUÉS de la lib): la
            //     página arrancada — tinta alfa que aletea
            VFXCore.AbrirAlpha();
            try
            {
                Texture2D glow = VFXCore.SoftGlow;
                if (glow != null)
                {
                    float aleteo = MathF.Sin(time * 3.1f + semilla) * 0.35f;
                    Main.spriteBatch.Draw(glow, c - Main.screenPosition, null,
                        LibreriaDeSombras.Negro * (0.8f * disipa), aleteo + rumbo.ToRotation() * 0.25f,
                        glow.Size() * 0.5f, new Vector2(0.52f, 0.72f),
                        SpriteEffects.None, 0f);
                }
            }
            finally { VFXCore.CerrarLoteSiAbierto(); }

            // === 3. EL BORDE DE TINTA VIOLETA (aditivo — la escritura del
            //     sello corre por la página robada)
            VFXCore.AbrirAdditive();
            try
            {
                Vector2 cs = c - Main.screenPosition;
                VFXCore.Capsule(cs, 10f, 34f, MathHelper.PiOver2 + 0.1f,
                    LibreriaDeSombras.Violeta * (0.6f * disipa));
                VFXCore.Capsule(cs, 10f, 22f, MathHelper.PiOver2 - 0.15f,
                    LibreriaDeSombras.Violeta * (0.35f * disipa));
            }
            finally { VFXCore.CerrarLoteSiAbierto(); }

            // === 4. EL GLIFO que la marca como página del grimorio
            VFXCore.Begin();
            int glifo = Math.Abs(semilla) % LibreriaDeSigilos.RunasSolares.Length;
            LibreriaDeSigilos.Runa(c, time * 1.2f, LibreriaDeSigilos.RunasSolares, glifo, 0.6f, time,
                semilla, SelladoArsenalComun.VioletaSello, SelladoArsenalComun.PuntaOro,
                0.8f * disipa);
            VFXCore.FlushAdditive();
        }
    }
}
