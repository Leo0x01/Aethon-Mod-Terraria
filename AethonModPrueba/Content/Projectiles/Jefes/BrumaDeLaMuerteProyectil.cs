// ============================================================================
//  BrumaDeLaMuerteProyectil — v6.203 — LA BRUMA DE LA ÚLTIMA PÁGINA.
//
//  LA CARTA (textual): «Aethon sellado tiene un problema en donde se queda
//  con 1 de vida y no muere, cuando Aethon sellado tenga 1 de vida o menos
//  se tiene que hacer una cinematica de muerte en donde todo Aethon se
//  llene de bruma y explote en brumas luego todas estas brumas van al
//  jugador y desaparecen al llegar al centro del jugador».
//
//  LOS TRES ACTOS (el reloj del dios viaja en NPC.ai[1]; esta bruma lleva
//  el SUYO en ai[0] — nace en el T 1 del dios):
//   (A) EL LLENADO (T 1 → 90): 80 brumas pegan al CUERPO del dios — 30
//       dentro del libro y 50 en la corona de los ojos. Nacen con el
//       FRENTE de bruma (del centro hacia fuera) y el dios se APAGA bajo
//       ellas (DibujarElCuerpo / DibujarLaCorona leen CubiertaDeBruma).
//   (B) EL ESTALLIDO (T 90): la nube REVIENTA — cada bruma sale disparada
//       hacia su lado (5–18 px/t) y frena; en ese mismo tick el dios
//       muere de verdad (NPC.life = 0 → checkDead → el botín cae).
//   (C) EL VIAJE: las brumas, escalonadas (salen primero las LEJANAS),
//       aceleran hacia el CENTRO del jugador, se encogen en los últimos
//       170 px, se clavan en presa.Center (10 t de «trago») y
//       desaparecen. Si la presa murió o no hay presa: se disuelven
//       subiendo.
//
//  INOFENSIVA: NO es de la familia del sello (LimpiarLaFamiliaDelSello no
//  la toca), hostil = false, friendly = false, daño 0. Su lógica corre
//  solo en el lado que la lleva (SP o servidor); su piel se dibuja en SU
//  PreDraw con el contrato del lote: UN lote aditivo de aliento
//  (VFXCore.Begin → FlushAdditive: sale CERRADO) + UN lote de masa
//  (EfectoDeBruma.BeginMass → End), y sale con el lote del juego reabierto.
// ============================================================================

using Microsoft.Xna.Framework;
using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Effects.Bruma;
using AethonModPrueba.Content.VFX;
using Registro = AethonModPrueba.Content.Systems.RegistroSistema;

namespace AethonModPrueba.Content.Projectiles.Jefes
{
    public class BrumaDeLaMuerteProyectil : ModProjectile
    {
        // ── LAS FASES (viajan en ai[2]) ──
        public const byte FASE_LLENANDO = 0;
        public const byte FASE_ESTALLANDO = 1;
        public const byte FASE_VIAJANDO = 2;
        public const byte FASE_TRAGADA = 3;
        public const byte FASE_DISOLVIENDO = 4;

        /// <summary>Ticks del acto (A): el dios llenándose de bruma. Al terminar, el estallido.</summary>
        public const float T_LLENADO = 90f;
        /// <summary>Ticks del acto (B): las brumas vuelan y frenan.</summary>
        public const float T_ESTALLIDO = 34f;
        /// <summary>Ticks que la bruma pasa en el centro del jugador antes de desaparecer.</summary>
        public const float T_TRAGO = 10f;
        /// <summary>El mayor retraso (ticks) con que una bruma arranca su viaje.</summary>
        public const float RETRASO_MAX = 36f;
        /// <summary>Las brumas del cine: 30 en el libro + 50 en la corona.</summary>
        public const int CUANTAS = 80;

        // ── LOS CONTADORES DEL CINE (el arnés los lee) ──
        public static int Nacidas, Llegadas, Disueltas;
        public static float PeorErrorDeLlegada;

        /// <summary>v6.243 — EL CINE SE REINICIA (hallazgo A12): los
        /// contadores del diagnóstico no cruzaban de un mundo a
        /// otro.</summary>
        public static void ReiniciarDiagnostico()
        {
            Nacidas = 0; Llegadas = 0; Disueltas = 0; PeorErrorDeLlegada = 0f;
        }

        public int DueñoJefe = -1;
        /// <summary>El punto (respecto al centro del dios) donde vive pegada durante el llenado.</summary>
        public Vector2 Desface = Vector2.Zero;
        public float Radio = 30f;
        public int Presa = -1;
        public int Semilla = 1;

        private Vector2 _ancla = Vector2.Zero;   // el último centro del dios (solo el lado de la lógica)
        private bool _cuenta;

        public byte Fase
        {
            get => (byte)Projectile.ai[2];
            set => Projectile.ai[2] = value;
        }

        private float _relojVisto = -1f;
        private float _reloj;
        /// <summary>El reloj de la bruma: ai[0] en el lado de la lógica, interpolado en el cliente.</summary>
        public float Reloj
        {
            get
            {
                if (Projectile.ai[0] != _relojVisto) { _relojVisto = Projectile.ai[0]; _reloj = _relojVisto; }
                else if (Main.netMode == NetmodeID.MultiplayerClient) _reloj += 1f;   // el cliente solo recibe ai[0] de vez en cuando
                return _reloj;
            }
        }

        public int Retraso => (int)Projectile.ai[1];

        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        public static void ReiniciarContadores()
        {
            Nacidas = 0; Llegadas = 0; Disueltas = 0; PeorErrorDeLlegada = 0f;
        }

        public override void SetDefaults()
        {
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.hostile = false;      // la bruma del cine NO muerde: es la muerte del dios, no un ataque
            Projectile.friendly = false;     // y JAMÁS toca al dios ni a ningún NPC
            Projectile.damage = 0;
            Projectile.tileCollide = false;
            Projectile.penetrate = -1;
            Projectile.aiStyle = -1;
            Projectile.netImportant = true;
            Projectile.timeLeft = 60;        // se renueva en cada tick de lógica: vive mientras su cine vive
        }

        // ════════════════════════════════════════════════════════════
        //  LA IA — los tres actos (solo en el lado que lleva el reloj)
        // ════════════════════════════════════════════════════════════
        public override void AI()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            Projectile.timeLeft = 60;
            Projectile.ai[0] += 1f;
            float reloj = Projectile.ai[0];
            if (!_cuenta) { _cuenta = true; Nacidas++; }
            if (reloj % 6f == 0f) Projectile.netUpdate = true;

            try
            {
                if (Fase == FASE_LLENANDO)
                {
                    NPC dios = DueñoJefe >= 0 && DueñoJefe < Main.npc.Length ? Main.npc[DueñoJefe] : null;
                    bool vivo = dios != null && dios.active;
                    if (vivo) _ancla = dios.Center;
                    Projectile.Center = _ancla + Desface;
                    Projectile.velocity = Vector2.Zero;
                    // EL ESTALLIDO: dos ticks antes de que el dios se apague (o si ya no está)
                    if (reloj >= T_LLENADO - 2f || !vivo) Estallar();
                    return;
                }

                if (Fase == FASE_ESTALLANDO)
                {
                    Projectile.velocity *= 0.90f;
                    if (reloj >= T_LLENADO + T_ESTALLIDO + Retraso)
                    {
                        if (LaPresa() == null) { Disolver(); return; }
                        Fase = FASE_VIAJANDO;
                        Projectile.netUpdate = true;
                    }
                    return;
                }

                if (Fase == FASE_VIAJANDO)
                {
                    Player presa = LaPresa();
                    if (presa == null) { Disolver(); return; }
                    Vector2 hacia = presa.Center - Projectile.Center;
                    float d = hacia.Length();
                    float paso = Projectile.velocity.Length();
                    if (d <= paso + 1.5f)
                    {
                        // LA LLEGADA: se clava en el CENTRO exacto del jugador
                        PeorErrorDeLlegada = MathF.Max(PeorErrorDeLlegada, d);
                        Projectile.Center = presa.Center;
                        Projectile.velocity = Vector2.Zero;
                        Fase = FASE_TRAGADA;
                        Llegadas++;
                        Projectile.ai[0] = 0f;
                        Projectile.netUpdate = true;
                        return;
                    }
                    Vector2 acel = d > 1f ? hacia / d * 2.4f : Vector2.Zero;
                    Projectile.velocity = (Projectile.velocity + acel) * 0.935f;   // velocidad tope ≈ 37 px/t
                    return;                                                        // (el paso lo integra vanilla)
                }

                if (Fase == FASE_TRAGADA)
                {
                    Player presa = LaPresa();
                    if (presa == null) { Disolver(); return; }
                    Projectile.Center = presa.Center;   // pegada al centro aunque el jugador se mueva
                    Projectile.velocity = Vector2.Zero;
                    if (reloj >= T_TRAGO) Projectile.Kill();
                    return;
                }

                // DISOLVIENDO: sin presa válida, la bruma sube y se apaga
                Projectile.velocity *= 0.96f;
                Projectile.velocity.Y -= 0.03f;
                if (reloj >= 70f)
                {
                    Disueltas++;
                    Projectile.Kill();
                }
            }
            catch (Exception exRegistro)
            {
                Registro.Fallo("BrumaDeLaMuerte.IA", exRegistro);
            }
        }

        private Player LaPresa()
        {
            if (Presa < 0 || Presa >= Main.maxPlayers) return null;
            Player p = Main.player[Presa];
            return p != null && p.active && !p.dead ? p : null;
        }

        private void Estallar()
        {
            Vector2 centro = _ancla;
            Vector2 fuera = Projectile.Center - centro;
            float h = VFXCore.Hash01(Semilla, 3, 5);
            if (fuera.LengthSquared() < 25f)
                fuera = new Vector2(MathF.Cos(h * MathHelper.TwoPi), MathF.Sin(h * MathHelper.TwoPi)) * 30f;
            fuera.Normalize();
            float rapidez = 5f + 13f * VFXCore.Hash01(Semilla, 5, 9);
            Projectile.velocity = fuera * rapidez;
            Fase = FASE_ESTALLANDO;
            Projectile.netUpdate = true;
        }

        private void Disolver()
        {
            Fase = FASE_DISOLVIENDO;
            Projectile.ai[0] = 0f;
            Projectile.netUpdate = true;
        }

        // ════════════════════════════════════════════════════════════
        //  LA PIEL — un aliento violáceo ELÍPTICO (alargado por el rumbo,
        //  nunca un disco quieto) bajo la masa de humo que oculta
        // ════════════════════════════════════════════════════════════
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            VFXCore.CerrarLoteSiAbierto();
            try { DibujarLaBruma(); }
            catch (Exception exRegistro)
            { Registro.Fallo("BrumaDeLaMuerte.Dibujo", exRegistro); }
            finally
            {
                VFXCore.CerrarLoteSiAbierto();
                VFXCore.ReabrirLoteVanilla();
            }
            return false;
        }

        private static float Suave01(float x)
        {
            x = MathHelper.Clamp(x, 0f, 1f);
            return x * x * (3f - 2f * x);
        }

        private void DibujarLaBruma()
        {
            float tiempo = Main.GlobalTimeWrappedHourly;
            float reloj = Reloj;
            byte fase = Fase;

            // ── LA ENVOLVENTE: cuán grande y cuán densa es la bruma en cada acto ──
            float d01 = MathHelper.Clamp(Desface.Length() / 112f, 0f, 1f);   // 0 el centro · 1 el borde de la corona
            float escala, alfa;
            switch (fase)
            {
                case FASE_LLENANDO:
                {
                    float nace = Suave01((reloj - 26f * d01) / 24f);
                    escala = 0.35f + 0.65f * nace;
                    alfa = 0.90f * nace;
                    break;
                }
                case FASE_ESTALLANDO:
                {
                    float f = MathHelper.Clamp((reloj - (T_LLENADO - 2f)) / T_ESTALLIDO, 0f, 1f);
                    escala = 1f + 0.34f * Suave01(f);
                    alfa = 0.86f;
                    break;
                }
                case FASE_VIAJANDO:
                {
                    Player presa = LaPresa();
                    float d = presa != null ? Vector2.Distance(Projectile.Center, presa.Center) : 400f;
                    escala = MathHelper.Clamp(d / 170f, 0.20f, 1.32f);
                    alfa = 0.88f;
                    break;
                }
                case FASE_TRAGADA:
                {
                    float f = MathHelper.Clamp(reloj / T_TRAGO, 0f, 1f);
                    escala = 0.22f * (1f - f);
                    alfa = 0.88f * (1f - f);
                    break;
                }
                default:
                {
                    float f = MathHelper.Clamp(reloj / 70f, 0f, 1f);
                    escala = 1.2f * (1f - f * 0.6f);
                    alfa = 0.8f * (1f - f);
                    break;
                }
            }
            if (alfa <= 0.01f || escala <= 0.01f) return;

            // EL CENTRO A LA HORA DE DIBUJAR: la bruma TRAGADA va pegada al centro del
            // jugador también en el dibujo. En el servidor la IA la clava en el centro
            // exacto, pero en multijugador su posición viaja por la red a saltos y el
            // jugador local se mueve entre paquete y paquete: sin esto la bruma iría
            // unos píxeles por detrás del pecho. (En SP es el mismo punto.)
            Vector2 centroDibujo = Projectile.Center;
            if (fase == FASE_TRAGADA)
            {
                Player tragada = LaPresa();
                if (tragada != null) centroDibujo = tragada.Center;
            }

            Vector2 p = centroDibujo - Main.screenPosition;
            float radio = Radio * escala;
            if (radio < 0.5f) return;
            int h2 = (int)(VFXCore.Hash01(Semilla, 11, 13) * 3f);
            Color color = h2 == 0 ? LibreriaDeSombras.HumoNegro : h2 == 1 ? LibreriaDeSombras.HumoVioleta : new Color(40, 24, 62);

            // ── EL ALIENTO VIOLÁCEO (aditivo, coords de mundo — el buffer de VFXCore): ──
            //    un resplandor ELÍPTICO alargado por el rumbo: es lo que hace
            //    legible la bruma negra en la oscuridad del mundo interior.
            VFXCore.Begin();
            try
            {
                Vector2 v = Projectile.velocity;
                float rap = v.Length();
                float ang = rap > 0.5f ? v.ToRotation() : VFXCore.Hash01(Semilla, 17, 19) * MathHelper.TwoPi;
                float largo = radio * (2.4f + MathHelper.Clamp(rap, 0f, 40f) * 0.07f);
                VFXCore.Quad(centroDibujo, LibreriaDeSombras.Violeta * (0.13f * alfa), new Vector2(largo, radio * 1.6f), ang);
                if (fase == FASE_TRAGADA && reloj < 5f)
                {
                    float f = reloj / 5f;
                    VFXCore.Quad(centroDibujo, new Color(186, 118, 246) * (0.55f * (1f - f)), new Vector2(76f * (1f + f), 76f * (1f + f)));
                }
            }
            finally { VFXCore.FlushAdditive(); }

            // ── LA MASA (AlphaBlend): el humo que OCULTA — con el rumbo del viaje ──
            EfectoDeBruma.BeginMass();
            try
            {
                EfectoDeBruma.Bocanilla(p, radio, color, Semilla, tiempo, alfa * 0.80f, 0.55f, Projectile.velocity);
            }
            catch (Exception exRegistro)
            { Registro.Fallo("BrumaDeLaMuerte.Masa", exRegistro); }
            finally
            {
                try { Main.spriteBatch.End(); }
                catch (Exception exRegistro) { Registro.Fallo("BrumaDeLaMuerte.Masa.End", exRegistro); }
            }
        }

        // ════════════════════════════════════════════════════════════
        //  LA RED — el estado viaja entero (la fase y el retraso van en ai)
        // ════════════════════════════════════════════════════════════
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(DueñoJefe);
            writer.Write(Presa);
            writer.Write(Semilla);
            writer.Write(Desface.X);
            writer.Write(Desface.Y);
            writer.Write(Radio);
        }
        public override void ReceiveExtraAI(BinaryReader reader)
        {
            DueñoJefe = reader.ReadInt32();
            Presa = reader.ReadInt32();
            Semilla = reader.ReadInt32();
            Desface = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            Radio = reader.ReadSingle();
        }
    }
}
