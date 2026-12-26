using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Libreria
{
    /// <summary>
    /// HazDeLaLibreria — v6.222 — EL PROYECTIL DE TODOS LOS HACES DEL MOD.
    ///
    /// LA LETRA: «una única librería la cual será usada para crear todas las
    /// estelas y haces del mod, incluyendo el ataque Ira de un Ser Exterior».
    /// Antes había un proyectil distinto por haz (el de la Ira, el del jefe,
    /// el del arma de prueba…), cada uno con su pila de capas. AHORA hay uno
    /// solo: este. Un haz es su CONDUCTA (<see cref="ConductaDeHaz"/>: qué
    /// hace) vestida con su PERFIL (<see cref="PerfilDeHaz"/>: cómo luce), y
    /// este proyectil se limita a llevarlas:
    ///
    ///   · EL RELOJ — ai[0] avanza un tick por tick; ai[1] lleva el número de
    ///     la conducta y, en sus decimales, los ticks de carga (así todas las
    ///     máquinas construyen la misma conducta sin enviar objetos); ai[2]
    ///     es el ancla de la conducta (el ojo del jefe, el libro…).
    ///   · LA COLISIÓN POR SILUETA — <see cref="Efectos.Conducto.Toca"/>:
    ///     golpea el ancho REAL del conducto en cada punto, el mismo que
    ///     dibuja las capas. Si lo ves, te pega.
    ///   · EL DIBUJO — no se dibuja aquí: el sistema «el haz sobre el mundo»
    ///     llama a <see cref="DibujarElConjuro"/> después del mundo y antes de
    ///     la interfaz, y el motor (<see cref="Efectos.Conducto.Dibujar"/>)
    ///     pinta la boca, la corona y las siete capas.
    ///   · EL SONIDO EN LAZO, la luz y el temblor — leídos del perfil.
    ///
    /// HAY DOS POLARIDADES: <see cref="HazDeEfectosProyectil"/> (el haz del
    /// jugador) y <see cref="HazHostilDeEfectosProyectil"/> (el haz del
    /// jefe). El motor no sincroniza el indicador «hostil» de un proyectil:
    /// tiene que salir de sus valores por defecto, así que la polaridad va
    /// en la clase.
    /// </summary>
    public abstract class HazDeLaLibreria : ModProjectile
    {
        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        /// <summary>Si este haz golpea jugadores (jefe) o enemigos (jugador).</summary>
        protected abstract bool EsHostil { get; }

        private ConductaDeHaz _conducta;
        private SonidoEnLoop _lazo;
        private readonly Efectos.Trazo _trazo = new Efectos.Trazo();
        private bool _encendido;
        private float _reloj;

        /// <summary>La conducta que porta este haz.</summary>
        public ConductaDeHaz Conducta => _conducta;

        /// <summary>Si el conducto está disparando ahora mismo.</summary>
        public bool Encendido => _encendido;

        /// <summary>La envolvente con la que el haz baja la música (0 a 1).</summary>
        public float EnvolventeDeMusica { get; private set; }

        /// <summary>Si el perfil de este haz baja la música mientras vive.</summary>
        public bool BajaLaMusica => _conducta != null && _conducta.Perfil.BajaLaMusica;

        /// <summary>
        /// NACE UN HAZ DE LA LIBRERÍA. Solo lo llama la máquina que manda sobre
        /// el haz (el jugador que dispara, o el servidor para el jefe).
        /// «conducta» pasa a ser del proyectil: sus tiempos y su perfil se
        /// leen de aquí; no la reutilices después.
        /// </summary>
        public static Projectile Nacer<T>(IEntitySource fuente, Vector2 boca, float rumbo, int daño,
            float retroceso, int dueño, ConductaDeHaz conducta, int ancla = 0) where T : HazDeLaLibreria
            => Nacer(fuente, ModContent.ProjectileType<T>(), boca, rumbo, daño, retroceso, dueño, conducta, ancla);

        /// <summary>Lo mismo, con el tipo de proyectil ya resuelto (lo usan las
        /// armas de haz de la librería, que conocen el suyo).</summary>
        public static Projectile Nacer(IEntitySource fuente, int tipoDeHaz, Vector2 boca, float rumbo, int daño,
            float retroceso, int dueño, ConductaDeHaz conducta, int ancla = 0)
        {
            Type tipoDeConducta = conducta != null ? conducta.GetType() : typeof(ConductaIraDelGrimorio);
            int modelo = Efectos.Conducto.NumeroDe(tipoDeConducta);
            if (modelo < 0)
            {
                // Conducta que nadie registró al cargar el mod: se registra
                // aquí para que el haz pueda nacer (el registro de siempre
                // vive en SistemaDeHaces).
                modelo = Efectos.Conducto.Registrar((ConductaDeHaz)Activator.CreateInstance(tipoDeConducta));
            }
            float carga = conducta != null ? MathHelper.Clamp(conducta.Carga, 0f, 999f) : 0f;
            Projectile p = Projectile.NewProjectileDirect(fuente, boca, rumbo.ToRotationVector2(),
                tipoDeHaz, daño, retroceso, dueño, 0f, modelo + carga / 1000f, ancla);
            p.rotation = rumbo;

            // LECCIÓN v6.221: en un servidor dedicado tModLoader no guarda
            // «ai» al nacer un proyectil cuyo dueño no es el jugador local, y
            // el haz del jefe nace sin dueño local. Se escribe a mano, con
            // netUpdate: el reloj, la conducta y el ancla llegan siempre.
            p.ai[0] = 0f;
            p.ai[1] = modelo + carga / 1000f;
            p.ai[2] = ancla;
            p.netUpdate = true;

            HazDeLaLibreria haz = p.ModProjectile as HazDeLaLibreria;
            if (haz != null)
            {
                if (conducta == null) conducta = (ConductaDeHaz)Activator.CreateInstance(tipoDeConducta);
                conducta.Rumbo = rumbo;
                conducta.Boca = boca;
                haz._conducta = conducta;
                haz._conducta.Vincular(p);
            }
            return p;
        }

        public override void SetStaticDefaults()
        {
            // El conducto mide hasta 6000 px: nunca se descarta por estar
            // «fuera de pantalla».
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 7000;
        }

        public override void SetDefaults()
        {
            Projectile.width = 80;
            Projectile.height = 80;
            Projectile.tileCollide = false;
            Projectile.friendly = !EsHostil;
            Projectile.hostile = EsHostil;
            Projectile.penetrate = -1;
            Projectile.aiStyle = -1;
            Projectile.manualDirectionChange = true;
            Projectile.netImportant = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 6;
            Projectile.timeLeft = 3600;
        }

        /// <summary>Construye la conducta desde los datos del proyectil (la
        /// máquina que lo recibió por red llega por aquí).</summary>
        private void NacerLaConducta()
        {
            float numero = Projectile.ai[1];
            int modelo = (int)MathF.Floor(numero);
            _conducta = Efectos.Conducto.Crear(modelo) ?? new ConductaIraDelGrimorio();
            _conducta.Carga = (numero - modelo) * 1000f;
            _conducta.Rumbo = Projectile.rotation;
            _conducta.Boca = Projectile.Center;
            _conducta.Vincular(Projectile);
        }

        public override void AI()
        {
            if (_conducta == null) NacerLaConducta();
            PerfilDeHaz perfil = _conducta.Perfil;
            float tiempo = Projectile.ai[0];
            // EL FIN VIGENTE: el que dejó escrito el programa del tick
            // ANTERIOR. Las armas a ráfagas y a lunas reescriben su carga
            // dentro de CadaTick; si el apagado se mirara contra el fin
            // NUEVO, la luna que acababa nunca se apagaba (el Reloj de las
            // Dos Lunas se quedaba encendido entre luna y luna).
            float finVigente = _conducta.Carga + _conducta.Laser;

            _conducta.CadaTick();
            if (!_conducta.SigueVivo)
            {
                Projectile.Kill();
                return;
            }

            // LAS ARMAS A RÁFAGAS (v6.222): una conducta puede reescribir su
            // carga y su láser DENTRO de CadaTick. Los tiempos se releen
            // aquí para que la envoltura de ESTE tick ya use los nuevos.
            float carga = _conducta.Carga;
            float fin = carga + _conducta.Laser;

            Projectile.Center = _conducta.Boca;
            Projectile.rotation = _conducta.Rumbo;
            Projectile.velocity = _conducta.Rumbo.ToRotationVector2();

            if (!Main.dedServ && tiempo == 2f && carga > 0f && !string.IsNullOrEmpty(perfil.SonidoDeCarga))
            {
                // EL SONIDO DE LA CARGA — uno solo a la vez (MaxInstances 1).
                Efectos.Recursos.Sonar(new SoundStyle(perfil.SonidoDeCarga, SoundType.Sound)
                {
                    MaxInstances = 1,
                    Volume = 1f,
                }, Projectile.Center);
            }

            // EL APAGADO primero, contra el fin vigente. EL ENCENDIDO solo
            // DENTRO de la ventana: con el criterio viejo (tiempo >= carga)
            // el haz se reencendía en CADA tick de descanso de una ráfaga
            // (la Aguja del Cometa empujaba a su dueño ochenta veces por uso
            // en lugar de nueve, y sonaba y sacudía en cada una).
            if (_encendido && tiempo >= finVigente)
            {
                _encendido = false;
                _conducta.AlApagar();
            }
            if (!_encendido && _conducta.Laser > 0f && tiempo >= carga && tiempo < fin) Encender(perfil);

            // LA ENVOLVENTE DE TAMAÑO: nace en cero, tarda ~60 ticks en
            // abrirse del todo y se cierra en los últimos 60.
            float objetivo = EnvolventeDeTamaño(perfil, tiempo, carga, fin);
            _conducta.TamañoObjetivo = objetivo;
            _conducta.TamañoReal = MathHelper.Lerp(_conducta.TamañoReal, objetivo, 0.1f);
            EnvolventeDeMusica = Utils.GetLerpValue(carga - 15f, carga + 40f, tiempo, true)
                * Utils.GetLerpValue(fin + 50f, fin, tiempo, true);
            _reloj++;

            if (!Main.dedServ)
            {
                Luces(perfil, carga, fin);
                if (_encendido && perfil.SacudidaSostenida > 0f)
                    Pantalla.Sacudir(perfil.SacudidaSostenida, 0.4f, "HazDeLaLibreria-sostenido");
                if (_encendido && perfil.Polvo > 0
                    && tiempo % MathF.Max(1, perfil.CadaCuantoPolvo) == 0f)
                {
                    Efectos.Conducto.SembrarPolvo(RellenarTrazo(), perfil.Polvo, 2, 1.4f);
                }
                // v6.224 — LAS RUNAS DEL CONDUCTO (la carta: «pequeñas
                // partículas de polvo en su haz, pero que este polvo sean
                // diferentes runas muy pequeñas»): el haz encendido suelta
                // runas diminutas del abecedario, cada una con su lámina y su
                // color del tramo. Van a SU compás, más lento que el polvo
                // común: la runa se LEE, no llena el haz.
                if (_encendido && perfil.RunasDelConducto > 0
                    && tiempo % MathF.Max(1, perfil.CadaCuantoRuna) == 0f)
                {
                    for (int r = 0; r < perfil.RunasDelConducto; r++)
                        Efectos.Conducto.SembrarRuna(RellenarTrazo());
                }
                // v6.232 — EL POLVO DE LA IRA de los jefes: la brasa pequeña
                // y la estrellita del vacío, cada 3 ticks mientras dispara.
                if (_encendido && perfil.PolvoDeLaIra && tiempo % 3f == 0f)
                    PolvosDeLaIra.Sembrar(RellenarTrazo());
                if (tiempo == fin + 20f)
                {
                    // EL ÚLTIMO SUSPIRO: el haz se apaga con su golpe de aire.
                    Efectos.Recursos.Sonar(SoundID.Item34.WithPitchOffset(-0.4f), Projectile.Center);
                    LibreriaDeOndas.Kick(6f, 10);
                }
            }

            if (Main.netMode != NetmodeID.MultiplayerClient && tiempo % MathF.Max(1f, _conducta.SincroniaCada) == 0f)
                Projectile.netUpdate = true;

            Projectile.ai[0] = tiempo + 1f;
            Projectile.timeLeft = 10;
            SonidoDelLazo(perfil, tiempo, fin);

            if (tiempo > fin + 50f) Projectile.Kill();
        }

        private void Encender(PerfilDeHaz perfil)
        {
            _encendido = true;
            _conducta.AlEncender();
            if (Main.dedServ) return;
            // v6.58 — LA IGNICIÓN A CIEGAS: el golpe de cine SIN destello (ni
            // flash blanco ni baño de luz): el momento se lee por el movimiento.
            if (perfil.GolpeDeCine)
                LibreriaDeImpactos.GolpeDeCine(Projectile.Center, 1.25f, 6, suave: true, destello: false);
            if (perfil.SacudidaDeEncendido > 0f)
                Pantalla.Sacudir(perfil.SacudidaDeEncendido, 0.8f, "HazDeLaLibreria-encendido");
            if (!string.IsNullOrEmpty(perfil.SonidoDeEncendido))
            {
                Efectos.Recursos.Sonar(new SoundStyle(perfil.SonidoDeEncendido, SoundType.Sound)
                {
                    Volume = 0.95f,
                    MaxInstances = 1,
                }, Projectile.Center);
            }
            Projectile.netUpdate = true;
        }

        /// <summary>LA LUZ DEL CONDUCTO: la boca y dos puntos del haz, con el
        /// color que viaja por la paleta en este tick.</summary>
        private void Luces(PerfilDeHaz perfil, float carga, float fin)
        {
            float tiempo = Projectile.ai[0];
            if (tiempo <= carga - 10f || tiempo >= fin) return;
            Color luz = perfil.ColorEn(_reloj);
            float k = _conducta.TamañoReal;
            float r = luz.R / 255f, g = luz.G / 255f, b = luz.B / 255f;
            Vector2 donde = Projectile.Center, medio = Projectile.Center, lejos = Projectile.Center;
            if (_conducta.Camino == null || _conducta.Camino.Length < 2)
            {
                Vector2 dir = Projectile.rotation.ToRotationVector2();
                float tercio = perfil.Largo / 3f;
                medio = donde + dir * tercio;
                lejos = donde + dir * (tercio * 2f);
            }
            else
            {
                medio = Efectos.Conducto.PuntoEn(RellenarTrazo(), 0.33f);
                lejos = Efectos.Conducto.PuntoEn(RellenarTrazo(), 0.66f);
            }
            Lighting.AddLight(donde, r * 1.8f * k, g * 1.7f * k, b * 1.5f * k);
            Lighting.AddLight(medio, r * 1.4f * k, g * 1.3f * k, b * 1.1f * k);
            Lighting.AddLight(lejos, r * 1.0f * k, g * 0.9f * k, b * 0.8f * k);
        }

        /// <summary>EL LAZO: suena mientras el conductor vive; el volumen
        /// sigue al tamaño y el tono cae cuando el haz se apaga.</summary>
        private void SonidoDelLazo(PerfilDeHaz perfil, float tiempo, float fin)
        {
            if (string.IsNullOrEmpty(perfil.SonidoDelLazo) || Main.dedServ) return;
            if (_lazo == null)
            {
                _lazo = new SonidoEnLoop(new SoundStyle(perfil.SonidoDelLazo, SoundType.Sound)
                {
                    MaxInstances = 0,
                }, new ProjectileAudioTracker(Projectile).IsActiveAndInGame);
            }
            float volumen = 1.3f * Utils.GetLerpValue(0f, 0.05f, _conducta.TamañoReal);
            float tono = MathHelper.Lerp(-0.22f, -0.7f, 1f - Utils.GetLerpValue(fin + 60f, fin, tiempo, true));
            _lazo.PlaySound(() => Projectile.Center, () => volumen, () => tono);
        }

        /// <summary>LA COLISIÓN POR SILUETA: el objetivo toca el haz si
        /// algún tramo del conducto pasa a menos de su ancho real.</summary>
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (_conducta == null) return false;
            float tiempo = Projectile.ai[0];
            float carga = _conducta.Carga;
            float fin = carga + _conducta.Laser;
            if (tiempo <= InicioDelGolpe(_conducta.Perfil, carga) || tiempo >= fin + 10f) return false;
            float crece = EnvolventeDeTamaño(_conducta.Perfil, tiempo, carga, fin);
            Vector2 centro = targetHitbox.Center();
            float radio = MathF.Max(targetHitbox.Width, targetHitbox.Height) * 0.5f;
            return Efectos.Conducto.Toca(RellenarTrazo(), centro, radio, crece);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            _conducta?.AlGolpear(target);
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info)
        {
            _conducta?.AlHerirJugador(target);
        }

        public override void OnKill(int timeLeft)
        {
            _lazo?.StopSound();
        }

        /// <summary>El trazo de este frame, rellenado con los datos de la
        /// conducta (una sola instancia: no se aloca memoria).</summary>
        private Efectos.Trazo RellenarTrazo()
        {
            Efectos.Trazo t = _trazo;
            t.Perfil = _conducta.Perfil;
            t.Boca = _conducta.Boca;
            t.Rumbo = _conducta.Rumbo;
            t.Tiempo = Projectile.ai[0];
            t.Reloj = _reloj;
            t.TamañoReal = _conducta.TamañoReal;
            t.Carga = _conducta.Carga;
            t.Laser = _conducta.Laser;
            t.Camino = _conducta.Camino;
            t.BrumaDeBoca = _conducta.BrumaDelCirculo;
            t.CentroDelCirculo = _conducta.CentroDelCirculo;
            t.RadioDelCirculo = _conducta.RadioDelCirculo;
            return t;
        }

        /// <summary>El dibujo del haz: lo llama el sistema «el haz sobre el
        /// mundo» con el lote del mundo abierto. Dentro pinta el motor.</summary>
        internal void DibujarElConjuro()
        {
            if (Main.dedServ) return;
            if (_conducta == null) NacerLaConducta();
            if (Main.netMode == NetmodeID.MultiplayerClient && Projectile.owner != Main.myPlayer)
            {
                // ESTA MÁQUINA SOLO RECIBE EL HAZ (la IA corre en su dueño y
                // en el servidor): su boca y su rumbo son los sincronizados.
                _conducta.Boca = Projectile.Center;
                _conducta.Rumbo = Projectile.rotation;
                // Lo que solo depende del reloj (el perfil de cada fase, la
                // ráfaga que toca) lo rehace la conducta con el reloj recibido.
                _conducta.AlDibujarse();
                float tiempo = Projectile.ai[0];
                float carga = _conducta.Carga;
                _conducta.TamañoReal = EnvolventeDeTamaño(_conducta.Perfil, tiempo, carga, carga + _conducta.Laser);
            }
            Efectos.Trazo trazo = RellenarTrazo();
            Efectos.Conducto.Dibujar(trazo);
            _conducta.DibujarExtra(trazo);
        }

        /// <summary>LA ENVOLVENTE DE TAMAÑO: nace en cero, tarda la apertura
        /// del perfil en abrirse del todo y se cierra antes de apagarse.</summary>
        private static float EnvolventeDeTamaño(PerfilDeHaz perfil, float tiempo, float carga, float fin)
        {
            float apertura = MathF.Max(4f, perfil.Apertura);
            return MathF.Pow(
                Utils.GetLerpValue(carga - PreludioDeApertura(perfil), carga + apertura, tiempo, true)
                * Utils.GetLerpValue(fin + apertura, fin, tiempo, true), 3f);
        }

        /// <summary>Los ticks de envoltorio que preceden al encendido: el
        /// tercio de la apertura (mínimo 2, máximo 20).</summary>
        private static float PreludioDeApertura(PerfilDeHaz perfil)
            => MathF.Max(2f, MathF.Min(20f, MathF.Max(4f, perfil.Apertura) / 3f));

        /// <summary>El primer tick en que el conducto YA HIERE: al tercio de la
        /// apertura (la Ira: 20 ticks; un latigazo seco: casi al instante).</summary>
        private static float InicioDelGolpe(PerfilDeHaz perfil, float carga)
            => carga + PreludioDeApertura(perfil);

        public override bool PreDraw(ref Color lightColor) => false;

        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs,
            List<int> behindProjectiles, List<int> overPlayers, List<int> overWires)
        {
            // Encima de los jugadores: el conducto nace en la mano o en el
            // libro y atraviesa el mundo.
            overPlayers.Add(index);
        }
    }

    /// <summary>
    /// HazDeEfectosProyectil — EL HAZ DEL JUGADOR (la Ira del grimorio, la
    /// del arma de referencia y todos los haces de las armas de la librería).
    /// </summary>
    public class HazDeEfectosProyectil : HazDeLaLibreria
    {
        protected override bool EsHostil => false;
    }

    /// <summary>
    /// HazHostilDeEfectosProyectil — EL HAZ DEL JEFE (la Ira de un Ser
    /// Exterior con la que ataca Aethon Sellado). Golpea jugadores; su
    /// nombre en español es el que aparece en los mensajes de muerte.
    /// </summary>
    public class HazHostilDeEfectosProyectil : HazDeLaLibreria
    {
        protected override bool EsHostil => true;
    }
}
