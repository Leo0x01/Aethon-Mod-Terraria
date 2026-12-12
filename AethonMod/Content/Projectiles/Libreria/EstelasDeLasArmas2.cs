using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Buffs;
using AethonMod.Content.Dusts;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// Las armas de ESTELA de la librería combinada de la v6.222 (segunda
    /// mitad: del Cometa de Tinta al Arpa de Estrellas). Cada una usa la
    /// librería de una forma que ninguna de las otras armas usa:
    ///
    ///   6.  EL COMETA DE TINTA        — arco con gravedad que atraviesa a los
    ///                                   enemigos y salpica tinta al caer
    ///   7.  LOS ANILLOS DEL VACÍO     — un anillo hueco que crece y golpea
    ///                                   solo en su borde
    ///   8.  LA VELA DEL ALBA          — se planta donde apunta el cursor y
    ///                                   gira un haz de plasma a su alrededor
    ///   9.  EL CUERNO DE LA MAREA     — ola que corre por el suelo, salta y
    ///                                   rebota en las paredes
    ///   10. EL ARPA DE ESTRELLAS      — siete notas de siete colores; cada
    ///                                   séptimo uso, un acorde de siete
    /// </summary>

    /// <summary>
    /// El Cometa de Tinta: una bola de tinta violeta que sale en arco, deja
    /// una estela de tinta y humo, atraviesa a los enemigos rozándolos y, al
    /// tocar un bloque o acabársele el tiempo, SALPICA: golpea a todo el que
    /// está cerca (entero en el centro, la mitad en el borde).
    /// </summary>
    public class CometaDeTintaProyectil : ProyectilDeLaLibreria
    {
        /// <summary>El radio de la salpicadura (px).</summary>
        public const float Radio = 110f;

        /// <summary>La parte del daño que cobra en el borde de la salpicadura.</summary>
        public const float DanoEnElBorde = 0.5f;

        /// <summary>La gravedad del arco (px por tick al cuadrado).</summary>
        public const float Gravedad = 0.2f;

        /// <summary>Cada cuántos ticks roza al mismo enemigo.</summary>
        public const int CadaCuantoRozo = 20;

        private bool _salpico;

        /// <summary>Verdadero cuando el cometa ya salpicó.</summary>
        public bool Salpico => _salpico;

        protected override Color Tinte => new Color(126, 62, 200);

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;        // atraviesa: solo salpica al morir
            Projectile.timeLeft = 240;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = CadaCuantoRozo;
        }

        public override void AI()
        {
            Projectile.velocity.Y += Gravedad;
            Projectile.rotation += 0.07f;
            if (!Main.dedServ && ++Projectile.ai[0] % 4f == 0f)
            {
                PolvoDeLaLibreria.Soltar<PolvoHumoDeTinta>(
                    Projectile.Center + Main.rand.NextVector2Circular(5f, 5f),
                    -Projectile.velocity * 0.08f + Main.rand.NextVector2Circular(0.6f, 0.6f),
                    Tinte, Main.rand.NextFloat(0.8f, 1.4f));
            }
            Iluminar(0.35f);
        }

        public override void OnKill(int timeLeft) => Salpicar();

        /// <summary>La salpicadura de tinta: el golpe del cometa.</summary>
        private void Salpicar()
        {
            if (_salpico) return;
            _salpico = true;

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !VFXCore.EsObjetivo(n)) continue;
                float alcance = Radio + Math.Max(n.width, n.height) * 0.5f;
                float distancia = Vector2.Distance(n.Center, Projectile.Center);
                if (distancia > alcance) continue;
                float cercania = 1f - Math.Clamp(distancia / alcance, 0f, 1f);
                Golpear(n, (int)Math.Round(Projectile.damage * (DanoEnElBorde + (1f - DanoEnElBorde) * cercania)),
                    3f, Projectile.Center);
                n.AddBuff(ModContent.BuffType<QuemaduraVacioExterior>(), 120);
            }

            LibreriaDeImpactos.Golpe(Projectile.Center, 0.9f, Tinte);
            LibreriaDeOndas.Flash(Tinte, 0.1f, 8, Projectile.Center);
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Splash, Projectile.Center);

            if (Main.dedServ) return;
            for (int i = 0; i < 24; i++)
            {
                PolvoDeLaLibreria.Soltar<PolvoHumoDeTinta>(Projectile.Center,
                    Main.rand.NextVector2Circular(4.5f, 4.5f), Tinte, Main.rand.NextFloat(1f, 1.8f));
            }
            for (int i = 0; i < 10; i++)
            {
                PolvoDeLaLibreria.Soltar<PolvoFragmentoDeEstela>(Projectile.Center,
                    Main.rand.NextVector2Circular(6f, 6f), Tinte, Main.rand.NextFloat(0.6f, 1.2f));
            }
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }

    /// <summary>
    /// El Anillo del Vacío: un anillo HUECO que nace pequeño y crece hasta
    /// los ciento cincuenta píxeles. Solo golpea a los enemigos que están
    /// sobre su borde: quien queda dentro o fuera no recibe nada.
    /// </summary>
    public class AnillosDelVacioProyectil : ProyectilDeLaLibreria
    {
        /// <summary>Los ticks que vive el anillo.</summary>
        public const int Vida = 75;

        /// <summary>El radio con el que nace (px).</summary>
        public const float RadioAlNacer = 16f;

        /// <summary>El radio con el que muere (px).</summary>
        public const float RadioAlMorir = 150f;

        /// <summary>El grosor del borde que golpea (px).</summary>
        public const float Grosor = 22f;

        /// <summary>Cada cuántos ticks golpea el borde.</summary>
        public const int CadaCuanto = 8;

        /// <summary>El radio actual del anillo (px).</summary>
        public float Radio { get; private set; }

        /// <summary>Cuántas veces golpeó el borde.</summary>
        public int VecesQueGolpeo { get; private set; }

        protected override Color Tinte => new Color(190, 130, 255);

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;        // el daño es manual: el anillo no muere al herir
            Projectile.timeLeft = Vida;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;   // el anillo cruza los muros
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = CadaCuanto;
        }

        public override void AI()
        {
            float reloj = ++Projectile.ai[0];
            float edad = Vida - Projectile.timeLeft;
            Radio = MathHelper.Lerp(RadioAlNacer, RadioAlMorir, edad / Vida);
            Projectile.velocity *= 0.97f;
            Projectile.rotation += 0.05f;
            Iluminar(0.45f);

            // EL BORDE DIBUJADO: ocho polvos de onda recorren el anillo.
            if (!Main.dedServ && reloj % 4f == 0f)
            {
                const int puntos = 8;
                for (int k = 0; k < puntos; k++)
                {
                    float angulo = k * (MathHelper.TwoPi / puntos) + edad * 0.06f;
                    PolvoDeLaLibreria.Soltar<PolvoAnilloDeOnda>(
                        Projectile.Center + angulo.ToRotationVector2() * Radio, Vector2.Zero, Tinte,
                        0.25f + 0.5f * (Radio / RadioAlMorir));
                }
            }

            if (reloj % CadaCuanto != 0f) return;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !VFXCore.EsObjetivo(n)) continue;
                // El cuerpo del proyectil ya cobra su roce: el borde solo
                // golpea a quien está en el aro.
                if (n.Hitbox.Intersects(Projectile.Hitbox)) continue;
                float distancia = Vector2.Distance(n.Center, Projectile.Center);
                if (Math.Abs(distancia - Radio) > Grosor + Math.Max(n.width, n.height) * 0.5f) continue;
                Golpear(n, Projectile.damage, 2.5f, Projectile.Center);
                VecesQueGolpeo++;
                Vector2 borde = Projectile.Center + (n.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * Radio;
                LibreriaDeImpactos.Golpe(borde, 0.3f, Tinte, suave: true, destello: false);
            }
        }

        public override void OnKill(int timeLeft)
        {
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.4f, Tinte);
            LibreriaDeOndas.Flash(Tinte, 0.07f, 6, Projectile.Center);
        }

        public override bool PreDraw(ref Color lightColor)
            => DibujarNucleo(Projectile.rotation, 0.6f + 0.9f * (Radio / RadioAlMorir));
    }

    /// <summary>
    /// La Vela del Alba: vuela hasta el punto donde apunta el cursor, se
    /// planta allí y durante seis segundos gira a su alrededor un haz fino de
    /// plasma dorado que golpea a los enemigos y les deja la quemadura del
    /// vacío exterior.
    /// </summary>
    public class VelaDelAlbaProyectil : ProyectilDeLaLibreria
    {
        /// <summary>El largo del haz giratorio (px).</summary>
        public const float Largo = 440f;

        /// <summary>Cada cuántos ticks golpea el haz.</summary>
        public const int CadaCuanto = 9;

        /// <summary>El ancho del golpe del haz (px).</summary>
        public const float AnchoDeGolpe = 15f;

        /// <summary>El giro del haz cuando ya alcanzó su velocidad (radianes por tick).</summary>
        public const float Giro = 0.052f;

        /// <summary>Los ticks de quemadura del vacío que deja.</summary>
        public const int TicksDeQuemadura = 120;

        private HazPorCapas _haz;
        private Vector2 _cola;
        private Vector2 _punta;

        /// <summary>Cuántas veces golpeó el haz.</summary>
        public int VecesQueGolpeo { get; private set; }

        /// <summary>El largo real del haz (se corta en los bloques).</summary>
        public float LargoActual { get; private set; }

        /// <summary>El ángulo actual del haz.</summary>
        public float Angulo { get; private set; }

        /// <summary>Verdadero cuando la vela ya se plantó.</summary>
        public bool Plantada => _planta;

        private bool _planta;

        protected override Color Tinte => new Color(255, 226, 150);

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;        // el daño es manual: la vela vive sus seis segundos
            Projectile.timeLeft = 360;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;   // la vela se planta donde apunta el cursor
        }

        public override void AI()
        {
            float reloj = ++Projectile.ai[0];

            // EL VUELO: recorre la distancia hasta el cursor (ai[2]) y se
            // planta. Sin destino, frena sola hasta quedarse quieta.
            if (Projectile.ai[2] > 0f)
            {
                if (Projectile.ai[1] < Projectile.ai[2])
                {
                    float falta = Projectile.ai[2] - Projectile.ai[1];
                    float paso = Projectile.velocity.Length();
                    if (paso >= falta || paso < 0.25f)
                    {
                        Projectile.Center += Projectile.velocity.SafeNormalize(Vector2.UnitX) * Math.Max(0f, falta);
                        Projectile.ai[1] = Projectile.ai[2];
                    }
                    else
                    {
                        Projectile.ai[1] += paso;
                    }
                    Iluminar(0.4f);
                    return;
                }
            }
            else if (Projectile.velocity.LengthSquared() >= 1f)
            {
                Projectile.velocity *= 0.9f;
                Iluminar(0.4f);
                return;
            }
            Projectile.velocity = Vector2.Zero;
            if (!_planta)
            {
                _planta = true;
                PlantaFueraDelMuro();
            }

            // EL HAZ GIRATORIO: arranca despacio y llega a giro completo.
            Angulo = Giro * reloj * reloj / (reloj + 30f);
            Vector2 direccion = Angulo.ToRotationVector2();
            float largo = Largo;
            for (float d = 24f; d <= Largo; d += 16f)
            {
                if (Collision.SolidCollision(Projectile.Center + direccion * d, 2, 2))
                {
                    largo = d - 16f;
                    break;
                }
            }
            LargoActual = largo;
            _cola = Projectile.Center + direccion * 10f;
            _punta = Projectile.Center + direccion * largo;

            if (_haz == null)
            {
                _haz = Efectos.Recetas.HazDePlasma(Vector2.Zero, Vector2.Zero, Tinte);
                _haz.Ancho = 22f;
            }
            _haz.Trazar(_cola, _punta, 16);

            Lighting.AddLight(Projectile.Center + direccion * largo * 0.5f,
                Tinte.R / 255f * 0.5f, Tinte.G / 255f * 0.5f, Tinte.B / 255f * 0.5f);
            Iluminar(0.5f);

            if (!Main.dedServ && reloj % 7f == 0f)
            {
                PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(
                    Projectile.Center + Main.rand.NextVector2Circular(4f, 4f),
                    new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), Main.rand.NextFloat(-1.4f, -0.6f)),
                    Tinte, 0.6f);
            }

            if (reloj % CadaCuanto != 0f) return;
            Vector2 rumbo = direccion;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !VFXCore.EsObjetivo(n)) continue;
                float aLoLargo = Math.Clamp(Vector2.Dot(n.Center - _cola, rumbo) / Math.Max(largo, 1f), 0f, 1f);
                Vector2 punto = _cola + rumbo * (aLoLargo * largo);
                if (Vector2.Distance(n.Center, punto) > AnchoDeGolpe + Math.Max(n.width, n.height) * 0.5f)
                    continue;
                Golpear(n, Projectile.damage, 1.5f, _cola);
                n.AddBuff(ModContent.BuffType<QuemaduraVacioExterior>(), TicksDeQuemadura);
                LibreriaDeImpactos.Golpe(punto, 0.3f, Tinte, suave: true, destello: false);
                VecesQueGolpeo++;
            }
        }

        /// <summary>Si la vela quedó dentro de un bloque, retrocede hasta un sitio libre.</summary>
        private void PlantaFueraDelMuro()
        {
            Vector2 haciaElJugador = (Main.player[Projectile.owner].MountedCenter - Projectile.Center).SafeNormalize(-Vector2.UnitY);
            for (int paso = 0; paso < 24 && Collision.SolidCollision(Projectile.position, Projectile.width, Projectile.height); paso++)
                Projectile.Center += haciaElJugador * 16f;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.dedServ) return false;
            if (_haz != null && _punta != _cola)
                _haz.Dibujar(Main.screenPosition, Main.GameUpdateCount / 60f);
            return DibujarNucleo(0f);
        }

        public override void OnKill(int timeLeft)
        {
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.4f, Tinte);
        }
    }

    /// <summary>
    /// El Cuerno de la Marea: una ola turquesa que corre por el suelo, SALTA
    /// al tocarlo y REBOTA en las paredes, crece mientras vive y empuja con
    /// mucha fuerza a todo el que alcanza.
    /// </summary>
    public class CuernoDeLaMareaProyectil : ProyectilDeLaLibreria
    {
        /// <summary>Cada cuántos ticks golpea al mismo enemigo.</summary>
        public const int CadaCuantoGolpea = 18;

        /// <summary>El impulso del salto al tocar el suelo.</summary>
        public const float Salto = 5.5f;

        /// <summary>La velocidad máxima de la ola (px por tick).</summary>
        public const float Tope = 17f;

        /// <summary>Los ticks que tarda en crecer del todo.</summary>
        public const int CreceDurante = 90;

        /// <summary>El retroceso del golpe.</summary>
        public const float Empuje = 9f;

        private readonly int[] _enfriamiento = new int[Main.maxNPCs];

        /// <summary>Los saltos que dio la ola.</summary>
        public int SaltosDados { get; private set; }

        /// <summary>Cuántas veces golpeó.</summary>
        public int VecesQueGolpeo { get; private set; }

        /// <summary>La escala actual de la ola (crece al vivir).</summary>
        public float Escala => MathHelper.Lerp(0.7f, 1.5f, Math.Clamp(Projectile.ai[0] / CreceDurante, 0f, 1f));

        protected override Color Tinte => new Color(96, 232, 236);

        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 20;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;        // el daño es manual, con su cadencia
            Projectile.timeLeft = 240;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = true;
        }

        public override void AI()
        {
            Projectile.ai[0]++;

            // LA CARRERA: la ola cae, corre y empuja al enemigo que alcanza.
            Projectile.velocity.Y += 0.3f;
            if (Projectile.velocity.Y > 12f) Projectile.velocity.Y = 12f;
            Projectile.rotation = Projectile.velocity.Y * 0.03f;
            Iluminar(0.7f);

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                if (_enfriamiento[i] > 0) _enfriamiento[i]--;
            }

            if (!Main.dedServ && Projectile.ai[0] % 3f == 0f)
            {
                PolvoDeLaLibreria.Soltar<PolvoAnilloDeOnda>(
                    new Vector2(Projectile.Center.X, Projectile.Bottom.Y), Vector2.Zero, Tinte, 0.5f * Escala);
            }

            float alcance = 26f * Escala;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !VFXCore.EsObjetivo(n) || _enfriamiento[i] > 0) continue;
                if (Vector2.Distance(n.Center, Projectile.Center) > alcance + Math.Max(n.width, n.height) * 0.5f)
                    continue;
                _enfriamiento[i] = CadaCuantoGolpea;
                Golpear(n, Projectile.damage, Empuje, Projectile.Center - Projectile.velocity);
                VecesQueGolpeo++;
                LibreriaDeImpactos.Golpe(n.Center, 0.35f, Tinte, suave: true, destello: false);
            }
        }

        /// <summary>La ola no muere en los bloques: salta en el suelo y rebota en las paredes.</summary>
        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            if (Projectile.velocity.X != oldVelocity.X)
            {
                Projectile.velocity.X = -oldVelocity.X;      // la pared: rebota
                SaltosDados++;
            }
            if (Projectile.velocity.Y != oldVelocity.Y)
            {
                if (oldVelocity.Y > 0f)
                {
                    // EL SALTO: la ola pega en el suelo y vuelve a saltar, un poco más rápida.
                    Projectile.velocity.Y = -Math.Max(Salto, oldVelocity.Y * 0.75f);
                    Projectile.velocity.X = Math.Clamp(Projectile.velocity.X * 1.05f, -Tope, Tope);
                    SaltosDados++;
                }
                else
                {
                    Projectile.velocity.Y = 0f;               // el techo: se deja caer
                }
            }
            return false;
        }

        public override void OnKill(int timeLeft)
        {
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.6f, Tinte);
            if (Main.dedServ) return;
            for (int i = 0; i < 12; i++)
            {
                PolvoDeLaLibreria.Soltar<PolvoAnilloDeOnda>(Projectile.Center,
                    Main.rand.NextVector2Circular(3f, 3f), Tinte, Main.rand.NextFloat(0.5f, 1f));
            }
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation, Escala);
    }

    /// <summary>
    /// La estrella del Arpa: cada estrella viaja en una onda cuya frecuencia
    /// y color son los de su nota (siete notas, siete colores). Al golpear
    /// suelta un puñado de brasas del color de la nota.
    /// </summary>
    public class ArpaDeEstrellasProyectil : ProyectilDeLaLibreria
    {
        /// <summary>Las notas del arpa.</summary>
        public const int Notas = 7;

        /// <summary>La velocidad de la estrella (px por tick).</summary>
        public const float Corre = 19f;

        /// <summary>La amplitud de la onda (radianes).</summary>
        public const float Vaiven = 0.34f;

        /// <summary>El color de cada nota.</summary>
        public static Color ColorDeLaNota(int nota)
            => Main.hslToRgb((nota % Notas + Notas) % Notas / (float)Notas, 1f, 0.6f);

        /// <summary>La nota que canta esta estrella (de 0 a 6).</summary>
        public int Nota => (int)Projectile.ai[1];

        protected override Color Tinte => ColorDeLaNota(Nota);

        public override void SetDefaults()
        {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 90;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = true;
        }

        public override void AI()
        {
            // LA ONDA: el rumbo general vive en ai[2]; la nota decide cuán
            // cerrada es la onda (sin sorteo: todas las máquinas, la misma).
            float fase = Projectile.ai[0] + 0.11f + (Nota % Notas) * 0.015f;
            Projectile.ai[0] = fase;
            float rumbo = Projectile.ai[2] + MathF.Sin(fase) * Vaiven;
            Projectile.velocity = new Vector2(MathF.Cos(rumbo), MathF.Sin(rumbo)) * Corre;
            Projectile.rotation = fase * 1.4f;

            if (!Main.dedServ && fase % 4f < 0.11f)
            {
                PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(Projectile.Center,
                    Main.rand.NextVector2Circular(0.5f, 0.5f), Tinte, Main.rand.NextFloat(0.4f, 0.7f));
            }
            Iluminar(0.4f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.35f, Tinte);
            if (Main.dedServ) return;
            for (int i = 0; i < 8; i++)
            {
                PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(Projectile.Center,
                    Main.rand.NextVector2Circular(2.5f, 2.5f), Tinte, Main.rand.NextFloat(0.5f, 1f));
            }
        }

        public override void OnKill(int timeLeft)
        {
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.3f, Tinte);
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }
}
