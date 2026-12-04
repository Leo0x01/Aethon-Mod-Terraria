// ============================================================================
//  ProyectilesDelSello — v6.202 — LA FAMILIA DE TINTA DEL DIOS SELLADO.
//
//  LA CARTA (textual, v6.202): «sobre los proyectiles del jefe Aethon
//  sellado, todos tienen circulos planos y eso se ve horrible, ademas no
//  uses colmillos, la regla de la casa es no usar circulos planos».
//
//  EL DIAGNÓSTICO: la v6.201 vestía los proyectiles con Quad() — capas
//  elípticas apiladas que, en pantalla, se leen como DISCOS PLANOS — y la
//  lanza/el colmillo/el zarpazo clavaban «colmillos» de marfil
//  (ColmilloTexturizado). La carta los prohíbe TODOS.
//
//  LA PIEL NUEVA (la de la casa, la MISMA del arma Sombra de la Página):
//  cada proyectil es TINTA QUE FLUYE — SombrasLib.Masa (la cinta de carne
//  texturizada con perfil muscular), BrumaColumna (el vaho que exhala) y
//  CabezaDeBruma (la punta viva) sobre ColumnaViva (la física verlet):
//  NADA de Quads circulares, NADA de colmillos. Todo negro y morado.
//
//  LA FAMILIA:
//   · CoguloDeTintaProjectile — LA GOTA: una colilla de tinta con masa
//     muscular y bruma (curva fija o caza a la presa).
//   · LanzaDeBrumaProjectile — LA LANZA: la señal de tinta (línea de
//     gotas que crece) y luego el ASTA de tinta con cabeza de bruma.
//   · LluviaDeTintaProjectile — LA GOTA QUE LLUEVE: sube, cae con
//     gravedad y estalla en gotas (antes era el «colmillo»).
//   · ZarpazoSelladoAvisoProjectile — LA SEÑAL DEL ZARPAZO (solo dibujo).
//   · ZarpazoSelladoProjectile — EL ZARPAZO: tres trazos de tinta que
//     se abren (ColumnaViva + Masa — sin dientes).
//   · HazDelSelloProjectile — EL HAZ CONCENTRADO: el filamento de
//     vértices de la casa (nunca una línea), que barre desde el dios.
//
//  LAS REGLAS DE LA CASA QUE CUMPLE:
//   · «si ataca con un rayo siempre debe ser un rayo concentrado»: el haz
//     es un filamento grueso con fundas y corazón (RayoStrip), jamás una
//     línea fina.
//   · «si ataca con un ojo siempre debe ser un minion»: aquí NO hay ningún
//     proyectil-ojo (los ojos del ataque son el minion de la casa).
//   · EL CONTRATO DEL LOTE: toda salida de PreDraw deja el lote de
//     vanilla ABIERTO (CerrarLoteSiAbierto → dibujo → Cerrar + Reabrir).
//   · Determinista en el dibujo (Hash01 — cero dados) y el reloj viaja en
//     ai[0] (el reloj de la red); el dibujo lo adelanta un tick en los
//     proyectiles ajenos para no verlo a saltos.
// ============================================================================

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Jefes
{
    /// <summary>LA PALETA de la familia: negro y morado en todos los tonos.
    /// v6.202 — SIN LAVANDA CLARA: la carta prohíbe el marfil y los destellos
    /// blancos (la visión los leía como «colmillos»): el tono más claro de la
    /// familia es el MoradoVivo — todo brillo es morado, nunca blanco.</summary>
    internal static class TintaDelSello
    {
        public static readonly Color Tinta = new(10, 5, 12);
        public static readonly Color Humo = new(28, 15, 40);
        public static readonly Color VioletaHondo = new(76, 34, 120);
        public static readonly Color Violeta = new(134, 80, 206);
        public static readonly Color MoradoVivo = new(186, 118, 246);
        public static readonly Color Lavanda = new(186, 118, 246);   // el alias de seguridad: nada de blanco
    }

    /// <summary>
    /// LA RAÍZ DE LA FAMILIA. Todo proyectil del dios nace hostil, sin
    /// dueño-jugador, sabe quién lo parió (Jefe) y pinta TODO en su
    /// PreDraw con el contrato del lote. El reloj de cada uno vive en
    /// ai[0] y lo lleva el dueño (un jugador solo o el servidor).
    /// </summary>
    public abstract class ProyectilDelSello : ModProjectile
    {
        /// <summary>El whoAmI del dios que lo parió (-1: huérfano).</summary>
        public int Jefe = -1;
        /// <summary>True si a este lado le toca llevar la lógica (SP o servidor).</summary>
        protected static bool LlevaElReloj => Main.netMode != NetmodeID.MultiplayerClient;

        protected NPC Dios => Jefe >= 0 && Jefe < Main.npc.Length ? Main.npc[Jefe] : null;

        /// <summary>LA PRESA: la que mira el dios (su target viaja con él).</summary>
        protected Player Presa
        {
            get
            {
                NPC d = Dios;
                int quien = d != null && d.active ? d.target : -1;
                if (quien < 0 || quien >= Main.maxPlayers) return null;
                Player p = Main.player[quien];
                return p != null && p.active && !p.dead ? p : null;
            }
        }

        private float _relojVisto = -1f;
        private float _reloj;
        /// <summary>
        /// EL RELOJ DE DIBUJO: en el dueño es ai[0] exacto; en los demás
        /// lados ai[0] llega a saltos (los paquetes) y aquí se adelanta un
        /// tick por dibujo para que la animación no tiemble.
        /// </summary>
        protected float Reloj
        {
            get
            {
                if (Projectile.ai[0] != _relojVisto) { _relojVisto = Projectile.ai[0]; _reloj = _relojVisto; }
                else if (!LlevaElReloj) _reloj += 1f;
                return _reloj;
            }
        }

        /// <summary>Avanza el reloj y pide su paquete cada `cada` ticks (0: cada tick).</summary>
        protected void Latir(int cada = 1)
        {
            Projectile.ai[0] += 1f;
            if (cada <= 1 || ((int)Projectile.ai[0] % cada) == 0) Projectile.netUpdate = true;
        }

        /// <summary>EL FUTURO cercano de la presa, con la velocidad acotada a
        /// 22 px por tick (la misma cuenta que hace el dios para apuntar).</summary>
        protected static Vector2 PrediccionDeLaPresa(Player presa, float ticks = 25f)
        {
            Vector2 v = presa != null ? presa.velocity : Vector2.Zero;
            if (v.LengthSquared() > 22f * 22f) v = v * (22f / v.Length());
            return (presa != null ? presa.Center : Vector2.Zero) + v * ticks;
        }

        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.tileCollide = false;
            Projectile.friendly = false;    // JAMÁS daña a un NPC (jamás al dios)
            Projectile.hostile = true;      // daña al JUGADOR
            Projectile.penetrate = -1;
            Projectile.aiStyle = -1;
            Projectile.netImportant = true;
            Projectile.timeLeft = 300;
        }

        /// <summary>El dibujo entero del proyectil (todo determinista).</summary>
        protected abstract void Pintar(float tiempo);

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { Pintar(Main.GlobalTimeWrappedHourly); }
            catch (Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("ProyectilDelSello." + GetType().Name, exRegistro); }
            finally
            {
                // el cierre extra: un helper de vértices (RayoStrip) puede
                // dejar un lote ADITIVO abierto — vanilla quiere el suyo
                VFXCore.CerrarLoteSiAbierto();
                VFXCore.ReabrirLoteVanilla();
            }
            return false;   // TODO lo pinta esta rutina
        }

        public override void SendExtraAI(BinaryWriter writer) => writer.Write(Jefe);
        public override void ReceiveExtraAI(BinaryReader reader) => Jefe = reader.ReadInt32();

        /// <summary>El rumbo del proyectil (o hacia arriba si está quieto).</summary>
        protected Vector2 Rumbo => Projectile.velocity.LengthSquared() > 0.04f
            ? Vector2.Normalize(Projectile.velocity) : -Vector2.UnitY;
    }

    // ══════════════════════════════════════════════════════════════════════
    //  LA GOTA DE TINTA — la bala de la familia (antes «coágulo»: era un
    //  montón de Quads elípticos = círculo plano. Ahora es tinta viva)
    // ══════════════════════════════════════════════════════════════════════
    public class CoguloDeTintaProjectile : ProyectilDelSello
    {
        // ai[0] = reloj · ai[1] = rapidez (≤ 0: libre) ·
        // ai[2] = giro por tick — > 0: curva fija · < 0: CAZA a la presa con ese giro

        public override void AI()
        {
            try
            {
                if (!LlevaElReloj) return;
                Latir(30);
                float reloj = Projectile.ai[0];
                float giro = Projectile.ai[2];
                Player presa = Presa;
                bool vuela = Projectile.velocity.LengthSquared() > 0.01f;
                if (giro < 0f && reloj > 30f && presa != null && vuela)
                {
                    // LA CACERÍA TARDÍA (el giro negativo): tras 30 t se
                    // vuelve hacia la presa — nunca del todo: se esquiva cruzando
                    float deseado = (presa.Center - Projectile.Center).ToRotation();
                    float delta = MathHelper.WrapAngle(deseado - Projectile.velocity.ToRotation());
                    Projectile.velocity = Projectile.velocity.RotatedBy(MathHelper.Clamp(delta, giro, -giro));
                }
                else if (giro > 0f && vuela)
                {
                    Projectile.velocity = Projectile.velocity.RotatedBy(giro);
                }
                float rapidez = Projectile.ai[1];
                if (rapidez > 0f && Projectile.velocity.LengthSquared() > 0.01f)
                    Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * rapidez;
            }
            catch (Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("CoguloDeTinta", exRegistro); }
        }

        protected override void Pintar(float tiempo)
        {
            // v6.202 — LA GOTA VIVA: una COLILLA de tinta — ColumnaViva
            // (el cuerpo que ondea con inercia) + Masa (la cinta texturizada
            // con perfil muscular: gruesa atrás, fina adelante — jamás un
            // disco) + la bruma que exhala + la CABEZA de bruma de la punta.
            Vector2 c = Projectile.Center;
            int sem = Projectile.whoAmI * 17 + 5;
            Vector2 rumbo = Rumbo;
            float apagado = Projectile.timeLeft < 24f ? MathHelper.Clamp(Projectile.timeLeft / 24f, 0f, 1f) : 1f;
            if (apagado <= 0.02f) return;

            // el cuerpo: de la cola (atrás, quieto) a la cabeza (adelante, viva)
            Vector2 cola = c - rumbo * 34f - rumbo * 6f * MathF.Sin(tiempo * 7f + sem);
            Vector2[] col = SombrasLib.ColumnaViva(cola, c, tiempo, sem, 8, 0.16f,
                0.10f * MathF.Sin(tiempo * 3.3f + sem));
            SombrasLib.Masa(col, 9f, 4.5f, 0.92f * apagado, sem, tiempo, grosorCentro: 14f);
            // el vaho de la gota (la tinta EXHALA — se lee en movimiento)
            SombrasLib.BrumaColumna(col, 16f, 0.40f * apagado, tiempo, sem, 5);
            // LA PUNTA viva (la cabeza de bruma hacia donde vuela)
            Vector2 punta = col[col.Length - 1];
            Vector2 dirPunta = (punta - col[Math.Max(col.Length - 3, 0)]).SafeNormalize(rumbo);
            SombrasLib.CabezaDeBruma(punta, dirPunta, 0.85f + 0.15f * MathF.Sin(tiempo * 9f + sem),
                apagado, tiempo, sem + 13);
            // EL CORAZÓN violáceo: la herida interior que late (un trazo,
            // no un círculo: recorre la gota por dentro)
            VFXCore.Begin();
            VFXCore.Line(cola, c + rumbo * 8f, TintaDelSello.Violeta * (0.40f * apagado
                * (0.7f + 0.3f * MathF.Sin(tiempo * 5.1f + sem))), 4f);
            VFXCore.FlushAdditive();
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  LA LANZA DE BRUMA — la señal de tinta y el asta viva
    // ══════════════════════════════════════════════════════════════════════
    public class LanzaDeBrumaProjectile : ProyectilDelSello
    {
        /// <summary>El punto que va a atravesar (la predicción de la presa).</summary>
        public Vector2 Objetivo;
        /// <summary>El daño con el que VUELA (mientras señala no hace daño).</summary>
        public int DañoDeVuelo;

        // ai[0] = reloj · ai[1] = la señal (ticks; 0 = vuela ya) · ai[2] = rapidez
        private bool Vuela => Projectile.velocity.LengthSquared() > 1f;
        private bool _lanzada;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 28;      // el asta mide ~110 px de cola a punta: la caja acompaña
            Projectile.height = 28;
            Projectile.timeLeft = 600;
        }

        public override void AI()
        {
            try
            {
                NPC dios = Dios;
                if (dios == null || !dios.active || dios.life <= 0) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                Projectile.ai[0] += 1f;
                float reloj = Projectile.ai[0];
                if (!_lanzada && reloj <= Projectile.ai[1])
                {
                    // LA SEÑAL: quieta en la mano del dios, la línea de tinta crece
                    Projectile.damage = 0;
                    Projectile.Center = dios.Center;
                    Projectile.velocity = Vector2.Zero;
                    Projectile.netUpdate = true;
                    return;
                }
                if (!_lanzada)
                {
                    // EL LANZAMIENTO: vuela recta hacia su punto (si el punto
                    // se quedara en el origen del mundo — un dato sin sync —,
                    // apunta a la presa: jamás un asta hacia la nada)
                    if (Objetivo == Vector2.Zero)
                    {
                        Player presa = Presa;
                        Objetivo = presa != null ? PrediccionDeLaPresa(presa) : Projectile.Center + Vector2.UnitY;
                    }
                    _lanzada = true;
                    Projectile.velocity = (Objetivo - Projectile.Center).SafeNormalize(Vector2.UnitX) * Projectile.ai[2];
                    Projectile.damage = DañoDeVuelo;
                    Projectile.timeLeft = 110;
                    Projectile.netUpdate = true;
                }
                else if (reloj % 20f == 0f) Projectile.netUpdate = true;
                // los bordes del mundo se la tragan
                if (Projectile.Center.X < 80f || Projectile.Center.X > (Main.maxTilesX - 5) * 16f ||
                    Projectile.Center.Y < 80f || Projectile.Center.Y > (Main.maxTilesY - 5) * 16f)
                    Projectile.Kill();
            }
            catch (Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("LanzaDeBruma", exRegistro); }
        }

        /// <summary>La señal viva: mientras no vuela, el punto se re-prueba (el dios la llama).</summary>
        public void Repuntar(Vector2 objetivo) { if (!_lanzada) Objetivo = objetivo; }

        protected override void Pintar(float tiempo)
        {
            Vector2 c = Projectile.Center;
            int sem = Projectile.whoAmI * 29 + 3;
            float reloj = Reloj;
            float apagado = Projectile.timeLeft < 16f ? MathHelper.Clamp(Projectile.timeLeft / 16f, 0f, 1f) : 1f;
            if (!Vuela)
            {
                // ══ LA SEÑAL DE TINTA: la línea de gotas que crece hasta el punto ══
                float avance = Projectile.ai[1] > 0f ? MathHelper.Clamp(reloj / Projectile.ai[1], 0f, 1f) : 1f;
                Vector2 rumbo = (Objetivo - c);
                float largo = Math.Min(rumbo.Length(), 1700f);
                if (largo < 24f) return;
                rumbo.Normalize();
                Vector2 hasta = c + rumbo * largo * avance;
                float temblor = MathF.Sin(tiempo * 23f + sem) * 1.4f * avance;
                VFXCore.Begin();
                // el hilo tenue (la tinta que lo anuncia)
                VFXCore.Line(c, hasta, TintaDelSello.VioletaHondo * (0.34f * (0.35f + 0.65f * avance)), 7f);
                VFXCore.Line(c, hasta, TintaDelSello.Tinta * (0.70f * avance), 2.4f);
                // las gotas espaciadas (CORTAS: trazos de tinta, no discos)
                int gotas = (int)(largo / 46f) + 1;
                for (int k = 1; k <= gotas; k++)
                {
                    float f = k / (float)gotas;
                    if (f > avance) break;
                    Vector2 pos = Vector2.Lerp(c, c + rumbo * largo, f) + new Vector2(0f, temblor);
                    VFXCore.Line(pos - rumbo * 7f, pos + rumbo * 7f,
                        TintaDelSello.Violeta * (0.55f * avance), 5.5f);
                    VFXCore.Line(pos - rumbo * 4f, pos + rumbo * 4f, TintaDelSello.Tinta * 0.85f, 2.6f);
                }
                VFXCore.FlushAlpha();
                // LA PUNTA quieta en la mano: una lengua de tinta ya clavada
                // en su rumbo (Masa corta — no hay colmillo NI disco)
                Vector2[] lengua = SombrasLib.ColumnaViva(c - rumbo * 14f, c + rumbo * 26f,
                    tiempo, sem, 6, 0.12f, 0.2f);
                SombrasLib.Masa(lengua, 7f, 2.5f, 0.80f + 0.20f * avance, sem, tiempo, grosorCentro: 12f);
                SombrasLib.CabezaDeBruma(lengua[lengua.Length - 1], rumbo,
                    0.9f, 0.6f + 0.4f * avance, tiempo, sem + 13);
                return;
            }

            // ══ EL VUELO: el asta de tinta viva (Masa con perfil muscular —
            //    gruesa en la base, fina en la punta — y su cabeza de bruma) ══
            Vector2 dir = Rumbo;
            Vector2 cola = c - dir * (64f + 26f * MathF.Sin(MathHelper.Clamp(1f - Projectile.timeLeft / 110f, 0f, 1f) * MathF.PI));
            Vector2[] col = SombrasLib.ColumnaViva(cola, c, tiempo, sem, 10, 0.15f,
                0.10f * MathF.Sin(tiempo * 4f + sem), holgura: 0.12f);
            SombrasLib.Masa(col, 11f, 3f, 0.95f * apagado, sem, tiempo, grosorCentro: 18f);
            SombrasLib.BrumaColumna(col, 22f, 0.38f * apagado, tiempo, sem, 6);
            // LA CABEZA del asta (la punta de bruma que abre el aire)
            SombrasLib.CabezaDeBruma(col[col.Length - 1], dir, 1f, apagado, tiempo, sem + 13);
            // la brasa de la base
            VFXCore.Begin();
            VFXCore.Line(cola, cola + dir * 22f, TintaDelSello.Violeta * (0.30f * apagado), 6f);
            VFXCore.FlushAdditive();
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            base.SendExtraAI(writer);
            writer.WriteVector2(Objetivo);
            writer.Write(DañoDeVuelo);
        }
        public override void ReceiveExtraAI(BinaryReader reader)
        {
            base.ReceiveExtraAI(reader);
            Objetivo = reader.ReadVector2();
            DañoDeVuelo = reader.ReadInt32();
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  LA GOTA QUE LLUEVE — sube, cae y estalla (antes «colmillo»: ya no
    //  hay colmillo — es una gota pesada de tinta)
    // ══════════════════════════════════════════════════════════════════════
    public class ColmilloSelladoProjectile : ProyectilDelSello
    {
        // ai[0] = reloj · ai[1] = gravedad · ai[2] = el vuelo (ticks: al
        // terminar ESTALLA en gotas; ≤ 0: no estalla)
        // El dios la lanza con el tiro parabólico EXACTO hacia el FUTURO de
        // la presa: el estallido cae donde la presa iba a estar.
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 22;
            Projectile.height = 22;
            Projectile.timeLeft = 400;
        }
        public override void AI()
        {
            try
            {
                NPC dios = Dios;
                if (dios == null || !dios.active) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                Latir(8);
                Projectile.velocity.Y += Projectile.ai[1];
                if (Projectile.velocity.Y > 16f) Projectile.velocity.Y = 16f;
                if (Projectile.ai[2] > 0f && Projectile.ai[0] >= Projectile.ai[2]) Estallar();
            }
            catch (Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("LluviaDeTinta", exRegistro); }
        }
        private void Estallar()
        {
            // el vuelo corto (la fase 3) estalla en más gotas
            int cuantos = Projectile.ai[2] <= 52f ? 8 : 6;
            if (cuantos > 0)
            {
                int tipo = ModContent.ProjectileType<CoguloDeTintaProjectile>();
                int daño = (int)(Projectile.damage * 0.8f);
                for (int k = 0; k < cuantos; k++)
                {
                    float ang = k * MathHelper.TwoPi / cuantos + VFXCore.Hash01(Projectile.whoAmI, k, 5) * 0.5f;
                    int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center,
                        ang.ToRotationVector2() * 3.4f, tipo, daño, 0f, Main.myPlayer,
                        0f, 3.4f, 0.012f * ((k % 2 == 0) ? 1f : -1f));
                    if (idx >= 0 && idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is ProyectilDelSello hijo)
                    {
                        hijo.Jefe = Jefe;
                        Main.projectile[idx].netUpdate = true;
                    }
                }
            }
            Projectile.Kill();
        }
        protected override void Pintar(float tiempo)
        {
            // v6.202 — LA GOTA PESADA: la misma piel de la bala (Masa +
            // bruma + cabeza) pero ESTIRADA por la gravedad: la columna
            // vive de la cola (arriba, donde nació) a la cabeza (abajo,
            // donde va a reventar) — sin sombras circulares ni colmillo.
            Vector2 c = Projectile.Center;
            int sem = Projectile.whoAmI * 13 + 7;
            Vector2 dir = Rumbo;
            float apagado = Projectile.timeLeft < 20f ? MathHelper.Clamp(Projectile.timeLeft / 20f, 0f, 1f) : 1f;
            // la cola mira CONTRA el rumbo (la estela del arco)
            Vector2 cola = c - dir * 30f;
            Vector2[] col = SombrasLib.ColumnaViva(cola, c, tiempo, sem, 7, 0.14f,
                0.14f * MathF.Sin(tiempo * 5f + sem));
            SombrasLib.Masa(col, 8f, 3.5f, 0.90f * apagado, sem, tiempo, grosorCentro: 13f);
            SombrasLib.BrumaColumna(col, 18f, 0.42f * apagado, tiempo, sem, 5);
            SombrasLib.CabezaDeBruma(col[col.Length - 1], dir, 1f, apagado, tiempo, sem + 13);
            // el latido del impacto inminente (se acelera al acercarse el estallido)
            float cerca = Projectile.ai[2] > 0f
                ? MathHelper.Clamp(1f - (Projectile.ai[2] - Projectile.ai[0]) / 30f, 0f, 1f) : 0f;
            if (cerca > 0f)
            {
                VFXCore.Begin();
                VFXCore.Line(c - dir * 12f, c + dir * 12f,
                    TintaDelSello.MoradoVivo * (0.55f * cerca * (0.6f + 0.4f * MathF.Sin(tiempo * 16f))), 5f);
                VFXCore.FlushAdditive();
            }
        }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  LA SEÑAL DEL ZARPAZO — solo dibujo (jamás daña)
    // ══════════════════════════════════════════════════════════════════════
    public class ZarpazoSelladoAvisoProjectile : ProyectilDelSello
    {
        /// <summary>El largo del zarpazo que anuncia.</summary>
        public float Largo = 300f;

        // ai[0] = reloj · ai[1] = cuánto dura la señal · ai[2] = (sin uso)
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.hostile = false;    // la señal no muerde
            Projectile.friendly = false;
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.timeLeft = 400;
        }
        public override void AI()
        {
            try
            {
                NPC dios = Dios;
                if (dios == null || !dios.active) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                Latir(4);
                if (Projectile.ai[0] >= Projectile.ai[1]) Projectile.Kill();
            }
            catch (Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("ZarpazoAviso", exRegistro); }
        }
        protected override void Pintar(float tiempo)
        {
            Vector2 c = Projectile.Center;
            int sem = Projectile.whoAmI * 19 + 11;
            Vector2 dir = Rumbo;
            Vector2 lado = new(-dir.Y, dir.X);
            float avance = Projectile.ai[1] > 0f ? MathHelper.Clamp(Reloj / Projectile.ai[1], 0f, 1f) : 1f;
            float latido = 0.55f + 0.45f * MathF.Sin(tiempo * (6f + 8f * avance));
            float hasta = Largo * (0.25f + 0.75f * avance);
            VFXCore.Begin();
            for (int j = -1; j <= 1; j++)
            {
                Vector2 a = c + lado * (j * 15f) - dir * 34f;
                Vector2 b = a + dir * (hasta + 34f);
                // el filo que se anuncia: tinta fina + su filo violáceo que late
                VFXCore.Line(a, b, TintaDelSello.Violeta * (0.30f * (0.3f + 0.7f * avance) * latido), 9f);
                VFXCore.Line(a, b, TintaDelSello.Tinta * (0.72f * avance), 3f);
                // la gota al final de cada filo (un TRAZO corto, no un disco)
                VFXCore.Line(b - dir * 8f, b, TintaDelSello.MoradoVivo * (0.55f * avance * latido), 6f);
            }
            // el charco donde nace (una mancha ALARGADA en el rumbo del tajo)
            VFXCore.Line(c - dir * 30f, c + dir * 30f, TintaDelSello.Humo * (0.6f * avance), 26f);
            VFXCore.FlushAlpha();
        }
        public override void SendExtraAI(BinaryWriter writer) { base.SendExtraAI(writer); writer.Write(Largo); }
        public override void ReceiveExtraAI(BinaryReader reader) { base.ReceiveExtraAI(reader); Largo = reader.ReadSingle(); }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  EL ZARPAZO — los tres trazos de tinta que se abren
    //  (nace YA armado: su caja es fija desde el nacimiento)
    // ══════════════════════════════════════════════════════════════════════
    public class ZarpazoSelladoProjectile : ProyectilDelSello
    {
        /// <summary>El índice del tramo (0 = el talón … Ultimo = la punta).</summary>
        public int Tramo;
        /// <summary>El largo total del zarpazo.</summary>
        public float Largo = 300f;

        // ai[0] = reloj · ai[1] = la vida del trazo · ai[2] = (sin uso)
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 56;
            Projectile.height = 44;
            Projectile.timeLeft = 60;
        }
        public override void AI()
        {
            try
            {
                NPC dios = Dios;
                if (dios == null || !dios.active) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                Latir(6);
                if (Projectile.ai[0] >= Projectile.ai[1]) Projectile.Kill();
            }
            catch (Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("ZarpazoSellado", exRegistro); }
        }
        protected override void Pintar(float tiempo)
        {
            // v6.202 — LOS TRAZOS DE TINTA: tres cintas vivas (ColumnaViva +
            // Masa con perfil muscular) que se abren del talón a la punta —
            // SIN dientes de marfil: la garra ES la tinta que corta.
            Vector2 c = Projectile.Center;
            int sem = Projectile.whoAmI * 23 + 9;
            Vector2 dir = Rumbo;
            Vector2 lado = new(-dir.Y, dir.X);
            float vida = Projectile.ai[1] > 0f ? Projectile.ai[1] : 30f;
            float reloj = Reloj;
            // EL BARRIDO: el trazo nace del talón y muere en la punta
            float f = MathHelper.Clamp((reloj - Tramo * 2f) / 9f, 0f, 1f);
            float abre = MathHelper.Clamp((vida - reloj) / 10f, 0f, 1f);
            float alfa = f * abre;
            if (alfa <= 0.02f) return;
            Vector2 punta = c + dir * 40f * f;
            Vector2 talon = c - dir * 40f;
            // LAS TRES CINTAS (cada una su columna viva — la garra de la casa)
            for (int j = -1; j <= 1; j++)
            {
                Vector2 a = talon + lado * (j * 14f);
                Vector2 b = punta + lado * (j * 17f);
                Vector2[] col = SombrasLib.ColumnaViva(a, b, tiempo, sem + j * 7, 6, 0.10f,
                    j * 0.25f, holgura: 0.12f);
                SombrasLib.Masa(col, 10f, 3.5f, 0.92f * alfa, sem + j * 11, tiempo, grosorCentro: 16f);
            }
            VFXCore.Begin();
            // EL CORAZÓN violáceo del trazo
            VFXCore.Line(talon, punta, TintaDelSello.VioletaHondo * (0.42f * alfa), 10f);
            // los hilos de tinta que saltan (trazos cortos, no discos)
            for (int k = 0; k < 3; k++)
            {
                float h = VFXCore.Hash01(sem, k, 17);
                Vector2 q = Vector2.Lerp(talon, punta, h) + lado * ((h - 0.5f) * 44f * f);
                VFXCore.Line(q - lado * 4f, q + lado * 4f, TintaDelSello.MoradoVivo * (0.5f * alfa), 4f);
            }
            VFXCore.FlushAdditive();
        }
        public override void SendExtraAI(BinaryWriter writer) { base.SendExtraAI(writer); writer.Write(Tramo); writer.Write(Largo); }
        public override void ReceiveExtraAI(BinaryReader reader) { base.ReceiveExtraAI(reader); Tramo = reader.ReadInt32(); Largo = reader.ReadSingle(); }
    }

    // ══════════════════════════════════════════════════════════════════════
    //  EL HAZ CONCENTRADO DEL SELLO — el filamento de vértices que barre
    // ══════════════════════════════════════════════════════════════════════
    public class HazDelSelloProjectile : ProyectilDelSello
    {
        /// <summary>El rumbo al nacer (rad).</summary>
        public float Angulo0;

        // ai[0] = reloj · ai[1] = giro por tick (rad, con signo) · ai[2] = largo (px)
        private static readonly int[] UltimoGolpe = new int[Main.maxPlayers];
        public override void SetStaticDefaults() { ProjectileID.Sets.DrawScreenCheckFluff[Type] = 3200; }
        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 2;       // el daño va por la LÍNEA del haz (abajo)
            Projectile.height = 2;
            Projectile.timeLeft = 1200;
        }
        private float Encendido => MathHelper.Clamp((Projectile.ai[0] - 18f) / 20f, 0f, 1f);
        public override void AI()
        {
            try
            {
                NPC dios = Dios;
                if (dios == null || !dios.active || dios.life <= 0) { Projectile.Kill(); return; }
                if (!LlevaElReloj) return;
                Latir(2);
                // LA ANCLA: la boca vive en el dios
                Projectile.Center = dios.Center;
                float ang = Angulo0 + Projectile.ai[1] * Projectile.ai[0];
                float encendido = Encendido;
                if (encendido <= 0f) return;
                Vector2 dir = ang.ToRotationVector2();
                float largo = Projectile.ai[2];
                long ahora = (long)Main.GameUpdateCount;
                // EL DAÑO DE LA LÍNEA (el patrón del haz de la casa): cada
                // jugador del segmento, con su propio compás de golpe
                for (int q = 0; q < Main.maxPlayers; q++)
                {
                    Player p = Main.player[q];
                    if (p == null || !p.active || p.dead) continue;
                    Vector2 rel = p.Center - Projectile.Center;
                    float proyeccion = Vector2.Dot(rel, dir);
                    if (proyeccion < 24f || proyeccion > largo) continue;
                    Vector2 punto = Projectile.Center + dir * proyeccion;
                    float ancho = 20f * encendido;
                    if (p.Center.DistanceSQ(punto) > ancho * ancho) continue;
                    if (ahora - UltimoGolpe[q] < 26L) continue;
                    UltimoGolpe[q] = (int)ahora;
                    int hacia = p.Center.X < Projectile.Center.X ? -1 : 1;
                    p.Hurt(PlayerDeathReason.ByProjectile(p.whoAmI, Projectile.whoAmI),
                        (int)(Projectile.damage * 0.45f), hacia, false, false, -1, false);
                }
            }
            catch (Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("HazDelSello", exRegistro); }
        }
        protected override void Pintar(float tiempo)
        {
            float ang = Angulo0 + Projectile.ai[1] * Reloj;
            float largo = Projectile.ai[2];
            float encendido = Encendido;
            float apagado = Projectile.timeLeft < 24f ? MathHelper.Clamp(Projectile.timeLeft / 24f, 0f, 1f) : 1f;
            float alfa = encendido * apagado;
            if (alfa <= 0.02f) return;
            Vector2 o = Main.screenPosition;
            Vector2 a = Projectile.Center - o;
            Vector2 dir = ang.ToRotationVector2();
            Vector2 b = a + dir * largo;
            Vector2 centro = (a + b) * 0.5f;
            var glow = VFXCore.SoftGlow;
            // LAS TRES FUNDAS (la técnica del haz de la casa) en NEGRO-VIOLETA:
            // la ancha violácea, la media morada y el corazón lavanda
            VFXCore.CerrarLoteSiAbierto();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive,
                SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                null, Main.GameViewMatrix.TransformationMatrix);
            try
            {
                if (glow != null)
                {
                    for (int capa = 0; capa < 3; capa++)
                    {
                        float ancho = capa == 0 ? 64f : capa == 1 ? 34f : 13f;
                        Color c = capa == 0 ? TintaDelSello.VioletaHondo
                            : capa == 1 ? TintaDelSello.Violeta : TintaDelSello.Lavanda;
                        float f = capa == 0 ? 0.34f : capa == 1 ? 0.42f : 0.90f;
                        Main.spriteBatch.Draw(glow, centro, null, c * (f * alfa), ang,
                            glow.Size() * 0.5f, new Vector2(largo / glow.Width, ancho / glow.Height),
                            SpriteEffects.None, 0f);
                    }
                }
            }
            finally { Main.spriteBatch.End(); }

            // EL FILAMENTO DE VÉRTICES (el rayo concentrado de la casa: nunca
            // una línea) — y encima, el CORAZÓN DE TINTA: un hilo negro que
            // recorre el haz (el negro del dios dentro del morado)
            int nodos = 24;
            Vector2[] pts = new Vector2[nodos];
            int sem = Projectile.whoAmI * 31 + 1;
            int flick = (int)(tiempo * 60f) >> 1;
            for (int k = 0; k < nodos; k++)
            {
                float f = k / (float)(nodos - 1);
                float h1 = VFXCore.Hash01(sem, k, flick & 1023) - 0.5f;
                float h2 = VFXCore.Hash01(sem, k + 97, flick & 1023) - 0.5f;
                Vector2 ladoV = new(-dir.Y, dir.X);
                pts[k] = Vector2.Lerp(a, b, f) + ladoV * (h1 * 9f * (0.3f + 0.7f * f)) + dir * (h2 * 6f);
            }
            RayoStrip.Filamento(pts, 16f, TintaDelSello.Violeta, TintaDelSello.Lavanda,
                alfa * 0.85f, StormTaper.Linear, sem, flick, suavizar: false, crackle: true);
            VFXCore.CerrarLoteSiAbierto();

            // EL CORAZÓN DE TINTA + LA BOCA (la bruma negra en la mano del dios)
            VFXCore.Begin();
            VFXCore.Line(a, b, TintaDelSello.Tinta * (0.62f * alfa), 5f);
            VFXCore.Line(a + dir * 6f, a + dir * 46f, TintaDelSello.Humo * (0.75f * alfa), 34f);
            VFXCore.FlushAlpha();
        }
        public override void SendExtraAI(BinaryWriter writer) { base.SendExtraAI(writer); writer.Write(Angulo0); }
        public override void ReceiveExtraAI(BinaryReader reader) { base.ReceiveExtraAI(reader); Angulo0 = reader.ReadSingle(); }
    }
}
