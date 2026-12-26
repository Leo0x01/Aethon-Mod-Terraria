using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Definitivas
{
    /// <summary>
    /// HazDeLaIraDeUnSerExteriorProyectil — v6.232 — EL HAZ DE LA IRA DE UN
    /// SER EXTERIOR DEL GRIMORIO, RESTAURADO DE LA v6.188.
    ///
    /// LA CARTA: «sobre el ataque de ira de un ser exterior, esta mal, el
    /// sonido esta mal, y su daño se distribuye mal, lo mejor que puedes hacer
    /// es copiar la version de commits viejos, revisa el commit de la version
    /// 6.188, copia la ira de un ser exterior que usa el grimorio en esa
    /// version y tambien sus efectos de sonido que esos son los correctos,
    /// ten en cuenta que en esa version no existia la montura asi que debes
    /// adaptar para que no afecta la animacion de la montura actual».
    ///
    /// Es el haz de la v6.188 en su modo Ira, reintegrado tal cual era — la
    /// pila de siete capas (bruma, resplandor, segundo resplandor, cuerpo con
    /// el shader del plasma, alma, núcleo y velo de perlin), la esfera y el
    /// punto de luz de la boca, la bruma que cae al nacimiento desde el
    /// círculo del escuadrón, la corona rúnica y el lazo de siempre — con lo
    /// que pidieron las cartas posteriores:
    ///
    ///   · LA COLISIÓN DE LA v6.188, que es la que reparte bien el daño: cada
    ///     enemigo se mide en SU punto del eje (la distancia PERPENDICULAR al
    ///     conducto contra el ancho real del haz en ese punto). El motor de la
    ///     librería (v6.222) medía la distancia al tramo más cercano, y con
    ///     eso hería también a los enemigos a los lados de la boca y más
    ///     allá de la punta: «su daño se distribuye mal».
    ///   · LA CORONA NO SE REABRE (v6.231): la v6.188 volvía a abrir los
    ///     círculos al morir; la regla vigente es que permanecen CERRADOS
    ///     como quedaron al cerrarse — la despedida apaga la alfa.
    ///   · EL POLVO DE LA IRA (v6.232): la brasa de cuatro puntas y la
    ///     estrellita del vacío, pequeñas, además de las runas diminutas del
    ///     conducto (v6.224).
    ///
    /// LA MONTURA: el haz de la Ira nunca escribe en su portador (ni en su
    /// dirección, ni en su brazo, ni en su velocidad, ni en su vuelo): solo
    /// SU CÍRCULO lo acompaña, desde el libro o desde su pecho a la altura
    /// que tenga con la montura puesta. El destello de «Andar Estelar» se
    /// sigue dibujando con su propia velocidad.
    ///
    /// Lo lanza la ceremonia (<see cref="CeremoniaDeLaIraDelSerExteriorProyectil"/>)
    /// YA DISPARANDO (reloj = 300: la ceremonia fue la carga) y lo dibuja
    /// <see cref="HazSobreElMundoSistema"/> encima de todo el mundo. El dibujo
    /// vive en el otro archivo de la clase parcial
    /// (<c>DibujoDelHazDeLaIra.cs</c>).
    /// </summary>
    public partial class HazDeLaIraDeUnSerExteriorProyectil : ModProjectile
    {
        /// <summary>El reloj con el que nace el haz (la ceremonia ya lo cargó).</summary>
        internal static readonly int ChargeTime = 300;

        /// <summary>Lo que dura el disparo, en ticks.</summary>
        internal static readonly int LaserDuration = 800;

        /// <summary>El largo del conducto a pleno disparo.</summary>
        private const float LargoCono = 3500f;

        // ── LAS CAPAS DE LA v6.188 (grosor y alfa de cada una) ─────────────
        private const float KBruma = 3.60f, AlfaBruma = 0.20f;
        private const float KGlow = 2.50f, AlfaGlow = 0.24f;
        private const float KGlow2 = 1.90f, AlfaGlow2 = 0.12f;
        private const float KNucleo = 0.28f, AlfaNucleo = 0.65f;
        private const float KAlma = 0.96f, AlfaAlma = 0.30f;
        private const float KPerlin = 1.00f, AlfaPerlin = 0.34f;

        /// <summary>El ciclo de la paleta del conjuro (el de la Ira: 48).</summary>
        private const float CicloConjuro = 48f;

        /// <summary>El rumbo que persigue al cursor (se sincroniza solo).</summary>
        public float RumboAlCursor;

        /// <summary>La boca del conjuro: el centro del círculo del escuadrón.</summary>
        public Vector2 CentroDeLaIra = Vector2.Zero;

        private float _tamañoObjetivo;
        private float _tamañoReal;
        private SonidoEnLoop _lazo;

        /// <summary>El trazo con el que se siembran las runas y el polvo del
        /// conducto (la geometría de la librería: el mismo ancho que dibuja).</summary>
        private readonly Efectos.Trazo _trazo = new Efectos.Trazo();

        /// <summary>LA MÚSICA AL 70 % MIENTRAS VIVE (el contrato de siempre):
        /// la envolvente con la que <see cref="SistemaDeHaces"/> baja la banda
        /// sonora.</summary>
        public float EnvolventeDeMusica
            => Utils.GetLerpValue(ChargeTime - 15, ChargeTime + 40, Time, true)
                * Utils.GetLerpValue(ChargeTime + LaserDuration + 50, ChargeTime + LaserDuration, Time, true);

        /// <summary>El reloj de la IA (los ticks de vida del haz).</summary>
        private ref float Time => ref Projectile.ai[0];

        /// <summary>El reloj del color (avanza un tick por tick).</summary>
        private float Reloj => Projectile.localAI[0];

        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        public override void SetStaticDefaults()
        {
            // El conducto mide 3500 px: la caja de 80 px del proyectil no
            // puede decidir si el ataque se ve.
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 5000;
        }

        public override void SetDefaults()
        {
            Projectile.width = 80;
            Projectile.height = 80;
            Projectile.tileCollide = false;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.aiStyle = -1;
            Projectile.manualDirectionChange = true;
            Projectile.netImportant = true;
            // EL RITMO DE LOS AGUJEROS RÚNICOS: golpea cada 6 ticks (el mismo
            // compás del centro del agujero rúnico), el mismo daño por golpe.
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 6;
            _lazo = null;
            _trazo.Carga = ChargeTime;
            _trazo.Laser = LaserDuration;
        }

        // El rumbo y la boca viajan por el canal de siempre.
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(RumboAlCursor);
            writer.Write(CentroDeLaIra.X);
            writer.Write(CentroDeLaIra.Y);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            RumboAlCursor = reader.ReadSingle();
            CentroDeLaIra = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        }

        // ================================================================
        //  LA IA — la de la v6.188, en su rama de la Ira.
        // ================================================================
        public override void AI()
        {
            // LA IRA NO MUERE CON SU PORTADOR: un hechizo empezado se cumple
            // (el dueño caído deja la boca flotando en su último punto).
            Player dueno = Main.player[Projectile.owner];
            bool duenoVivo = dueno != null && dueno.active && !dueno.dead;
            if (duenoVivo)
            {
                // LA BOCA VIAJA CON SU PORTADOR: sigue al libro (o al pecho del
                // dueño, a la altura que tenga con la montura puesta) con el
                // lerp de la ceremonia (0,18 por tick). El portador queda
                // LIBRE: nada de cadenas ni empujones — la montura no se entera.
                Vector2? libro = global::AethonModPrueba.Content.Projectiles.SirvienteDeOjoEterno
                    .PosicionDelLibro(dueno);
                Vector2 objetivo = libro is Vector2 c ? c : dueno.MountedCenter + new Vector2(0f, -100f);
                CentroDeLaIra = Vector2.Lerp(CentroDeLaIra, objetivo, 0.18f);
            }
            Projectile.Center = CentroDeLaIra;

            if (!Main.dedServ)
            {
                // EL TEMBLOR SOSTENIDO BAJA LA VOZ: la conversación sostenida
                // es un susurro y el golpe suave de la ignición ES el momento.
                if (Time > ChargeTime && Time < ChargeTime + LaserDuration)
                    Pantalla.Sacudir(2.6f, 0.4f, "IraDelGrimorio-sostenido");
                if (Time == ChargeTime + 1)
                {
                    // LA IGNICIÓN A CIEGAS: sin destello — el momento se lee
                    // por el MOVIMIENTO (temblor dulce + hitstop).
                    LibreriaDeImpactos.GolpeDeCine(Projectile.Center, 1.25f, 6, suave: true, destello: false);
                }
            }

            // EL SINCRONISMO DEL RUMBO: cada 15 ticks, por el canal de siempre.
            if (Main.netMode != NetmodeID.MultiplayerClient && Time % 15f == 0f)
                Projectile.netUpdate = true;

            // EL RUMBO ES DEL JUGADOR: el conducto SIGUE AL CURSOR del dueño
            // TODO el disparo, a media vuelta por frame, y se CLAVA al llegar
            // — SIN vaivén, SIN azar. Solo en la máquina del dueño (el cursor
            // es SU ratón: los demás ven el rumbo en el sincronismo).
            if (Main.netMode != NetmodeID.Server && Main.myPlayer == Projectile.owner)
            {
                Vector2 alCursor = Main.MouseWorld - Projectile.Center;
                // La guarda de los 10 px: con el cursor ENCIMA de la boca el
                // ángulo no existe — el haz conserva su última mirada.
                if (alCursor.LengthSquared() > 100f)
                {
                    float objetivo = alCursor.ToRotation();
                    RumboAlCursor = RumboAlCursor.AngleLerp(objetivo, 0.55f);
                    if (Math.Abs(MathHelper.WrapAngle(objetivo - RumboAlCursor)) < 0.02f)
                        RumboAlCursor = objetivo;
                }
            }

            _tamañoObjetivo = (float)Math.Pow(
                Utils.GetLerpValue(ChargeTime - 20, ChargeTime + 60, Time, true) *
                Utils.GetLerpValue(ChargeTime + LaserDuration + 60, ChargeTime + LaserDuration, Time, true), 3f);

            Projectile.rotation = RumboAlCursor;
            _tamañoReal = MathHelper.Lerp(_tamañoReal, _tamañoObjetivo, 0.1f);
            Projectile.velocity = Projectile.rotation.ToRotationVector2();

            Projectile.localAI[0] += 1f;

            if (!Main.dedServ && Time > ChargeTime - 10 && Time < ChargeTime + LaserDuration)
            {
                // LAS LUCES del conducto: la boca y dos puntos del haz.
                Color cLuz = PaletaDeLaIra.En(Projectile.localAI[0]);
                float k = _tamañoReal;
                Vector2 dir = Projectile.rotation.ToRotationVector2();
                Lighting.AddLight(Projectile.Center,
                    cLuz.R / 255f * 1.8f * k, cLuz.G / 255f * 1.7f * k, cLuz.B / 255f * 1.5f * k);
                Lighting.AddLight(Projectile.Center + dir * 1100f,
                    cLuz.R / 255f * 1.4f * k, cLuz.G / 255f * 1.3f * k, cLuz.B / 255f * 1.1f * k);
                Lighting.AddLight(Projectile.Center + dir * 2400f,
                    cLuz.R / 255f * 1.0f * k, cLuz.G / 255f * 0.9f * k, cLuz.B / 255f * 0.8f * k);
            }

            if (Time == ChargeTime + LaserDuration + 20)
            {
                // EL ÚLTIMO SUSPIRO: el haz se apaga con su golpe de aire.
                Efectos.Recursos.Sonar(SoundID.Item34.WithPitchOffset(-0.4f), Projectile.Center);
                LibreriaDeOndas.Kick(6f, 10);
            }

            // ── EL POLVO DE LA IRA y LAS RUNAS DEL CONDUCTO ────────────────
            // Mientras dispara: cada 3 ticks una brasa pequeña y una
            // estrellita del vacío (v6.232), y cada 6 ticks dos runas
            // diminutas del abecedario (v6.224). El polvo nace en la IA,
            // nunca en el dibujo.
            if (!Main.dedServ && Time > ChargeTime && Time < ChargeTime + LaserDuration)
            {
                Efectos.Trazo trazo = _trazo;
                trazo.Boca = Projectile.Center;
                trazo.Rumbo = Projectile.rotation;
                trazo.Tiempo = Time;
                trazo.Reloj = Reloj;
                trazo.TamañoReal = _tamañoReal;
                trazo.Camino = null;
                if (Time % 3f == 0f) PolvosDeLaIra.Sembrar(trazo);
                if (Time % 6f == 0f)
                {
                    Efectos.Conducto.SembrarRuna(trazo);
                    Efectos.Conducto.SembrarRuna(trazo);
                }
            }

            Time++;
            Projectile.timeLeft = 10;

            SonidoDelLazo();

            if (Time > ChargeTime + LaserDuration + 50)
            {
                _lazo?.StopSound();
                Projectile.Kill();
            }
        }

        /// <summary>EL LAZO DE SIEMPRE (el «HandleSound» de la v6.188): suena
        /// mientras el conductor vive y el tono cae cuando el haz se apaga.
        ///
        /// LA LETRA (v6.233): «analiza por qué no se escucha el
        /// RayoConcentradoLoop.ogg en el momento de disparar». LA CAUSA
        /// (medida sobre el código, no supuesta): el volumen seguía al
        /// tamaño del conducto — 1,3 · lerp(0 → 0,05, _tamañoReal) — y el
        /// haz nace con _tamañoReal = 0. En el tick de la ignición el lazo
        /// sonaba a volumen 0,00 y tardaba unos 14 ticks (0,23 s) en llegar
        /// al 100 %: justo cuando suena el disparo, el lazo es un susurro.
        /// En la v6.188 este proyectil vivía la carga entera (300 ticks)
        /// antes de disparar y el tamaño ya venía de antes; aquí no. El
        /// motor no limita nada (MaxInstances = 0 es «sin tope» y el lazo
        /// solo muere con su proyectil). El tono sigue cayendo cuando el
        /// haz se apaga.
        ///
        /// v6.233: el lazo entra A PLENA VOZ con la ignición (en dos ticks),
        /// sin esperar al crecimiento del conducto.</summary>
        private void SonidoDelLazo()
        {
            if (Main.dedServ) return;
            float volumen = 1.3f * Utils.GetLerpValue(ChargeTime, ChargeTime + 2f, Time, true);
            float tono = MathHelper.Lerp(-0.22f, -0.7f,
                1f - Utils.GetLerpValue(ChargeTime + LaserDuration + 60, ChargeTime + LaserDuration, Time, true));
            _lazo ??= new SonidoEnLoop(
                new SoundStyle("AethonModPrueba/Content/Sounds/RayoConcentradoLoop") { MaxInstances = 0 },
                new ProjectileAudioTracker(Projectile).IsActiveAndInGame);
            _lazo.PlaySound(() => Projectile.Center, () => volumen, () => tono);
        }

        /// <summary>v6.234 — LA ACTIVIDAD DEL CONDUCTO (0 → 1): la envolvente
        /// con la que el dibujo enciende y apaga el haz. UNA sola función
        /// para las siete capas, para el largo que se DIBUJA y para el largo
        /// que HIERE: el daño nace y muere donde el ojo ve nacer y morir el
        /// haz. (Antes el dibujo crecía en línea recta y la colisión al cubo:
        /// al encenderse había luz sin daño y al apagarse el daño se recogía
        /// antes que la luz.)</summary>
        internal static float ActividadDelLaser(float time)
        {
            float fin = ChargeTime + LaserDuration;
            return Utils.GetLerpValue(ChargeTime - 30f, ChargeTime + 70f, time, true)
                * Utils.GetLerpValue(fin + 60f, fin, time, true);
        }

        /// <summary>v6.234 — EL LARGO VIVO DEL CONDUCTO: la fracción de
        /// <see cref="LargoCono"/> que se dibuja y que hiere en el tick
        /// <paramref name="time"/>.</summary>
        internal static float FactorDeLargo(float time)
            => 0.5f + 0.5f * ActividadDelLaser(time);

        /// <summary>LA SILUETA DEL HAZ COMO GEOMETRÍA PURA (la prueba del arnés
        /// la llama sin proyectil): un punto hiere si va DELANTE de la boca y
        /// no más allá de la punta, en un tramo donde la cola aún se ve, y su
        /// distancia al eje no pasa del BORDE del haz —
        /// <see cref="KBordeDelHaz"/> por el semiancho del conducto en su
        /// punto. Sin holguras: el daño no sale del haz.</summary>
        internal static bool ElPuntoEstaEnElHaz(float aLoLargo, float perp, float largo,
            float semianchoDelConducto, float cola)
            => LaCajaEstaEnElHaz(aLoLargo, perp, largo, semianchoDelConducto, cola, 0f, 0f);

        /// <summary>v6.234 — LO MISMO PARA UNA CAJA (el enemigo de verdad):
        /// <paramref name="alcanceAlLargo"/> y <paramref name="alcanceAlCostado"/>
        /// son las mitades de la caja del objetivo medidas sobre el eje del
        /// haz y sobre su perpendicular. EL HAZ HIERE A LA CAJA QUE LO TOCA:
        /// si un flanco del enemigo ya entró en el haz, recibe daño. La
        /// v6.233 medía solo el CENTRO y dejaba fuera a todo objetivo grande
        /// (un jefe ancho podía tener medio cuerpo dentro del haz sin recibir
        /// nada); la v6.188 sumaba la mitad de su lado mayor a TODAS las
        /// distancias, también hacia atrás y hacia la punta (el daño se
        /// salía del haz por la boca y por la punta: «no puede salir del
        /// haz»).</summary>
        internal static bool LaCajaEstaEnElHaz(float aLoLargo, float perp, float largo,
            float semianchoDelConducto, float cola, float alcanceAlLargo, float alcanceAlCostado)
        {
            if (aLoLargo + alcanceAlLargo < 0f || aLoLargo - alcanceAlLargo > largo) return false;
            if (cola < ColaMinima) return false;
            return perp <= KBordeDelHaz * semianchoDelConducto + alcanceAlCostado;
        }

        /// <summary>LA COLISIÓN (v6.234 — EL DAÑO LLEGA A LOS BORDES DEL HAZ):
        /// cada enemigo se mide contra la silueta del conducto en su punto —
        /// el semiancho con que se DIBUJA la tira del plasma (la misma
        /// función), hasta el cuerpo entero — y hiere si su caja LO TOCA. El
        /// largo es el mismo con el que se dibuja
        /// (<see cref="FactorDeLargo"/>).</summary>
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (Time > ChargeTime + 20 && Time < ChargeTime + LaserDuration + 10)
            {
                float largo = LargoCono * FactorDeLargo(Time);
                Vector2 dir = Projectile.rotation.ToRotationVector2();
                Vector2 alCostado = new Vector2(-dir.Y, dir.X);
                Vector2 v = targetHitbox.Center() - Projectile.Center;
                float aLoLargo = v.X * dir.X + v.Y * dir.Y;
                float p = MathHelper.Clamp(aLoLargo / MathF.Max(largo, 1f), 0f, 1f);
                float perp = MathF.Abs(v.X * alCostado.X + v.Y * alCostado.Y);

                // LA CAJA DEL OBJETIVO PROYECTADA SOBRE LOS EJES DEL HAZ.
                float mitadAncho = targetHitbox.Width * 0.5f;
                float mitadAlto = targetHitbox.Height * 0.5f;
                float alcanceAlLargo = mitadAncho * MathF.Abs(dir.X) + mitadAlto * MathF.Abs(dir.Y);
                float alcanceAlCostado = mitadAncho * MathF.Abs(alCostado.X) + mitadAlto * MathF.Abs(alCostado.Y);

                return LaCajaEstaEnElHaz(aLoLargo, perp, largo, AnchoDelConducto(p), ColaSuave(p),
                    alcanceAlLargo, alcanceAlCostado);
            }
            return false;
        }

        public override void OnKill(int timeLeft)
        {
            _lazo?.StopSound();
        }

        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs,
            List<int> behindProjectiles, List<int> overPlayers, List<int> overWires)
            => overPlayers.Add(index);

        /// <summary>El dibujo propio está desactivado: el ataque se dibuja
        /// entero en <see cref="HazSobreElMundoSistema"/>, encima de todo el
        /// mundo y debajo de la interfaz.</summary>
        public override bool PreDraw(ref Color lightColor) => false;
    }
}
