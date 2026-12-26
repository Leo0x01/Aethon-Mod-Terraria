using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.NPCs;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Jefes
{
    // ======================================================================
    //  v6.195 (T12) — LA FAMILIA DEL DIVINO.
    //
    //  LA LETRA: «una copia exacta de la IA de combate del jefe de
    //  referencia». La IA del jefe vive en AethonSelladoMotorDivino.cs; este
    //  proyectil es SU arsenal: las familias que el dios sellado lanza,
    //  con la misma geometría, cadencia, vida y rapidez que su fuente (las
    //  líneas están en la tabla de correspondencias del informe). Los
    //  CUERPOS son de la casa: el oro y el violeta del sello
    //  (SelladoArsenalComun) dibujados con SoftGlow.
    //
    //  CONTRATO DE RED (el de la casa): solo el dueño Main.myPlayer engendra
    //  hijos (SelladoArsenalComun.LanzarHijo) — jamás un doble parto.
    //
    //  ai[0] = LA FAMILIA. El resto de ai depende de cada familia (abajo).
    // ======================================================================
    public class ProyectilDivinoProyectil : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        // v6.197 — EL CUARTO DATO (la cura del client.log): Projectile.ai y
        // Projectile.localAI son float[3] (maxAI = 3, verificado al IL — el
        // mismo hallazgo que BocadoDelSuelo v6.52.2). El cuarto valor que el
        // motor necesita (el rumbo del estallido, el lado del ojo, la clase
        // del rayo) vive AQUÍ: un array estático por whoAmI, sincronizado
        // por red con Send/ReceiveExtraAI. Escribir ai[3] lanzaba
        // IndexOutOfRange en cada tick — los 70 fallos del log.
        private static readonly float[] _dato = new float[Main.maxProjectiles];
        public static void FijarDato(int whoAmI, float valor)
        {
            if (whoAmI >= 0 && whoAmI < Main.maxProjectiles) _dato[whoAmI] = valor;
        }
        public float Dato => _dato[Projectile.whoAmI];
        public override void SendExtraAI(System.IO.BinaryWriter writer)
            => writer.Write(_dato[Projectile.whoAmI]);
        public override void ReceiveExtraAI(System.IO.BinaryReader reader)
            => _dato[Projectile.whoAmI] = reader.ReadSingle();

        // ── LAS FAMILIAS ──────────────────────────────────────────────────
        public const float Lanza = 0f;          // ai[1] = daño de las gotas (0 = sin gotas) · ai[2] = vida (0 = 180)
        public const float Rayo = 1f;           // ai[1] = vida (180 / 90) · ai[2] = giro por t · ai[3] = 0 recto · 1 abanico (frena) · 2 rayo del ojo
        public const float RayoGigante = 2f;    // el rayo de la chispa final: sigue al jefe · vida 780 · escala hasta 10
        public const float Marca = 3f;          // 46×46 · rapidez 2 · 90 t
        public const float Ojo = 4f;            // ai[1]: 0 recto · 1 cazador · 2 recto sin arena · 3 cuchilla
        public const float Esfera = 5f;         // ai[1] = rapidez · ai[2] = modificador de giro con signo
        public const float Espada = 6f;         // ai[1] = distancia al jefe en el arco
        public const float Arma = 7f;           // ai[1] = vida (240 / 180) · la lanza que gira alrededor del jefe
        public const float Estocada = 8f;       // ai[1] = 0 normal · −2 última embestida (gota cada t a 16) · la lanza pegada al jefe
        public const float Bomba = 9f;          // ai[1] = escala de la caja (1 = 400×400)
        public const float Pilar = 10f;         // ai[1] = 0 del jefe · 1 clon (ai[2] = 1 → (−1, 1) · −1 → (1, −1) · 0 → (1, 1))
        public const float Boomerang = 11f;     // ai[1] = aceleración de giro · ai[2] = vida
        public const float Nuke = 12f;          // ai[1] = gravedad (0,2)
        public const float Guardian = 13f;      // 70×70 · recto · 240 t
        public const float Reticula = 14f;      // 110×110 · telegrafo sin daño · 120 t
        public const float Bola = 15f;          // ai[1] = vida (90 / 180) · ai[2] = margen de la arena
        public const float OjoCthulhu = 16f;    // 80×80 · rodea 120 t y embiste soltando cuchillas
        public const float OjoOnda = 17f;       // ai[1] = amplitud · ai[2] = periodo · ondula con el rayo final
        public const float EsferaChica = 18f;   // 46×46 · penetrate 1 · ai[2] = vida (15)
        public const float OjoVerdadero = 19f;  // ai[1] = 0 grande · 1 pequeño · 2 con esferas · ai[2] = fase · ai[3] = lado
        public const float Gusano = 20f;        // 42×42 · persigue tras 60 t · ai[2] = multiplicador de rapidez
        public const float Pez = 21f;           // 90×90 · flota junto a la presa y embiste a 24 · ai[1]/ai[2] = distancia al objetivo
        public const float Marca2 = 22f;        // ai[1] = demora en frenar · ai[2] = demora en embestir
        public const float Mano = 23f;          // 50×50 · flota junto a la presa y embiste a 20 · ai[1]/ai[2] = distancia al objetivo
        public const float OjoEsfera = 24f;     // 46×46 · las esferas del ojo con esferas · ai[1] = su ojo (whoAmI + 1) · ai[2] = índice
        public const float Estallido = 25f;     // el estallido lunar en cadena · ai[1] = generaciones · ai[2] = 0 cadena · 1 quieto · 2 sin hijos · ai[3] = rumbo
        public const float Ritual = 26f;        // el aura de la Nuke: 320×320, anillo dañino alrededor del jefe
        public const float Hoja = 27f;          // la hoja de cristal: orbita a 100 px de su marca · ai[1] = ángulo · ai[2] = su marca (whoAmI + 1)
        public const float EspadaOla = 28f;     // la lanza de la Emperatriz: flota 30 t y sale a 40 · ai[1] = rumbo
        public const float Punta = 29f;        // el puntero de la lanza (la lanza apuntada): 16×16, daño real, apunta a la presa
        public const float Aviso = 30f;        // el aviso brillante (el aviso brillante): 18×18, sin daño, crece y se apaga

        private static int _tipoJefe;
        private static NPC _jefeVivo;
        private static uint _jefeTick = uint.MaxValue;

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.aiStyle = -1;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 180;
            Projectile.alpha = 0;
            Projectile.netImportant = true;
        }

        // La familia llega en ai[0] ya poblada: aquí se acaba de dar forma.
        public override void OnSpawn(IEntitySource source)
        {
            Vector2 centro = Projectile.Center;
            float vida;
            switch ((int)Projectile.ai[0])
            {
                case (int)Lanza:
                    Projectile.extraUpdates = 1;
                    Projectile.timeLeft = Projectile.ai[2] > 0f ? (int)Projectile.ai[2] : 180;
                    break;
                case (int)Rayo:
                    Projectile.width = 20;
                    Projectile.height = 20;
                    Projectile.timeLeft = Projectile.ai[1] > 0f ? (int)Projectile.ai[1] : 180;
                    break;
                case (int)RayoGigante:
                    Projectile.width = 20;
                    Projectile.height = 20;
                    Projectile.timeLeft = 2;
                    break;
                case (int)Marca:
                    Projectile.width = 46;
                    Projectile.height = 46;
                    Projectile.timeLeft = 90;
                    break;
                case (int)Ojo:
                    Projectile.width = 12;
                    Projectile.height = 12;
                    Projectile.penetrate = 1;
                    Projectile.timeLeft = 300;
                    if (Projectile.ai[1] == 1f) Projectile.timeLeft = 900;
                    break;
                case (int)Esfera:
                    Projectile.width = 40;
                    Projectile.height = 40;
                    Projectile.timeLeft = 480;
                    Projectile.alpha = 200;
                    break;
                case (int)Espada:
                    Projectile.width = 64;
                    Projectile.height = 64;
                    Projectile.timeLeft = 110;
                    Projectile.alpha = 255;
                    break;
                case (int)Arma:
                    Projectile.width = 152;
                    Projectile.height = 152;
                    Projectile.timeLeft = Projectile.ai[1] > 0f ? (int)Projectile.ai[1] : 240;
                    break;
                case (int)Estocada:
                    Projectile.width = 16;
                    Projectile.height = 16;
                    Projectile.timeLeft = 90;
                    break;
                case (int)Bomba:
                    vida = Projectile.ai[1] > 0f ? Projectile.ai[1] : 1f;
                    Projectile.width = (int)(400 * vida);
                    Projectile.height = (int)(400 * vida);
                    // el diosBomb real: la tira de fotogramas (frame cada 3 t)
                    // manda — el paso la mata al acabar (~15 t), el 60 aquí
                    // es solo el techo de red.
                    Projectile.timeLeft = 60;
                    break;
                case (int)Pilar:
                    Projectile.width = 120;
                    Projectile.height = 120;
                    Projectile.timeLeft = 600;
                    Projectile.alpha = 255;
                    break;
                case (int)Boomerang:
                    Projectile.width = 50;
                    Projectile.height = 50;
                    Projectile.scale = 1.5f;
                    Projectile.timeLeft = Projectile.ai[2] > 0f ? (int)Projectile.ai[2] + 2 : 300;
                    break;
                case (int)Nuke:
                    Projectile.width = 20;
                    Projectile.height = 20;
                    Projectile.timeLeft = 120;
                    break;
                case (int)Guardian:
                    Projectile.width = 70;
                    Projectile.height = 70;
                    Projectile.timeLeft = 240;
                    break;
                case (int)Reticula:
                    Projectile.width = 110;
                    Projectile.height = 110;
                    Projectile.timeLeft = 120;
                    Projectile.alpha = 255;
                    Projectile.hostile = false;
                    Projectile.damage = 0;
                    break;
                case (int)Bola:
                    Projectile.width = 14;
                    Projectile.height = 14;
                    Projectile.scale = 1.5f;
                    Projectile.alpha = 50;
                    Projectile.timeLeft = Projectile.ai[1] > 0f ? (int)Projectile.ai[1] : 90;
                    break;
                case (int)OjoCthulhu:
                    Projectile.width = 80;
                    Projectile.height = 80;
                    Projectile.timeLeft = 186;       // 216 − 30 del Modo Real
                    Projectile.alpha = 255;
                    break;
                case (int)OjoOnda:
                    Projectile.width = 12;
                    Projectile.height = 12;
                    Projectile.penetrate = 1;
                    Projectile.timeLeft = 180;
                    break;
                case (int)EsferaChica:
                    Projectile.width = 46;
                    Projectile.height = 46;
                    Projectile.penetrate = 1;
                    Projectile.alpha = 200;
                    Projectile.timeLeft = Projectile.ai[2] > 0f ? (int)Projectile.ai[2] : 120;
                    break;
                case (int)OjoVerdadero:
                    Projectile.width = 32;
                    Projectile.height = 42;
                    Projectile.timeLeft = 3600;
                    break;
                case (int)Gusano:
                    Projectile.width = 42;
                    Projectile.height = 42;
                    Projectile.alpha = 255;
                    break;
                case (int)Pez:
                    Projectile.width = 90;
                    Projectile.height = 90;
                    Projectile.alpha = 100;
                    Projectile.timeLeft = 240;
                    break;
                case (int)Marca2:
                    Projectile.width = 32;
                    Projectile.height = 32;
                    Projectile.timeLeft = 900;
                    break;
                case (int)Mano:
                    Projectile.width = 50;
                    Projectile.height = 50;
                    Projectile.alpha = 100;
                    Projectile.timeLeft = 240;
                    break;
                case (int)OjoEsfera:
                    Projectile.width = 46;
                    Projectile.height = 46;
                    Projectile.alpha = 255;
                    Projectile.timeLeft = 360;
                    break;
                case (int)Estallido:
                    Projectile.width = 70;
                    Projectile.height = 70;
                    Projectile.timeLeft = 3600;
                    break;
                case (int)Ritual:
                    Projectile.width = 320;
                    Projectile.height = 320;
                    Projectile.timeLeft = 600;
                    Projectile.alpha = 255;
                    break;
                case (int)Hoja:
                    Projectile.width = 20;
                    Projectile.height = 20;
                    Projectile.timeLeft = 900;
                    break;
                case (int)EspadaOla:
                    Projectile.width = 18;
                    Projectile.height = 18;
                    Projectile.extraUpdates = 1;
                    Projectile.timeLeft = 360;
                    break;
                case (int)Punta:
                    // la lanza apuntada: 16×16 hostil; la vida la ajusta su paso
                    // (60 + el extra por modo: −1 → +120 · 1 → −30 · 3 → +30 · 4 → +20).
                    Projectile.width = 16;
                    Projectile.height = 16;
                    Projectile.penetrate = -1;
                    Projectile.timeLeft = 60;
                    break;
                case (int)Aviso:
                    // el aviso brillante: 18×18 SIN daño, escala 0,5 creciendo.
                    Projectile.width = 18;
                    Projectile.height = 18;
                    Projectile.scale = 0.5f;
                    Projectile.hostile = false;
                    Projectile.damage = 0;
                    break;
            }
            // los cuerpos de adorno (daño 0) no pueden rozar a nadie
            if (Projectile.damage <= 0 && Projectile.ai[0] != Ritual) Projectile.hostile = false;
            Projectile.Center = centro;
        }

        public override void AI()
        {
            try
            {
                Paso();
            }
            catch (System.Exception exRegistro)
            { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SelladoDivino.Proyectil", exRegistro); }
        }

        // EL JEFE VIVO (una búsqueda por tick: la familia entera comparte el resultado)
        private static NPC JefeVivo()
        {
            if (_jefeVivo != null && _jefeVivo.active && _jefeTick == Main.GameUpdateCount) return _jefeVivo;
            if (_tipoJefe == 0) _tipoJefe = ModContent.NPCType<AethonSellado>();
            _jefeVivo = null;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && n.type == _tipoJefe) { _jefeVivo = n; break; }
            }
            _jefeTick = Main.GameUpdateCount;
            return _jefeVivo;
        }

        // EL DESPRECIO DE LA ARENA: lo que se aleja más de 1200 px del centro
        // del ritual muere (la regla de el ojo del dios / el anillo de esferas).
        private void MuereFueraDeArena()
        {
            Vector2 arena = AethonSellado.ArenaDivina;
            if (arena == Vector2.Zero) return;
            if (Projectile.Distance(arena) > 1200f) Projectile.timeLeft = 0;
        }

        // Un valor de ai que el padre fija DESPUÉS del nacimiento (viaja al
        // cliente con el netUpdate del mismo t).
        private static void Fijar(int idx, int hueco, float valor)
        {
            if (idx < 0 || idx >= Main.maxProjectiles) return;
            Projectile p = Main.projectile[idx];
            if (p == null || !p.active) return;
            p.ai[hueco] = valor;
            p.netUpdate = true;
        }

        // El parto de CUATRO valores de ai (el estallido necesita familia,
        // generaciones, clase y rumbo): mismo contrato que LanzarHijo.
        private static void NacerEstallido(Projectile padre, Vector2 posicion, float generaciones, float clase, float rumbo)
        {
            if (padre == null || padre.owner != Main.myPlayer || Main.netMode == NetmodeID.MultiplayerClient) return;
            int idx = Projectile.NewProjectile(padre.GetSource_FromAI(), posicion, Vector2.Zero, padre.type,
                padre.damage, 4f, Main.myPlayer, ai0: Estallido, ai1: generaciones, ai2: clase);
            if (idx >= 0 && idx < Main.maxProjectiles && Main.projectile[idx].active)
            {
                FijarDato(Main.projectile[idx].whoAmI, rumbo);   // v6.197: el cuarto dato ya no es ai[3]
                Main.projectile[idx].netUpdate = true;
            }
        }

        private void Paso()
        {
            int tipo = Projectile.type;
            float k = Projectile.ai[0];
            NPC jefe;
            Player presa;
            switch ((int)k)
            {
                case (int)Lanza:
                    // EL GOTE (la lanza arrojada en Modo Real): cada 3
                    // actualizaciones DOS esferas perpendiculares a 8 px/t
                    // con vida 15 y EL DAÑO DE LA LANZA (siempre: el original
                    // gotea con Maso activo, sin mirar ai[1]).
                    if (--Projectile.localAI[0] < 0f)
                    {
                        Projectile.localAI[0] = 3f;
                        Vector2 n = Projectile.velocity.SafeNormalize(Vector2.UnitX);
                        for (int i = -1; i <= 1; i += 2)
                            SelladoArsenalComun.LanzarHijo(Projectile, Projectile.Center,
                                8f * n.RotatedBy(MathHelper.PiOver2 * i), tipo, Projectile.damage, EsferaChica, 0f, 15f);
                    }
                    Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4 * 3f;
                    break;

                case (int)Punta:
                    // EL PUNTERO (la lanza apuntada): pegado al jefe, apuntando
                    // a la presa — predictivo (velocidad × 30) si ai[1] > 1.
                    {
                        NPC jefeP = JefeVivo();
                        if (jefeP == null) { Projectile.Kill(); return; }
                        Projectile.Center = jefeP.Center;
                        Player presaP = SelladoArsenalComun.Presa(jefeP);
                        if (presaP == null) { Projectile.Kill(); return; }
                        if (Projectile.localAI[0] == 0f)
                        {
                            Projectile.localAI[0] = 1f;
                            if (Projectile.ai[1] == -1f) { Projectile.timeLeft += 120; Projectile.localAI[1] = -120f; }
                            else if (Projectile.ai[1] == 1f) { Projectile.timeLeft -= 30; Projectile.localAI[1] = 30f; }
                            else if (Projectile.ai[1] == 3f) { Projectile.timeLeft += 30; Projectile.localAI[1] = -30f; }
                            else if (Projectile.ai[1] == 4f) { Projectile.timeLeft += 20; Projectile.localAI[1] = -20f; }
                            Projectile.rotation = (presaP.Center - jefeP.Center).SafeNormalize(Vector2.UnitX).ToRotation();
                        }
                        if (Projectile.ai[1] > 1f)
                            Projectile.rotation = (presaP.Center + presaP.velocity * 30f - jefeP.Center).SafeNormalize(Vector2.UnitX).ToRotation();
                        else if (!(Projectile.ai[1] == 4f && Projectile.timeLeft < System.Math.Abs(Projectile.localAI[1]) + 5f))
                            Projectile.rotation = Projectile.rotation.AngleLerp(
                                (presaP.Center - jefeP.Center).SafeNormalize(Vector2.UnitX).ToRotation(), 0.2f);
                    }
                    break;

                case (int)Aviso:
                    // EL AVISO BRILLANTE (el aviso brillante): gira con su
                    // ángulo, vive a 96·escala px del jefe por su rumbo y
                    // crece 0,2 por t hasta 4 (2 si ai[2] = 1); al llegar
                    // se apaga (alfa +10) y muere.
                    {
                        Projectile.rotation = Projectile.ai[1];
                        NPC jefeA = JefeVivo();
                        if (jefeA != null)
                            Projectile.Center = jefeA.Center + Vector2.UnitX.RotatedBy(Projectile.ai[1]) * 96f * Projectile.scale;
                        float escalaMax = Projectile.ai[2] == 0f ? 4f : 2f;
                        if (Projectile.scale < escalaMax)
                            Projectile.scale += 0.2f;
                        else
                        {
                            Projectile.scale = escalaMax;
                            Projectile.alpha += 10;
                            if (Projectile.alpha > 255) { Projectile.Kill(); return; }
                        }
                    }
                    break;

                case (int)Rayo:
                    PasoDelRayo(false);
                    break;

                case (int)RayoGigante:
                    PasoDelRayo(true);
                    break;

                case (int)Ojo:
                    if (Projectile.ai[1] == 1f) Cazar();
                    else if (Projectile.ai[1] == 3f) GirarCuchilla();
                    else if (Projectile.ai[1] != 2f) MuereFueraDeArena();
                    break;

                case (int)Esfera:
                    // EL GIRO QUE SE APAGA: el ángulo por t es rapidez ÷ (2π ·
                    // modificador · n) con n creciendo — la esfera se enrosca al
                    // nacer y luego va recta.
                    if (Dato == 0f) FijarDato(Projectile.whoAmI, Projectile.velocity.Length());   // v6.197: localAI[3] no existe
                    Projectile.localAI[0] += 1f;
                    if (MathF.Abs(Projectile.ai[2]) > 0.0001f)
                    {
                        float giro = Projectile.ai[1] / (MathHelper.TwoPi * Projectile.ai[2] * Projectile.localAI[0]);
                        Projectile.velocity = Dato * Projectile.velocity.SafeNormalize(Vector2.UnitY).RotatedBy(giro);
                    }
                    if (Projectile.alpha > 0) Projectile.alpha = Math.Max(0, Projectile.alpha - 20);
                    Projectile.scale = 1f - Projectile.alpha / 255f;
                    MuereFueraDeArena();
                    break;

                case (int)Espada:
                    jefe = JefeVivo();
                    if (jefe == null || !AethonSellado.EspadasValidas) { Projectile.Kill(); return; }
                    if (Projectile.localAI[0] == 0f)
                    {
                        Projectile.localAI[0] = 1f;
                        Projectile.localAI[1] = Projectile.DirectionFrom(jefe.Center).ToRotation();
                    }
                    Projectile.Center = jefe.Center + new Vector2(Projectile.ai[1], 0f)
                        .RotatedBy(AethonSellado.GiroDeEspadas + Projectile.localAI[1]);
                    if (Projectile.alpha > 0) Projectile.alpha = Math.Max(0, Projectile.alpha - 10);
                    Projectile.scale = Projectile.Opacity;
                    break;

                case (int)Arma:
                    if (Projectile.localAI[1] == 0f) Projectile.localAI[1] = Main.rand.NextBool() ? -1f : 1f;
                    Projectile.rotation += MathHelper.Pi / 6.85f * Projectile.localAI[1];
                    jefe = JefeVivo();
                    if (jefe == null) { Projectile.Kill(); return; }
                    Projectile.Center = jefe.Center;
                    // la lluvia de ojos: cada 9 t si la presa está a más de 360 px
                    if (AethonSellado.ArmaGirando && ++Projectile.localAI[0] > 8f)
                    {
                        Projectile.localAI[0] = 0f;
                        presa = SelladoArsenalComun.Presa(jefe);
                        if (presa != null && Projectile.Distance(presa.Center) > 360f)
                        {
                            Vector2 rapidez = Vector2.UnitY.RotatedByRandom(MathHelper.PiOver2) * Main.rand.NextFloat(6f, 9f);
                            if (jefe.Center.Y < presa.Center.Y) rapidez *= -1f;
                            float vida = Projectile.timeLeft + Main.rand.Next(Projectile.timeLeft / 2);
                            SelladoArsenalComun.LanzarHijo(Projectile,
                                Projectile.position + Main.rand.NextVector2Square(0f, Projectile.width),
                                rapidez, tipo, Projectile.damage, Ojo, 1f, vida);
                        }
                    }
                    break;

                case (int)Estocada:
                    // LA LANZA DE LA EMBESTIDA (la lanza de la embestida): vive mientras
                    // el jefe embiste (estados 6 / 15 / 23) y, en Modo Real,
                    // suelta DOS esferas cada 2 t a 8 px/t (cada t a 16 en la
                    // última embestida predictiva).
                    jefe = JefeVivo();
                    {
                        int estado = AethonSellado.EstadoDivino;
                        if (jefe == null || !(estado == 6 || estado == 15 || estado == 23))
                        {
                            Projectile.Kill();
                            return;
                        }
                        Projectile.velocity = jefe.velocity.SafeNormalize(Vector2.Zero);
                        Projectile.position -= Projectile.velocity;
                        Projectile.rotation = jefe.velocity.ToRotation() + MathHelper.ToRadians(135f);
                        Projectile.Center = jefe.Center + jefe.velocity;
                        bool ultima = Projectile.ai[1] == -2f;
                        if (--Projectile.localAI[0] < 0f)
                        {
                            Projectile.localAI[0] = ultima ? 1f : 2f;
                            Vector2 rumbo = jefe.velocity.SafeNormalize(Vector2.UnitX);
                            float paso = ultima ? 16f : 8f;
                            for (int i = -1; i <= 1; i += 2)
                                SelladoArsenalComun.LanzarHijo(Projectile, Projectile.Center,
                                    paso * rumbo.RotatedBy(MathHelper.PiOver2 * i), tipo, Projectile.damage, EsferaChica, 0f, 15f);
                        }
                    }
                    break;

                case (int)Pilar:
                    if (Projectile.localAI[0] == 0f) Projectile.localAI[0] = 1f;
                    if (Projectile.alpha > 0)
                    {
                        Projectile.velocity.Y += 5f / 120f;
                        Projectile.rotation += Projectile.velocity.Length() / 20f * 2f;
                        Projectile.localAI[1] += Projectile.velocity.Y;
                        Projectile.alpha -= 2;
                        if (Projectile.alpha <= 0)
                        {
                            Projectile.alpha = 0;
                            jefe = JefeVivo();
                            presa = jefe != null ? SelladoArsenalComun.Presa(jefe) : SelladoArsenalComun.JugadorCercano(Projectile.Center);
                            if (presa != null)
                            {
                                Projectile.velocity = presa.Center - Projectile.Center;
                                float distancia = Projectile.velocity.Length();
                                Projectile.velocity.Normalize();
                                const float rapidez = 32f;
                                Projectile.velocity *= rapidez;
                                Projectile.timeLeft = (int)(distancia / rapidez);
                                Projectile.netUpdate = true;
                            }
                            else Projectile.Kill();
                        }
                        else
                        {
                            // el pilar del jefe nace bajo el jefe; el del clon, bajo
                            // el clon (el sitio espejo de la presa)
                            Vector2 ancla;
                            if (Projectile.ai[1] == 1f)
                            {
                                jefe = JefeVivo();
                                presa = jefe != null ? SelladoArsenalComun.Presa(jefe) : null;
                                if (jefe == null || presa == null) { Projectile.Kill(); return; }
                                float sx = Projectile.ai[2] >= 0.5f ? -1f : 1f;
                                float sy = Projectile.ai[2] <= -0.5f ? -1f : 1f;
                                ancla = presa.Center + (presa.Center - jefe.Center) * new Vector2(sx, sy);
                            }
                            else
                            {
                                jefe = JefeVivo();
                                if (jefe == null) { Projectile.Kill(); return; }
                                ancla = jefe.Center;
                            }
                            Projectile.Center = ancla;
                            Projectile.position.Y += Projectile.localAI[1];
                            presa = SelladoArsenalComun.JugadorCercano(Projectile.Center, 4000f);
                            if (Projectile.alpha < 100 && presa != null)
                                Projectile.rotation = Projectile.rotation.AngleLerp(
                                    (presa.Center - Projectile.Center).ToRotation(), (255f - Projectile.alpha) / 255f * 0.08f);
                        }
                    }
                    else Projectile.rotation = Projectile.velocity.ToRotation();
                    break;

                case (int)Boomerang:
                    // EL BOOMERANG DE LOS GEMELOS: aceleración perpendicular
                    // constante → círculo; se apaga al cumplir su vida.
                    if (++Projectile.localAI[0] > Projectile.ai[2]) { Projectile.Kill(); return; }
                    if (Projectile.localAI[1] == 0f) Projectile.localAI[1] = Projectile.velocity.Length();
                    Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * Projectile.localAI[1]
                        + Projectile.velocity.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2) * Projectile.ai[1];
                    Projectile.rotation += 0.5f * Math.Sign(Projectile.ai[1]);
                    break;

                case (int)Nuke:
                    // la bomba con gravedad — y en la semilla secreta se acelera DOS veces cada
                    // séptimo t (el hyper del Divino)
                    if (++Projectile.localAI[2] > AethonSellado.HyperMax + 1)
                    {
                        Projectile.localAI[2] = 0;
                        Projectile.velocity.Y += Projectile.ai[1];
                    }
                    Projectile.velocity.Y += Projectile.ai[1];
                    Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
                    break;

                case (int)Bomba:
                    // LA BOMBA REAL (el diosBomb/el diosBombSmall): la tira de
                    // fotogramas manda — un frame cada 3 t y MUERE al acabar
                    // la tira (~15 t con 5 frames), no a los 60 t. La
                    // colisión la lleva el círculo (abajo, Colliding).
                    if (Projectile.localAI[1] == 0f)
                    {
                        Projectile.localAI[1] = 1f;
                        Projectile.rotation = Main.rand.NextFloat(MathHelper.TwoPi);
                        Terraria.Audio.SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
                    }
                    if (++Projectile.frameCounter >= 3)
                    {
                        Projectile.frameCounter = 0;
                        if (++Projectile.frame >= (Main.projFrames[645] > 0 ? Main.projFrames[645] : 5))
                        {
                            Projectile.frame--;
                            Projectile.Kill();
                            return;
                        }
                    }
                    break;

                case (int)Guardian:
                    Projectile.rotation += (Projectile.velocity.X < 0f ? -1f : 1f) * 0.3f;
                    break;

                case (int)Reticula:
                    if (Projectile.localAI[0] == 0f)
                        Projectile.localAI[0] = Main.rand.NextBool() ? -1f : 1f;
                    {
                        int mod = Math.Min(60, 90 - Projectile.timeLeft);
                        Projectile.scale = 1.5f - 0.5f / 60f * mod;
                        Projectile.velocity = Vector2.Zero;
                        Projectile.rotation += MathHelper.ToRadians(6f) * Projectile.localAI[0];
                    }
                    if (Projectile.timeLeft < 15) Projectile.alpha += 17;
                    else Projectile.alpha = Math.Max(0, Projectile.alpha - 4);
                    break;

                case (int)Bola:
                    Projectile.rotation = Projectile.velocity.ToRotation() - MathHelper.PiOver2;
                    Vector2 centroArena = AethonSellado.ArenaDivina;
                    if (++Projectile.localAI[1] > 10f && centroArena != Vector2.Zero)
                    {
                        float despY = Projectile.Center.Y - centroArena.Y;
                        if (Math.Sign(despY) == Math.Sign(Projectile.velocity.Y) &&
                            Projectile.Distance(centroArena) > 1200f + Projectile.ai[2])
                            Projectile.timeLeft = 0;
                    }
                    break;

                case (int)OjoCthulhu:
                    PasoOjoCthulhu();
                    break;

                case (int)OjoOnda:
                    // LAS ONDAS DEL RAYO FINAL: el rumbo es el del jefe ± π/4 en
                    // seno, y la posición gira en torno al jefe con el rayo.
                    jefe = JefeVivo();
                    if (jefe == null) { Projectile.Kill(); return; }
                    {
                        float rumbo = AethonSellado.GiroDeEspadas;
                        float rapidezOnda = Projectile.velocity.Length();
                        float contador = Projectile.localAI[1] * 4f;
                        float rot = rumbo + MathHelper.PiOver4 * MathF.Sin(MathHelper.TwoPi * contador / Projectile.ai[2]) * Projectile.ai[1];
                        Projectile.velocity = rapidezOnda * rot.ToRotationVector2();
                        if (Dato != 0f)
                            Projectile.Center = jefe.Center + (Projectile.Center - jefe.Center).RotatedBy(rumbo - Dato);
                        FijarDato(Projectile.whoAmI, rumbo);
                        Projectile.localAI[1] += 0.25f;
                    }
                    break;

                case (int)EsferaChica:
                    // el desvanecer del original: alfa −20 por t (la esfera chica)
                    if (Projectile.alpha > 0) Projectile.alpha = Math.Max(0, Projectile.alpha - 20);
                    Projectile.scale = (1f - Projectile.alpha / 255f) * 0.75f;
                    break;

                case (int)OjoVerdadero:
                    PasoDelOjoVerdadero();
                    break;

                case (int)Gusano:
                    // LA CABEZA DEL DEVORADOR: recta 60 t y luego persigue (la
                    // velocidad se funde 1/25 hacia la dirección de la presa).
                    Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
                    if (++Projectile.localAI[1] > 60f)
                    {
                        Player objetivo = SelladoArsenalComun.JugadorCercano(Projectile.Center, 4000f);
                        if (objetivo != null)
                        {
                            float rapidez = 10f * Projectile.ai[2];
                            float fusion = 25f;
                            if (Projectile.Distance(objetivo.Center) > 700f) { rapidez *= 2f; fusion /= 2f; }
                            Projectile.velocity = Vector2.Lerp(Projectile.velocity,
                                (objetivo.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * rapidez, 1f / fusion);
                        }
                    }
                    if (Projectile.alpha > 0) Projectile.alpha = Math.Max(0, Projectile.alpha - 4);
                    break;

                case (int)Pez:
                case (int)Mano:
                    // EL PEZ DRAGÓN / LA MANO DE SOMBRA: flota a un lado de la
                    // presa durante 85 t y embiste hacia ella.
                    bool esPez = k == Pez;
                    if (Projectile.localAI[1] == 0f) Projectile.localAI[1] = 1f;
                    if (++Projectile.localAI[0] > 85f)
                    {
                        Projectile.rotation = Projectile.velocity.ToRotation();
                    }
                    else if (Projectile.localAI[0] == 85f)
                    {
                        presa = SelladoArsenalComun.JugadorCercano(Projectile.Center, 4000f);
                        Projectile.velocity = presa != null ? (esPez ? 24f : 20f) * (presa.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) : Vector2.Zero;
                        Projectile.rotation = Projectile.velocity.ToRotation();
                    }
                    else
                    {
                        presa = SelladoArsenalComun.JugadorCercano(Projectile.Center, 4000f);
                        if (presa != null)
                        {
                            Vector2 destino = presa.Center + new Vector2(Projectile.ai[1], Projectile.ai[2]);
                            Vector2 distancia = (destino - Projectile.Center) / 4f;
                            Projectile.velocity = (Projectile.velocity * 19f + distancia) / 20f;
                            Projectile.position += presa.velocity / 2f;
                        }
                        Projectile.rotation = Projectile.velocity.Length() / 20f + Projectile.rotation.AngleLerp(Projectile.velocity.ToRotation(), 0.04f);
                    }
                    break;

                case (int)Marca2:
                    if (Projectile.ai[1] > 0f) Projectile.ai[1] -= 1f;
                    if (Projectile.ai[1] == 0f) Projectile.velocity = Vector2.Zero;
                    if (Projectile.ai[2] > 0f) Projectile.ai[2] -= 1f;
                    if (Projectile.ai[2] == 0f)
                    {
                        presa = SelladoArsenalComun.JugadorCercano(Projectile.Center, 4000f);
                        if (presa != null) Projectile.velocity = 15f * (presa.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
                        Projectile.ai[2] = -1f;
                    }
                    break;

                case (int)OjoEsfera:
                    // LAS ESFERAS DEL OJO CON ESFERAS (el diosTrueEyeSphere): los
                    // primeros 65 t repiten la velocidad de su ojo (si el ojo
                    // perdió a la presa se detienen), luego se quedan quietas;
                    // nacen opacas, se recortan a 200 y pierden 5 por t.
                    if (Projectile.timeLeft > 295f && Projectile.ai[1] > 0f)
                    {
                        int dueno = (int)Projectile.ai[1] - 1;
                        if (dueno >= 0 && dueno < Main.maxProjectiles && Main.projectile[dueno].active
                            && Main.projectile[dueno].type == tipo && Main.projectile[dueno].ai[0] == OjoVerdadero)
                        {
                            if (Main.projectile[dueno].ai[2] == 0f)
                            {
                                Projectile.ai[1] = 0f;
                                Projectile.velocity = Vector2.Zero;
                                Projectile.netUpdate = true;
                            }
                            else Projectile.velocity = Main.projectile[dueno].velocity;
                        }
                    }
                    if (Projectile.alpha > 200) Projectile.alpha = 200;
                    Projectile.alpha -= 5;
                    if (Projectile.alpha < 0) Projectile.alpha = 0;
                    Projectile.scale = 1f - Projectile.alpha / 255f;
                    break;

                case (int)Estallido:
                    // EL ESTALLIDO LUNAR EN CADENA (MoonLordSunBlast): un
                    // fotograma cada 2 t y muere al acabar la tira; solo daña en
                    // los fotogramas 3 y 4; cada 6 t (mientras le queden
                    // generaciones) pare un estallido quieto y otro 100 px más
                    // adelante en su rumbo ± 15°.
                    {
                        int fotogramas = Main.projFrames[645] > 0 ? Main.projFrames[645] : 5;
                        if (Projectile.localAI[0] == 0f)
                        {
                            Vector2 centro = Projectile.Center;
                            Projectile.scale = Main.rand.NextFloat(1.5f, 4f);
                            Projectile.rotation = Main.rand.NextFloat(MathHelper.TwoPi);
                            Projectile.width = (int)(Projectile.width * Projectile.scale);
                            Projectile.height = (int)(Projectile.height * Projectile.scale);
                            Projectile.Center = centro;
                        }
                        if (++Projectile.localAI[1] >= 2f)
                        {
                            Projectile.localAI[1] = 0f;
                            if (++Projectile.localAI[2] >= fotogramas)
                            {
                                Projectile.Kill();
                                return;
                            }
                        }
                        if (++Projectile.localAI[0] == 6f && Projectile.ai[1] > 0f)
                        {
                            Projectile.ai[1] -= 1f;
                            Vector2 rumboBase = Dato.ToRotationVector2();
                            const float azar = MathHelper.Pi / 12f;
                            if (Projectile.ai[2] != 2f)
                                NacerEstallido(Projectile, Projectile.Center + Main.rand.NextVector2Circular(20f, 20f),
                                    Math.Min(5f, Projectile.ai[1]), 1f, Dato);
                            if (Projectile.ai[2] != 1f)
                            {
                                float largo = Projectile.width / Projectile.scale * 10f / 7f;
                                Vector2 desp = largo * rumboBase.RotatedBy(Main.rand.NextFloat(-azar, azar));
                                NacerEstallido(Projectile, Projectile.Center + desp, Projectile.ai[1], Projectile.ai[2], Dato);
                            }
                        }
                        Projectile.hostile = Projectile.damage > 0 && (Projectile.localAI[2] == 3f || Projectile.localAI[2] == 4f);
                    }
                    break;

                case (int)Ritual:
                    // EL AURA DE LA NUKE (el diosFishronRitual): mientras el
                    // jefe prepara la Nuke (estado 34) se ciñe a él y se
                    // aclara 7 por t; luego se apaga 17 por t y muere. Daña
                    // solo del todo visible y con bombas vivas: su anillo de
                    // 320 px no muerde dentro de los 150 px del centro.
                    {
                        jefe = JefeVivo();
                        bool activo = jefe != null && jefe.active && AethonSellado.EstadoDivino == 34;
                        if (activo)
                        {
                            Projectile.alpha -= 7;
                            if (Projectile.alpha < 0) Projectile.alpha = 0;
                            Projectile.timeLeft = 300;
                            Projectile.Center = jefe.Center;
                            Projectile.position.Y -= 100f;
                        }
                        else
                        {
                            Projectile.alpha += 17;
                            if (Projectile.alpha > 255)
                            {
                                Projectile.Kill();
                                return;
                            }
                        }
                        Projectile.hostile = false;
                        if (activo && Projectile.alpha == 0 && Projectile.damage > 0 && HayBombaViva())
                            GolpeAnillo(Projectile.damage);
                    }
                    break;

                case (int)Hoja:
                    // LA HOJA DE CRISTAL (el diosCrystalLeaf): gira a 100 px de
                    // su marca; cuanto más cerca está la marca de embestir, más
                    // rápido gira (hasta 0,15 rad por t). Sin marca, quieta.
                    if (Projectile.ai[2] > 0f)
                    {
                        int marca = (int)Projectile.ai[2] - 1;
                        if (marca < Main.maxProjectiles && Main.projectile[marca].active && Main.projectile[marca].type == tipo
                            && Main.projectile[marca].ai[0] == Marca2)
                        {
                            Projectile.Center = Main.projectile[marca].Center + new Vector2(100f, 0f).RotatedBy(Projectile.ai[1]);
                            Projectile.localAI[1] = MathF.Max(0f, 150f - Main.projectile[marca].ai[1]) / 150f;
                            Projectile.ai[1] += 0.15f * Projectile.localAI[1];
                        }
                    }
                    Projectile.rotation = Projectile.ai[1] + MathHelper.PiOver2;
                    break;

                case (int)EspadaOla:
                    // LA LANZA DE LA EMPERATRIZ (IA 179 de vanilla, con sus dos
                    // actualizaciones por t): 60 actualizaciones (30 t) flota a
                    // la velocidad con que nació, luego sale a 40 px/t por su
                    // rumbo; muere a las 360 actualizaciones (180 t).
                    Projectile.localAI[0] += 1f;
                    if (Projectile.localAI[0] >= 60f)
                        Projectile.velocity = Projectile.ai[1].ToRotationVector2() * 40f;
                    if (Projectile.localAI[0] >= 360f)
                    {
                        Projectile.Kill();
                        return;
                    }
                    Projectile.alpha = (int)MathHelper.Lerp(255f, 0f, Utils.GetLerpValue(0f, 20f, Projectile.localAI[0], clamped: true));
                    Projectile.rotation = Projectile.ai[1];
                    break;
            }
        }

        // ════════════════════════════════════════════════════════════════
        //  LOS RAYOS (BaseDeathray y sus tres hijos del Divino)
        // ════════════════════════════════════════════════════════════════
        private void PasoDelRayo(bool gigante)
        {
            if (Projectile.velocity.HasNaNs() || Projectile.velocity == Vector2.Zero)
                Projectile.velocity = -Vector2.UnitY;
            float t = ++Projectile.localAI[0];
            if (gigante)
            {
                // EL RAYO DE LA CHISPA FINAL (el diosGiantDeathray2): escala
                // mín(10, seno · 35); nace a 175 · escala ÷ 10 px del jefe; solo
                // muerde con escala ≥ 5 (medio haz de 22 · escala).
                NPC jefe = JefeVivo();
                if (jefe == null) { Projectile.Kill(); return; }
                Projectile.timeLeft = 2;
                float esc = MathF.Min(10f, MathF.Sin(t * MathHelper.Pi / 780f) * 35f);
                Projectile.scale = esc;
                Vector2 rumbo = Vector2.UnitX.RotatedBy(AethonSellado.GiroDeEspadas);
                Projectile.velocity = rumbo;
                Projectile.Center = jefe.Center + Main.rand.NextVector2Circular(5f, 5f) + rumbo * (175f * esc / 10f);
                if (esc >= 5f && Projectile.damage > 0)
                    SelladoArsenalComun.GolpeRayo(Projectile, Projectile.Center, rumbo, 3000f, 22f * esc, Projectile.damage);
                if (t >= 780f) Projectile.Kill();
                return;
            }

            int clase = (int)Dato;
            float vida = Projectile.ai[1] > 0f ? Projectile.ai[1] : 180f;
            if (clase == 1)
            {
                // EL RAYO DEL ABANICO (el rayo del abanico): su giro frena (× 0,9716)
                // del t 45 al 150; su brillo sigue el seno de su propia vida.
                if (t == 1f) Projectile.localAI[1] = Math.Min(270f, Projectile.timeLeft + 2f);
                if (t > 45f && t < 150f) Projectile.ai[2] *= 0.9716f;
                Projectile.scale = MathF.Min(1f, MathF.Sin(t * MathHelper.Pi / MathF.Max(1f, Projectile.localAI[1])) * 6f);
                if (t >= 270f) { Projectile.Kill(); return; }
            }
            else if (clase == 2)
            {
                // EL RAYO DEL OJO (el diosTrueEyeDeathray): escala mín(0,4, seno · 10 · 0,4)
                // y gira sin frenar.
                Projectile.scale = MathF.Min(0.4f, MathF.Sin(t * MathHelper.Pi / vida) * 10f * 0.4f);
                if (t >= vida) { Projectile.Kill(); return; }
            }
            else
            {
                // EL RAYO DE LA PAREJA (el diosDeathray2): escala mín(0,7, seno · 2,5 · 0,7).
                Projectile.scale = MathF.Min(0.7f, MathF.Sin(t * MathHelper.Pi / vida) * 2.5f * 0.7f);
                if (t >= vida) { Projectile.Kill(); return; }
            }
            if (Projectile.ai[2] != 0f)
            {
                float rumbo = Projectile.velocity.ToRotation() + Projectile.ai[2];
                Projectile.velocity = rumbo.ToRotationVector2();
            }
            if (Projectile.damage > 0 && Projectile.scale > 0.02f)
                SelladoArsenalComun.GolpeRayo(Projectile, Projectile.Center, Projectile.velocity, 3000f,
                    22f * Projectile.scale, Projectile.damage);
        }

        // ════════════════════════════════════════════════════════════════
        //  LOS TRES OJOS VERDADEROS DE LA ZAMBULLIDA (los tres ojos verdaderos)
        // ════════════════════════════════════════════════════════════════
        private void PasoDelOjoVerdadero()
        {
            Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center, 4000f);
            if (presa == null) return;
            Projectile.localAI[0] += 1f;
            float t = Projectile.localAI[0];
            float lado = Dato;
            int tamano = (int)Projectile.ai[1];
            switch ((int)Projectile.ai[2])
            {
                case 0:
                    // EL RODEO: la velocidad se funde 29:30 hacia 24 px/t por
                    // encima de la presa (cada ojo a su lado) y se aparta si
                    // la toca (± 0,25).
                    {
                        Vector2 nueva = presa.Center - Projectile.Center;
                        if (tamano == 1) nueva += new Vector2(-200f * lado, -200f);
                        else if (tamano == 2) nueva += new Vector2(300f * lado, -300f);
                        else nueva += new Vector2(0f, -300f);
                        if (nueva != Vector2.Zero)
                        {
                            nueva.Normalize();
                            nueva *= 24f;
                            Projectile.velocity.X = (Projectile.velocity.X * 29f + nueva.X) / 30f;
                            Projectile.velocity.Y = (Projectile.velocity.Y * 29f + nueva.Y) / 30f;
                        }
                        if (Projectile.Distance(presa.Center) < 150f)
                        {
                            Projectile.velocity.X += (Projectile.Center.X < presa.Center.X) ? -0.25f : 0.25f;
                            Projectile.velocity.Y += (Projectile.Center.Y < presa.Center.Y) ? -0.25f : 0.25f;
                        }
                        float dura = tamano == 1 ? 60f : (tamano == 2 ? 90f : 120f);
                        if (t > dura)
                        {
                            Projectile.localAI[0] = 0f;
                            Projectile.ai[2] = 1f;
                            Projectile.netUpdate = true;
                        }
                    }
                    break;
                case 1:
                    // LA FRENADA: × 0,95 (× 0,9 el pequeño) hasta casi parar; el
                    // ojo con esferas suelta SU anillo de seis al primer t.
                    if (tamano == 2 && t == 1f)
                    {
                        const int max = 6;
                        for (int i = 0; i < max; i++)
                            SelladoArsenalComun.LanzarHijo(Projectile,
                                Projectile.Center - Vector2.UnitY * 6f + new Vector2(100f, 0f).RotatedBy(MathHelper.TwoPi / max * i),
                                Vector2.Zero, Projectile.type, Projectile.damage, OjoEsfera, Projectile.whoAmI + 1, i);
                    }
                    Projectile.velocity *= tamano == 1 ? 0.9f : 0.95f;
                    if (tamano == 2)
                    {
                        if (t > 60f)
                        {
                            Projectile.velocity = Vector2.Zero;
                            Projectile.localAI[0] = 0f;
                            Projectile.ai[2] = 2f;
                            Projectile.netUpdate = true;
                        }
                    }
                    else if (Projectile.velocity.Length() < 1f)
                    {
                        Projectile.velocity = Vector2.Zero;
                        Projectile.localAI[0] = 0f;
                        Projectile.ai[2] = 2f;
                        Projectile.netUpdate = true;
                    }
                    break;
                case 2:
                    if (tamano == 0)
                    {
                        // EL GRANDE: su rayo nace mirando 60 t atrás del barrido
                        // (π − giro · 60) y barre 120° en 90 t.
                        if (t == 1f)
                        {
                            float giro = MathHelper.TwoPi / 3f / 90f;       // positivo = horario
                            if (Projectile.Center.X < presa.Center.X) giro *= -1f;
                            Projectile.localAI[0] -= giro * 60f;
                            int idx = SelladoArsenalComun.LanzarHijo(Projectile,
                                Projectile.Center - Vector2.UnitY * 6f,
                                -Vector2.UnitX.RotatedBy(Projectile.localAI[0]), Projectile.type, Projectile.damage, Rayo, 90f, giro);
                            FijarDato(Main.projectile[idx].whoAmI, 2f);   // v6.197: la clase del rayo del ojo
                            Projectile.localAI[1] = giro;
                            Projectile.netUpdate = true;
                        }
                        else if (t > 90f)
                        {
                            Projectile.localAI[0] = 0f;
                            Projectile.ai[2] = 3f;
                            Projectile.netUpdate = true;
                        }
                        else Projectile.localAI[0] += Projectile.localAI[1];
                    }
                    else if (tamano == 1)
                    {
                        // EL PEQUEÑO: dos pernos (t 7 y t 14) a 8 px/t hacia
                        // donde estará la presa dentro de 15 t.
                        if (t == 7f || t == 14f)
                        {
                            Vector2 origen = Projectile.Center - Vector2.UnitY * 6f;
                            Vector2 perno = presa.Center + presa.velocity * 15f - origen;
                            if (perno != Vector2.Zero)
                            {
                                perno.Normalize();
                                SelladoArsenalComun.LanzarHijo(Projectile, origen, 8f * perno, Projectile.type, Projectile.damage, Ojo, 2f, 0f);
                            }
                        }
                        else if (t > 21f)
                        {
                            Projectile.localAI[0] = 0f;
                            Projectile.ai[2] = 3f;
                            Projectile.netUpdate = true;
                        }
                    }
                    else
                    {
                        // EL DE LAS ESFERAS: embiste a 24 px/t durante 10 t.
                        if (t == 1f)
                        {
                            Projectile.velocity = 24f * (presa.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
                            Projectile.netUpdate = true;
                        }
                        else if (t > 10f)
                        {
                            Projectile.localAI[0] = 0f;
                            Projectile.ai[2] = 3f;
                            Projectile.netUpdate = true;
                        }
                    }
                    break;
                default:
                    Projectile.Kill();
                    break;
            }
        }

        // ¿HAY ALGUNA BOMBA VIVA? (el ritual solo daña con la Nuke en el aire)
        private static bool HayBombaViva()
        {
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p != null && p.active && p.type == ModContent.ProjectileType<ProyectilDivinoProyectil>()
                    && p.ai[0] == Bomba && p.damage > 0 && p.ai[1] <= 1f)
                    return true;
            }
            return false;
        }

        // EL ANILLO DEL RITUAL: todo el cuadro de 320 px salvo el centro de 150.
        private void GolpeAnillo(float daño)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            Rectangle caja = new((int)Projectile.position.X, (int)Projectile.position.Y, Projectile.width, Projectile.height);
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player jug = Main.player[i];
                if (jug == null || !jug.active || jug.dead) continue;
                Rectangle cuerpo = new((int)jug.position.X, (int)jug.position.Y, jug.width, jug.height);
                if (!caja.Intersects(cuerpo)) continue;
                if (jug.Distance(Projectile.Center) <= 150f) continue;
                int dir = Math.Sign(jug.Center.X - Projectile.Center.X);
                if (dir == 0) dir = 1;
                jug.Hurt(PlayerDeathReason.ByProjectile(i, Projectile.whoAmI), (int)MathF.Max(1f, daño), dir);
            }
        }

        // EL OJO CAZADOR (el ojo del diosHoming): huye de la presa mientras su
        // contador vive, luego acelera hacia ella hasta 15 px/t.
        private void Cazar()
        {
            const float finCaza = -600f;
            const float rapidezTope = 15f;
            Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center, 4000f);
            Projectile.ai[2] -= 1f;
            if (Projectile.ai[2] > 0f && presa != null && Projectile.Distance(presa.Center) < 240f)
            {
                Projectile.velocity = Projectile.velocity.RotatedBy(
                    DiferenciaAngular(Projectile.DirectionFrom(presa.Center).ToRotation(), Projectile.velocity.ToRotation()) * 0.05f);
                if (Projectile.timeLeft > 180) Projectile.timeLeft = 180;
            }
            else if (Projectile.ai[2] < 0f && Projectile.ai[2] > finCaza && presa != null)
            {
                if (Projectile.velocity.Length() < rapidezTope) Projectile.velocity *= 1.02f;
                if (Projectile.Distance(presa.Center) > 360f)
                    Projectile.velocity = Projectile.velocity.RotatedBy(
                        DiferenciaAngular((presa.Center - Projectile.Center).SafeNormalize(Vector2.UnitX).ToRotation(), Projectile.velocity.ToRotation()) * 0.1f);
                else Projectile.ai[2] = finCaza;
            }
            if (Projectile.ai[2] < finCaza && Projectile.velocity.Length() > rapidezTope)
                Projectile.velocity *= 0.96f;
        }

        // LA CUCHILLA (el diosScythe1): gira quieta los primeros 180 t de su
        // vida y el resto acelera un 3 % por t por su rumbo (1,03ⁿ).
        private void GirarCuchilla()
        {
            float mod = MathHelper.Clamp((180f - Projectile.timeLeft + 90f) / 180f, 0f, 1f);
            Projectile.rotation += 0.1f + 0.7f * mod;
            if (Projectile.timeLeft < 180)
            {
                if (Projectile.velocity == Vector2.Zero)
                    Projectile.velocity = (Projectile.localAI[0] - 1f).ToRotationVector2();
                Projectile.velocity *= 1f + Projectile.ai[2];
            }
        }

        // EL OJO DE CTHULHU: 120 t rodeando a la presa, al 121 se coloca a 700
        // px y embiste a 120 px/t soltando dos cuchillas por t.
        private void PasoOjoCthulhu()
        {
            Player presa = SelladoArsenalComun.JugadorCercano(Projectile.Center, 5000f);
            if (presa == null) { Projectile.Kill(); return; }
            if (++Projectile.localAI[2] < 120f)
            {
                Projectile.alpha = Math.Max(0, Projectile.alpha - 8);
                Projectile.position += presa.velocity / 2f;
                float rango = MathHelper.Clamp(Projectile.localAI[2] * 1.5f / 120f, 0.25f, 1f);
                Vector2 destino = presa.Center + Projectile.DirectionFrom(presa.Center).RotatedBy(MathHelper.ToRadians(20f)) * 700f * rango;
                AcelerarHacia(destino, 0.6f);
                Projectile.rotation = (presa.Center - Projectile.Center).SafeNormalize(Vector2.UnitX).ToRotation() - MathHelper.PiOver2;
            }
            else if (Projectile.localAI[2] == 120f)
            {
                Projectile.localAI[0] = presa.Center.X;
                Projectile.localAI[1] = presa.Center.Y;
                Projectile.Center = presa.Center + Projectile.DirectionFrom(presa.Center) * 700f;
                Projectile.velocity = Vector2.Zero;
                Projectile.netUpdate = true;
            }
            else if (Projectile.localAI[2] == 121f)
            {
                Vector2 fijado = new(Projectile.localAI[0], Projectile.localAI[1]);
                SoltarCuchilla(fijado);
                SoltarCuchilla(fijado);
                Projectile.velocity = 120f * (fijado - Projectile.Center).SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.ToRadians(45f / 2f));
                Projectile.netUpdate = true;
            }
            else
            {
                Projectile.rotation = Projectile.velocity.ToRotation() - MathHelper.PiOver2;
                Vector2 fijado = new(Projectile.localAI[0], Projectile.localAI[1]);
                SoltarCuchilla(fijado);
                SoltarCuchilla(fijado, Projectile.velocity / 2f);
            }
        }

        private void SoltarCuchilla(Vector2 objetivo, Vector2 desvio = default)
        {
            const float aceleracion = 0.03f;
            Vector2 posicion = Projectile.Center - desvio;
            float angulo = (objetivo - Projectile.Center).SafeNormalize(Vector2.UnitX).ToRotation();
            int idx = SelladoArsenalComun.LanzarHijo(Projectile, posicion, Vector2.Zero, Projectile.type,
                Projectile.damage, Ojo, 3f, aceleracion);
            if (idx >= 0 && idx < Main.maxProjectiles && Main.projectile[idx].active)
            {
                Main.projectile[idx].timeLeft = Projectile.timeLeft + 180 + 30;
                Main.projectile[idx].localAI[0] = angulo + 1f;    // el rumbo (+1: nunca cero)
            }
        }

        private void AcelerarHacia(Vector2 destino, float aceleracion)
        {
            if (Projectile.Center.X < destino.X)
            {
                Projectile.velocity.X += aceleracion;
                if (Projectile.velocity.X < 0f) Projectile.velocity.X += aceleracion * 2f;
            }
            else
            {
                Projectile.velocity.X -= aceleracion;
                if (Projectile.velocity.X > 0f) Projectile.velocity.X -= aceleracion * 2f;
            }
            if (Projectile.Center.Y < destino.Y)
            {
                Projectile.velocity.Y += aceleracion;
                if (Projectile.velocity.Y < 0f) Projectile.velocity.Y += aceleracion * 2f;
            }
            else
            {
                Projectile.velocity.Y -= aceleracion;
                if (Projectile.velocity.Y > 0f) Projectile.velocity.Y -= aceleracion * 2f;
            }
            if (MathF.Abs(Projectile.velocity.X) > 24f) Projectile.velocity.X = 24f * Math.Sign(Projectile.velocity.X);
            if (MathF.Abs(Projectile.velocity.Y) > 24f) Projectile.velocity.Y = 24f * Math.Sign(Projectile.velocity.Y);
        }

        private static float DiferenciaAngular(float objetivo, float actual)
        {
            float d = objetivo - actual;
            while (d > MathHelper.Pi) d -= MathHelper.TwoPi;
            while (d < -MathHelper.Pi) d += MathHelper.TwoPi;
            return d;
        }

        // ==================================================================
        //  EL DIBUJO
        // ==================================================================
        // LA BOMBA ES UN CÍRCULO (el diosBomb): su caja de 400 px era una
        // esquina que mordía de lejos — el original golpea al JUGADOR dentro
        // del radio, no por el rectángulo.
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (Projectile.ai[0] == Bomba && Projectile.damage > 0)
            {
                float radio = Projectile.width * 0.5f;
                Vector2 masCercano = targetHitbox.Center.ToVector2();
                masCercano.X = Math.Clamp(masCercano.X, projHitbox.Left, projHitbox.Right);
                masCercano.Y = Math.Clamp(masCercano.Y, projHitbox.Top, projHitbox.Bottom);
                return Vector2.DistanceSquared(masCercano, Projectile.Center) <= radio * radio;
            }
            return base.Colliding(projHitbox, targetHitbox);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;
            if (EsLigero())
            {
                // LAS FAMILIAS NUMEROSAS se dibujan EN el lote de vanilla que
                // Main.DrawProj deja abierto: ni Begin ni End (entró abierto,
                // sale abierto) — mil proyectiles, cero cambios de lote.
                DibujarLigero();
                return false;
            }
            VFXCore.CerrarLoteSiAbierto();
            try
            {
                Dibujar();
            }
            catch (System.Exception exRegistro)
            {
                VFXCore.CerrarLoteSiAbierto();
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("DivinoSellado.Proyectil.Dibujo", exRegistro);
            }
            VFXCore.RestaurarLoteVanilla();
            return false;
        }

        // LAS FAMILIAS PESADAS (pocas a la vez) llevan el patrón de la casa:
        // lote aditivo propio con cápsulas y anillos, y el búfer de quads.
        private bool EsLigero()
        {
            switch ((int)Projectile.ai[0])
            {
                case (int)Rayo:
                case (int)RayoGigante:
                case (int)Espada:
                case (int)Arma:
                case (int)Estocada:
                case (int)Bomba:
                case (int)Pilar:
                case (int)Reticula:
                case (int)OjoCthulhu:
                case (int)Ritual:
                    return false;
                default:
                    return true;
            }
        }

        private static Vector2 Pantalla(Vector2 mundo) => mundo - Main.screenPosition;

        // Un resplandor SoftGlow estirado: `largo` × `ancho` px finales, centrado.
        private static void Resplandor(Vector2 centroPantalla, float largo, float ancho, float rot, Color color)
        {
            Texture2D tex = VFXCore.SoftGlow;
            Main.spriteBatch.Draw(tex, centroPantalla, null, color, rot,
                new Vector2(tex.Width, tex.Height) * 0.5f,
                new Vector2(largo, ancho) / new Vector2(tex.Width, tex.Height),
                SpriteEffects.None, 0f);
        }

        // v6.198 — LAS TEXTURAS PROPIAS DEL ARSENAL (la carta: «texturas
        // propias para los proyectiles del jefe — sprites regenerados por
        // código»): cuatro texturas de la casa (blancas con alfa, el juego
        // las tiñe; generadas por tools/gen_texturas_dios_v6198.py):
        //   NucleoDivino — el corazón con corona de agujas (las esferas)
        //   PuntaDivina  — el rombo afilado (la lanza)
        //   OjoDivino    — la almendra con iris y pupila (los ojos)
        //   AnilloDivino — el aro con muescas (las marcas del sello)
        private static Texture2D _texNucleo, _texPunta, _texOjo, _texAnillo;
        private static Texture2D TexPropia(ref Texture2D cache, string nombre)
        {
            if (cache == null || cache.IsDisposed)
                cache = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Effects/Procedural/" + nombre,
                    ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
            return cache;
        }

        // El resplandor con TEXTURA PROPIA: mismo contrato que Resplandor
        // (si la textura faltara, cae al glow — jamás un hueco).
        private static void ResplandorTex(Texture2D tex, Vector2 centroPantalla,
            float largo, float ancho, float rot, Color color)
        {
            if (tex == null) { Resplandor(centroPantalla, largo, ancho, rot, color); return; }
            Main.spriteBatch.Draw(tex, centroPantalla, null, color, rot,
                new Vector2(tex.Width, tex.Height) * 0.5f,
                new Vector2(largo, ancho) / new Vector2(tex.Width, tex.Height),
                SpriteEffects.None, 0f);
        }

        private void DibujarLigero()
        {
            Vector2 pos = Pantalla(Projectile.Center);
            float rumbo = Projectile.velocity.LengthSquared() > 0.01f ? Projectile.velocity.ToRotation() : Projectile.rotation;
            float opacidad = Projectile.Opacity;
            Color oro = SelladoArsenalComun.OroSello * opacidad;
            Color punta = SelladoArsenalComun.PuntaOro * opacidad;
            Color violeta = SelladoArsenalComun.VioletaSello * opacidad;
            Color carmin = SelladoArsenalComun.CarminSello * opacidad;
            switch ((int)Projectile.ai[0])
            {
                case (int)Lanza:
                    // v6.198 — LA PUNTA PROPIA: el rombo afilado (el
                    // resplandor era un glow estirado sin forma).
                    ResplandorTex(TexPropia(ref _texPunta, "PuntaDivina"), pos,
                        52f, 12f, rumbo, oro * 0.95f);
                    ResplandorTex(TexPropia(ref _texPunta, "PuntaDivina"), pos,
                        26f, 7f, rumbo, punta);
                    break;
                case (int)Marca:
                case (int)Marca2:
                    // v6.198 — EL ANILLO PROPIO: el aro con muescas del
                    // sello (gira con la marca).
                    ResplandorTex(TexPropia(ref _texAnillo, "AnilloDivino"), pos,
                        64f, 64f, Projectile.rotation, violeta * 0.85f);
                    Resplandor(pos, 14f, 14f, 0f, punta);
                    break;
                case (int)Ojo:
                    if (Projectile.ai[1] == 3f)
                    {
                        // la cuchilla: dos filos cruzados que giran
                        Resplandor(pos, 64f, 7f, Projectile.rotation, oro * 0.9f);
                        Resplandor(pos, 64f, 7f, Projectile.rotation + MathHelper.PiOver2, violeta * 0.9f);
                        Resplandor(pos, 16f, 16f, 0f, punta);
                    }
                    else
                    {
                        // v6.198 — EL OJO PROPIO: la almendra con iris y
                        // pupila vertical (mira hacia donde viaja).
                        float tam = Projectile.ai[1] == 1f ? 40f : 28f;
                        ResplandorTex(TexPropia(ref _texOjo, "OjoDivino"), pos,
                            tam, tam, rumbo, violeta * 0.95f);
                        Resplandor(pos, tam * 0.2f, tam * 0.2f, 0f, punta);
                    }
                    break;
                case (int)Esfera:
                    {
                        float tam = 48f * Projectile.scale;
                        ResplandorTex(TexPropia(ref _texNucleo, "NucleoDivino"), pos,
                            tam * 1.1f, tam * 1.1f, Projectile.rotation, violeta * 0.95f);   // v6.198: núcleo propio
                        Resplandor(pos, tam * 0.3f, tam * 0.3f, 0f, Color.White * (0.8f * opacidad));
                    }
                    break;
                case (int)EsferaChica:
                    {
                        float tam = 40f * Projectile.scale;
                        // v6.198 — EL NÚCLEO PROPIO: el corazón con su
                        // corona de agujas (la firma del dios).
                        ResplandorTex(TexPropia(ref _texNucleo, "NucleoDivino"), pos,
                            tam * 1.15f, tam * 1.15f, Projectile.rotation, violeta * 0.95f);
                        Resplandor(pos, tam * 0.3f, tam * 0.3f, 0f, punta);
                    }
                    break;
                case (int)OjoEsfera:
                    {
                        float tam = 50f * Projectile.scale;
                        Resplandor(pos, tam, tam, 0f, Color.White * (0.55f * Projectile.scale));
                        Resplandor(pos, tam, tam, 0f, violeta * 0.9f);
                        Resplandor(pos, tam * 0.35f, tam * 0.35f, 0f, punta * Projectile.scale);
                    }
                    break;
                case (int)Bola:
                    Resplandor(pos, 30f, 30f, 0f, violeta * 0.9f);
                    Resplandor(pos, 12f, 12f, 0f, punta);
                    break;
                case (int)Boomerang:
                    Resplandor(pos, 66f, 14f, Projectile.rotation, oro * 0.9f);
                    Resplandor(pos, 66f, 14f, Projectile.rotation + MathHelper.PiOver2, violeta * 0.7f);
                    Resplandor(pos, 18f, 18f, 0f, punta);
                    break;
                case (int)Guardian:
                    Resplandor(pos, 74f, 74f, 0f, violeta * 0.9f);
                    Resplandor(pos, 34f, 34f, Projectile.rotation, punta);
                    break;
                case (int)Nuke:
                    Resplandor(pos, 44f, 44f, 0f, carmin * 0.9f);
                    Resplandor(pos, 14f, 14f, 0f, Color.White * (0.9f * opacidad));
                    break;
                case (int)Pez:
                    Resplandor(pos, 96f, 44f, rumbo, violeta * 0.9f);
                    Resplandor(pos, 44f, 20f, rumbo, punta);
                    break;
                case (int)Mano:
                    Resplandor(pos, 54f, 54f, 0f, violeta * 0.9f);
                    Resplandor(pos, 22f, 22f, 0f, punta);
                    break;
                case (int)OjoVerdadero:
                    {
                        float tam = Projectile.ai[1] == 1f ? 40f : 52f;
                        float abierta = Projectile.ai[2] == 2f ? 0.45f : 1f;
                        Resplandor(pos, tam, tam, 0f, violeta * 0.9f);
                        Resplandor(pos, tam * 0.45f * abierta, tam * 0.45f, 0f, Color.White * (0.85f * opacidad));
                        Resplandor(pos, 10f, 10f, 0f, punta);
                    }
                    break;
                case (int)Gusano:
                    Resplandor(pos, 46f, 46f, 0f, violeta * 0.9f);
                    Resplandor(pos, 18f, 18f, 0f, punta);
                    break;
                case (int)OjoOnda:
                    Resplandor(pos, 28f, 28f, 0f, violeta * 0.9f);
                    Resplandor(pos, 11f, 11f, 0f, punta);
                    break;
                case (int)Estallido:
                    {
                        float tam = Projectile.width * 0.6f;
                        float llama = 1f + 0.12f * MathF.Sin(Main.GlobalTimeWrappedHourly * 37f + Projectile.whoAmI);
                        Resplandor(pos, tam * llama, tam * llama, Projectile.rotation, carmin * 0.55f);
                        Resplandor(pos, tam * 0.7f, tam * 0.7f, Projectile.rotation, Color.White * (0.9f * opacidad));
                        Resplandor(pos, tam * 0.32f, tam * 0.32f, 0f, punta);
                    }
                    break;
                case (int)Hoja:
                    Resplandor(pos, 50f, 12f, Projectile.rotation, punta * 0.95f);
                    Resplandor(pos, 30f, 6f, Projectile.rotation, Color.White * (0.9f * opacidad));
                    break;
                case (int)EspadaOla:
                    Resplandor(pos, 72f, 11f, Projectile.rotation, oro * 0.95f);
                    Resplandor(pos, 48f, 4f, Projectile.rotation, Color.White * (0.9f * opacidad));
                    break;
                case (int)Punta:
                    // EL PUNTERO: la lanza quieta del jefe — verde directo,
                    // azul predictivo (los dos tonos del original).
                    {
                        bool predictiva = Projectile.ai[1] > 1f;
                        Color tono = predictiva ? new Color(120, 190, 255) : new Color(140, 255, 150);
                        Resplandor(pos, 58f, 12f, Projectile.rotation, tono * (0.85f * opacidad));
                        Resplandor(pos, 30f, 5f, Projectile.rotation, Color.White * (0.9f * opacidad));
                        Resplandor(pos, 14f, 14f, 0f, punta);
                    }
                    break;
                case (int)Aviso:
                    // EL AVISO BRILLANTE: un resplandor que CRECE con su
                    // escala y se apaga con su alfa.
                    {
                        float tam = 40f * Projectile.scale;
                        Color vivo = SelladoArsenalComun.OroSello * (1f - Projectile.alpha / 255f);
                        Resplandor(pos, tam, tam, Projectile.rotation, vivo * 0.8f);
                        Resplandor(pos, tam * 0.35f, tam * 0.35f, 0f, Color.White * (0.8f * (1f - Projectile.alpha / 255f)));
                    }
                    break;
            }
        }

        private void Dibujar()
        {
            float t = Main.GlobalTimeWrappedHourly;
            Vector2 c = Projectile.Center;
            Vector2 cs = Pantalla(c);
            int semilla = SelladoArsenalComun.Semilla(Projectile);
            float opacidad = Projectile.Opacity;
            switch ((int)Projectile.ai[0])
            {
                case (int)Rayo:
                case (int)RayoGigante:
                    {
                        // el haz mide 48 px por unidad de escala (la textura de
                        // los rayos de la referencia) y su brillo es su escala
                        bool gigante = Projectile.ai[0] == RayoGigante;
                        int clase = gigante ? -1 : (int)Dato;
                        float tope = gigante ? 10f : (clase == 1 ? 1f : (clase == 2 ? 0.4f : 0.7f));
                        float k = MathHelper.Clamp(Projectile.scale / tope, 0f, 1f);
                        Vector2 dir = Projectile.velocity.SafeNormalize(-Vector2.UnitY);
                        if (k <= 0.01f) break;
                        VFXCore.AbrirAdditive();
                        try
                        {
                            SelladoArsenalComun.RayoConcentradoSellado(Main.spriteBatch, cs, dir, 3000f,
                                48f * Projectile.scale, k, k, semilla, t);
                        }
                        finally { VFXCore.CerrarLoteSiAbierto(); }
                        VFXCore.Begin();
                        VFXCore.Quad(c, SelladoArsenalComun.PuntaOro * k, 22f * Projectile.scale + 6f);
                        VFXCore.FlushAdditive();
                    }
                    break;

                case (int)Espada:
                    {
                        float ang = AethonSellado.GiroDeEspadas + Projectile.localAI[1];
                        float s = Math.Max(0.05f, Projectile.scale);
                        VFXCore.AbrirAdditive();
                        try
                        {
                            VFXCore.Capsule(cs, 64f * s, 16f * s, ang, SelladoArsenalComun.OroSello * 0.9f);
                            VFXCore.Capsule(cs, 40f * s, 6f * s, ang, SelladoArsenalComun.PuntaOro);
                        }
                        finally { VFXCore.CerrarLoteSiAbierto(); }
                    }
                    break;

                case (int)Arma:
                    VFXCore.AbrirAdditive();
                    try
                    {
                        for (int i = 0; i < 3; i++)
                            VFXCore.Capsule(cs, 150f, 18f, Projectile.rotation + i * MathHelper.TwoPi / 3f,
                                SelladoArsenalComun.OroSello * 0.85f);
                        VFXCore.Capsule(cs, 60f, 30f, Projectile.rotation, SelladoArsenalComun.VioletaSello * 0.6f);
                    }
                    finally { VFXCore.CerrarLoteSiAbierto(); }
                    VFXCore.Begin();
                    VFXCore.Quad(c, SelladoArsenalComun.VioletaSello * 0.8f, 60f);
                    VFXCore.Quad(c, SelladoArsenalComun.PuntaOro, 18f);
                    VFXCore.FlushAdditive();
                    break;

                case (int)Estocada:
                    VFXCore.AbrirAdditive();
                    try
                    {
                        VFXCore.Capsule(cs, 70f, 12f, Projectile.rotation, SelladoArsenalComun.OroSello);
                        VFXCore.Capsule(cs, 30f, 6f, Projectile.rotation, SelladoArsenalComun.PuntaOro);
                    }
                    finally { VFXCore.CerrarLoteSiAbierto(); }
                    break;

                case (int)Bomba:
                    VFXCore.AbrirAdditive();
                    try
                    {
                        float late = 0.7f + 0.3f * MathF.Sin(t * MathHelper.TwoPi * 1.4f);
                        VFXCore.RingQuad(cs, Projectile.width * 0.5f, 0f, SelladoArsenalComun.CarminSello * (0.8f * late));
                    }
                    finally { VFXCore.CerrarLoteSiAbierto(); }
                    VFXCore.Begin();
                    VFXCore.Quad(c, SelladoArsenalComun.CarminSello * 0.35f, Projectile.width * 0.5f);
                    VFXCore.FlushAdditive();
                    break;

                case (int)Pilar:
                    VFXCore.Begin();
                    VFXCore.Line(c - 60f * Vector2.UnitY, c + 60f * Vector2.UnitY, SelladoArsenalComun.OroSello * 0.9f, 60f);
                    VFXCore.Quad(c, SelladoArsenalComun.PuntaOro, 70f);
                    VFXCore.FlushAdditive();
                    break;

                case (int)Reticula:
                    VFXCore.AbrirAdditive();
                    try
                    {
                        VFXCore.RingQuad(cs, 55f * Projectile.scale, Projectile.rotation,
                            SelladoArsenalComun.CarminSello * opacidad);
                    }
                    finally { VFXCore.CerrarLoteSiAbierto(); }
                    break;

                case (int)OjoCthulhu:
                    VFXCore.AbrirAdditive();
                    try
                    {
                        VFXCore.RingQuad(cs, 40f * opacidad, 0f, SelladoArsenalComun.VioletaSello * opacidad);
                    }
                    finally { VFXCore.CerrarLoteSiAbierto(); }
                    VFXCore.Begin();
                    VFXCore.Quad(c, SelladoArsenalComun.VioletaSello * (0.8f * opacidad), 90f);
                    VFXCore.Quad(c, Color.White * (0.8f * opacidad), 36f);
                    VFXCore.Quad(c, SelladoArsenalComun.PuntaOro * opacidad, 14f);
                    VFXCore.FlushAdditive();
                    break;

                case (int)Ritual:
                    {
                        // el aura: nace opaca (invisible en aditivo) y se abre
                        // en un anillo de 160 px alrededor del jefe
                        float abre = MathHelper.Clamp(1f - Projectile.alpha / 255f, 0f, 1f);
                        if (abre <= 0.01f) break;
                        float late = 0.85f + 0.15f * MathF.Sin(t * MathHelper.TwoPi * 2f);
                        VFXCore.AbrirAdditive();
                        try
                        {
                            VFXCore.RingQuad(cs, 160f * late, t * 0.4f, SelladoArsenalComun.CarminSello * (0.85f * abre));
                            VFXCore.RingQuad(cs, 150f, -t * 0.25f, SelladoArsenalComun.PuntaOro * (0.5f * abre));
                        }
                        finally { VFXCore.CerrarLoteSiAbierto(); }
                    }
                    break;
            }
        }
    }
}
