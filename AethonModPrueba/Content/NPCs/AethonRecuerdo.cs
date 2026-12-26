using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.GameContent.Bestiary;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Systems;
using AethonModPrueba.Content.Projectiles.Jefes;

namespace AethonModPrueba.Content.NPCs
{
    /// <summary>
    /// AETHON, LA LUZ PRIMORDIAL — LA ENCARNACIÓN (v6.50.36).
    ///
    /// v6.50.79 — EL DIOS QUE NO SE DESPEDÍA (el fix del jefe fantasma:
    /// «al matar a Aethon este explota pero no desaparece, sigue
    /// presente y comienza a caer bajo el mapa en vez de desaparecer
    /// apenas muere»). CAUSA RAÍZ (decompile tML 2026.08): el flush del
    /// NPC por el cable vive DENTRO de NPC.UpdateNPC — que ARRANCA con
    /// «if (!active) return;» — así que el «NPC.netUpdate = true» que el
    /// cine de muerte ponía DESPUÉS de apagar al jefe era CÓDIGO MUERTO:
    /// el mensaje 23 (SyncNPC) JAMÁS salía y los clientes (el host de
    /// «Host & Play» incluido — su pantalla es un cliente) se quedaban
    /// con una COPIA VIVA del dios corriendo su propia IA de combate,
    /// sin correcciones del servidor, atravesando el mundo hasta caer
    /// bajo el mapa. LA MISMA ENFERMEDAD que GrimorioFuriaSistema curó
    /// en la v6.50.1 («sin el 23 explícito, los clientes conservaban un
    /// jefe congelado/invulnerable») — pero nadie la había aplicado AL
    /// CINE DE MUERTE. LA CURA TRIPLE: (1) LA DESPEDIDA DE VERDAD — el
    /// apagado del cine difunde el 23 A MANO (el patrón vanilla:
    /// SendData(SyncNPC) tras active=false — el msg 23 de un slot
    /// inactivo viaja a TODOS los clientes, verificado en el decompile);
    /// (2) LA MUERTE VIAJA — el cine escribe ai[0]=99/ai[1]=tickMuerte
    /// cada tick y el cliente ADOPTA la muerte en AI (contrato MP de la
    /// casa: los remotos ven la contracción y el estallido, no un jefe
    /// peleando contra nadie) con RED DE SEGURIDAD a 200 t (jamás un
    /// fantasma aunque se pierda un paquete); (3) el estallido final se
    /// parte en VISUAL (todas las máquinas: kick, truenos, polvo dorado)
    /// y AUTORIDAD (bola final, botín, manada disuelta) — el cliente ya
    /// no intenta dropear botín fantasma. El despawn sin presa y la
    /// manada reciben EL MISMO 23 explícito.
    ///
    /// v6.50.46 — LAS ARMAS QUE NO FUNCIONABAN (el fix que despertó tres
    /// ataques muertos) + EL ECLIPSE MUERE: la ronda de feedback sobre
    /// la v6.50.45 reveló que EL CORO, EL TELAR y EL DECRETO NUNCA
    /// HABÍAN FUNCIONADO — el estilo del proyectil vive en ai[0] y los
    /// tres lo SOBRESCRIBÍAN con sus propios datos (el ancla del coro,
    /// el centro del telar, el radio del decreto) en sus primeros
    /// ticks: el estilo moría, la IA y el render dejaban de matchear y
    /// el ataque quedaba INVISIBLE E INERTE («el jefe lo hace mal»,
    /// «no lo usa al cambio de fase» — el jefe se quedaba CLAVADO
    /// decretando un círculo que no existía). EL FIX: NADIE toca ai[0]
    /// jamás. Y el resto de la ronda: EL ANILLO DEL TIEMPO (cuatro
    /// relojes ×5.2 cayendo alrededor de la presa), EL TELAR TRAZA LA
    /// ESTRELLA (pentagrama/heptagrama de punta en punta — la figura
    /// que dibuja el jefe ES la jaula), EL VÓRTICE PRIMORDIAL (el
    /// relevo del eclipse: la galaxia de pernos que gira y colapsa —
    /// «la luz se apaga y solo brillan las balas, se ve mal, quitala»),
    /// LOS TAJOS MUEREN (las runas disparan abanicos de pernos) y LA
    /// GRAVEDAD DE VERDAD (el volteo es inmediato y real — el anuncio
    /// ya no miente).
    ///
    /// v6.50.45 — EL JEFE QUE SE ESFUMABA A MEDIAS LA INVOCACIÓN + LAS
    /// CINCO ARMAS DEL MOD EN SUS MANOS: «si el jefe es invocado y el
    /// jugador se mueve el jefe desaparece / a veces no termina de ser
    /// invocado y a veces desaparece» — CAUSA RAÍZ (decompilado de
    /// NPC.CheckActive, tML 2026.07.3.0): vanilla mata a CUALQUIER NPC
    /// cuyo timeLeft expire (NewNPC lo pone en 937 t) y SOLO lo refresca
    /// si un jugador vive dentro del rectángulo ±(sWidth/2+ancho,
    /// sHeight/2+alto) ≈ ±(1180, 760) px del NPC. El jefe nace 860 px
    /// SOBRE el jugador (FUERA del rectángulo VERTICAL desde el tick 1)
    /// y durante temblor+carrera (hasta 150+900 t desde la v6.50.43, que
    /// lo hizo invocable A CUALQUIER HORA) NO SE MUEVE NI SE ACERCA:
    /// timeLeft jamás se refresca → si la llegada dura más de 15,6 s el
    /// jefe MUERE EN SECRETO a media llegada (invocado cerca del
    /// mediodía llegaba; por la tarde/noche, moría — el «a veces» del
    /// usuario). EL FIX DOBLE: (1) CheckActive() devuelve false durante
    /// la LLEGADA y la MUERTE (el cine manda — vanilla no lo toca) y
    /// (2) el jefe escondido SIGUE AL JUGADOR cada tick (nace sobre TI,
    /// no sobre el punto del llamado). Y LAS ARMAS PEDIDAS: el jefe usa
    /// LOS PROYECTILES DE LOS BASTONES DEL MOD — EL RELOJ DE ARENA
    /// CÓSMICO GIGANTE (EST_RELOJ), EL CORO ESPECTRAL alrededor de la
    /// presa (EST_CORO), LA MANADA ASTRAL en camada — cazadores NPC de
    /// verdad: MENOS VIDA, MÁS LENTOS, EN MAYOR NÚMERO (EST_MANADA), EL
    /// TELAR DE CONSTELACIONES con el jefe CORRIENDO EN CÍRCULO alrededor
    /// del jugador y las estrellas CLAVÁNDOSE para atraparlo (EST_TELAR,
    /// fase 4+) y EL DECRETO DEL ECLIPSE en CADA CAMBIO DE FASE — el
    /// círculo MÁS GRANDE con cada fase y el jefe INMÓVIL todo el
    /// decreto (la ventana de escape del jugador).
    ///
    /// v6.50.42 — EL JEFE QUE NO APARECÍA MUERE AQUÍ (reproducido y
    /// verificado en servidor headless): la materialización BAJO el sol
    /// de la v6.50.41 usaba la matemática pantalla→mundo EN LA MÁQUINA
    /// QUE CORRE LA IA — en el servidor (host MP/dedicado) no hay
    /// pantalla (screenWidth=0, matrices identidad) y la posición salía
    /// (0, ~5500): FUERA DEL MUNDO — el jefe MORÍA al materializarse
    /// (tick 44 del climax, ANTES del fade), el espejo dejaba de verlo,
    /// soltaba el reloj… y el sol NO se quedaba fijo en el centro (los
    /// DOS síntomas de la .41, una sola causa). AHORA: PosicionBajoElSol
    /// es SEGURA en servidor (sobre el jugador — la cámara lo centra:
    /// «bajo el sol» es el cielo de SU pantalla), exacta en cliente,
    /// NUNCA enterrada (mínimo 300 px sobre el jugador) y NUNCA fuera
    /// del mundo (clamp a los límites).
    ///
    /// v6.50.41 — EL MEDIO DÍA DEL DESTELLO: «mejor quita la capa de
    /// oscuridad, no se ve nada bien, se ve horrible» (LA OSCURIDAD Y
    /// EL SOL NEGRO MUEREN — VeloLib borrada de raíz) + «el sol no se
    /// haga teletransportación… si está más allá del centro, un día
    /// completo avanza con noche completa, un nuevo día hasta el
    /// amanecer» (el bug de la v6.50.40: con el sol en la tarde, el
    /// aterrizaje se disparaba al INSTANTE y el sol saltaba HACIA
    /// ATRÁS; ahora la VENTANA de aterrizaje es [26999, 27001] y la
    /// carrera da la vuelta entera por la noche) + EL DESTELLO nace
    /// DEL SOL («un brillo que viene del mismo sol, centrado en el sol
    /// y difuminándose hacia los bordes hasta ser transparente») y
    /// Aethon NO NACE DEL CENTRO del sol: se materializa BAJO él.
    ///
    /// v6.50.37 — MÁS GRANDE Y LA LLEGADA DEFINITIVA (EL MEDIO DÍA DE
    /// LA OSCURIDAD): «has que sea mas grande el jefe… cuando Aethon
    /// aparece el mundo debe temblar… si es de noche se hace de dia y
    /// si es de dia el tiempo avanza hasta que el sol quede centrado…
    /// destellos de luz aparecen en el cielo… el sol brilla con
    /// intensidad y de ahi aparece Aethon…».
    ///
    /// Petición del usuario: «el jefe se ve feo, intenta mejorar por
    /// código… ese jefe se supone que es Aethon, creo que en vez de
    /// hacerlo una sierpe, mejor hacerlo una luz brillante, el jefe es
    /// una potente luz que ataca al jugador con ataques devastadores».
    ///
    /// LA SIERPE MUERE (v6.50.19→35: seis versiones de hueso). Si el
    /// jefe ES Aethon y Aethon ES la Luz Primordial — ¿por qué esconder
    /// la luz dentro de un esqueleto? EL JEFE ES LA LUZ MISMA: un SOL
    /// VIVO que flota sobre el mundo y lo castiga con ataques de luz.
    ///
    /// · EL CUERPO: UN SOLO NPC (la cadena de 68 vértebras MUERE —
    ///   AethonSierpeCuerpo/AethonSierpeCola borrados del mod). Esfera
    ///   pura: no hay anatomía que pueda verse fea — hay FENÓMENO.
    /// · EL ARTE (100% código, la técnica de la casa): EL NÚCLEO blanco
    ///   pulsante + EL HALO dorado + LOS RAYOS RADIALES rotando lento +
    ///   LAS DOS CORONAS DE PERLAS (órbitas elípticas de blooms — el
    ///   efecto 3D de Saturno) + LAS CHISPAS orbitantes + LA ESTELA del
    ///   destello. Todo aditivo: la luz no tiene silueta, tiene brillo.
    /// · LA IA — LA LUZ ATACA CON TODO (devastador, decretado):
    ///   - EL JUICIO DE LUZ: columnas de luz que CAEN DEL CIELO sobre
    ///     las posiciones PREDICHAS (el proyectil se telegrafea solo:
    ///     cae lento 45 t — la línea de luz — y luego ACELERA a 52).
    ///   - EL RAYO PRIMORDIAL: el arco PerlinBolt GRUESO boca→presa con
    ///     lluvia densa de pernos (heredero del aliento de la sierpe).
    ///   - LA NOVA: contracción telegrafiada y ESTALLIDO en anillos con
    ///     huecos — hay que BUSCAR EL HUECO (el anuncio lo dice).
    ///   - LA CRUZ DE LUZ (fase 3+): cuatro chorros de pernos girando —
    ///     la cruz que barre la arena.
    ///   - EL DESTELLO: la embestida a velocidad luz con línea guía
    ///     (heredera del ram: cadena 2-3 desde ángulos nuevos).
    ///   - EL ECLIPSE (fase 4+): LA LUZ SE APAGA — el núcleo se oscurece,
    ///     la atracción tira de ti hacia el cuerpo muerto y SOLO LAS
    ///     BALAS BRILLAN (bullet hell lento); al final, EL REGRESO: la
    ///     luz VUELVE con una nova gratis.
    ///   - LA ROTACIÓN heredada (v6.50.34): NUNCA el mismo ataque dos
    ///     veces — la luz es impredecible.
    ///   - EL ANTI-CAMPING heredado: presa quieta → el flotar se corta.
    /// · LAS FASES (los umbrales de siempre): P1 POLVO ESTELAR (juicio
    ///   + rayo) · P2 NEBULOSA (+nova) · P3 GRAVEDAD (+cruz, +destello,
    ///   el volteo) · P4 AGUJERO NEGRO (+eclipse, las runas recuerdan)
    ///   P5 RECONOCIMIENTO (la furia: TODO + El Recordar + cadenas).
    /// · LA LLEGADA: ColaSierpeSky (el cielo de la casa) ahora pinta EL
    ///   CIELO SE ENCIENDE — resplandor creciente + columnas lejanas +
    ///   la ventana del núcleo (el mismo contrato de lote del fondo).
    ///
    /// LO QUE VIVE DE LA SIERPE: el drop (La Forma Ascendida + esencia
    /// + 250 shards), la barra de jefe con icono (regenerado: EL SOL),
    /// el cine de muerte (ahora: LA CONTRACCIÓN y el estallido final),
    /// el contrato MP (ai[0]/ai[1]/ai[2]/ai[3]), las runas, el volteo
    /// de gravedad, la predicción adaptativa y la paciencia dinámica.
    /// </summary>
    // v6.244 — YA NO ES JEFE (la letra: «el jefe de Aethon Recuerdo quitalo
    // de Jefe, el único jefe será Aethon Sellado; déjalo dentro del código
    // que será usado para otra cosa más tarde»). Las tres formas pierden SU
    // [AutoloadBossHead] y SU cabeza: sin cabeza registrada Terraria no pinta
    // ni la barra de vida ni el icono (la barra común exige un índice de
    // cabeza ≠ −1 — leído en el IL de este tModLoader: CommonBossBigProgressBar
    // .ValidateAndCollectNecessaryInfo). TODO lo demás sigue vivo: la IA, la
    // banda sonora, el botín, los llamados, la crónica y la puerta del 100.
    public partial class AethonRecuerdo : ModNPC
    {
        // v6.51.1 — LA CABEZA GARANTIZADA (historia): las tres clases llevaron
        // SU [AutoloadBossHead] y esta override de slot para que la barra de
        // vanilla viviera en el fusionado y el gemelo oscuro. v6.244: la
        // cabeza y la override se retiraron (arriba).
        // === LOS ESTADOS DE LA LUZ ===
        private const int EST_NACIENDO = 0;     // el cielo se enciende
        private const int EST_FLOTAR = 1;       // la órbita serena
        private const int EST_JUICIO = 2;       // LAS COLUMNAS DEL CIELO
        private const int EST_RAYO = 3;         // el arco primordial
        private const int EST_NOVA = 4;         // la contracción y el estallido
        private const int EST_CRUZ = 5;         // los cuatro chorros girando
        private const int EST_DESTELLO = 6;     // la embestida a velocidad luz
        private const int EST_VORTICE = 7;      // v6.50.46 — EL VÓRTICE PRIMORDIAL (el eclipse MURIÓ: «la luz se apaga y solo brillan las balas, se ve mal, quitala»)
        private const int EST_RELOJ = 8;        // v6.50.45 — EL RELOJ DE ARENA GIGANTE
        private const int EST_CORO = 9;         // v6.50.45 — EL CORO ESPECTRAL
        private const int EST_MANADA = 10;      // v6.50.45 — LA MANADA ASTRAL (camada)
        private const int EST_TELAR = 11;       // v6.50.45 — EL TELAR (el círculo veloz)
        private const int EST_DECRETO = 12;     // v6.50.45 — EL DECRETO DEL ECLIPSE (cambio de fase)
        private const int EST_ESTALLIDO = 13;   // v6.50.53 — EL ESTALLIDO RADIANTE (la imagen del usuario: el punto de luz que ARDE y lo arrasa todo — 60 t de recogida telegrafiada y la explosión de 360° con rayos, anillo segmentado, cruz y chispas)
        private const int EST_DANZA = 14;      // v6.50.54 — LA DANZA SOLAR (la investigación EoL: SUN DANCE — la rueda de rayos del dios girando sobre la presa, el ataque que un dios-sol DEBÍA tener)
        private const int EST_LANZAS = 15;     // v6.50.54 — LAS LANZAS ETERNAS (ETHEREAL LANCE: la luz sembrada DETRÁS de tu carrera, telegrafiada y translúcida hasta volar — castiga la línea recta)
        private const int EST_CORONA = 16;     // v6.50.54 — LA CORONA ETERNA (EVERLASTING RAINBOW: el anillo de 14 plumas prismáticas espiralando alrededor de la presa)
        private const int EST_SOL = 17;       // v6.50.57 — EL SOL DEL DIOS (el ataque especial: el jefe SE CONVIERTE en sol — la asunción — y LUEGO LO LANZA a la presa: persiga lenta + gravedad + la GIGANTE ROJA que estalla en luz, bruma y formas)
        // v6.95 — LOS TRES HACES DEL DIOS (la letra: «su ataque [el Renglón
        // Final] es bueno para darselo al jefe pero en vez de 3 hazes de
        // luz, que sean 6 y que este posicionado de forma pareja, giren a
        // su alrededor, tambien hay que darle al jefe el Rayo concentrado
        // 2 como ataque definitvo, y tambien darle la mirada del eterno
        // como ataque medio raro») — TODO sobre Efectos.Haces, la librería de
        // haces de la casa: el filo rgb=0 EXACTO también para el dios.
        private const int EST_RENGLONES = 18; // v6.95 — LOS SEIS RENGLONES DEL DIOS (SEIS barras de tinta cada 60°, GIRANDO alrededor del jefe — la rueda del Renglón Final)
        private const int EST_RC2 = 19;       // v6.95 — EL RAYO CONCENTRADO DEL DIOS (EL ATAQUE DEFINITIVO: la carga del conjuro y el cono que barre — la firma que abre LA FURIA)
        private const int EST_MIRADA = 20;    // v6.95 — LA MIRADA DEL DIOS (el ataque MEDIO RARO: el MISMO rayo de La Mirada del Eterno girado contra el portador — peso 1: el ojo se abre POCO)
        // v6.104 — LA COREOGRAFÍA NUEVA (la letra: «cambia toda la
        // coreagrafia de los jefes y mejora sus ataques»): LA MIRADA
        // asciende a ATAQUE COMÚN de la fase 1, nace LA MIRADA QUE CAE
        // DEL CIELO (la rejilla 6V+6H de la fase 2) y EL RAYO DE PRUEBA
        // C llega a la fase 3 con su Ley DE LOS DOS ANTERIORES.
        private const int EST_MIRADA_CIELO = 21; // v6.104 — LA MIRADA QUE CAE DEL CIELO (la rejilla del ojo: 6 haces VERTICALES + 6 HORIZONTALES cayendo del cielo, girando en diagonal y RELANZÁNDOSE)
        private const int EST_PRUEBAC = 22;     // v6.104 — EL RAYO DE PRUEBA C DEL DIOS (la Ley de la fase 3: SIEMPRE que los ataques anteriores se hayan lanzado 2+ veces — el conducto onírico de los seis soles)
        private const int EST_VEREDICTO = 23;   // v6.113 — EL HAZ DEL VEREDICTO (EL FARO DEL DIOS: la carga del radar que ESCRIBE el barrido completo y luego el haz de 2.400 px girando a través de la arena — el compás de los haces lo saca cada 2-4 ataques)
        protected const int EST_MURIENDO = 99;    // la contracción final

        // === v6.50.117 — LA FUSIÓN DE LOS GEMELOS DEL RECUERDO (la letra:
        //     «el primer jefe que llegue a 1000 queda orbitando al que
        //     sobrevive y además NO se le puede hacer daño, cuando ambos
        //     lleguen a 1000, los dos jefes se fusionan en uno solo, ese
        //     sería más fuerte con ataques más vistosos») ===
        /// <summary>LA VIDA DE LA FUSIÓN: al caer aquí, el fragmento entra en órbita.</summary>
        public const int VidaFusion = 1000;
        internal const int EST_ORBITANDO = 90;    // a mil: gira alrededor del hermano, INTOCABLE
        internal const int EST_FUSIONANDO = 91;   // ambos a mil: LA CINEMÁTICA (200 t) y el nacimiento del Recuerdo Completo

        // === v6.50.120 — LA CORREA DEL DUELO (la letra: «los jefes se
        //     alejan mucho del jugador»): el LÍMITE ABSOLUTO de la
        //     distancia a la presa — NINGÚN estado de combate deja al
        //     dios más lejos que esto (el empuje de retorno vive en AI,
        //     justo tras el switch de estados). ===
        internal const float CORREA_DUENO = 820f;

        // === v6.50.121 — EL DÚO HOSTIGA (la letra: «sus IAs deben
        //     atacar juntas y crear una coreografía perfecta»):
        //     mientras un gemelo tiene el batón (TurnoAtaque) con su
        //     ataque grande, el otro NO descansa — cada estos ticks
        //     suelta una RÁFAGA DE APOYO ligera desde su órbita. El
        //     plato fuerte sigue siendo uno a la vez (el batón manda),
        //     pero NUNCA hay un gemelo inactivo. ===
        internal const int TICKS_APOYO_DUO = 110;

        // === LA ENTRADA — v6.50.52 — LA LETRA NUEVA: «el jefe no aparece,
//     además demora mucho la animación del suelo temblando y todo eso /
//     la presentación debe durar hasta que el sol llegue al centro, LUEGO
//     APARECE EL JEFE» — los CINCO actos de la .51 (180+150+carrera+120+90)
//     se comían 10-20 s de cine antes de ver un solo jefe. Ahora DOS
//     actos, nada más:
//       9  LA PRESENTACIÓN — la lluvia de luz en TODO el cielo (solo
//          color luz) + el temblor creciendo + LA CARRERA del reloj
//          bidireccional, TODO JUNTO desde el tick 1: la presentación ES
//          la carrera — dura exactamente lo que tarda el sol en llegar
//          al centro (mínimo 75 t — v6.50.121: la mitad, para que
//          respire) y la luz permanece
//          INVISIBLE («LUEGO aparece el jefe»). EL PARACAÍDAS a los
//          285 t (v6.50.121: la mitad — apertura más ágil): si cualquier
//          cosa mete el sol, la IA lo posa a mano —
//          el jefe APARECE SIEMPRE (la cura del «no aparece»);
//       10 EL APARECER (40 t — v6.50.121: la mitad): el sol YA está en
//          el centro: EL PILAR
//          cae, EL DESTELLO nace del sol y la luz SE MATERIALIZA dentro
//          del pilar (fade 24 t) bajando a su órbita de pelea — y a
//          PELEAR. ===
public const int SUB_PRESENTA = 9;      // la presentación: la lluvia + el temblor + la carrera (el jefe INVISIBLE)
public const int SUB_APARICION = 10;    // el sol en el centro: el pilar + el destello + la luz APARECE

        // === EL ESTADO DEL MUNDO (el espejo de AethonLlegadaSistema lo
        //     sincroniza en TODAS las máquinas leyendo ai[] — el servidor
        //     lo escribe aquí, cada cliente lo reconstruye) ===

        /// <summary>El sub-estado de LA LLEGADA (0 = no está llegando).</summary>
        public static int SubLlegada = 0;

        /// <summary>EL TIEMPO CORRE: ModifyTimeRate acelera el día (la carrera al mediodía).</summary>
        public static bool TiempoCorriendo = false;

        /// <summary>EL TIEMPO CONGELADO: el sol clavado en el centro del cielo.</summary>
        public static bool TiempoCongelado = false;

        /// <summary>v6.50.117 — EL BATÓN DE LOS GEMELOS: el índice del NPC
        /// que tiene la palabra (−1 = nadie): los dos NUNCA ejecutan un
        /// ataque grande a la vez — el que ataca TOMA el batón y el otro
        /// reposiciona suave en su órbita hasta que se lo devuelva.</summary>
        internal static int TurnoAtaque = -1;

        /// <summary>v6.50.117 — LA FUSIÓN DECRETADA (compartida por el par):
        /// la cinemática vive UNA sola vez — el gemelo de MENOR whoAmI la
        /// decreta (solo la AUTORIDAD) y ambos la corren.</summary>
        internal static bool FusionDecretada = false;

        /// <summary>
        /// LA POSICIÓN DEL SOL EN EL CIELO (espacio del fondo) — LITERAL
        /// del decompile de Main.DrawSunAndMoon (2026.07): x avanza lineal
        /// con el tiempo (de −sunW a totalWidth+sunW a lo largo del día) e
        /// y cabalga una PARÁBOLA (250 px de caída desde bgTopY+180 en el
        /// alba hasta el cenit del mediodía y de vuelta al ocaso). Con el
        /// tiempo CONGELADO en el mediodía exacto (time=27000) degenera a
        /// x = totalWidth·0.5 (el centro EXACTO de la pantalla) e y =
        /// bgTopY + 180 — y durante LA CARRERA sigue al sol en su barrida
        /// (la ventana del cielo LO PERSIGUE). bgTopY (interno de Main) se
        /// replica: worldSurface·16 − screenPosition.Y + 16. Para espacio
        /// de PANTALLA: transformar con Main.BackgroundViewMatrix.EffectMatrix.
        /// </summary>
        public static Vector2 PosicionSolEnCielo()
        {
            float solW = 80f;
            try { solW = Terraria.GameContent.TextureAssets.Sun.Value.Width; }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonRecuerdo", exRegistro); }
            double t = Main.dayTime ? Math.Max(0.0, Math.Min(Main.dayLength, Main.time)) : Main.dayLength * 0.5;
            float x = (float)(t / 54000.0 * (Main.screenWidth + solW * 2f)) - solW;
            double parab = t < 27000.0
                ? Math.Pow(1.0 - t / 54000.0 * 2.0, 2.0)
                : Math.Pow((t / 54000.0 - 0.5) * 2.0, 2.0);
            float bgTopY = (float)((int)Main.worldSurface * 16) - Main.screenPosition.Y + 16f;
            float y = bgTopY + (float)(parab * 250.0) + 180f;
            return new Vector2(x, y);
        }

        protected int _estado = EST_NACIENDO;
        protected int _tickEstado = 0;
        private bool _nacio = false;
        private int _subLlegada = SUB_PRESENTA;   // v6.50.49 — LA PRESENTACIÓN de la Emperatriz

        // === EL RAYO (heredero del aliento: 1 carga · 2 fuego) ===
        private int _rayo = 0;
        private int _tickRayo = 0;

        // === LA ROTACIÓN (v6.50.34 — la luz nunca repite) ===
        protected int _ultimoAtaque = 0;          // 0 ninguno · 1 juicio · 2 rayo · 3 nova · 4 cruz · 5 destello · 6 eclipse
        private int _cadenasDestello = 0;       // cuántos destellos lleva la cadena
        private float _angDestello = 0f;        // el rumbo del destello (viaja en ai[3])

        // === EL ANTI-CAMPING (heredado) ===
        private int _ticksPresaQuieta = 0;

        // === LA MEMORIA DE LA PRESA (v6.50.44 — la predicción con
        //     pasado): un anillo de las últimas 8 posiciones — la luz
        //     no lee tu velocidad de AHORA, lee tu RITMO (y castiga la
        //     línea recta, no el quiebre honesto) ===
        private Vector2[] _memPresa = new Vector2[8];
        private int _idxMem = 0;
        private bool _memLlena = false;

        // === LA ESTELA MINADA DEL DESTELLO (v6.50.44): una mina por
        //     cruzamiento — el punto por el que VOLVISTE ya no es seguro ===
        private bool _minaPuesta = false;

        // === v6.50.54 — EL COMPÁS DEL ESTALLIDO (la frecuencia pedida: «1 vez
        //     en la fase 1, 2 veces en la fase 2 y ser un poco más grande, y
        //     en la fase 3 debe hacerla cada un número de veces aleatorio
        //     entre 1 a 9 ataques de otro tipo»): P1/P2 gastan un PRESUPUESTO
        //     por fase (1 y 2 usos); P3+ lo FUERZA un contador aleatorio 1-9
        //     que se RE-TIRA tras cada estallido) ===
        // (v6.210 — _ataquesDesdeEstallido, _proximoEstallidoEn y
        //  _estallidosUsadosEnFase MURIERON con el compás del estallido:
        //  la nueva coreografía lo mete en el pool de cada fase.)
        private float _proximaExplosion = 60f;    // viaja en ai[3]: el tick de la PRÓXIMA explosión (el telegrafo del cliente)

        // === v6.50.57 — LA COREOGRAFÍA DEL DIOS (la mejora de IA pedida:
        //     «investiga jefes de otros mods que sean similares o dioses,
        //     y crea una coreografia con nuestro jefe» — la cadena de la
        //     Emperatriz: los ataques se pasan el turno SIN volver a la
        //     órbita) y LA MEMORIA DOBLE (nunca el mismo plato NI el de
        //     atrás) ===
        private readonly int[] _coreoCola = new int[6];
        protected int _coreoLargo = 0;
        private int _ataquesDesdeCoreo = 0;
        // (v6.210 — _proximoCoreoEn MURIÓ: la cadencia de la danza-cadena
        //  se tira AL VUELO en cada elección — Main.rand.Next(6,9), o
        //  (4,6) en la furia — véase ElegirAtaque.)

        // === v6.113 — EL COMPÁS DE LOS HACES (la letra: «mejora los
        //     hazes del jefe, y añade nuevos hazes y mas seguido»):
        //     cada 2-4 ataques de OTRO tipo, UN HAZ SALE — la carta de
        //     haces de la fase (Mirada · Renglones · Rejilla · Sueño ·
        //     Veredicto) barajada con la memoria doble de la casa ===
        // (v6.210 — _ataquesDesdeHaz y _proximoHazEn MURIERON con el
        //  compás de los haces: la nueva coreografía los mete en el pool
        //  de cada fase con su peso.)
        protected int _anteultimoAtaque = 0;

        // === v6.50.60 — EL ATAQUE ESPECIAL DE CADA FASE (la letra:
        //     «intenta que el jefe tenga en cada fase un ataque especial»
        //     — la cura del «no hace nada de lo que tiene que hacer»):
        //     cada fase del dios tiene SU firma — y la firma ABRE la fase
        //     (el PRIMER ataque tras el decreto ES el especial, siempre):
        //       P1 · EL SOL DEL DIOS (también APERTURA de la pelea — el
        //            ataque pedido en .57 sale EN CADA combate, YA)
        //       P2 · LA CATEDRAL DEL TIEMPO (el reloj permanente de .59)
        //       P3 · EL TELAR DE CONSTELACIONES (la jaula estrella)
        //       P4 · EL VÓRTICE PRIMORDIAL (la galaxia que colapsa)
        //       P5 · LA CORONA ETERNA (el prisma de la furia) ===
        private int _especialPendiente = -1;

        // v6.104 — LA LEY DE LOS DOS ANTERIORES (la letra: «para la fase
        //     3 se usara el rayo de prueba C un ataque que se usara
        //     siempre que se lancen al menos 2 veces los ataques
        //     anteriores en la fase 3»): el contador de ATAQUES
        //     PREVIOS (Mirada · Renglón Final · Mirada del Cielo)
        //     lanzados en la fase 3 — al llegar a 2, el RAYO DE PRUEBA C
        //     sale SIEMPRE (y el contador se re-arma para la próxima).
        // (v6.210 — _previosP3 MURIÓ con la ley de los dos anteriores: la
        //  nueva coreografía mete EL SUEÑO en el pool de la fase 3+.)

        // === LAS RUNAS (heredadas de la sierpe). EL VOLTEO DE GRAVEDAD
        //     MURIÓ en la v6.50.57 (la letra: «eso que hace el jefe de
        //     cambiar la gravedad tiene que dejar de hacerlo») — el suelo
        //     vuelve a ser tuyo PARA SIEMPRE ===
        private int _tickRunas = 0;

        // === v6.50.46 — EL TELAR: EL TRAZO DE LA ESTRELLA (qué punta
        //     visita el jefe y cuánto lleva en la pierna del salto) ===
        private int _telarPaso = 0;
        private int _tickPierna = 0;

        // === LA FASE (los umbrales de siempre) ===
        protected int Phase = 1;

        /// <summary>
        /// v6.50.59 — LA FASE PÚBLICA: el RELOJ PERMANENTE de fase 2 la
        /// lee (el reloj vive mientras la fase 2 viva — el ataque que dura
        /// TODA la fase, la letra de la decimasexta ronda).
        /// </summary>
        internal int FasePublica => Phase;

        /// <summary>v6.50.59 — el whoAmI del RELOJ PERMANENTE de la fase 2 (−1 = sin reloj).</summary>
        private int _relojPermanente = -1;

        /// <summary>LA FURIA: la fase final es MÁS RÁPIDA en todo.</summary>
        protected bool Furia => Phase >= 5;

        // === v6.50.117 — LOS GEMELOS DEL RECUERDO: los anclajes que
        //     AethonRecuerdoOscuro (la mitad oscura) y AethonRecuerdoCompleto (el
        //     recuerdo completo) re-escriben — la IA de la luz queda
        //     INTACTA para el jefe original ===

        /// <summary>¿Este dios corre LA LLEGADA? (el gemelo oscuro NUNCA:
        /// no toca Main.time ni la coreografía — el reloj es del de luz).</summary>
        protected virtual bool HaceLlegada => true;

        /// <summary>¿Inunda el mundo con su luz? (el sol moribundo del gemelo NO ilumina).</summary>
        protected virtual bool Ilumina => true;

        /// <summary>LA PALETA DEL SOL: el gemelo la viste de negro y morado profundo.</summary>
        protected virtual Color PaletaOro => OroLuz;
        /// <summary>El velo/segunda corona (la nota oscura de la paleta).</summary>
        protected virtual Color PaletaVioleta => VioletaLuz;
        /// <summary>EL NÚCLEO (el corazón del sol).</summary>
        protected virtual Color PaletaNucleo => NucleoBlanco;

        /// <summary>La paleta de los PERNOS del dios (viaja en ai[1]: 0/1 =
        /// luz balística/guiada · 2/3 = oscuridad): el gemelo escupe lluvia oscura.</summary>
        protected virtual float PaletaPer => 0f;

        /// <summary>v6.50.119 — EL CUERPO GIGANTE (la letra: «además los
        /// jefes son pequeños, hacer que sean mas grande, al menos un 150%
        /// mas grande»): TODO el sol de código crece ×2.5 (un 150% MÁS
        /// grande): el núcleo 130→325, el velo 540→1350, el halo 295→737,
        /// las coronas y las chispas con él — y las órbitas del duelo
        /// escalan con el cuerpo. El OSCURO hereda (la misma mitad) y
        /// EL RECUERDO COMPLETO nace YA gigante (la fusión no se
        /// encoge: su disco del eclipse lo lee también).</summary>
        protected virtual float EscalaCuerpo => 2.50f;

        /// <summary>¿Es EL RECUERDO COMPLETO (la fusión)? Sin hermano, sin
        /// órbita — y con SU moveset propio.</summary>
        protected virtual bool EsFusion => false;

        /// <summary>El TIPO NPC del hermano (0 = no tiene: el fusionado).</summary>
        protected virtual int TipoHermano => ModContent.NPCType<AethonRecuerdoOscuro>();

        /// <summary>¿Los fondos de fase callan? (el ÚLTIMO ALIENTO del
        /// fusionado: la despedida no dispara).</summary>
        protected virtual bool SilencioFinal => false;

        /// <summary>LOS ESTADOS PROPIOS DEL FUSIONADO (los ≥30): el switch
        /// de la base se los pasa — devuelve false si no lo conoce.</summary>
        protected virtual bool EstadoFusionado(int estado, Player target) => false;

        // === LA ÓRBITA DE FLOTACIÓN ===
        private float _angOrbita = -MathHelper.PiOver2;
        private int _sentidoOrbita = 1;

        // === EL CINE DE MUERTE ===
        protected bool _muriendo = false;
        private int _tickMuerte = 0;
        protected bool _yaDropeo = false;

        // === v6.50.117 — LA FUSIÓN: el estado del par de gemelos ===
        private bool _fusionando = false;       // órbita o cine activos (el guard de CheckDead)
        private float _angHermano = 0f;         // el ángulo de la órbita alrededor del hermano
        private int _hermanoIdx = -1;           // el cache del hermano (refresco cada 30 t)
        private int _ticksBuscaHermano = 0;     // el reloj del cache
        private int _tickApoyoDuo = 0;          // v6.50.121 — el reloj de la RÁFAGA DE APOYO del dúo

        // === LA PALETA DE LA LUZ PRIMORDIAL ===
        private static readonly Color OroLuz = new(255, 240, 190);
        private static readonly Color VioletaLuz = new(196, 150, 255);
        private static readonly Color NucleoBlanco = new(255, 252, 240);

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 1;

            // === v6.51.4 — LA POSE DEL BESTIARIO (la letra: «los jefes
            //     no tiene sprite en el bestiario»). LA CAUSA (cazada al
            //     IL del UnlockableNPCEntryIcon): el bestiario dibuja al
            //     dummy con screenPos=Zero y su Center YA en coordenadas
            //     de la caja — pero ESTE PreDraw mide con
            //     Main.screenPosition (el del MUNDO: en el menú vale lo
            //     que la última partida dejó) → el sol de código caía
            //     donde quería y la casilla quedaba VACÍA; y de propina
            //     la danza de lotes (End → aditivo → ReabrirLoteVanilla)
            //     devolvía un lote con parámetros del MUNDO a mitad de
            //     la UI. LA CURA VANILLA: NPCBestiaryDrawOffset con
            //     CustomTexturePath — el icono dibuja LA POSE (el arte
            //     del dios destilado en miniatura por
            //     tools/gen_poses_bestiario_v6514.py) y JAMÁS llama a
            //     DrawNPCDirect (el PreDraw ya no corre en el catálogo). ===
            NPCID.Sets.NPCBestiaryDrawOffset[Type] =
                new NPCID.Sets.NPCBestiaryDrawModifiers()
                {
                    CustomTexturePath = "AethonModPrueba/Content/NPCs/AethonRecuerdo_PoseBestiario",
                    Scale = 0.30f,          // la cuadrícula: ~34 px de dios
                    PortraitScale = 0.95f,  // el retrato: el sol entero
                };
        }

        public override void SetDefaults()
        {
            // v6.50.119 — EL CUERPO GIGANTE (la letra: «además los jefes
            // son pequeños, hacer que sean mas grande, al menos un 150%
            // mas grande»): la hitbox pasó de 220 a 550 px (×2.5 — un 150%
            // MÁS grande: 34 tiles de sol). El dibujo creció con ella
            // (EscalaCuerpo en el PreDraw) y TODAS las órbitas también
            // (para no envolver a la presa en el reposo).
            NPC.width = 550;
            NPC.height = 550;
            NPC.damage = 120;    // TOCAR LA LUZ quema (devastador, decretado)
            NPC.defense = 50;
            NPC.lifeMax = 2_400_000;
            NPC.HitSound = SoundID.NPCHit52;    // el golpe de energía
            NPC.DeathSound = SoundID.NPCDeath55;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;   // la luz atraviesa el mundo
            // v6.244 — EL RECUERDO YA NO ES JEFE, pero «boss» se queda en true
            // como ETIQUETA INTERNA de «entidad de clase jefe»: 32 reglas del
            // mod la leen (la XP de jefe, la crónica del Testigo, el festín de
            // las Fauces, el hambre que suelta su muerte y — la más importante
            // — la inmunidad de los jefes a los efectos de ejecución y
            // arrastre de los proyectiles). Ponerlo en false rompería la
            // pelea; lo que ve el jugador (barra e icono) se quita con la
            // cabeza, arriba. El texto AethonRecuerdo_Head_Boss.png se queda
            // en el mod para cuando la forma vuelva a usarse.
            NPC.boss = true;
            NPC.npcSlots = 30f;
            NPC.aiStyle = -1;
            NPC.netAlways = true;
            // v6.210 — LA BANDA NUEVA (la carta: «crea nueva banda sonora
            // para el debe ser epica con varios instrumentos, debe ser una
            // banda sonora en loop y debe durar al menos 3 minutos»): la
            // Luna de vanilla (Boss5) MUERE — AethonRecuerdo.ogg (201,6 s,
            // 20 instrumentos, bucle, −14,2 LUFS — tools/qc_musica_recuerdos_
            // v6210.py la controló entera). La heredan el gemelo oscuro y el
            // fusionado (no la sobreescriben).
            Music = MusicLoader.GetMusicSlot(Mod, "Music/AethonRecuerdo");
            SceneEffectPriority = SceneEffectPriority.BossHigh;
            // v6.217 — INMUNE A LA QUEMADURA DEL VACÍO (la carta: «La forma
            //     eterna y el aura del vacío no deben afectar ni a Aethon
            //     Sellado ni a Aethon Recuerdo, ellos deben ser inmunes a
            //     quemadura del vacío»). El aura lo marcaba como a
            //     cualquier enemigo: dentro del radio cobraba el daño por
            //     cercanía y, al salir, sus 5 s de fuego solos cobraban el
            //     1 % de la vida MÁXIMA por medio segundo. La inmunidad es
            //     LA de vanilla (NPC.buffImmune — NPC.AddBuff la respetó
            //     desde siempre) y nace aquí, después de que vanilla pobló
            //     su tabla (el IL de NPC.SetDefaults: la tabla se escribe y
            //     DESPUÉS corre NPCLoader.SetDefaults). Lo heredan el
            //     gemelo oscuro y el Recuerdo Completo (los dos llaman a
            //     base.SetDefaults()).
            NPC.buffImmune[ModContent.BuffType<global::AethonModPrueba.Content.Buffs.QuemaduraVacioExterior>()] = true;
        }

        // ================================================================
        //  v6.51.2 — EL BESTIARIO DE AETHON (la letra: «el jefe Aethon
        //  debe estar también en el bestiario y no aparece»). LA CAUSA
        //  (investigada al IL): el cine de muerte CERRABA al jefe con
        //  NPC.active=false a mano — CheckDead devolvía false SIEMPRE,
        //  NPCLoot jamás corría y el bestiario de tModLoader desbloquea
        //  a los JEFES por MUERTE REGISTRADA (Main.BestiaryTracker.Kills
        //  .RegisterKill, con quickUnlock: UNA kill = ficha completa).
        //  Con la MUERTE REAL de abajo (la cura), la kill se registra
        //  sola — y esta entrada le pone SU sabor al catálogo (los tres
        //  cuerpos del dios comparten la ficha base; los gemelos y el
        //  Recuerdo llevan SU línea propia en sus overrides).
        // ================================================================
        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
            {
                new FlavorTextBestiaryInfoElement("Mods.AethonModPrueba.NPCs.AethonRecuerdo.Bestiary"),
            });
            // v6.193 (T8) — EL FONDO DEL MUNDO INTERIOR (la letra: para TODOS los monstruos y NPC del mod)
            global::AethonModPrueba.Content.Bestiary.FondoBestiarioInterior.PonerEn(bestiaryEntry);
        }

        // ==================================================================
        //  v6.50.117 — LA FUSIÓN A 1000 (la letra del gemelo): corre ANTES
        //  de la IA de combate — el que cae a VidaFusion entra en ÓRBITA
        //  (intocable, sin ataques) y cuando AMBOS están a mil, el de MENOR
        //  whoAmI DECRETA la cinemática. Solo la AUTORIDAD decide (SP o
        //  servidor); los remotos adoptan por el cable (ai[0] = 91).
        //  v6.50.120 — LA FUSIÓN ES UNA FASE (la letra: «no se activa la
        //  mecanica, pongamosla como una fase, cuando tengan cierta
        //  cantidad de vida se activa y ambos se fucionen»): el umbral
        //  ya no son los 1000 ABSOLUTOS — es la vida COMBINADA del par
        //  al 50% (ver LA FASE, abajo). La órbita a mil queda como la
        //  red de siempre (el refugio del overkill).
        // ==================================================================
        protected virtual void PasoFusionPrevia()
        {
            if (EsFusion) return;                             // el Recuerdo Completo no se fusiona
            if (_muriendo || _estado == EST_MURIENDO) return; // la muerte manda sobre todo
            if (_estado == EST_FUSIONANDO) return;            // ya corre el cine

            NPC hermano = BuscarHermano();   // v6.50.120 — EL HERMANO PRIMERO: la FASE lo necesita (sin él, el flujo viejo ya retornaba en el clamp individual)
            if (hermano == null) return;                      // sin hermano no hay fusión (si orbitaba a uno que murió, el estado lo devuelve a la pelea)

            // === v6.50.120 — LA FUSIÓN ES UNA FASE (la letra: «no se
            //     activa la mecanica, pongamosla como una fase, cuando
            //     tengan cierta cantidad de vida se activa y ambos se
            //     fucionen haciendose mas grandes, mas epicos»): el
            //     umbral de los 1000 ABSOLUTOS exigía vaciar el 99,96%
            //     de 4,8 millones de vida combinada — la mitad de la
            //     pelea JAMÁS se veía. AHORA, cuando la vida COMBINADA
            //     del par baja al 50% (o la red .119 atrapa un
            //     overkill), LA FUSIÓN SE DECRETA: ambos se juntan
            //     intocables y EL RECUERDO COMPLETO nace — la letra:
            //     «cuando tengan cierta cantidad de vida se activa».
            //     Solo la AUTORIDAD, solo el de MENOR whoAmI, UNA sola
            //     vez (el contrato MP de la casa). ===
            if (hermano.ai[0] != EST_MURIENDO && !FusionDecretada &&
                Main.netMode != NetmodeID.MultiplayerClient &&
                NPC.whoAmI < hermano.whoAmI)
            {
                float vidaPar = Math.Max(NPC.life, VidaFusion) + Math.Max(hermano.life, VidaFusion);
                float maxPar = NPC.lifeMax + hermano.lifeMax;
                bool rescatado = NPC.life <= VidaFusion || hermano.life <= VidaFusion;   // la red .119: un overkill también funde
                if (vidaPar <= maxPar * 0.50f || rescatado)
                {
                    FusionDecretada = true;

                    // EL ANUNCIO ÉPICO (una sola vez, en el instante del
                    // decreto): el mundo ENTERO sabe que la fase cambió —
                    // y el estruendo con él.
                    EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Fusion", PaletaOro);
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item74, NPC.Center);
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                    LibreriaDeOndas.Kick(12f, 24);
                }
            }

            // EL DECRETO MANDA: la FASE se decretó — AMBOS a la cinemática,
            // intocables y congelados (el sonido vive SOLO en el decreto
            // épico de arriba: nada de doble estruendo).
            if (FusionDecretada)
            {
                _estado = EST_FUSIONANDO;
                _tickEstado = 0;
                _fusionando = true;
                NPC.dontTakeDamage = true;
                NPC.velocity = Vector2.Zero;
                NPC.netUpdate = true;      // MP: el cambio de estado viaja YA
                return;
            }

            if (NPC.life > VidaFusion) return;                // todavía le queda memoria que quemar

            // EL PRIMERO A MIL: órbita alrededor del que sobrevive +
            // INTOCABLE (la letra: «queda orbitando al que sobrevive y
            // además NO se le puede hacer daño»).
            if (_estado != EST_ORBITANDO)
            {
                _estado = EST_ORBITANDO;
                _tickEstado = 0;
                _fusionando = true;
                _angHermano = Main.rand.NextFloat(MathHelper.TwoPi);
                NPC.dontTakeDamage = true;
                NPC.netUpdate = true;      // MP: el cambio de estado viaja YA
            }
            NPC.life = Math.Max(NPC.life, VidaFusion);        // EL CLAMP: a mil no baja más
        }

        // ==================================================================
        //  LA IA — LA LUZ PRIMORDIAL
        // ==================================================================
        public override void AI()
        {
            PasoFusionPrevia(); // v6.50.117 — el motor de la fusión corre ANTES de la IA de combate
            // === LA ADOPCIÓN DE LA MUERTE (v6.50.79 — el contrato MP de la
            //     casa): la autoridad apagó al dios por CheckDead, pero el
            //     cine vive en ai[0]=99/ai[1]=tickMuerte — el cliente que
            //     recibe el sync ADOPTA la agonía y corre SU cine (la
            //     contracción, el estallido) en vez de pelear contra
            //     nadie. Sin esto, el cliente seguía con la IA de combate
            //     hasta que el 23 de la despedida lo apagaba. ===
            if (!_muriendo && NPC.ai[0] == EST_MURIENDO)
            {
                _muriendo = true;
                _estado = EST_MURIENDO;
                _tickMuerte = Math.Max(0, (int)NPC.ai[1]);
                NPC.dontTakeDamage = true;
                NPC.velocity = Vector2.Zero;
            }

            // === EL CINE DE MUERTE (CheckDead manda aquí) ===
            if (_muriendo) { CineMuerte(); return; }

            // === v6.50.117 — LA ADOPCIÓN DE LA FUSIÓN (el contrato MP de
            //     la casa, gemelo de la adopción de la muerte): la
            //     AUTORIDAD decretó la fusión (ai[0]=91) — el remoto la
            //     ADOPTA y corre SU cine local (los anillos, el abrazo) ===
            if (!_fusionando && NPC.ai[0] == EST_FUSIONANDO)
            {
                _fusionando = true;
                _estado = EST_FUSIONANDO;
                _tickEstado = Math.Max(0, (int)NPC.ai[2]);
                NPC.dontTakeDamage = true;
                NPC.velocity = Vector2.Zero;
            }

            // === v6.50.117 — LA ÓRBITA Y EL CINE DE FUSIÓN tienen su
            //     propio motor (nada del estado de combate corre mientras
            //     tanto) ===
            if (_estado == EST_ORBITANDO) { EstadoOrbitando(); SincronizarEstado(); return; }
            if (_estado == EST_FUSIONANDO) { EstadoFusionando(); SincronizarEstado(); return; }

            // === LA PRESA (el despawn limpio de la casa) ===
            Player target = Main.player[NPC.target];
            if (!target.active || target.dead)
            {
                NPC.TargetClosest(false);
                target = Main.player[NPC.target];
                if (!target.active || target.dead)
                {
                    NPC.life = 0;
                    NPC.active = false;
                    // v6.50.79 — LA DESPEDIDA TAMBIÉN EN EL DESPAWN: sin
                    // presa no hay pelea — y sin el 23 explícito, los
                    // clientes se quedaban con el dios huérfano (el
                    // fantasma de la muerte, en versión silenciosa).
                    if (Main.netMode == NetmodeID.Server)
                        Terraria.NetMessage.SendData(MessageID.SyncNPC,
                            -1, -1, null, NPC.whoAmI);
                    return;
                }
            }

            // === EL DETECTOR DE PRESA QUIETA (heredado: pararse es invitar) ===
            if (target.velocity.LengthSquared() < 0.36f) _ticksPresaQuieta++;
            else _ticksPresaQuieta = 0;

            // === LA MEMORIA DE LA PRESA (v6.50.44): guarda el ritmo —
            //     el anillo de las últimas 8 posiciones (la predicción
            //     nueva lo lee cada vez que apunta) ===
            _memPresa[_idxMem] = target.Center;
            _idxMem = (_idxMem + 1) & 7;
            if (_idxMem == 0) _memLlena = true;

            // === LA ENTRADA — v6.123 — NACER ES EXPLOSIONAR DE LUZ (la
            //     letra: «al invocar a aethon este no se invoca como te
            //     dije que debe invocarse, debe invocarse con una
            //     explosion de luz asi que elimina la animacion de
            //     invocacion actual»): LA CARRERA DEL RELOJ, LA LLUVIA,
            //     EL TEMBLOR, EL PILAR Y EL FADE DE LA EMPERATRIZ
            //     MURIERON — los TRES (la luz, el gemelo oscuro y el
            //     fusionado) nacen YA: VISIBLES, en la órbita de pelea,
            //     y su nacimiento ES EL ESTALLIDO RADIANTE (escala 1.45,
            //     pura luz que jamás daña). El mediodía también llega con
            //     la luz (el reloj se posa YA en 27000: el sol está en el
            //     centro porque LA LUZ ACABA DE ENTRAR AL MUNDO — sin
            //     carrera que esperar). ===
            if (!_nacio)
            {
                NPC.velocity = Vector2.Zero;
                NPC.alpha = 0;
                NPC.dontTakeDamage = false;
                _tickEstado = 0;
                _estado = EST_FLOTAR;
                _sentidoOrbita = Main.rand.NextBool() ? 1 : -1;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    // EL MEDIODÍA LLEGA CON LA LUZ (solo la autoridad).
                    Main.dayTime = true;
                    Main.time = 27000.0;
                    // EL ESTALLIDO DE NACIMIENTO — la explosión de luz
                    // que ES la invocación.
                    Projectile.NewProjectile(NPC.GetSource_FromAI(),
                        NPC.Center, Vector2.Zero,
                        ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                        0, 0f, Main.myPlayer,
                        AtaqueDelJefeProyectil.EstiloAparicionLuz,
                        0f, NPC.whoAmI * 31 + 7);
                    // EL RUGIDO de la luz que entra.
                    if (!Main.dedServ)
                    {
                        Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                        // v6.210 — EL NACIMIENTO CON SU SFX (la carta): el
                        // rugido de la luz que ENTRA al mundo (2,6 s).
                        SonarRecuerdo("Recuerdo_Nace", 1.0f);
                    }
                }
                _nacio = true;
                NPC.netUpdate = true;
            }

            // === LA FASE POR VIDA (los umbrales de siempre, histéresis) ===
            float hpPct = (float)NPC.life / NPC.lifeMax;
            int newPhase = 1;
            if (hpPct < 0.8f) newPhase = 2;
            if (hpPct < 0.6f) newPhase = 3;
            if (hpPct < 0.4f) newPhase = 4;
            if (hpPct < 0.2f) newPhase = 5;
            if (newPhase > Phase)
            {
                Phase = newPhase;
                OnPhaseChange();
                _coreoLargo = 0;   // v6.50.57 — la danza muere con la fase
            }

            // === EL FADE DE NACIMIENTO (v6.50.50): la PRESENTACIÓN tomó el
            //     rampa ENTERA — la curva LITERAL de la Emperatriz (alpha =
            //     255·(1 − t/180), su Opacity clavada) vive ahora en
            //     EstadoNaciendo con dueño ÚNICO (el −17/t de la .49 murió:
            //     la Emperatriz no se materializa en 15 ticks). ===

            // === EL MOTOR DE ESTADOS ===
            _tickEstado++;
            switch (_estado)
            {
                case EST_NACIENDO: EstadoNaciendo(target); break;
                case EST_FLOTAR: EstadoFlotar(target); break;
                case EST_JUICIO: EstadoJuicio(target); break;
                case EST_RAYO: EstadoRayo(target); break;
                case EST_NOVA: EstadoNova(target); break;
                case EST_CRUZ: EstadoCruz(target); break;
                case EST_DESTELLO: EstadoDestello(target); break;
                case EST_VORTICE: EstadoVortice(target); break;
                case EST_RELOJ: EstadoReloj(target); break;
                case EST_CORO: EstadoCoro(target); break;
                case EST_MANADA: EstadoManada(target); break;
                case EST_TELAR: EstadoTelar(target); break;
                case EST_DECRETO: EstadoDecreto(target); break;
                case EST_ESTALLIDO: EstadoEstallido(target); break;
                case EST_DANZA: EstadoDanza(target); break;
                case EST_LANZAS: EstadoLanzas(target); break;
                case EST_CORONA: EstadoCorona(target); break;
                case EST_SOL: EstadoSol(target); break;
                case EST_RENGLONES: EstadoRenglones(target); break;
                case EST_RC2: EstadoRC2(target); break;
                case EST_MIRADA: EstadoMirada(target); break;
                case EST_MIRADA_CIELO: EstadoMiradaCielo(target); break;
                case EST_PRUEBAC: EstadoPruebaC(target); break;
                // v6.222 — EL FARO SE CABLEA DE VERDAD: el estado del
                // veredicto ESTABA en el sorteo y en la danza pero nadie lo
                // ejecutaba (el ataque salía elegido y caía en el default:
                // el dios volvía a la órbita sin dispararlo). Ahora sí.
                case EST_VEREDICTO: EstadoVeredicto(target); break;

                default:
                    // v6.50.117 — LOS ESTADOS DEL FUSIONADO (los ≥30: El
                    // Recuerdo Completo reescribe el moveset): el que sabe,
                    // lo corre; el que no, de vuelta a la órbita.
                    if (!EstadoFusionado(_estado, target))
                    {
                        _estado = EST_FLOTAR;
                        _tickEstado = 0;
                    }
                    break;
            }

            // === v6.50.120 — LA CORREA DEL DUELO (la letra: «los jefes se alejan
            //     mucho del jugador»): NINGÚN estado deja al dios a más de
            //     CORREA_DUENO px de su presa — los flancos del cuerpo gigante
            //     (×2.5) lo mandaban a 1000-1400 px: fuera de pantalla, inalcanzable.
            //     El empuje crece con el exceso: suave al borde, firme al doble.
            //     (No aplica en órbita/fusión/muerte/llegada: esos estados
            //     corren antes con return temprano o son cine.) ===
            if (!_fusionando && !_muriendo && _estado != EST_NACIENDO)
            {
                float distDuelo = Vector2.Distance(NPC.Center, target.Center);
                if (distDuelo > CORREA_DUENO)
                {
                    Vector2 haciaPresa = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitY);
                    float exceso = distDuelo - CORREA_DUENO;
                    NPC.velocity += haciaPresa * (exceso * 0.035f + 2f);
                }
            }

            // === LOS ATAQUES DE FONDO (las runas recuerdan — heredado) ===
            // v6.50.117 — SALIDA: en el ÚLTIMO ALIENTO del fusionado todo
            // calla (la despedida no dispara).
            if (!SilencioFinal)
            {
                switch (Phase)
                {
                    case 4: Fase4Runas(); break;
                    case 5: Fase5FuriaFondo(target); break;
                }
            }

            // === v6.50.117 — EL BATÓN DE LOS GEMELOS: quien ataca, tiene
            //     la palabra — el que espera reposiciona suave (los dos
            //     NUNCA ejecutan un ataque grande a la vez) ===
            bool enAtaqueGrande = _estado != EST_FLOTAR && _estado != EST_NACIENDO &&
                _estado != EST_ORBITANDO && _estado != EST_FUSIONANDO && _estado != EST_MURIENDO;
            if (enAtaqueGrande) TurnoAtaque = NPC.whoAmI;
            else if (TurnoAtaque == NPC.whoAmI) TurnoAtaque = -1;

            // === LA LUZ DEL MUNDO: la luz inunda SIEMPRE (el eclipse y su
            //     apagón MURIERON con la v6.50.46 — el sol no se apaga más)
            //     v6.50.117 — salvo el SOL MORIBUNDO del gemelo: la mitad
            //     oscura del recuerdo NO ilumina ===
            if (Ilumina)
                Lighting.AddLight(NPC.Center, new Vector3(1.55f, 1.35f, 0.95f)); // el sol vivo (más grande)

            // === EL CONTRATO MP (la casa): estado/subfase/tick/param viajan ===
            NPC.ai[0] = _estado;
            NPC.ai[1] = _estado == EST_NACIENDO ? _subLlegada : _rayo;
            //     entrada: 9 presentación (lluvia + temblor + carrera —
            //      el jefe invisible) · 10 aparición (pilar + destello
            //      + materialización — v6.50.52, la llegada en DOS actos)
            //     pelea: 0 nada · 1 rayo cargando · 2 rayo ardiendo
            //     (v6.50.45: los estados nuevos — 8 reloj · 9 coro · 10 manada
            //      · 11 telar · 12 decreto — viajan en ai[0] y usan ai[1]=0
            //      salvo el decreto, que manda LA FASE por ai[1] al círculo
            //      desde su spawn, no desde aquí. v6.50.46: el 3 del eclipse
            //      MURIÓ con él — ai[1] jamás vuelve a 3 en la pelea)
            NPC.ai[2] = _tickEstado;
            // v6.50.54 — ai[3] DUPLA: en EL DESTELLO sigue siendo el rumbo (la
            // línea guía del cliente); en EL ESTALLIDO viaja el tick de la
            // PRÓXIMA explosión (el aro del telegrafo se re-dibuja antes de
            // CADA detonación — el compás del multi-estallido).
            NPC.ai[3] = _estado == EST_ESTALLIDO ? _proximaExplosion : _angDestello;

            // MP: la luz respira por el cable cada 12 ticks.
            if ((Main.GameUpdateCount % 12u) == 0u) NPC.netUpdate = true;
        }

        /// <summary>
        /// v6.50.45 — EL FIX DEL JEFE QUE SE ESFUMABA (los DOS síntomas del
        /// usuario: «si el jefe es invocado y el jugador se mueve el jefe
        /// desaparece» + «a veces no termina de ser invocado»): vanilla
        /// CheckActive mata a cualquier NPC cuyo timeLeft expire. v6.50.52
        /// — la llegada en DOS actos mantiene al jefe cerca de su presa
        /// (la presentación ES la carrera y EL APARECER lo baja del pilar
        /// a la órbita en 80 t): el cine de la llegada NO se interrumpe
        /// (la presentación · la carrera · la aparición), SpawnBoss ya
        /// trajo el timeLife ×20 y la luz SIGUE
        /// al jugador en todo momento (SeguirCielo — jamás clavada en el
        /// punto del llamado, la lección de la .45).
        /// Durante la PELEA el comportamiento vanilla queda intacto (el
        /// jefe persigue: siempre está cerca).
        /// </summary>
        public override bool CheckActive()
        {
            if (_estado == EST_NACIENDO) return false;   // la llegada es cine (2 actos)
            if (_muriendo) return false;                 // la muerte es cine
            if (_fusionando) return false;               // v6.50.117 — la fusión es cine (la órbita persigue al hermano: nunca queda huérfana)
            return base.CheckActive();
        }

        // ==================================================================
        //  LA PREDICCIÓN ADAPTATIVA (v6.50.44 — LA QUE LEE TU RITMO)
        // ==================================================================
        protected Vector2 PredPresa(Player target)
        {
            // v6.50.44 — LA PREDICCIÓN LEE TU RITMO, NO TU INSTANTE: la
            // velocidad MEDIA de las últimas 8 posiciones (el ritmo real
            // de tu esquivo) en vez de la velocidad de ESTE tick (que
            // miente cuando zigzagueas — el jitter del control no es
            // rumbo). Correr en línea recta queda EXPUESTO; el quiebre
            // honesto, premiado.
            Vector2 velMedia = target.velocity;
            if (_memLlena)
            {
                velMedia = Vector2.Zero;
                for (int i = 0; i < 8; i++)
                {
                    int nuevo = (_idxMem - 1 - i) & 7;
                    int viejo = (_idxMem - 2 - i) & 7;
                    velMedia += _memPresa[nuevo] - _memPresa[viejo];
                }
                velMedia /= 8f;   // px/tick promediados
            }

            // LA FINTA: si estás CAMBIANDO de dirección (la media apunta
            // CONTRA tu velocidad actual), la luz NO muerde el anzuelo —
            // recorta el lead a la mitad (respeta el quiebre, castiga la
            // costumbre).
            float dist = Vector2.Distance(NPC.Center, target.Center);
            float lead = MathHelper.Clamp(dist / 35f, 10f, 34f);
            if (Vector2.Dot(velMedia, target.velocity) < 0f) lead *= 0.5f;
            return target.Center + velMedia * lead;
        }

        // ==================================================================
        //  LOS ESTADOS
        // ==================================================================

        /// <summary>
        /// v6.123 — EL NACIMIENTO INSTANTÁNEO (la letra: «debe invocarse
        /// con una explosion de luz asi que elimina la animacion de
        /// invocacion actual»): LA CARRERA DEL RELOJ, LA LLUVIA, EL
        /// TEMBLOR, EL PILAR Y EL FADE MURIERON con sus dos actos — el
        /// nacimiento YA ES el estallido (lo dispara el primer tick en
        /// el bloque !_nacio). Este estado queda SOLO como red de
        /// seguridad: si cualquier camino viejo volviera a entrar, sale
        /// a la órbita EN EL MISMO TICK — jamás un jefe invisible ni un
        /// reloj atascado.
        /// </summary>
        private void EstadoNaciendo(Player target)
        {
            _subLlegada = 0;
            _estado = EST_FLOTAR;
            _tickEstado = 0;
            _sentidoOrbita = Main.rand.NextBool() ? 1 : -1;
            NPC.alpha = 0;
            NPC.dontTakeDamage = false;
            _especialPendiente = EST_SOL;   // la apertura de siempre (v6.50.60)
            NPC.netUpdate = true;
        }


        // (v6.50.52 — SeguirCielo MURIÓ con los actos largos de la .51:
        // la presentación deja al jefe cerca de la presa con la caída
        // frenada de la Emperatriz y EL APARECER lo baja del pilar a la
        // órbita en 80 t — ya no hay 150+900 ticks de cielo que seguir.)

        // v6.123 — SubFaseLlegada MURIÓ con la llegada de dos actos: el
        // nacimiento instantáneo no tiene sub-fases que cambiar.

        /// <summary>
        /// LA ÓRBITA SERENA: la luz pasea en elipse sobre la presa —
        /// la fase de leerla. Al agotarse la paciencia (o la quietud de
        /// la presa), LA LUZ ELIGE su próximo castigo — NUNCA el último.
        /// </summary>
        private void EstadoFlotar(Player target)
        {
            float velAng = (0.014f + Phase * 0.003f) * _sentidoOrbita;
            _angOrbita += velAng;
            // v6.50.44 — LA ÓRBITA QUE RESPIRA: el radio ONDULA (la luz no
            // patrulla un circuito muerto — se acerca y se aleja en olas)
            // y en la FURIA se APRIETA (la distancia de seguridad muere:
            // 320 → 260 con la misma ola encima).
            // v6.50.57 — LA ÓRBITA QUE LEE LA DISTANCIA (la mejora de IA
            // pedida: «mejora su IA y movimiento» — como los god-bosses
            // de los mods grandes): si la presa SE ALEJA la luz SE ACERCA
            // y si se APEGA TOMA ESPACIO — el dios ya no patrulla un
            // circuito muerto: MANTIENE su distancia de duelo.
            float distF = Vector2.Distance(NPC.Center, target.Center);
            // v6.50.120 — LA CORREA DEL DUELO, LA ÓRBITA (la letra: «los
            //     jefes se alejan mucho del jugador»): el ×2.5 del cuerpo
            //     gigante (.119) mandaba el reposo a 650-1100 px de la
            //     presa — media pantalla de duelo perdida. El sol gigante
            //     ahora reposa a 420 px (su borde, con 275 de radio, a un
            //     paso del jugador): la pelea es un duelo, no un
            //     espectáculo a distancia.
            //     v6.50.121 — REPOSO SIN CONTACTO GRATIS: la altura sube
            //     de (–300+sin·80) a (–420+sin·90) — con la hitbox de
            //     550 (radio 275) el borde inferior del sol quedaba a
            //     ~–25 px del jugador (contacto perpetuo de 120 sin
            //     quererlo); a –420 el borde queda a ~–145: cerca,
            //     imponente, pero justo.
            float radioBase = Furia ? 300f : (Phase >= 4 ? 360f : 420f);
            float radio = radioBase +
                MathHelper.Clamp(distF - radioBase, -140f, 190f) * 0.35f;
            radio += MathF.Sin(_angOrbita * 3f) * 30f;
            Vector2 punto = target.Center + new Vector2(
                MathF.Cos(_angOrbita) * radio,
                -420f + MathF.Sin(_angOrbita) * 90f);
            // v6.50.121 — EL REPOSO PERSIGUE (catch-up, la letra: «deben
            //     pelear cerca del jugador»): si la presa HUYE
            //     (distF > 700) el muelle suave solo no llega — el
            //     acercamiento extra crece con la distancia
            //     ((distF–700)·0.02: suave al borde, ~14 px/t al doble
            //     de 700 — el patrón de la correa) y vive DENTRO del
            //     muelle: el lerp lo integra suave.
            Vector2 acoso = Vector2.Zero;
            if (distF > 700f)
                acoso = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitY) *
                    ((distF - 700f) * 0.02f);
            NPC.velocity = Vector2.Lerp(NPC.velocity,
                (punto - NPC.Center) * 0.08f + acoso, 0.14f);

            // v6.50.57 — EL QUIEBRO DEL DUELISTA (determinista — sin dados:
            // lee el EMBISTE y cam bia de lado): si la presa viene
            // DISPUESTA a cruzarse, la luz VOLTEA el sentido de giro — el
            // dios que se esquiva vivo, no el patrón que se lee dormido.
            if (_tickEstado > 0 && (_tickEstado % 45) == 0 && distF < 250f * EscalaCuerpo &&
                Vector2.Dot(target.velocity, NPC.Center - target.Center) > 3f)
            {
                _sentidoOrbita = -_sentidoOrbita;
            }

            // === v6.50.121 — EL DÚO: EL GEMELO SIN BATÓN HOSTIGA (la
            //     letra: «sus IAs deben atacar juntas y crear una
            //     coreografía perfecta»): mientras el hermano tiene el
            //     batón con su ataque grande, este gemelo ya NO lo mira
            //     pasivo desde la órbita — cada TICKS_APOYO_DUO suelta
            //     DOS pernos ligeros hacia la presa (10 px/t, abanico
            //     ±0.12 rad, 0.35× del daño: hostigio, no plato fuerte).
            //     El gemelo NO cambia de estado: sigue flotando (esto
            //     vive en EST_FLOTAR — jamás corre en órbita/fusión/
            //     nacimiento/muerte ni en la llegada), solo la
            //     AUTORIDAD dispara, y cuando el hermano suelta el
            //     batón la paciencia normal retoma y este lo toma. ===
            if (TurnoAtaque >= 0 && TurnoAtaque != NPC.whoAmI && HermanoAtacando())
            {
                _tickApoyoDuo++;
                if (_tickApoyoDuo >= TICKS_APOYO_DUO)
                {
                    _tickApoyoDuo = 0;
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        for (int p = 0; p < 2; p++)
                        {
                            float angA = (target.Center - NPC.Center).ToRotation() +
                                (p == 0 ? -0.12f : 0.12f);
                            Vector2 vA = new Vector2(MathF.Cos(angA), MathF.Sin(angA)) * 10f;
                            Projectile.NewProjectile(NPC.GetSource_FromAI(),
                                NPC.Center, vA,
                                ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                                (int)(NPC.damage * 0.35f), 2f, Main.myPlayer,
                                AtaqueDelJefeProyectil.EstiloPernoEstelar, PaletaPer,
                                NPC.whoAmI * 89 + _tickEstado + p * 5);
                        }
                        Terraria.Audio.SoundEngine.PlaySound(
                            SoundID.Item4.WithPitchOffset(0.2f), NPC.Center);
                        NPC.netUpdate = true;
                    }
                }
            }
            else
            {
                _tickApoyoDuo = 0;   // sin batón en juego: el reloj vuelve a cero
            }

            // v6.50.57 — EL VOLTEO DE GRAVEDAD MURIÓ (la letra: «eso que
            // hace el jefe de cambiar la gravedad tiene que dejar de
            // hacerlo»): el suelo vuelve a ser tuyo PARA SIEMPRE.

            // LA PACIENCIA (heredada): cada fase flota MENOS… y la presa
            // quieta la derrite (anti-camping: el castigo llega YA).
            // v6.50.121 — MENOS TIEMPO MUERTO (la letra: «todas las
            //     mecanicas de su combate se sienten mal»): la paciencia
            //     por fase pasa de 120/106/92/78/64 a 70/55/45/35/28 —
            //     la órbita respira MENOS y el plato fuerte llega
            //     ANTES; y la presa quieta la derrite hasta 20 (el
            //     anti-camping pica YA).
            int paciencia = Phase switch
            {
                1 => 70, 2 => 55, 3 => 45, 4 => 35, _ => 28
            };
            if (_ticksPresaQuieta > 90) paciencia = Math.Min(paciencia, 20);

            if (_tickEstado >= paciencia)
            {
                ElegirAtaque(target);
            }
        }

        /// <summary>
        /// LA ROTACIÓN (v6.50.44 — LA LUZ TE LEE): el menú crece con la
        /// fase y NUNCA sale el mismo plato dos veces — pero ahora el
        /// plato sale de una BOLSA PONDERADA por lo que ESTÁS HACIENDO:
        /// correr en línea recta invita al DESTELLO (te va a cruzar el
        /// camino), quedarte quieto invita a la NOVA (el castigo del
        /// anti-camping), volar alto invita al JUICIO (las columnas caen
        /// del cielo) y pegarte invita a la CRUZ (los chorros barren).
        /// La luz no tiene patrón — tiene LECTURA.
        /// </summary>
        protected virtual void ElegirAtaque(Player target)
        {
            // ════════════════════════════════════════════════════════════
            //  v6.210 — LA GRAMÁTICA DE LAS TRES REFERENCIAS (la carta:
            //  «debes cambiar toda su coreografia y ataques por completo …
            //  mejora la coreografia combinando la coreografia de la
            //  emperatriz de la luz, el ojo de cuthulu y mutant»).
            //  LO QUE MUERE: los cinco motores de azar de la v6.113 — la
            //  bolsa ponderada por comportamiento, el compás del estallido,
            //  el compás de los haces, el compás de la coreografía y la ley
            //  de los dos anteriores. Los pesos por comportamiento
            //  (corredor/quieto/volador/pegado) ya no ELIGEN: solo
            //  alimentan el AZAR PESADO del pool de cada fase.
            //
            //  LA GRAMÁTICA COMÚN DE LAS TRES (la investigación vive en
            //  tools/investigacion_referencias_recuerdos_v6210.md):
            //   · LA REF. 1 — LA DAMA PRISMÁTICA: fase 1 CON CICLO FIJO
            //     (pernos → carga → danza → carga → prisma → pernos → carga
            //     → lanza → carga → prisma) y la EMBESTIDA como plato de
            //     puntuación (4 de cada 10). NADA de azar hasta la fase 2.
            //   · LA REF. 2 — EL OJO: umbral de transformación CON CINE
            //     (gira, ruge, cambia de cuerpo), y en la recta final la
            //     EMBESTIDA ENCADENADA con puntería PREDICTIVA.
            //   · LA REF. 3 — EL CAMALEÓN: fase 1 con CICLO FIJO de 6
            //     platos; al 66 % el GRAN SELLO; fase 2 con POOL ALEATORIO
            //     de 17; al final la secuencia FIJA de 4 con el Rayo Final.
            //  LA MEZCLA:
            //   · F1: ciclo fijo de 8 (el catecismo) — se APRENDE.
            //   · F2 (80 %): el pool aleatorio se abre (tabla nueva).
            //   · F3 (60 %): CINE de transformación + pool más denso.
            //   · F4 (40 %): el pool de la desesperación + la EMBESTIDA
            //     ENCADENADA (la firma del OJO: rachas de 3-5 destellos).
            //   · F5 (20 %): LA FURIA — el plato de puntuación sube (la
            //     danza-cadena cada ~6 platos) y TODO pesa letal.
            //   · SIEMPRE: la EMBESTIDA es el plato de puntuación (peso
            //     extra en TODAS las fases — la firma de la REF. 1).
            // ════════════════════════════════════════════════════════════

            // LA COORDINACIÓN DE LOS GEMELOS (intacta): si el hermano tiene
            // el batón, este ESPERA en la órbita (y hostiga con la ráfaga).
            if (TurnoAtaque >= 0 && TurnoAtaque != NPC.whoAmI && HermanoAtacando())
            {
                _tickEstado = 0;
                return;
            }

            // (1) EL ESPECIAL DE LA FASE MANDA (la firma del umbral).
            if (_especialPendiente >= 0 && EntrarEspecial()) return;

            // (2) LA DANZA-CADENA — EL PLATO DE PUNTUACIÓN (la REF. 1: la
            //     cadena que CIERRA cada tramo; la REF. 3: la secuencia
            //     fija del final). Cada ~6-8 platos la luz NO elige: DANZA.
            //     En la FURIA baja a ~4-5: el final es TODO cadena.
            int cadenciaCoreo = Furia ? Main.rand.Next(4, 6) : Main.rand.Next(6, 9);
            _ataquesDesdeCoreo++;
            if (Phase >= 3 && _coreoLargo == 0 && _ataquesDesdeCoreo >= cadenciaCoreo)
            {
                _ataquesDesdeCoreo = 0;
                EncadenarCoreografia();
                int primero = _coreoCola[0];
                for (int i = 1; i < _coreoLargo; i++) _coreoCola[i - 1] = _coreoCola[i];
                _coreoLargo--;
                _anteultimoAtaque = _ultimoAtaque;
                _ultimoAtaque = primero;
                _estado = primero;
                _tickEstado = 0;
                NPC.netUpdate = true;
                return;
            }

            // (3) EL CICLO FIJO DE LA FASE 1 (la REF. 1 y la REF. 3: la
            //     fase que se APRENDE — la lección determinista de la DAMA
            //     PRISMÁTICA: pernos, carga, danza, carga, prisma …).
            if (Phase == 1)
            {
                // LA LECCIÓN (8 tiempos): la mirada lee, el juicio ordena,
                // la carga castiga, la danza enseña el hueco, el sol busca,
                // el rayo castiga el quieto, el estallido firma y la nueva
                // carga CIERRA la vuelta (la REF. 2: la embestida abre y
                // cierra — 3 de 8 platos, el plato de puntuación).
                int siguienteCiclo = _estado switch
                {
                    EST_FLOTAR => EST_MIRADA,
                    EST_MIRADA => EST_DESTELLO,
                    EST_DESTELLO => EST_JUICIO,
                    EST_JUICIO => EST_SOL,
                    EST_SOL => EST_RAYO,
                    EST_RAYO => EST_DESTELLO,
                    EST_DANZA => EST_ESTALLIDO,
                    EST_ESTALLIDO => EST_DESTELLO,
                    _ => EST_MIRADA,
                };
                // la embestida del ciclo arranca con su línea guía
                if (siguienteCiclo == EST_DESTELLO) { _cadenasDestello = 1; PrepararDestello(target); }
                _anteultimoAtaque = _ultimoAtaque;
                _ultimoAtaque = siguienteCiclo;
                _estado = siguienteCiclo;
                _tickEstado = 0;
                NPC.netUpdate = true;
                return;
            }

            // (4) EL POOL ALEATORIO DE LA FASE (la REF. 1 en fase 2 y la
            //     REF. 3: la tabla CAMBIA en cada umbral — cada fase es una
            //     pelea nueva; nada se repite seguido).
            int[] pool = Phase switch
            {
                2 => new[] { EST_MIRADA, EST_JUICIO, EST_RAYO, EST_NOVA, EST_RELOJ, EST_CORO,
                    EST_SOL, EST_RENGLONES, EST_MIRADA_CIELO, EST_VEREDICTO, EST_DESTELLO, EST_ESTALLIDO },
                3 => new[] { EST_MIRADA, EST_JUICIO, EST_RAYO, EST_NOVA, EST_CRUZ, EST_DESTELLO,
                    EST_RELOJ, EST_CORO, EST_MANADA, EST_DANZA, EST_RENGLONES, EST_MIRADA_CIELO,
                    EST_PRUEBAC, EST_SOL, EST_VEREDICTO, EST_ESTALLIDO },
                4 => new[] { EST_MIRADA, EST_JUICIO, EST_RAYO, EST_NOVA, EST_CRUZ, EST_DESTELLO,
                    EST_VORTICE, EST_RELOJ, EST_CORO, EST_MANADA, EST_TELAR, EST_DANZA, EST_LANZAS,
                    EST_CORONA, EST_RENGLONES, EST_MIRADA_CIELO, EST_PRUEBAC, EST_RC2, EST_SOL,
                    EST_VEREDICTO, EST_ESTALLIDO },
                _ => new[] { EST_MIRADA, EST_RAYO, EST_NOVA, EST_CRUZ, EST_DESTELLO, EST_VORTICE,
                    EST_JUICIO, EST_RELOJ, EST_CORO, EST_MANADA, EST_TELAR, EST_DANZA, EST_LANZAS,
                    EST_CORONA, EST_RENGLONES, EST_MIRADA_CIELO, EST_PRUEBAC, EST_RC2, EST_SOL,
                    EST_VEREDICTO, EST_ESTALLIDO },
            };

            // EL AZAR PESADO (la lectura del duelista sigue viva — pero ya
            // no ELIGE el plato: solo le da PESO dentro del pool de SU fase).
            float velH = Math.Abs(target.velocity.X);
            bool alto = target.Center.Y < NPC.Center.Y - 160f;
            bool cerca = Vector2.Distance(NPC.Center, target.Center) < 300f;
            int[] bolsa = new int[pool.Length * 6];
            int n = 0;
            foreach (int plato in pool)
            {
                int peso = 2;
                if (plato == EST_DESTELLO) peso = 4;                            // el plato de puntuación
                if (plato == EST_DESTELLO && velH > 7f) peso = 6;               // el corredor
                if (plato == EST_NOVA && _ticksPresaQuieta > 30) peso = 5;      // el quieto
                if (plato == EST_JUICIO && alto) peso = 5;                      // el volador
                if (plato == EST_CRUZ && cerca) peso = 5;                       // el pegado
                if (plato == EST_SOL) peso = 3;
                if (plato == EST_SOL && Furia) peso = 4;                        // la firma de la furia
                if (plato == EST_RC2 && Furia) peso = 4;                        // EL DEFINITIVO en la furia
                if (plato == EST_VORTICE && Furia) peso = 4;                    // la galaxia de la furia
                for (int w = 0; w < peso; w++) bolsa[n++] = plato;
            }
            int elegido = bolsa[Main.rand.Next(n)];

            // LA MEMORIA DOBLE (intacta): ni el último ni el de atrás.
            if (pool.Length > 2)
            {
                int intentos = 0;
                while ((elegido == _ultimoAtaque || elegido == _anteultimoAtaque) &&
                    intentos++ < pool.Length)
                    elegido = pool[(Array.IndexOf(pool, elegido) + 1) % pool.Length];
            }
            _anteultimoAtaque = _ultimoAtaque;
            _ultimoAtaque = elegido;

            _estado = elegido;
            _tickEstado = 0;
            NPC.netUpdate = true;

            if (elegido == EST_DESTELLO)
            {
                _cadenasDestello = 1;
                PrepararDestello(target);
            }
            // LA RACHA DEL OJO (F4+, la REF. 2): el destello de la tabla
            // viene en RACHAS de 2-4 — la puntería predictiva de siempre.
            if (elegido == EST_DESTELLO && Phase >= 4)
                _cadenasDestello = Main.rand.Next(2, Furia ? 5 : 4);
        }

        // ==================================================================
        //  EL JUICIO DE LUZ — LOS MUROS DE LUZ (v6.113)
        // ==================================================================

        /// <summary>
        /// v6.113 — LA NUEVA LEY (la letra: «los 3 pilares no deben bajar
        /// deben ocupar toda la pantalla»): la luz YA NO CAE — NASCE
        /// PARADA. DOS oleadas de N MUROS (3 en P1 → 6 en P5) nacen a la
        /// altura de la presa, telegrafían 26 t (la línea fina que
        /// vibra), ENCIENDEN 16 t con el hitbox de 1.800 px de alto (más
        /// alto que cualquier pantalla) y se disuelven. La primera
        /// oleada cae sobre tu RITMO (PredPresa); la segunda, MÁS
        /// APRETADA y sobre tu POSICIÓN ACTUAL — castiga al que esquivó
        /// la primera y se quedó a mirar. Donde estabas parado, ya no
        /// existe; donde ESTÁS, tampoco.
        /// </summary>
        private void EstadoJuicio(Player target)
        {
            // se ALZA sobre la órbita: el juez mira desde arriba.
            // v6.50.121 — LA DERIVA VIVA: el reposo clavado gana una
            //     oscilación lateral de sin(t·0.03)·60 px — el coloso
            //     flota VIVO mientras las columnas caen.
            Vector2 punto = target.Center + new Vector2(
                MathF.Sin(_tickEstado * 0.03f) * 60f, -480f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (punto - NPC.Center) * 0.06f, 0.12f);

            bool primera = _tickEstado == 30;
            bool segunda = _tickEstado == 58;
            if (primera || segunda)
            {
                // v6.211 — LA COLMENA HEXAGONAL (la carta: «tienes que
                // darles patrones geometricos»): las columnas ya no caen
                // en una FILA con jitter al azar — caen en LOS VÉRTICES
                // DE UN PANAL DE HEXÁGONOS alrededor del punto de mira
                // (la primera tanda: el hexÁGONO entero; la segunda: la
                // ESTRELLA DE DAVID — dos triángulos entrelazados, el
                // hueco que deja el primero lo cruza el segundo). El
                // pilar que cae DIBUJA el panal en el suelo.
                float y = MathHelper.Clamp(target.Center.Y, 320f,
                    (Main.maxTilesY - 30) * 16f);
                float centro = segunda ? target.Center.X : PredPresa(target).X;
                float paso = 210f - Phase * 12f;   // el lado del hexágono (más chico con la fase)
                System.Collections.Generic.List<float> xs = new();
                if (!segunda)
                {
                    // TANDA 1 — EL HEXÁGONO: 6 vértices + el centro
                    for (int i = 0; i < 6; i++)
                    {
                        float ang = i * MathHelper.Pi / 3f + MathHelper.Pi / 6f;
                        xs.Add(centro + MathF.Cos(ang) * paso);
                    }
                    xs.Add(centro);   // el corazón del panal
                }
                else
                {
                    // TANDA 2 — LA ESTRELLA DE DAVID: dos triángulos
                    // entrelazados (uno derecho, uno invertido)
                    for (int i = 0; i < 3; i++)
                    {
                        float angD = -MathHelper.PiOver2 + i * MathHelper.TwoPi / 3f;
                        float angI = MathHelper.PiOver2 + i * MathHelper.TwoPi / 3f;
                        xs.Add(centro + MathF.Cos(angD) * paso * 0.92f);
                        xs.Add(centro + MathF.Cos(angI) * paso * 0.92f);
                    }
                }
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    foreach (float x in xs)
                    {
                        Projectile.NewProjectile(NPC.GetSource_FromAI(),
                            new Vector2(x, y), Vector2.Zero,
                            ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                            (int)(NPC.damage * 0.95f), 3f, Main.myPlayer,
                            AtaqueDelJefeProyectil.EstiloColumnaJuicio, 0f,
                            NPC.whoAmI * 61 + (int)(x * 0.1f));
                    }
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122, NPC.Center);
                if (primera)
                {
                    EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Juicio", PaletaOro);
                    LibreriaDeOndas.Kick(8f, 16);
                }
            }

            if (_tickEstado >= 150) { CerrarEstado(); }
        }

        // ==================================================================
        //  EL RAYO PRIMORDIAL — EL ARCO QUE TE BUSCA
        // ==================================================================

        /// <summary>
        /// EL HEREDERO DEL ALIENTO: 40 t de CARGA (el núcleo crece, los
        /// anillos aceleran) y 70 de FUEGO: el ARCO PerlinBolt GRUESO
        /// del núcleo al pecho de la presa (CINE en el PreDraw de cada
        /// máquina) + la lluvia DENSA de pernos (el daño real). En P5,
        /// al cargar, EL RECORDAR: las runas escupen tu propio estilo.
        /// </summary>
        private void EstadoRayo(Player target)
        {
            if (_rayo == 0)
            {
                _rayo = 1;
                _tickRayo = 0;
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item117, NPC.Center);
                // v6.210 — EL RAYO CON SU SFX (la carta): el silbido del
                // perno estelar que se arma (0,45 s) en cada carga.
                SonarRecuerdo("Recuerdo_Telegrafo", 0.7f, pitch: -0.15f);
                NPC.netUpdate = true;
            }
            RayoTick(target);

            if (_rayo == 0 && _tickEstado >= 120)
            {
                CerrarEstado();
            }
        }

        private void RayoTick(Player target)
        {
            if (_rayo == 0) return;
            _tickRayo++;

            if (_rayo == 1)
            {
                // LA CARGA: el núcleo se llena (el cliente dibuja el crescendo).
                if (_tickRayo >= 40)
                {
                    _rayo = 2;
                    _tickRayo = 0;
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122, NPC.Center);
                    EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Aliento", PaletaVioleta);
                    NPC.netUpdate = true;
                }
                return;
            }

            // EL FUEGO (v6.211 — LA DOBLE HÉLICE, la carta: «sus ataques y
            //     proyectiles que siguen siendo iguales y simples, tienes
            //     que darles patrones geometricos»): ya no es el abanico
            //     plano de 3 — cada ráfaga nace SOBRE UNA HÉLICE DE DOS
            //     BRAZOS que gira con el tiempo (el brazo izquierdo y el
            //     derecho se intercambian cada emisión): las balas dibujan
            //     LA DOBLE TRENZA al volar, y el hueco ENTRE brazos es el
            //     punto seguro que se PASEA — se esquiva leyendo la trenza,
            //     no al azar.
            if ((_tickRayo % (Furia ? 6 : 8)) == 0 && _tickRayo <= 64)
            {
                Vector2 pred = PredPresa(target);
                float giro = _tickRayo * 0.55f;   // la hélice gira con el tiroteo
                int emision = _tickRayo / (Furia ? 6 : 8);
                for (int l = 0; l < 4; l++)
                {
                    // DOS BRAZOS opuestos + el descentrado del nivel: hélice
                    int brazo = (l + emision) % 2;                       // 0 · 1
                    float ang = giro + brazo * MathHelper.Pi            // los dos brazos
                        + (l / 2) * 0.30f - 0.15f;                      // el descentrado del brazo
                    Vector2 pos = NPC.Center + new Vector2(
                        MathF.Cos(ang), MathF.Sin(ang)) * (120f + 50f * (l / 2));
                    // y cada bala VUELA hacia el RITMO de la presa (la puntería
                    // predictiva de la casa sigue viva: la hélice APUNTA)
                    float apuntar = (pred - pos).ToRotation();
                    Vector2 v = new Vector2(MathF.Cos(apuntar), MathF.Sin(apuntar)) * 12.5f;
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, v,
                            ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                            (int)(NPC.damage * 0.45f), 2f, Main.myPlayer,
                            AtaqueDelJefeProyectil.EstiloPernoEstelar, PaletaPer,
                            NPC.whoAmI * 97 + _tickRayo * 3 + l);
                    }
                }
            }
            if (_tickRayo >= 70)
            {
                _rayo = 0;
                _tickRayo = 0;
                NPC.netUpdate = true;
            }
        }

        // ==================================================================
        //  LA NOVA PRIMORDIAL — LA CONTRACCIÓN Y EL ESTALLIDO
        // ==================================================================

        /// <summary>
        /// 45 t de contracción (el núcleo CRECE y se APRIETA — el pulso
        /// acelera en el render) y EL ESTALLIDO: 2-3 anillos de orbes
        /// ESPIRALES con HUECOS (v6.50.44: los anillos giran al abrirse
        /// — la nova que BARRE, no la que solo empuja — y los huecos se
        /// CIERRAN con la fase). En la FURIA: LA SEGUNDA NOVA — 20 t
        /// después, dos anillos rápidos con los huecos girados: la
        /// trampa para quien encontró el primer hueco y se quedó en él.
        /// </summary>
        private void EstadoNova(Player target)
        {
            // v6.50.121 — LA DERIVA VIVA (la letra: «todas las mecanicas
            //     de su combate se sienten mal»): el estado plantado ya
            //     no es una estatua — el punto de reposo ondula LATERAL
            //     ±60 px (sin(t·0.03)·60; su velocidad, cos(t·0.03)·1.8
            //     px/t, es lo que el muelle persigue): el coloso flota
            //     VIVO mientras se llena y mientras estalla.
            NPC.velocity = Vector2.Lerp(NPC.velocity,
                new Vector2(MathF.Cos(_tickEstado * 0.03f) * 1.8f, 0f), 0.15f);

            if (_tickEstado < 45)
            {
                // LA CONTRACCIÓN: se frena sobre su ondulación y se llena.
                if (_tickEstado == 1)
                {
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item117, NPC.Center);
                    // v6.210 — LA NOVA CARGA CON SU SFX (la carta): el
                    // embole que se traga la luz antes del estallido.
                    SonarRecuerdo("Recuerdo_Embole", 0.8f);
                    EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Nova", PaletaOro);
                    LibreriaDeOndas.Kick(6f, 12);
                }
                return;
            }

            if (_tickEstado == 45)
            {
                // EL ESTALLIDO: anillos espirales con huecos (4 gaps de ~30°
                // que se cierran con la fase: 0.26 rad en P1 → 0.17 en P5).
                // v6.211 — LA FLOR DE CINCO (la carta: «tienes que darles
                // patrones geometricos»): los pernos ya no se sientan en el
                // círculo uniforme — cada anillo es UN PENTÁGONO ESTRELLADO
                // (r(θ) = 1 + 0,34·cos(5θ): cinco puntas y cinco valles) y
                // el de arriba gira AL REVÉS que el de abajo: el estallido
                // dibuja UNA FLOR que se abre, no un disco.
                int anillos = Furia ? 3 : (Phase >= 3 ? 3 : 2);
                for (int a = 0; a < anillos; a++)
                {
                    float vel = 6.5f + a * 2.2f;
                    float desfase = a * MathHelper.Pi / 9f;
                    float sentido = (a % 2 == 0) ? 1f : -1f;   // los pétalos alternos
                    float hueco = Math.Max(0.17f, 0.26f - (Phase - 1) * 0.022f);
                    for (int i = 0; i < 18; i++)
                    {
                        float ang = i * MathHelper.TwoPi / 18f + desfase;
                        // LOS HUECOS: 4 sectores libres (la salida).
                        float grad = Math.Abs(MathHelper.WrapAngle(ang - desfase));
                        if (grad < hueco || Math.Abs(grad - MathHelper.PiOver2) < hueco ||
                            Math.Abs(grad - MathHelper.Pi) < hueco ||
                            Math.Abs(grad - MathHelper.Pi * 1.5f) < hueco) continue;
                        // LA FLOR: el radio MODULA con 5 pétalos (la firma
                        // geométrica — las puntas vuelan MÁS RÁPIDO)
                        float flor = 1f + 0.34f * MathF.Cos(5f * ang * sentido);
                        // v6.50.44 — LA ESPIRAL: componente TANGENCIAL (el
                        // anillo GIRA mientras se abre — las balas no
                        // radian, BARREN).
                        Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                        Vector2 tan = new Vector2(-dir.Y, dir.X) * (1.1f + a * 0.55f) * sentido;
                        Vector2 v = dir * vel * flor + tan;
                        if (Main.netMode != NetmodeID.MultiplayerClient)
                        {
                            Projectile.NewProjectile(NPC.GetSource_FromAI(),
                                NPC.Center, v,
                                ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                                (int)(NPC.damage * 0.60f), 2f, Main.myPlayer,
                                AtaqueDelJefeProyectil.EstiloPernoEstelar, PaletaPer,
                                NPC.whoAmI * 71 + a * 19 + i);
                        }
                    }
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122, NPC.Center);
                LibreriaDeOndas.Kick(11f, 22);
                NPC.netUpdate = true;
            }

            // v6.50.44 — LA SEGUNDA NOVA (solo FURIA): 20 t después, dos
            // anillos RÁPIDOS con los huecos GIRADOS — el hueco de la
            // primera ya NO sirve: hay que leer la segunda.
            if (Furia && _tickEstado == 65)
            {
                for (int a = 0; a < 2; a++)
                {
                    float vel = 9.5f + a * 2.5f;
                    float desfase = MathHelper.Pi / 5f + a * 0.4f;   // girados
                    float hueco = 0.17f;
                    for (int i = 0; i < 18; i++)
                    {
                        float ang = i * MathHelper.TwoPi / 18f + desfase;
                        float grad = Math.Abs(MathHelper.WrapAngle(ang - desfase));
                        if (grad < hueco || Math.Abs(grad - MathHelper.PiOver2) < hueco ||
                            Math.Abs(grad - MathHelper.Pi) < hueco ||
                            Math.Abs(grad - MathHelper.Pi * 1.5f) < hueco) continue;
                        Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
                        Vector2 tan = new Vector2(-dir.Y, dir.X) * (1.4f + a * 0.6f);
                        Vector2 v = dir * vel + tan;
                        if (Main.netMode != NetmodeID.MultiplayerClient)
                        {
                            Projectile.NewProjectile(NPC.GetSource_FromAI(),
                                NPC.Center, v,
                                ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                                (int)(NPC.damage * 0.55f), 2f, Main.myPlayer,
                                AtaqueDelJefeProyectil.EstiloPernoEstelar, PaletaPer,
                                NPC.whoAmI * 73 + a * 23 + i);
                        }
                    }
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122, NPC.Center);
                LibreriaDeOndas.Kick(9f, 18);
            }

            if (_tickEstado >= 95) { CerrarEstado(); }
        }

        // ==================================================================
        //  v6.50.53 — EL ESTALLIDO RADIANTE (LA IMAGEN DEL USUARIO: «te
        //  envié una imagen, crea por código un ataque del jefe que sea
        //  igual que la imagen» — el punto de luz potente: la explosión
        //  radiante con núcleo blanco-oro, anillo segmentado de emisores,
        //  rayos radiales de largo variable en 360°, chispas que vuelan y
        //  el destello que inunda la pantalla)
        // ==================================================================

        /// <summary>
        /// LA RECOGIDA (60 t SIEMPRE — ni en FURIA se acorta: el telegrafo
        /// debe leerse IGUAL todas las veces): el jefe se DETIENE, SE LLENA
        /// y el anillo se CIERRA sobre él (DibujarTelegrafos lo pinta
        /// leyendo ai[2] en cada pantalla)… y al tick 60 NACE EL PUNTO DE
        /// LUZ — el proyectil del estallido: daño en radio 600 (EL ARO que
        /// se telegrafeó) durante los primeros 12 t (la onda) y TODO el
        /// espectáculo de la imagen (los 44 rayos, el anillo de emisores,
        /// la cruz, las chispas, el flash que inunda) derritiéndose durante
        /// 2,5 s. El jefe queda PARADO en el centro de su estallido — el
        /// sol no se esconde de su propia luz.
        /// v6.50.54 — EL MULTI-ESTALLIDO (la letra: «1 vez en la fase 1,
        /// 2 veces en la fase 2… y en la fase 3 cada 1-9 ataques de otro
        /// tipo»): cada activación suelta 1 explosión en P1, 2 en P2 y 3
        /// en P3+ (t=60/105/150) — y CADA una con SU recogida telegrafiada
        /// (ai[3] lleva el tick de la próxima: el aro se re-dibuja SIEMPRE).
        /// La ESCALA («un poco más grande») viaja en ai[2] del proyectil
        /// (fase·8192 + seed) y crece con la ira del dios.
        /// </summary>
        private void EstadoEstallido(Player target)
        {
            // LA RECOGIDA: la luz se detiene y se junta.
            // v6.50.121 — LA DERIVA VIVA: la misma ondulación lateral de
            //     la nova (reposo ±60 px, sin(t·0.03); velocidad
            //     cos·1.8 px/t) — el coloso flota VIVO mientras arde y
            //     detona (el aro del telegrafo lo sigue: es suyo).
            NPC.velocity = Vector2.Lerp(NPC.velocity,
                new Vector2(MathF.Cos(_tickEstado * 0.03f) * 1.8f, 0f), 0.15f);

            if (_tickEstado == 1)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item117, NPC.Center);
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Estallido", PaletaOro);
                LibreriaDeOndas.Kick(5f, 10);
            }

            // EL MULTI-ESTALLIDO: 1 detonación en P1 · 2 en P2 · 3 en P3+.
            int detonaciones = Phase >= 3 ? 3 : Phase;
            int[] ticksDet = { 60, 105, 150 };
            for (int d = 0; d < detonaciones; d++)
            {
                if (_tickEstado == ticksDet[d] && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int dano = (int)(NPC.damage * 0.95f);
                    // LA ESCALA VIAJA EN EL SEED: ai[2] = fase·8192 + seed —
                    // el proyectil la separa (Seed = ai[2]%9973, fase = ai[2]/8192)
                    // y TODO el espectáculo crece con la ira del dios.
                    Projectile.NewProjectile(NPC.GetSource_FromAI(),
                        NPC.Center, Vector2.Zero,
                        ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                        dano, 3f, Main.myPlayer,
                        AtaqueDelJefeProyectil.EstiloEstallidoRadiante,
                        dano, NPC.whoAmI * 79 + _tickEstado + Phase * 8192);
                    NPC.netUpdate = true;
                }
            }

            // LA PRÓXIMA DETONACIÓN (viaja en ai[3]: el aro del telegrafo
            // se dibuja en los 60 t previos a CADA explosión — la señal
            // nunca falta, ni antes de la segunda ni de la tercera).
            _proximaExplosion = -1f;
            for (int d = 0; d < detonaciones; d++)
                if (_tickEstado < ticksDet[d]) { _proximaExplosion = ticksDet[d]; break; }

            int finEst = ticksDet[detonaciones - 1] + 45;
            if (_tickEstado >= finEst) { CerrarEstado(); }
        }

        // ==================================================================
        //  v6.50.54 — LAS TRES ARMAS NUEVAS DE LA INVESTIGACIÓN EMPERATRIZ
        //  (la petición: «intenta mejorar los ataques del jefe y su IA,
        //  investiga el mod mas popular de la emperatris de la luz, que la
        //  mejora sea tanto visual como de variedad, y que los ataques
        //  tengan sentido para un jefe de tipo DIOS»): LA DANZA SOLAR
        //  (Sun Dance — la rueda de rayos girando), LAS LANZAS ETERNAS
        //  (Ethereal Lance — la luz sembrada DONDE VAS, telegrafiada y
        //  translúcida hasta volar) y LA CORONA ETERNA (Everlasting
        //  Rainbow — el anillo de plumas prismáticas espiralando).
        // ==================================================================

        /// <summary>
        /// LA DANZA SOLAR — EL ATAQUE QUE UN DIOS-SOL DEBÍA TENER: el jefe
        /// se cierne sobre la presa y despliega SU RUEDA — SEIS rayos
        /// largos (860 px) que GIRAN despacio (una vuelta cada ~8,4 s) en
        /// TRES tandas desfasadas, cada una naciendo TRANSLÚCIDA los
        /// primeros 25 t (la regla de legibilidad de la casa: lo que aún
        /// no daña, se ve translúcido — el rayo se ENCIENDE de verdad
        /// cuando ya mata). La rueda CABALGA con el jefe (ai[2] = su
        /// whoAmI): hay que caminar ENTRE los rayos, moviéndose con el
        /// giro — la firma de la Emperatriz, el compás de un dios.
        /// </summary>
        private void EstadoDanza(Player target)
        {
            // SE ALZA sobre la presa: la danza barre desde arriba.
            // v6.50.121 — LA DERIVA VIVA: sin(t·0.03)·60 lateral — el
            //     coloso flota VIVO mientras la rueda gira.
            Vector2 punto = target.Center + new Vector2(
                MathF.Sin(_tickEstado * 0.03f) * 60f, -420f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (punto - NPC.Center) * 0.06f, 0.12f);

            if (_tickEstado == 1)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    // LA RUEDA: nace en el jefe y LO SIGUE (ai[2] = whoAmI).
                    Projectile.NewProjectile(NPC.GetSource_FromAI(),
                        NPC.Center, Vector2.Zero,
                        ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                        (int)(NPC.damage * 0.55f), 0f, Main.myPlayer,
                        AtaqueDelJefeProyectil.EstiloDanzaSolar,
                        Furia ? 1f : 0f, NPC.whoAmI);
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item117, NPC.Center);
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Danza", PaletaOro);
                LibreriaDeOndas.Kick(7f, 14);
                NPC.netUpdate = true;
            }

            if (_tickEstado >= 580) { CerrarEstado(); }
        }

        /// <summary>
        /// LAS LANZAS ETERNAS — EL TELEGRAFO MÁS ELEGANTE DE VANILLA, en
        /// manos del dios: DOS tandas de lanzas de luz sembradas LEJOS
        /// (620 px, en el arco DETRÁS de tu carrera — donde VAS, no donde
        /// estás: el corredor en línea recta las encuentra de frente) que
        /// primero DIBUJAN SU TRAYECTORIA (la línea fina translúcida —
        /// inofensiva mientras se ve así) y a los 50 t VUELAN a su punto.
        /// La SEGUNDA tanda es LA SENTENCIA: cae sobre tu posición ACTUAL
        /// — el que esquivó la primera mirando, paga la segunda moviéndose.
        /// </summary>
        private void EstadoLanzas(Player target)
        {
            // A FLANCO (el arquero divino no dispara de frente).
            // v6.50.121 — EL FLANCO ABSOLUTO (fin de la guerra
            //     correa-vs-flancos: el flanco ×2.5 quedaba a 1250 px y
            //     la CORREA_DUENO de 820 lo empujaba de vuelta CADA TICK
            //     — jefe clavado con velocidad neta 0). Distancia
            //     ABSOLUTA dentro de la correa: 620 px (EscalaCuerpo
            //     queda para el CUERPO) + LA DERIVA VIVA sin(t·0.03)·60
            //     lateral — el coloso flota VIVO mientras siembra.
            Vector2 lejos = target.Center + new Vector2(
                MathF.Cos(_angOrbita) * 620f + MathF.Sin(_tickEstado * 0.03f) * 60f, -280f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (lejos - NPC.Center) * 0.05f, 0.10f);

            bool primera = _tickEstado == 30;
            bool segunda = _tickEstado == 92;
            if (primera || segunda)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    SembrarLanzas(target, segunda);
                Terraria.Audio.SoundEngine.PlaySound(
                    SoundID.Item122.WithPitchOffset(segunda ? 0.25f : -0.1f), NPC.Center);
                // v6.210 — LAS LANZAS CON SU SFX (la carta): el silbido de
                // la estrella que cae (0,90 s) en cada tanda.
                SonarRecuerdo("Recuerdo_Lanza", 0.85f, segunda ? 0.15f : 0f);
                if (primera)
                {
                    EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Lanzas", PaletaOro);
                    LibreriaDeOndas.Kick(6f, 12);
                }
                NPC.netUpdate = true;
            }

            if (_tickEstado >= 175) { CerrarEstado(); }
        }

        /// <summary>LA SIEMBRA: n lanzas alrededor del ancla — cada una
        /// con SU origen (620 px, el arco trasero de tu carrera) y SU
        /// destino (el punto que van a atravesar) — el proyectil dibuja
        /// la línea y vuela (ai[1]/ai[2] = el destino · ai[3] = el daño).</summary>
        private void SembrarLanzas(Player target, bool sentencia)
        {
            int n = Math.Min(14, 8 + Phase);
            // EL ARCO: la primera tanda nace DETRÁS de tu RITMO (donde VAS);
            // LA SENTENCIA nace alrededor de tu posición ACTUAL.
            Vector2 ancla = sentencia ? target.Center : PredPresa(target);
            Vector2 atras = target.velocity.LengthSquared() > 1f
                ? Vector2.Normalize(target.velocity) : new Vector2(0f, -1f);
            float angBase = atras.ToRotation();
            for (int i = 0; i < n; i++)
            {
                float f = (i - (n - 1) * 0.5f) / Math.Max(1f, n - 1);   // -1..1
                float ang = angBase + f * 2.1f + (sentencia ? MathHelper.Pi : 0f);
                Vector2 origen = ancla + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.82f) * 620f;
                // EL DESTINO: el punto que la lanza ATRAVIESA — el ancla con
                // el abanico (la cortina que hay que cruzar por decisión).
                Vector2 destino = ancla + new Vector2(f * 360f, MathF.Abs(f) * -70f);
                // LA FIRMA (ai0 = el estilo · ai[1]/ai[2] = EL DESTINO · el
                // daño viaja en el PARÁMETRO damage — el daño manual es del
                // cauce de la casa: HerirJugador con Projectile.damage).
                Projectile.NewProjectile(NPC.GetSource_FromAI(),
                    origen.X, origen.Y, 0f, 0f,
                    ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                    (int)(NPC.damage * 0.75f), 0f, Main.myPlayer,
                    AtaqueDelJefeProyectil.EstiloLanzaEterna,
                    destino.X, destino.Y);
            }
        }

        /// <summary>
        /// LA CORONA ETERNA — EL ANILLO ARCOÍRIS DE LA EMPERATRIZ: CATORCE
        /// plumas prismáticas (cada una SU color del espectro) en círculo
        /// alrededor de la presa, espiralando HACIA AFUERA y LUEGO HACIA
        /// ADENTRO (el mismo sentido, girando — la jaula que respira) y
        /// dejando el anillo guía translúcido como única advertencia. El
        /// ancla DERIVA hacia ti (el coro de la casa): la corona TE SIGUE
        /// cantando — hay que cruzarla en el compás justo.
        /// </summary>
        private void EstadoCorona(Player target)
        {
            // EL DIOS OBSERDA desde su flanco (la corona espira alrededor TUYO).
            // v6.50.121 — EL FLANCO ABSOLUTO (fin de la guerra
            //     correa-vs-flancos: 1350 px ×2.5 contra la correa de
            //     820 cada tick = jefe clavado). 660 px ABSOLUTOS
            //     dentro de la correa + LA DERIVA VIVA sin(t·0.03)·60
            //     lateral — flota VIVO mientras el prisma espira.
            Vector2 lejos = target.Center + new Vector2(
                MathF.Cos(_angOrbita) * 660f + MathF.Sin(_tickEstado * 0.03f) * 60f, -320f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (lejos - NPC.Center) * 0.05f, 0.10f);

            if (_tickEstado == 30)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Projectile.NewProjectile(NPC.GetSource_FromAI(),
                        target.Center, Vector2.Zero,
                        ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                        (int)(NPC.damage * 0.50f), 0f, Main.myPlayer,
                        AtaqueDelJefeProyectil.EstiloCoronaEterna,
                        Furia ? 1f : 0f, NPC.whoAmI * 53);
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item70.WithPitchOffset(-0.3f), NPC.Center);
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Corona", PaletaOro);
                LibreriaDeOndas.Kick(6f, 13);
                NPC.netUpdate = true;
            }

            if (_tickEstado >= 230) { CerrarEstado(); }
        }

        // ==================================================================
        //  v6.50.57 — EL SOL DEL DIOS — EL ATAQUE ESPECIAL (la letra: «el
        //  jefe debe tener un ataque especial, debe convertirse en solo y
        //  luego lanzar ese sol al jugador… el sol que lanza el jefe debe
        //  perseguir lentamente al jugador, tener gravedad y que cresca al
        //  menos 5 a 10 veces su tamañao al convertirse en gigante roja y
        //  explotar en luz, bruma y formas, la cual hace daño»)
        // ==================================================================

        /// <summary>
        /// LA ASUNCIÓN: el dios SE DETIENE (no camina mientras es sol) y el
        /// sol NACE EN ÉL — el proyectil (EstiloSolJefe) lo VISTE: crece de
        /// chispa a sol entero blanco-dorado MIENTRAS el dios se convierte
        /// en él (80 t); al soltarlo EL LANZAMIENTO lo despide rumbo a la
        /// presa y el dios RETROCEDE por el retroceso (el cañón de luz
        /// empuja hacia atrás al que lo dispara). El resto del acto vive en
        /// el proyectil: la persiga LENTA con GRAVEDAD, LA GIGANTE ROJA ×6
        /// y la explosión de luz, bruma y formas.
        /// </summary>
        private void EstadoSol(Player target)
        {
            if (_tickEstado == 1)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int danoSol = Math.Max(1, (int)(NPC.damage * 1.05f));
                    Projectile.NewProjectile(NPC.GetSource_FromAI(),
                        NPC.Center, Vector2.Zero,
                        ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                        danoSol, 3f, Main.myPlayer,
                        AtaqueDelJefeProyectil.EstiloSolJefe,
                        danoSol, NPC.whoAmI);
                }
                Terraria.Audio.SoundEngine.PlaySound(
                    SoundID.Item117.WithPitchOffset(-0.25f), NPC.Center);
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Sol", PaletaOro);
                LibreriaDeOndas.Kick(8f, 16);
                NPC.netUpdate = true;
            }

            if (_tickEstado <= 50)
            {
                // SE DETIENE y SE ALZA: el dios no camina mientras se
                // convierte — QUIETO mientras el sol lo viste.
                // v6.50.60 — LA ASUNCIÓN ES MÁS CORTA (80→50 t): el
                // lanzamiento llega ANTES y con más rabia (el proyectil
                // del sol lleva el mismo compás).
                NPC.velocity = Vector2.Lerp(NPC.velocity,
                    new Vector2(0f, -0.35f), 0.18f);
            }
            else if (_tickEstado <= 76)
            {
                // EL RETROCESO del cañonazo (la luz devuelta lo empuja
                // atrás — el dios siente SU propio disparo).
                Vector2 atras = (NPC.Center - target.Center)
                    .SafeNormalize(Vector2.UnitY) * 2.4f;
                NPC.velocity = Vector2.Lerp(NPC.velocity, atras, 0.10f);
            }

            if (_tickEstado >= 100) CerrarEstado();
        }

        // ==================================================================
        //  v6.95 — LOS TRES HACES DEL DIOS (la letra: «su ataque es bueno
        //  para darselo al jefe pero en vez de 3 hazes de luz, que sean
        //  6 y que este posicionado de forma pareja, giren a su
        //  alrededor… el Rayo concentrado 2 como ataque definitvo… la
        //  mirada del eterno como ataque medio raro») — los proyectiles
        //  viven en Jefes/JefeHacesProjectiles.cs, TODO sobre Efectos.Haces.
        // ==================================================================

        /// <summary>
        /// LOS SEIS RENGLONES DEL DIOS: SEIS barras de tinta MÁS
        /// SEPARADAS (v6.104 — la letra: «el ataque el renglon final
        /// para el jefe es ligeramente diferente ya que los hazes estan
        /// mas separados y son 6 hazes»: el aro despejado se ABRE —
        /// RadioBoca 92→230) y LA MEZCLA DEL 50% (la letra: «a veces en
        /// un 50% de las veces se mezcla con la mirada del eterno
        /// teniendo los dos el mismo sentido horario al usarse
        /// juntos»): la MITAD de las veces, LA MIRADA DEL DIOS gira con
        /// la rueda — la MISMA velocidad angular, el MISMO sentido
        /// horario: el ojo es el séptimo renglón.
        /// </summary>
        private void EstadoRenglones(Player target)
        {
            // SE ALZA sobre la presa con la deriva viva (la casa).
            Vector2 punto = target.Center + new Vector2(
                MathF.Sin(_tickEstado * 0.02f) * 90f, -340f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (punto - NPC.Center) * 0.05f, 0.10f);

            if (_tickEstado == 1)
            {
                // LA MONEDA DEL 50%: la MITAD de las veces, un SÉPTIMO haz
                // acompaña a la rueda — MISMO sentido horario, MISMA
                // velocidad (el séptimo renglón de la letra).
                bool mezcla = Main.rand.NextBool();
                float velRueda = Furia ? 0.024f : 0.015f;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    // v6.222 — LA RUEDA DE SEIS ES AHORA SEIS IRAS (la carta:
                    // «el tambien debe usar la Ira de un ser exterior»): el
                    // viejo JefeRenglonesProj se retira; cada renglón es un
                    // haz de la librería única naciendo a 230 px del jefe y
                    // girando a la velocidad de la rueda de siempre.
                    int daño = Math.Max(1, (int)(NPC.damage * 0.70f));
                    for (int k = 0; k < 6; k++)
                        IraDelRecuerdo.Lanzar(NPC,
                            new ConductaIraDeLaRueda(k * MathHelper.TwoPi / 6f, 230f, velRueda),
                            daño);
                    if (mezcla)
                        // EL SÉPTIMO: la vieja Mirada de la rueda — un haz
                        // LARGO (3000 px) nacido en el propio jefe (radio 0:
                        // la boca es su centro) girando con la rueda.
                        IraDelRecuerdo.Lanzar(NPC,
                            new ConductaIraDeLaRueda(0f, 0f, velRueda, 3000f),
                            Math.Max(1, (int)(NPC.damage * 0.75f)));
                }
                Terraria.Audio.SoundEngine.PlaySound(
                    SoundID.Item122.WithPitchOffset(-0.35f), NPC.Center);
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Renglones", PaletaVioleta);
                LibreriaDeOndas.Kick(6f, 12);
                NPC.netUpdate = true;
            }

            if (_tickEstado >= 230) CerrarEstado();
        }

        /// <summary>
        /// EL RAYO CONCENTRADO DEL DIOS — EL ATAQUE DEFINITIVO (la firma
        /// que abre LA FURIA): 90 t de carga y 300 t de cono barriendo la
        /// arena — el temblor sostenido y el loop grave de la casa. El dios
        /// SE DETIENE a canalizar (solo la deriva): la carga se lee, el
        /// cono se esquiva corriendo EN PERPENDICULAR.
        /// v6.222 — EL RECUEERDO DISPARA LA IRA (la carta: «el tambien debe
        /// usar la Ira de un ser exterior»): el viejo JefeRC2Proj se retira
        /// y el definitivo es AHORA un haz de la librería única — misma
        /// luz, misma pila de capas, misma corona que el grimorio y el
        /// Sello — con la conducta de siempre.
        /// </summary>
        private void EstadoRC2(Player target)
        {
            // LA CARGA LO CLAVA: el definitivo no se canaliza corriendo —
            // la deriva viva apenas lo mece.
            if (_tickEstado <= 90)
                NPC.velocity = Vector2.Lerp(NPC.velocity,
                    new Vector2(MathF.Sin(_tickEstado * 0.03f) * 0.8f, -0.2f), 0.15f);
            else
                NPC.velocity = Vector2.Lerp(NPC.velocity, Vector2.Zero, 0.10f);

            if (_tickEstado == 1)
            {
                // v6.210 — EL DEFINITIVO CON SU SFX (la carta): el rayo del
                // recuerdo (1,4 s) al nacer la carga del cono.
                SonarRecuerdo("Recuerdo_Rayo", 0.95f);
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    IraDelRecuerdo.Lanzar(NPC,
                        new ConductaIraConcentradaDelRecuerdo(),
                        Math.Max(1, (int)(NPC.damage * 1.05f)));
                }
                NPC.netUpdate = true;
            }

            if (_tickEstado >= 440) CerrarEstado();
        }

        /// <summary>
        /// LA MIRADA DEL DIOS — v6.211 era el rayo concentrado; v6.222 — LA
        /// IRA DEL RECUEERDO (la carta: «el tambien debe usar la Ira de un
        /// ser exterior»): la MISMA conducta del definitivo (carga 90 t →
        /// cono 300 t que barre) con la luz de la Ira, disparada desde el
        /// cuerpo del jefe. El jefe QUIETO mientras sentencia (la deriva
        /// viva apenas lo mece). Se esquiva corriendo EN PERPENDICULAR al
        /// cono.
        /// </summary>
        private void EstadoMirada(Player target)
        {
            // LA CARGA LO CLAVA: el rayo concentrado no se
            // canaliza persiguiendo — la deriva viva apenas lo mece.
            if (_tickEstado <= 100)
                NPC.velocity = Vector2.Lerp(NPC.velocity,
                    new Vector2(MathF.Sin(_tickEstado * 0.03f) * 0.8f, -0.2f), 0.15f);
            else
                NPC.velocity = Vector2.Lerp(NPC.velocity, Vector2.Zero, 0.10f);

            if (_tickEstado == 1)
            {
                // EL RAYO CON SU SFX: el silbido del conjuro que
                // se arma (0,45 s) en cada carga.
                SonarRecuerdo("Recuerdo_Telegrafo", 0.8f);
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    IraDelRecuerdo.Lanzar(NPC,
                        new ConductaIraConcentradaDelRecuerdo(),
                        Math.Max(1, (int)(NPC.damage * 1.05f)));
                }
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Mirada", PaletaVioleta);
                NPC.netUpdate = true;
            }

            if (_tickEstado >= 420) CerrarEstado();
        }

        /// <summary>
        /// v6.104 — LA MIRADA QUE CAE DEL CIELO (la letra: «tambien usa
        /// en la fase 2 la mirada del eterno pero como hacez que caen
        /// del cielo y que sean 6 en vertical y 6 en horizontal, luego
        /// se mueven en diagonal y vuelven a ser lanzado»): LA REJILLA
        /// DEL OJO — DOCE haces de La Mirada del Eterno cayendo del
        /// cielo sobre la arena: SEIS VERTICALES y SEIS HORIZONTALES,
        /// que ARDEN, giran 45° y SE DESLIZAN en diagonal… y se
        /// RELANZAN. El dios SE ALZA a mirar la rejilla que escribió
        /// (la rejilla vive donde estaba la presa: se LEE, no persigue).
        /// </summary>
        private void EstadoMiradaCielo(Player target)
        {
            // EL DIOS SE APARTA y SE ALZA: la rejilla es la que castiga —
            // él solo la escribe desde arriba.
            Vector2 punto = target.Center + new Vector2(
                MathF.Sin(_tickEstado * 0.018f) * 150f, -460f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (punto - NPC.Center) * 0.05f, 0.10f);

            if (_tickEstado == 1)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    // v6.222 — LA REJILLA DEL CIELO ES AHORA DOCE IRAS (la
                    // carta: «el tambien debe usar la Ira de un ser
                    // exterior»): el viejo JefeMiradaCieloProj se retira; las
                    // SEIS VERTICALES y las SEIS HORIZONTALES nacen YA EN SU
                    // SITIO (la boca de cada línea viaja con el proyectil: se
                    // reconstruye igual en todas las máquinas), donde estaba
                    // la presa, con los cinco actos de siempre (aviso → fuego
                    // → diagonal → segundo fuego → disolución).
                    int daño = Math.Max(1, (int)(NPC.damage * 0.85f));
                    Vector2 centro = target.Center;
                    for (int k = 0; k < 3; k++)
                    {
                        // las verticales (rumbo 0), cada una a su lado del centro
                        IraDelRecuerdo.Lanzar(NPC, new ConductaIraDeLaRejilla(), daño,
                            centro + new Vector2((k - 1) * 190f, 0f), 0f);
                        // las horizontales (rumbo π/2), desplazadas en Y
                        IraDelRecuerdo.Lanzar(NPC, new ConductaIraDeLaRejilla(), daño,
                            centro + new Vector2(0f, (k - 1) * 150f), MathHelper.PiOver2);
                    }
                }
                Terraria.Audio.SoundEngine.PlaySound(
                    SoundID.Item122.WithPitchOffset(-0.5f), NPC.Center);
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.MiradaCielo", PaletaVioleta);
                LibreriaDeOndas.Kick(5f, 14);
                NPC.netUpdate = true;
            }

            // LA REJILLA vive 320 t — el dios la espera entera (más el
            // respiro de la casa).
            if (_tickEstado >= 345) CerrarEstado();
        }

        /// <summary>
        /// v6.104 — EL RAYO DE PRUEBA C DEL DIOS (la letra: «para la fase
        /// 3 se usara el rayo de prueba C un ataque que se usara siempre
        /// que se lancen al menos 2 veces los ataques anteriores en la
        /// fase 3»): EL CONDUCTO ONÍRICO — la carga de LOS SEIS SOLES
        /// (los destellos de 4 puntas naciendo LEJOS y CAYENDO hacia la
        /// boca del dios) y el cono del sueño con su doble glow, su
        /// núcleo suave y su aguja. LA LEY que lo dispara vive en
        /// ElegirAtaque: DOS ataques previos (Mirada · Renglones ·
        /// Mirada del Cielo) en fase 3 = el sueño sale SIEMPRE.
        /// </summary>
        private void EstadoPruebaC(Player target)
        {
            // LA CARGA LO CLAVA (el conducto no se canaliza corriendo).
            if (_tickEstado <= 110)
                NPC.velocity = Vector2.Lerp(NPC.velocity,
                    new Vector2(MathF.Sin(_tickEstado * 0.026f) * 0.7f, -0.2f), 0.15f);
            else
                NPC.velocity = Vector2.Lerp(NPC.velocity, Vector2.Zero, 0.10f);

            if (_tickEstado == 1)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    // v6.222 — EL SUEÑO ES AHORA LA IRA (la carta: «el tambien
                    // debe usar la Ira de un ser exterior»): el viejo
                    // JefePruebaCProj se retira; el conducto onírico es un haz
                    // de la librería con la carga de los SEIS SOLES y el cono
                    // que persigue más rápido y barre más ancho. LA LEY que lo
                    // dispara (DOS ataques previos en fase 3) sigue viva en
                    // ElegirAtaque.
                    IraDelRecuerdo.Lanzar(NPC,
                        new ConductaIraDelSueno(),
                        Math.Max(1, (int)(NPC.damage * 0.95f)));
                }
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.PruebaC", PaletaVioleta);
                NPC.netUpdate = true;
            }

            if (_tickEstado >= 460) CerrarEstado();
        }

        /// <summary>
        /// v6.113 — EL HAZ DEL VEREDICTO (la letra: «mejora los hazes del
        /// jefe, y añade nuevos hazes y mas seguido»): EL FARO DEL DIOS —
        /// la carga del radar que ESCRIBE el barrido completo (la línea
        /// fina recorriendo el camino en 40 t) y luego EL HAZ de 2.400 px
        /// encendido girando a través de la arena (155°, lento y
        /// constante — se esquiva leyéndolo, no corriendo). El compás de
        /// los haces (cada 2-4 ataques) y la carta de la fase lo sacan.
        /// </summary>
        private void EstadoVeredicto(Player target)
        {
            // EL DIOS SE ALZA SERENO (el faro no persigue: ilumina).
            Vector2 punto = target.Center + new Vector2(
                MathF.Sin(_tickEstado * 0.022f) * 110f, -440f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (punto - NPC.Center) * 0.06f, 0.10f);

            if (_tickEstado == 1)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    // v6.222 — EL FARO DEL VEREDICTO ES AHORA LA IRA (la
                    // carta: «el tambien debe usar la Ira de un ser
                    // exterior»): el viejo JefeVeredictoProj se retira; el
                    // radar de la carga y el barrido de 2,7 rad en 135 t son
                    // un haz de la librería con la línea de radar propia.
                    IraDelRecuerdo.Lanzar(NPC,
                        new ConductaIraDelFaro(),
                        Math.Max(1, (int)(NPC.damage * 0.95f)));
                }
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Veredicto", PaletaOro);
                LibreriaDeOndas.Kick(6f, 14);
                NPC.netUpdate = true;
            }

            // LA VIDA DEL FARO: 40 de carga + 135 de barrido + 35 de
            // disolución (210 t) + el respiro de la casa.
            if (_tickEstado >= 235) CerrarEstado();
        }

        /// <summary>
        /// v6.50.57 — EL CIERRE CON COREOGRAFÍA: si la danza tiene pasos en
        /// la cola, el SIGUIENTE entra YA — sin pasar por la órbita (la
        /// cadena de la Emperatriz: los ataques se pasan el turno); si la
        /// cola está vacía, la órbita de siempre.
        /// </summary>
        protected void CerrarEstado()
        {
            if (_coreoLargo > 0)
            {
                int siguiente = _coreoCola[0];
                for (int i = 1; i < _coreoLargo; i++) _coreoCola[i - 1] = _coreoCola[i];
                _coreoLargo--;

                _anteultimoAtaque = _ultimoAtaque;
                _ultimoAtaque = siguiente;

                // (v6.210 — la contabilidad de los compases MURIÓ con
                //  ellos: el plato encadenado ya no re-arma nada — la
                //  próxima elección tira su cadencia al vuelo. Solo el
                //  destello encadenado conserva su deber de rumbo.)
                if (siguiente == EST_DESTELLO)
                {
                    _cadenasDestello = 1;
                    Player tD = Main.player[NPC.target];
                    if (tD != null && tD.active && !tD.dead)
                        PrepararDestello(tD);
                }

                _estado = siguiente;
                _tickEstado = 0;
                NPC.netUpdate = true;
                return;
            }
            _estado = EST_FLOTAR;
            _tickEstado = 0;
        }

        /// <summary>
        /// v6.50.57 — LA DANZA ESCRITA (la investigación de los jefes-DIOS:
        /// la Emperatriz de vanilla y los jefes supremos del
        /// género — TODOS encadenan ataques sin respiro): EL SOL abre la
        /// danza (el ataque especial), las armas del dios se pasan el turno
        /// SIN volver a la órbita y EL ESTALLIDO cierra con su firma. P3 la
        /// corta · P4 la completa · P5 (LA FURIA) la larga entera.
        /// </summary>
        private void EncadenarCoreografia()
        {
            _coreoLargo = 0;
            void Paso(int s)
            {
                if (_coreoLargo < _coreoCola.Length) _coreoCola[_coreoLargo++] = s;
            }
            // v6.104 — LA DANZA NUEVA (la letra: «cambia toda la
            // coreagrafia de los jefes y mejora sus ataques»): las
            // armas de la carta nueva TEJEN la cadena — LA MIRADA
            // abre la lectura, LA REJILLA DEL CIELO cerca la arena, el
            // RENGLÓN FINAL barre y EL SUEÑO del Prueba C responde a
            // los DOS ANTERIORES (la ley hecha danza).
            Paso(EST_SOL);                       // el dios SE VUELVE sol y lo lanza
            Paso(EST_MIRADA);                    // el ojo lee primero (común ya)
            if (Phase >= 2) Paso(EST_MIRADA_CIELO);  // la rejilla del cielo
            if (Phase >= 3) Paso(EST_RENGLONES);     // la rueda de tinta separada
            if (Phase >= 3) Paso(EST_PRUEBAC);       // el sueño responde a los dos
            // v6.113 — LOS DOS PLATOS NUEVOS DE LA DANZA: LOS MUROS del
            // juicio a pantalla completa y EL FARO del veredicto barriendo
            // la arena (la letra: «mejora los ataques del jefe, los
            // visuales y toda la coreografia»).
            if (Phase >= 4) Paso(EST_JUICIO);        // los muros: la fila que no se cruza
            if (Phase >= 4) Paso(EST_VEREDICTO);     // el faro: el barrido que la cierra
            if (Phase >= 4) Paso(EST_TELAR);     // la jaula mientras el sol vuela
            Paso(EST_DANZA);                     // la rueda de rayos de la EoL
            if (Phase >= 4) Paso(EST_LANZAS);    // la sentencia sobre tu carrera
            if (Phase >= 5) Paso(EST_CORONA);    // la furia: el prisma completo
            if (Phase >= 5) Paso(EST_RC2);       // v6.95 — la furia: EL DEFINITIVO (el cono del conjuro)
            Paso(EST_ESTALLIDO);                 // el cierre radiante SIEMPRE
        }

        // ==================================================================
        //  LA CRUZ DE LUZ — LOS CUATRO CHORROS GIRANDO (fase 3+)
        // ==================================================================

        /// <summary>
        /// LA ASPIRADORA: la luz se queda CASI quieta en su órbita y
        /// escupe CUATRO chorros de pernos en cruz — la cruz GIRA lento
        /// (0.011 rad/t: una vuelta cada ~9.5 s) y barre la arena. Y
        /// v6.50.44 — LA RESPIRACIÓN y LA CONTRACRUZ: los chorros ONDULAN
        /// su velocidad (olas de presión — hay ventanas honestas para
        /// acercarse) y en P4+ TRES chorros más giran AL REVÉS: la doble
        /// cruz que no se puede orbitar tranquila.
        /// </summary>
        private void EstadoCruz(Player target)
        {
            // se aparta de la presa: la cruz necesita espacio.
            // v6.50.121 — EL FLANCO ABSOLUTO (fin de la guerra
            //     correa-vs-flancos: 1300 px ×2.5 contra la correa de
            //     820 cada tick = jefe clavado). 640 px ABSOLUTOS
            //     dentro de la correa + LA DERIVA VIVA sin(t·0.03)·60
            //     lateral — flota VIVO mientras la cruz barre.
            Vector2 lejos = target.Center + new Vector2(
                MathF.Cos(_angOrbita) * 640f + MathF.Sin(_tickEstado * 0.03f) * 60f, -300f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (lejos - NPC.Center) * 0.05f, 0.10f);

            if (_tickEstado >= 30 && (_tickEstado % (Furia ? 6 : 8)) == 0 && _tickEstado <= 200)
            {
                float giro = _tickEstado * 0.011f * (Furia ? 1.5f : 1f);
                // v6.50.44 — LA RESPIRACIÓN: la velocidad ONDULA (9 ± 2.6
                // — olas de presión, ventanas para acercarse).
                float pulsar = 9f + MathF.Sin(_tickEstado * 0.05f) * 2.6f;
                for (int b = 0; b < 4; b++)
                {
                    float ang = giro + b * MathHelper.PiOver2;
                    Vector2 v = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * pulsar;
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        Projectile.NewProjectile(NPC.GetSource_FromAI(),
                            NPC.Center, v,
                            ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                            (int)(NPC.damage * 0.50f), 2f, Main.myPlayer,
                            AtaqueDelJefeProyectil.EstiloPernoEstelar, PaletaPer,
                            NPC.whoAmI * 83 + _tickEstado + b * 7);
                    }
                }
                // v6.50.44 — LA CONTRACRUZ (P4+): tres chorros girando AL
                // REVÉS (×1.35 más rápido) — la doble cruz.
                if (Phase >= 4)
                {
                    for (int b = 0; b < 3; b++)
                    {
                        float ang = -giro * 1.35f + b * (MathHelper.TwoPi / 3f);
                        Vector2 v = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * (pulsar * 0.85f);
                        if (Main.netMode != NetmodeID.MultiplayerClient)
                        {
                            Projectile.NewProjectile(NPC.GetSource_FromAI(),
                                NPC.Center, v,
                                ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                                (int)(NPC.damage * 0.50f), 2f, Main.myPlayer,
                                AtaqueDelJefeProyectil.EstiloPernoEstelar, PaletaPer,
                                NPC.whoAmI * 87 + _tickEstado + b * 11);
                        }
                    }
                }
                if ((_tickEstado % 24) == 0)
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item9, NPC.Center);
            }

            if (_tickEstado >= 240) { CerrarEstado(); }
        }

        // ==================================================================
        //  EL DESTELLO — LA EMBESTIDA A VELOCIDAD LUZ
        // ==================================================================

        /// <summary>Prepara un destello: rumbo DIRECTO a la presa.</summary>
        private void PrepararDestello(Player target)
        {
            // v6.50.54 — CENTRADO EN EL JUGADOR (la letra: «ese dash que sea
            // mas corto y que este centrado en el jugador"): el rumbo apunta
            // DIRECTO a la posición predicha — el CORTE LATERAL de la .44
            // (pred + perp·150, el flanco de la huida) mandaba la luz «a
            // ningún lado» cuando la presa cambiaba de rumbo. El dios embiste
            // DONDE ESTÁS, no donde no puedes estar.
            Vector2 pred = PredPresa(target);
            _angDestello = (pred - NPC.Center).ToRotation();
            _minaPuesta = false;   // la mina es una por cruzamiento
            NPC.velocity *= 0.25f;
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
            EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Carga", PaletaOro);
            LibreriaDeOndas.Kick(7f, 14);
            NPC.netUpdate = true;
        }

        /// <summary>
        /// EL HEREDERO DEL RAM: 20 t de LÍNEA GUÍA (el cliente dibuja el
        /// rayo de puntería creciendo) y EL CRUCE a 46 px/t A TRAVÉS de
        /// la posición predicha — con ESTELA de fantasmas. La CADENA
        /// (fase 3+): 2-3 destellos seguidos, cada uno con rumbo NUEVO
        /// (la vuelta en U de la v6.50.34, ahora en cualquier ángulo).
        /// </summary>
        private void EstadoDestello(Player target)
        {
            // === EL TELEGRAPH (0..20): la línea de luz que apunta ===
            if (_tickEstado <= 20)
            {
                NPC.velocity = Vector2.Lerp(NPC.velocity, Vector2.Zero, 0.14f);
                if (_tickEstado == 1)
                {
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                    // v6.210 — LA CARGA DE LA EMBESTIDA CON SU SFX (la
                    // carta): el bufido de la carga (0,55 s).
                    SonarRecuerdo("Recuerdo_Carga", 0.9f);
                }
                return;
            }

            // === EL CRUCE: a velocidad luz por la línea (v6.50.54 — MÁS
            //     CORTO: 44→34 px/t — la embestida legible que CRUZA tu
            //     posición y frena, no la que desaparece del mapa) ===
            float vel = 34f + Phase * 2f + (Furia ? 3f : 0f);
            Vector2 rumbo = new Vector2(MathF.Cos(_angDestello), MathF.Sin(_angDestello));
            NPC.velocity = Vector2.Lerp(NPC.velocity, rumbo * vel, 0.30f);

            // v6.50.44 — LA ESTELA MINADA (P3+): al pasar junto a tu
            // posición, la luz deja UNA MINA ESTELAR — el punto donde
            // estabas deja de ser seguro (castiga el esquivo perezoso:
            // volver corriendo por donde viniste).
            if (Phase >= 3 && !_minaPuesta && _tickEstado > 20 &&
                Vector2.Distance(NPC.Center, target.Center) < 240f * EscalaCuerpo)
            {
                _minaPuesta = true;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Projectile.NewProjectile(NPC.GetSource_FromAI(),
                        target.Center, Vector2.Zero,
                        ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                        (int)(NPC.damage * 0.70f), 2f, Main.myPlayer,
                        AtaqueDelJefeProyectil.EstiloMinaEstelar, 0f,
                        NPC.whoAmI * 53 + _cadenasDestello);
                }
            }

            // el cruce terminó (v6.50.54 — CORTO Y CENTRADO): pasó AL
            // jugador y se apagó — cuando se ALEJA del objetivo, a los 58 t
            // o a 1200 px, la embestida muere (antes: 1900 px y 90 t = el
            // «dash que no va a ninguna parte»).
            float distD = Vector2.Distance(NPC.Center, target.Center);
            bool alejando = Vector2.Dot(NPC.velocity, target.Center - NPC.Center) < 0f;
            if (_tickEstado > 34 && (alejando || _tickEstado > 58 || distD > 1200f))
            {
                int maxCadena = Furia ? 3 : (Phase >= 3 ? 2 : 1);
                if (_cadenasDestello < maxCadena)
                {
                    _cadenasDestello++;
                    _tickEstado = 0;
                    PrepararDestello(target);   // rumbo NUEVO a la presa
                    return;
                }
                CerrarEstado();
            }
        }

        // ==================================================================
        //  v6.50.46 — EL VÓRTICE PRIMORDIAL (el relevo del eclipse)
        //  (la petición: «la fase final, la luz se apaga y solo brillan
        //  las balas, se ve mal, quitala y crea una nueva fase que sea
        //  mejor») — el apagón MURIÓ: la luz ya no se apaga NUNCA. El
        //  relevo es TODO lo contrario: MÁS luz. El jefe se alza sobre
        //  la presa, sus rayos GIRAN más rápido (el sol que acelera) y
        //  decreta LA GALAXIA: brazos de pernos dorados nacen en
        //  espiral alrededor del jugador y ROTAN mientras COLAPSAN
        //  hacia el centro — un remolino de estrellas que hay que leer
        //  y cruzar POR LOS HUECOS, moviéndose CON el giro. Tres
        //  oleadas (cuatro en furia), cada una girada y más hambrienta.
        // ==================================================================

        /// <summary>
        /// LA FIRMA DE LA FASE FINAL: la luz no se apaga — se ENROSACA.
        /// El jefe canaliza arriba (40 t de crescendo: los rayos del sol
        /// giran a cuádruple velocidad en el render) y suelta LA GALAXIA:
        /// 3 brazos (4 en furia) de 12 pernos cada uno, sembrados a lo
        /// largo de una espiral alrededor de la presa y lanzados con
        /// velocidad TANGENCIAL (el giro) + HUNDIMIENTO hacia adentro (el
        /// colapso) — el remolino que se cierra. Segunda galaxia girada
        /// (y tercera en furia): los huecos se mueven, el giro no se
        /// detiene. La luz INUNDA el campo: nada de oscuridad, SOLO
        /// estrellas doradas girando alrededor tuyo.
        /// </summary>
        private void EstadoVortice(Player target)
        {
            // SE ALZA y casi se clava: el sol que ordena su propia luz.
            // v6.50.121 — LA DERIVA VIVA: sin(t·0.03)·60 lateral — el
            //     coloso flota VIVO mientras la galaxia gira.
            Vector2 punto = target.Center + new Vector2(
                MathF.Sin(_tickEstado * 0.03f) * 60f, -480f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (punto - NPC.Center) * 0.05f, 0.10f);

            if (_tickEstado == 1)
            {
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item117, NPC.Center);
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Vortice", PaletaOro);
                LibreriaDeOndas.Kick(6f, 14);
            }

            // LAS GALAXIAS: dos oleadas (tres en furia), cada una GIRADA
            // y con más hambre de colapso.
            bool segunda = _tickEstado == (Furia ? 110 : 120);
            bool tercera = Furia && _tickEstado == 190;
            if (_tickEstado == 40 || segunda || tercera)
                SoltarGalaxia(target, _tickEstado == 40 ? 0 : (segunda ? 1 : 2));

            if (_tickEstado >= 250) { CerrarEstado(); }
        }

        /// <summary>
        /// LA SIEMBRA DE UNA GALAXIA: brazos en espiral alrededor de la
        /// presa — cada perno nace en su lugar de la espiral (radio de
        /// 150 a 630 px) y sale disparado TANGENCIALMENTE (la rotación
        /// del remolino) con un HUNDIMIENTO hacia adentro (el colapso).
        /// Los HUECOS entre brazos son las puertas — y giran con el
        /// remolino.
        /// </summary>
        private void SoltarGalaxia(Player target, int indice)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            int brazos = Furia ? 4 : 3;
            float giro0 = indice * 0.95f + Main.rand.NextFloat(0.35f);
            float hambre = 0.65f + indice * 0.45f;   // cada oleada colapsa más rápido
            for (int b = 0; b < brazos; b++)
            {
                float faseBrazo = giro0 + b * MathHelper.TwoPi / brazos;
                for (int p = 0; p < 12; p++)
                {
                    float tP = p / 11f;                          // 0→1 a lo largo del brazo
                    float ang = faseBrazo + tP * 1.9f;           // el enrollado
                    float r = 150f + tP * 480f;                  // del borde interno al externo
                    Vector2 pos = target.Center +
                        new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.78f) * r;
                    // LA VELOCIDAD DEL REMOLINO: tangencial (ω·r — gira
                    // más rápido cuanto más lejos, como un disco) + el
                    // hundimiento hacia adentro (la galaxia colapsa).
                    Vector2 radial = new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.78f);
                    Vector2 tangencial = new Vector2(-radial.Y, radial.X);
                    Vector2 v = tangencial * (r * 0.021f) - radial * hambre;
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, v,
                        ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                        (int)(NPC.damage * 0.45f), 2f, Main.myPlayer,
                        AtaqueDelJefeProyectil.EstiloPernoEstelar, PaletaPer,
                        NPC.whoAmI * 61 + indice * 29 + b * 13 + p);
                }
            }
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(0.2f), NPC.Center);
            LibreriaDeOndas.Kick(8f, 16);
            NPC.netUpdate = true;
        }

        // ==================================================================
        //  v6.50.45 — LAS ARMAS DEL MOD EN MANOS DE LA LUZ
        //  (la petición: el jefe usa LOS PROYECTILES DE LOS BASTONES)
        // ==================================================================

        /// <summary>
        /// v6.50.54 — EL RELOJ DE LA CORONA (la letra: «son 4 ataques
        /// grandes, pero no debe ser asi, debe ser un solo ataque grande
        /// centrado en el jefe y que debe moverse con el jefe»): YA NO EL
        /// ANILLO DE CUATRO — UN SOLO RELOJ GIGANTE (×7.5 — la catedral del
        /// tiempo) que NACE EN EL JEFE y CABALGA CON ÉL: el proyectil lee
        /// ai[2] = el whoAmI del dios y lo SIGUE (la goma suave de Lerp).
        /// El PESO de la arena aplasta alrededor DEL JEFE (radio 560) y
        /// cada INVERSIÓN es el pulso que HUNDE — el tiempo cae del cielo
        /// DONDE ESTÁ EL DIOS, no donde estabas tú.
        /// </summary>
        private void EstadoReloj(Player target)
        {
            // SE ALZA (el reloj necesita cielo sobre su presa).
            // v6.50.121 — LA DERIVA VIVA: sin(t·0.03)·60 lateral — el
            //     coloso flota VIVO mientras la catedral pesa.
            Vector2 punto = target.Center + new Vector2(
                MathF.Sin(_tickEstado * 0.03f) * 60f, -460f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (punto - NPC.Center) * 0.06f, 0.12f);

            if (_tickEstado == 30)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    // v6.50.59 — EL RELOJ DE TODA LA FASE 2 (la letra: «el
                    // ataque reloj de arena del jefe es muy corto, deberia
                    // durar al menos toda la fase 2 completa»): en fase 2 el
                    // reloj nace PERMANENTE (ai[1]=2) — INMORTAL mientras
                    // la fase 2 viva, cabalgando al jefe por TODA la fase
                    // (los demás platos siguen saliendo CON el reloj encima)
                    // y disuelto al primer tick de fase 3. En fases 3+ el
                    // plato es el de siempre (la catedral de 620 t). EL
                    // RELOJ ÚNICO: si el permanente YA está vivo, no nace
                    // otro — solo el anuncio de que sigue allí.
                    bool permanente = Phase == 2 && !Furia;
                    if (permanente && !RelojPermanenteVivo())
                    {
                        int idxR = Projectile.NewProjectile(NPC.GetSource_FromAI(),
                            NPC.Center, Vector2.Zero,
                            ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                            (int)(NPC.damage * 0.60f), 0f, Main.myPlayer,
                            AtaqueDelJefeProyectil.EstiloRelojGigante,
                            2f, NPC.whoAmI);
                        _relojPermanente = idxR;
                    }
                    else if (!permanente)
                    {
                        Projectile.NewProjectile(NPC.GetSource_FromAI(),
                            NPC.Center, Vector2.Zero,
                            ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                            (int)(NPC.damage * 0.60f), 0f, Main.myPlayer,
                            AtaqueDelJefeProyectil.EstiloRelojGigante,
                            Furia ? 1f : 0f, NPC.whoAmI);
                    }
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item45.WithPitchOffset(-0.4f), NPC.Center);
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Reloj", PaletaOro);
                LibreriaDeOndas.Kick(8f, 18);
                NPC.netUpdate = true;
            }

            // v6.50.59 — LA FASE 2 SUELTA EL ESTADO ANTES (120 t): el reloj
            // PERMANENTE ya vuela solo cabalgando al jefe — el dios vuelve
            // a la pelea con la catedral del tiempo ENCIMA. Las fases 3+
            // mantienen los 210 t de la catedral clásica.
            int cierreReloj = Phase == 2 ? 120 : 210;
            if (_tickEstado >= cierreReloj) { CerrarEstado(); }
        }

        /// <summary>
        /// v6.50.59 — ¿El RELOJ PERMANENTE de la fase 2 sigue vivo? (el
        /// menú lo lee: con el reloj de toda-la-fase en la mesa, el plato
        /// EST_RELOJ SALE de la rotación — el jefe pelea CON él, no lo
        /// re-invoca).
        /// </summary>
        private bool RelojPermanenteVivo()
        {
            if (_relojPermanente < 0 || _relojPermanente >= Main.maxProjectiles) return false;
            Projectile r = Main.projectile[_relojPermanente];
            return r != null && r.active &&
                r.type == ModContent.ProjectileType<AtaqueDelJefeProyectil>() &&
                r.ai[0] == AtaqueDelJefeProyectil.EstiloRelojGigante &&
                r.ai[1] >= 2f;
        }

        /// <summary>
        /// EL CORO ESPECTRAL (la petición: «el jefe deberia usar el
        /// proyectil de baston del coro espectral»). Seis notas de luz
        /// fantasmales orbitan a la PRESA — cada ciclo canta la nota
        /// siguiente y su anillo de onda se expande: el frente del anillo
        /// corta a quien atraviesa. Daño bajo pero FRECUENTE: el canto
        /// castiga al que se queda quieto escuchándolo.
        /// </summary>
        private void EstadoCoro(Player target)
        {
            // LA CANTORA: se aparta a flanco (el coro canta alrededor TUYO,
            // no de ella).
            // v6.50.121 — EL FLANCO ABSOLUTO (fin de la guerra
            //     correa-vs-flancos: 1400 px ×2.5 contra la correa de
            //     820 cada tick = jefe clavado). 680 px ABSOLUTOS
            //     dentro de la correa + LA DERIVA VIVA sin(t·0.03)·60
            //     lateral — flota VIVO mientras el coro canta.
            Vector2 lejos = target.Center + new Vector2(
                MathF.Cos(_angOrbita) * 680f + MathF.Sin(_tickEstado * 0.03f) * 60f, -320f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (lejos - NPC.Center) * 0.05f, 0.10f);

            if (_tickEstado == 40)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Projectile.NewProjectile(NPC.GetSource_FromAI(),
                        target.Center, Vector2.Zero,
                        ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                        (int)(NPC.damage * 0.42f), 0f, Main.myPlayer,
                        AtaqueDelJefeProyectil.EstiloCoroJefe,
                        Furia ? 1f : 0f, NPC.whoAmI * 37);
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item70.WithPitchOffset(-0.2f), NPC.Center);
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Coro", PaletaOro);
                NPC.netUpdate = true;
            }

            if (_tickEstado >= 140) { CerrarEstado(); }
        }

        /// <summary>
        /// LA MANADA ASTRAL (la petición: «el jefe deberia usar el
        /// proyectil de la manada astral, pero con menos vida y mas
        /// lentos, pero en mayor numero»). Los cazadores del bastón, al
        /// servicio de la luz — pero de VERDAD: son NPCs con vida propia
        /// (MENOS VIDA: se matan), persiguen DESPACIO (MÁS LENTOS) y
        /// llegan en CAMADA (MÁS NÚMERO: dos oleadas de cinco). La luz
        /// suelta a los perros del cielo.
        /// </summary>
        private void EstadoManada(Player target)
        {
            // LA CAMADA: el jefe se alza y abre las jaulas.
            // v6.50.121 — LA DERIVA VIVA: sin(t·0.03)·60 lateral — el
            //     coloso flota VIVO mientras abre las jaulas.
            Vector2 punto = target.Center + new Vector2(
                MathF.Sin(_tickEstado * 0.03f) * 60f, -560f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (punto - NPC.Center) * 0.06f, 0.12f);

            if (_tickEstado == 30 || _tickEstado == 80)
            {
                SoltarManada(target);
                if (_tickEstado == 30)
                {
                    EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Manada", PaletaVioleta);
                    LibreriaDeOndas.Kick(7f, 15);
                }
            }

            if (_tickEstado >= 140) { CerrarEstado(); }
        }

        /// <summary>La jaula se abre: hasta 10 cazadores astrales vivos (la casa: NUNCA más).</summary>
        private void SoltarManada(Player target)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            int vivos = ContarCazadores();
            int n = Math.Min(5, 10 - vivos);
            for (int i = 0; i < n; i++)
            {
                float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 pos = NPC.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.6f) * 90f;
                int idx = NPC.NewNPC(NPC.GetSource_FromAI(),
                    (int)pos.X, (int)pos.Y, ModContent.NPCType<CazadorAstral>(),
                    0, target.whoAmI);
                if (idx >= 0 && idx < Main.maxNPCs)
                {
                    Main.npc[idx].netUpdate = true;
                }
            }
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(0.5f), NPC.Center);
            NPC.netUpdate = true;
        }

        /// <summary>Los cazadores astrales vivos en el campo.</summary>
        internal static int ContarCazadores()
        {
            int tipo = ModContent.NPCType<CazadorAstral>();
            int n = 0;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC c = Main.npc[i];
                if (c != null && c.active && c.type == tipo) n++;
            }
            return n;
        }

        /// <summary>
        /// EL TELAR DE CONSTELACIONES — LA FIGURA DE ESTRELLA (v6.50.46 —
        /// la corrección LITERAL del pedido: «el jefe debe moverse
        /// formando una figura de tantas puntas como proyectiles se
        /// puedan lanzar al rededor del jugador y rapidamente»). El
        /// jefe YA NO corre el círculo: TRAZA LA ESTRELLA — vuela de
        /// PUNTA EN PUNTA por el SALTO DE LA ESTRELLA (pentagrama +2 en
        /// fase 4 · heptagrama +3 en furia) y cada vez que PASA por una
        /// punta, SU ESTRELLA se clava ahí: la figura que dibuja el
        /// jefe ES la jaula que te atrapa. Con la figura cerrada, el
        /// polígono se ENCIENDE cada 30 t y TODO jugador DENTRO paga —
        /// y el jefe sigue el círculo veloz vigilando su trampa.
        /// </summary>
        private void EstadoTelar(Player target)
        {
            // LAS PUNTAS: 5 en fase 4 (pentagrama) · 7 en furia (heptagrama).
            int puntas = Furia ? 7 : 5;

            if (_tickEstado == 1)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    // EL TELAR: ai[2] = el whoAmI DEL JEFE — el proyectil
                    // vigila su paso por las puntas y clava cada estrella.
                    Projectile.NewProjectile(NPC.GetSource_FromAI(),
                        target.Center, Vector2.Zero,
                        ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                        (int)(NPC.damage * 0.55f), 0f, Main.myPlayer,
                        AtaqueDelJefeProyectil.EstiloTelarJefe,
                        Furia ? 1f : 0f, NPC.whoAmI);
                }
                _telarPaso = 0;
                _tickPierna = 0;
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item4, NPC.Center);
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Telar", PaletaOro);
                LibreriaDeOndas.Kick(8f, 16);
                NPC.netUpdate = true;
            }

            // EL CENTRO de la figura: el telar sembrado (SU posición — la
            // misma que leen TODAS las máquinas; si aún no llegó, la presa).
            Vector2 centro = target.Center;
            Projectile telar = BuscarTelar();
            if (telar != null) centro = telar.Center;

            if (_telarPaso <= puntas)
            {
                // === EL TRAZO DE LA ESTRELLA: de punta en punta, por el
                //     SALTO (pentagrama +2 · heptagrama +3) — RÁPIDO ===
                int paso = (_telarPaso * (puntas == 7 ? 3 : 2)) % puntas;
                Vector2 punta = AtaqueDelJefeProyectil.PuntaTelar(
                    centro, paso, puntas, NPC.whoAmI);

                // VUELO RÁPIDO a la punta (el trazo no se detiene).
                NPC.velocity = Vector2.Lerp(NPC.velocity,
                    (punta - NPC.Center) * 0.20f, 0.32f);

                // ¿LLEGÓ? (rozó la punta o el compás de la pierna murió —
                // el trazo jamás se cuelga aunque lo bloqueen).
                _tickPierna++;
                if (Vector2.Distance(NPC.Center, punta) < 80f || _tickPierna > 40)
                {
                    _telarPaso++;
                    _tickPierna = 0;
                    Terraria.Audio.SoundEngine.PlaySound(
                        SoundID.Item4.WithPitchOffset(0.25f), NPC.Center);
                }
            }
            else
            {
                // === LA FIGURA CERRADA: el CÍRCULO VELOZ alrededor de la
                //     jaula (la luz vigila su trampa — el cometa de siempre) ===
                _angOrbita += 0.058f * _sentidoOrbita;
                Vector2 punto = centro + new Vector2(
                    // v6.50.121 — EL CÍRCULO ABSOLUTO (fin de la guerra
                    //     correa-vs-flancos: la elipse ×2.5 de 1175 px
                    //     peleaba contra la CORREA_DUENO de 820 cada
                    //     tick). 600 px ABSOLUTOS dentro de la correa.
                    MathF.Cos(_angOrbita) * 600f,
                    MathF.Sin(_angOrbita) * 600f * 0.80f - 120f);
                NPC.velocity = Vector2.Lerp(NPC.velocity, (punto - NPC.Center) * 0.24f, 0.38f);
            }

            // LA ESTELA DEL CORREDOR (el cometa que traza la figura).
            if (!Main.dedServ && Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustPerfect(
                    NPC.Center + new Vector2(Main.rand.NextFloat(-60f, 60f),
                        Main.rand.NextFloat(-60f, 60f)),
                    DustID.GoldFlame,
                    -NPC.velocity * 0.06f, 170, PaletaOro, 1.1f);
                d.noGravity = true;
            }

            if (_tickEstado >= 340) { CerrarEstado(); }
        }

        /// <summary>
        /// v6.50.46 — EL TELAR DEL JEFE: su proyectil sembrado (ai[2] =
        /// el whoAmI de ESTE jefe — el contrato para que ambos dibujen
        /// la MISMA figura).
        /// </summary>
        private Projectile BuscarTelar()
        {
            int tipo = ModContent.ProjectileType<AtaqueDelJefeProyectil>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p == null || !p.active || p.type != tipo) continue;
                if ((int)p.ai[0] == AtaqueDelJefeProyectil.EstiloTelarJefe &&
                    (int)p.ai[2] == NPC.whoAmI)
                    return p;
            }
            return null;
        }

        /// <summary>
        /// EL DECRETO DEL ECLIPSE — EL CAMBIO DE FASE (v6.50.46 — la
        /// corrección del pedido: «el jefe no lo usa al cambio de fase» —
        /// NO lo usaba porque su proyectil SE ROMPÍA en el segundo tick:
        /// el estilo vive en ai[0] y el círculo SOBRESCRIBÍA ai[0] con su
        /// radio → la IA moría, el render moría, el decreto era un
        /// círculo invisible congelado. EL FIX está en el proyectil — y
        /// este estado AHORA SÍ es lo pedido: el jefe se CLAVA donde
        /// está — INMÓVIL, canalizando — y decreta: EL CÍRCULO DEL
        /// ECLIPSE nace pequeño sobre el jugador y CRECE, MÁS GRANDE
        /// con cada fase (P2 600 → P5 960 px de radio), con LA MARCA DEL
        /// OJO y las EJECUCIONES del bastón cada 15 t. El jefe queda
        /// INMÓVIL TODO el decreto — ESO es la ventana de escape.
        /// </summary>
        private void EstadoDecreto(Player target)
        {
            // v6.50.54 — YA NO INMÓVIL (la letra: «ese ataque debe estar
            // centrado en el jefe, moverse con el jefe»): el decreto
            // CABALGA con el dios — órbita LENTA alrededor de la presa
            // mientras el círculo lo sigue (el proyectil lee ai[2] = su
            // whoAmI). La ventana de escape sigue existiendo: el círculo
            // crece DESPACIO y el aro se ve venir — pero hay que leerlo
            // EN MOVIMIENTO, como se lee a un dios de verdad.
            _angOrbita += 0.010f * _sentidoOrbita;
            Vector2 punto = target.Center + new Vector2(
                // v6.50.121 — LA ÓRBITA ABSOLUTA (fin de la guerra
                //     correa-vs-flancos: la órbita ×2.5 de 950 px
                //     peleaba contra la CORREA_DUENO de 820 cada tick
                //     — jefe clavado). 720 px ABSOLUTOS dentro de la
                //     correa (sigue GIRANDO — el decreto cabalga).
                MathF.Cos(_angOrbita) * 720f,
                -240f + MathF.Sin(_angOrbita) * 70f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (punto - NPC.Center) * 0.05f, 0.10f);

            if (_tickEstado == 24)
            {
                // v6.50.54 — EL CÍRCULO: nace EN EL JEFE y LO SIGUE (la
                // petición: centrado en el jefe, moviéndose con el jefe) —
                // ai[1] = la FASE (el tamaño crece con la ira) · ai[2] = el
                // whoAmI DEL JEFE (el caballo del círculo).
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Projectile.NewProjectile(NPC.GetSource_FromAI(),
                        NPC.Center, Vector2.Zero,
                        ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                        (int)(NPC.damage * 0.80f), 0f, Main.myPlayer,
                        AtaqueDelJefeProyectil.EstiloDecretoJefe,
                        Phase, NPC.whoAmI);
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item88, NPC.Center);
                EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Decreto", PaletaVioleta);
                NPC.netUpdate = true;
            }

            // EL JEFE ESPERA TODO el decreto (la vida del círculo: nace a
            // 80 px y crece +2 px/t hasta su radio máximo) + un respiro.
            // v6.50.46 — MÁS GRANDE POR FASE: P2 600 → P3 720 → P4 840
            // → P5 960 (la fórmula gemela de la del proyectil).
            float radioMax = 600f + (Phase - 2) * 120f;
            // EL DECRETO NO ENCADENA (la coreografía muere aquí: es el
            // cambio de FASE — pero v6.50.60: TRAS el decreto viene EL
            // ESPECIAL DE LA FASE — la firma abre la fase SIEMPRE).
            int espera = 24 + (int)((radioMax - 80f) / 2f) + 25;
            if (_tickEstado >= espera)
            {
                if (_especialPendiente >= 0 && EntrarEspecial()) return;
                _estado = EST_FLOTAR;
                _tickEstado = 0;
            }
        }

        // ==================================================================
        //  v6.50.60 — EL ESPECIAL DE CADA FASE (la letra: «intenta que el
        //  jefe tenga en cada fase un ataque especial») — LA FIRMA abre
        //  la fase: P1 el SOL, P2 la CATEDRAL, P3 el TELAR, P4 el VÓRTICE
        //  y P5 la CORONA. El decreto lo suelta al cerrar; la apertura
        //  de la pelea (P1) lo trae de nacimiento.
        // ==================================================================

        /// <summary>LA FIRMA de cada fase (el ataque especial que la abre).
        /// v6.95 — LA FURIA ABRE CON EL DEFINITIVO: el Rayo Concentrado del
        /// Dios reemplaza a la corona como firma de la fase 5 (la letra:
        /// «hay que darle al jefe el Rayo concentrado 2 como ataque
        /// definitvo») — la corona sigue en el menú de la furia.</summary>
        private static int EspecialDeFase(int fase) => fase switch
        {
            1 => EST_SOL,       // EL SOL DEL DIOS — el especial de .57, POR FIN en su casa
            2 => EST_RELOJ,     // LA CATEDRAL DEL TIEMPO — el reloj permanente de TODA la fase
            3 => EST_TELAR,     // EL TELAR — la jaula de la estrella
            4 => EST_VORTICE,   // EL VÓRTICE — la galaxia que colapsa
            _ => EST_RC2,       // EL RAYO CONCENTRADO DEL DIOS — EL DEFINITIVO abre la furia
        };

        /// <summary>
        /// ENTRA al especial pendiente (lo consume). Devuelve false si el
        /// especial ya no tiene sentido (la firma de P2 con el reloj
        /// permanente YA vivo: la catedral está servida — la rotación
        /// normal sigue su curso).
        /// </summary>
        private bool EntrarEspecial()
        {
            int especial = _especialPendiente;
            _especialPendiente = -1;
            if (especial < 0) return false;
            if (especial == EST_RELOJ && Phase == 2 && RelojPermanenteVivo())
                return false;   // la catedral de la fase 2 ya está en pie

            _anteultimoAtaque = _ultimoAtaque;
            _ultimoAtaque = especial;
            _estado = especial;
            _tickEstado = 0;
            _coreoLargo = 0;        // la firma entra LIMPIA (sin cola vieja)
            NPC.netUpdate = true;
            return true;
        }

        // ==================================================================
        //  v6.50.117 — LA ÓRBITA DEL QUE LLEGÓ A MIL (la letra): gira
        //  alrededor del hermano que sobrevive — INTOCABLE, sin ataques,
        //  un hilo de bruma hacia él. Si el hermano muere, el fragmento
        //  VUELVE a la pelea con la vida que le quede.
        // ==================================================================
        private void EstadoOrbitando()
        {
            NPC hermano = BuscarHermano();
            if (hermano == null)
            {
                // EL HERMANO MURIÓ: el fragmento vuelve a la pelea (ya sin
                // el clamp ni la invulnerabilidad — la vida que le quede).
                _estado = EST_FLOTAR;
                _tickEstado = 0;
                _fusionando = false;
                NPC.dontTakeDamage = false;
                NPC.netUpdate = true;
                return;
            }

            // v6.50.119 — LA PRESA MUERTA TAMBIÉN ROMPE LA ÓRBITA: este
            // estado saltaba el despawn de la casa (el return temprano de
            // la IA) — el jugador muerto dejaba a los fragmentos girando
            // eternos y el llamado no volvía a caber (YaViveLaFamilia).
            // Con la presa caída, el fragmento vuelve a la pelea y el
            // flujo normal la despawnea.
            {
                Player presa = Main.player[NPC.target];
                if (presa == null || !presa.active || presa.dead)
                {
                    _estado = EST_FLOTAR;
                    _tickEstado = 0;
                    _fusionando = false;
                    NPC.dontTakeDamage = false;
                    NPC.netUpdate = true;
                    return;
                }
            }

            // EL CLAMP ETERNO: a mil no baja más (la fusión lo decidirá).
            NPC.life = Math.Max(NPC.life, VidaFusion);
            NPC.dontTakeDamage = true;

            // LA ÓRBITA: círculo alrededor del hermano, giro 0.02 rad/t
            // (una vuelta cada ~5,2 s) — el reposo del fragmento.
            // v6.50.119 — el radio creció con el cuerpo (240·2.5 = 600):
            // dos soles de 550 de hitbox casi tocándose — el pre-abrazo
            // que la fusión vino a consumar.
            _angHermano += 0.02f;
            Vector2 punto = hermano.Center + new Vector2(
                MathF.Cos(_angHermano) * (240f * EscalaCuerpo),
                MathF.Sin(_angHermano) * (240f * EscalaCuerpo) * 0.86f);
            NPC.velocity = Vector2.Lerp(NPC.velocity, (punto - NPC.Center) * 0.10f, 0.18f);
            _tickEstado++;

            // LA BRUMA DEL FRAGMENTO (la hecha de luz la dibuja el PreDraw;
            // esta es la de polvo que respira alrededor del que orbita).
            if (!Main.dedServ && Main.rand.NextBool(4))
            {
                Dust d = Dust.NewDustPerfect(
                    NPC.Center + Main.rand.NextVector2Circular(90f, 90f),
                    DustID.PurpleTorch, -NPC.velocity * 0.05f, 150,
                    PaletaVioleta, 1.1f);
                d.noGravity = true;
            }
        }

        // ==================================================================
        //  v6.50.117 — LA CINEMÁTICA DE FUSIÓN (la letra): «cuando ambos
        //  lleguen a 1000, los dos jefes se fusionan en uno solo, ese
        //  sería más fuerte con ataques más vistosos». 200 t: los dos
        //  CONGELADOS atrayéndose lentamente, ANILLOS DE ONDA alternando
        //  luz/oscuridad y un flash que CRECE… y al final ambos se apagan
        //  SIN pasar por CheckDead (ni botín ni muerte doble) y EL
        //  RECUERDO COMPLETO nace donde se abrazaron.
        // ==================================================================
        private void EstadoFusionando()
        {
            _tickEstado++;
            NPC hermano = BuscarHermano();
            if (hermano == null)
            {
                // el hermano se perdió a media cine: la fusión muere y
                // este fragmento vuelve a la pelea.
                FusionDecretada = false;
                _estado = EST_FLOTAR;
                _tickEstado = 0;
                _fusionando = false;
                NPC.dontTakeDamage = false;
                NPC.netUpdate = true;
                return;
            }

            // CONGELADOS E INTOCABLES: nada del mundo los mueve.
            NPC.dontTakeDamage = true;
            NPC.velocity = Vector2.Zero;

            // LA ATRACCIÓN: cada fragmento se acerca a su espejo — el punto
            // medio se alcanza solo (simetría: nadie mueve al otro).
            Vector2 medio = (NPC.Center + hermano.Center) * 0.5f;
            float tire = 0.012f + 0.0022f * Math.Min(200, _tickEstado);
            NPC.Center = Vector2.Lerp(NPC.Center, medio, tire);

            // EL FINAL (a los 200 t): SOLO la autoridad, SOLO el de menor
            // whoAmI — ambos se apagan SIN CheckDead (el recuerdo NO
            // muere, se COMPLETA) y el FUSIONADO nace con la vida entera.
            if (_tickEstado >= 200 && Main.netMode != NetmodeID.MultiplayerClient &&
                NPC.whoAmI < hermano.whoAmI)
            {
                Vector2 cuna = (NPC.Center + hermano.Center) * 0.5f;
                FusionDecretada = false;
                TurnoAtaque = -1;

                // LA DESPEDIDA DOBLE (el patrón del cine de muerte de la
                // casa: apagar + difundir el 23 A MANO — sin él, los
                // clientes se quedan con un gemelo fantasma).
                NPC.active = false;
                hermano.active = false;
                if (Main.netMode == NetmodeID.Server)
                {
                    Terraria.NetMessage.SendData(MessageID.SyncNPC,
                        -1, -1, null, NPC.whoAmI);
                    Terraria.NetMessage.SendData(MessageID.SyncNPC,
                        -1, -1, null, hermano.whoAmI);
                }

                // v6.51.2 — LOS GEMELOS TAMBIÉN ENTRAN AL CATÁLOGO: no
                // mueren — se COMPLETAN — pero el bestiario los conoce
                // desde hoy (la kill se registra por su cuenta; la ficha
                // del RECUERDO llega con SU muerte real del cine).
                try
                {
                    Main.BestiaryTracker.Kills.RegisterKill(NPC);
                    Main.BestiaryTracker.Kills.RegisterKill(hermano);
                }
                catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonRecuerdo", exRegistro); }

                // EL NACIMIENTO DEL RECUERDO COMPLETO: en el punto exacto
                // del abrazo, con la vida entera y la presa heredada.
                int idx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)cuna.X, (int)cuna.Y,
                    ModContent.NPCType<AethonRecuerdoCompleto>(), 0, 0f, 0f, 0f, NPC.target);
                if (idx >= 0 && idx < Main.maxNPCs)
                {
                    Main.npc[idx].life = Main.npc[idx].lifeMax;
                    Main.npc[idx].netUpdate = true;
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item74, cuna);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, cuna);
                // v6.210 — EL NACIMIENTO DEL RECUERDO COMPLETO CON SU SFX
                // (la carta): el himno de la fusión (3,8 s, EL GOLPE en
                // t=2,2) — la VOZ del abrazo de los dos gemelos.
                if (!Main.dedServ)
                    Terraria.Audio.SoundEngine.PlaySound(
                        new Terraria.Audio.SoundStyle("AethonModPrueba/Content/Sounds/Recuerdo_Fusion")
                        { Volume = 1.0f, MaxInstances = 1 }, cuna);
                LibreriaDeOndas.Kick(16f, 34);
                return;
            }

            // LA RED DE SEGURIDAD DEL CLIENTE (el patrón del cine de
            // muerte): si la despedida del servidor se retrasa, el remoto
            // se apaga solo a los 260 t — jamás un gemelo fantasma.
            if (Main.netMode == NetmodeID.MultiplayerClient && _tickEstado > 260)
            {
                NPC.active = false;
            }
        }

        /// <summary>v6.50.117 — EL CABLE de los estados de fusión (el
        /// contrato del final de AI, resumido: estado + tick viajan).</summary>
        private void SincronizarEstado()
        {
            NPC.ai[0] = _estado;
            NPC.ai[1] = _rayo;
            NPC.ai[2] = _tickEstado;
            NPC.ai[3] = _angDestello;
            if ((Main.GameUpdateCount % 12u) == 0u) NPC.netUpdate = true;
        }

        /// <summary>v6.50.117 — EL HERMANO: el otro fragmento del recuerdo
        /// (para el de luz es el gemelo oscuro, y viceversa). El índice se
        /// CACHEA y se refresca cada 30 ticks (la letra: buscar barato).</summary>
        private NPC BuscarHermano()
        {
            int tipo = TipoHermano;
            if (tipo <= 0) return null;

            if (_hermanoIdx >= 0 && _hermanoIdx < Main.maxNPCs)
            {
                NPC c = Main.npc[_hermanoIdx];
                if (c != null && c.active && c.type == tipo) return c;
                _hermanoIdx = -1;
            }

            if (++_ticksBuscaHermano >= 30)
            {
                _ticksBuscaHermano = 0;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n != null && n.active && n.type == tipo)
                    {
                        _hermanoIdx = i;
                        return n;
                    }
                }
            }
            return null;
        }

        /// <summary>v6.50.117 — ¿El hermano está VIVO y en pleno ataque
        /// grande? (lee su ai[0] — el contrato del cable: 0 naciendo · 1
        /// flotando · 90/91 fusión · 99 muriendo = NO está atacando).</summary>
        private bool HermanoAtacando()
        {
            NPC h = BuscarHermano();
            if (h == null) return false;
            float a = h.ai[0];
            return a != 0f && a != 1f && a != EST_ORBITANDO && a != EST_FUSIONANDO && a != 99f;
        }

        // ==================================================================
        //  LOS FONDOS DE FASE (heredados de la sierpe)
        // ==================================================================

        private void Fase4Runas()
        {
            _tickRunas++;
            if (_tickRunas >= 240 && ContarRunas() < 2)
            {
                _tickRunas = 0;
                NacerRuna();
            }
        }

        private void Fase5FuriaFondo(Player target)
        {
            _tickRunas++;
            if (_tickRunas >= 200 && ContarRunas() < 4)
            {
                _tickRunas = 0;
                NacerRuna();
            }
        }

        // v6.50.57 — FLIPGRAVITY MURIÓ (la letra: «eso que hace el jefe de
        // cambiar la gravedad tiene que dejar de hacerlo») — el método
        // entero ELIMINADO: el suelo vuelve a ser tuyo PARA SIEMPRE.

        // ==================================================================
        //  LAS RUNAS MEMORIZADAS (heredadas: la luz LEE tu estilo)
        // ==================================================================

        private static int ContarRunas()
        {
            int tipo = ModContent.ProjectileType<AtaqueDelJefeProyectil>();
            int n = 0;
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.type == tipo &&
                    (int)p.ai[0] == AtaqueDelJefeProyectil.EstiloRunaMemorizada)
                    n++;
            }
            return n;
        }

        private void NacerRuna()
        {
            float fase = Main.rand.NextFloat(MathHelper.TwoPi);
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                Projectile.NewProjectile(NPC.GetSource_FromAI(),
                    NPC.Center, Vector2.Zero,
                    ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                    (int)(NPC.damage * 0.65f), 2f, Main.myPlayer,
                    AtaqueDelJefeProyectil.EstiloRunaMemorizada, fase, NPC.whoAmI * 97);
            }
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item4, NPC.Center);
        }

        /// <summary>EL CAMBIO DE FASE (v6.50.45: con EL DECRETO — el círculo nace en el JEFE y CABALGA con él; el jugador gana LA ventana de escape leyendo el aro en movimiento).</summary>
        protected virtual void OnPhaseChange()
        {
            NPC.life = Math.Min(NPC.lifeMax, NPC.life + NPC.lifeMax / 20);
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
            // v6.210 — EL CINE SONORO DE LA FASE (la carta: «con nuevos
            // efectos de sonido para ese jefe»): el trueno de la fase —
            // Recuerdo_Fase (3,4 s, EL GOLPE en t=2,0) — sustituye al
            // rugido seco de vanilla como VOZ del cambio.
            SonarRecuerdo("Recuerdo_Fase", 1.0f);
            LibreriaDeOndas.Kick(10f, 20);
            EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Fase",
                PaletaOro, Phase, PhaseName());
            NPC.netUpdate = true;

            // v6.210 — LOS CINCO COMPASES MURIERON con la nueva
            // coreografía (el estallido, los haces, la ley de los dos
            // anteriores y la cadencia de la danza viven DENTRO de
            // ElegirAtaque: el pool de la fase ya los trae). Aquí ya no
            // queda nada que re-armar.

            // v6.50.45 — EL DECRETO DEL ECLIPSE EN CADA CAMBIO DE FASE: el
            // círculo nace EN EL JEFE y LO SIGUE (v6.50.54 — centrado en el
            // dios y moviéndose con él), MÁS GRANDE con cada fase — la
            // ventana de escape se lee EN MOVIMIENTO. Solo si no está YA en
            // pleno decreto (los cambios encadenados por DPS no re-decretan:
            // un decreto a la vez).
            // v6.50.60 — Y TRAS EL DECRETO, LA FIRMA (la letra: «que el
            // jefe tenga en cada fase un ataque especial»): la fase nueva
            // abre con SU especial — P2 la catedral, P3 el telar, P4 el
            // vórtice, P5 la corona (P1 abre con el sol desde la propia
            // aparición). El decreto anuncia, la firma CASTIGA. La firma
            // se arma SIEMPRE con la fase MÁS NUEVA (dos cambios
            // encadenados durante un decreto no dejan la firma vieja).
            _especialPendiente = EspecialDeFase(Phase);
            if (Phase >= 2 && _estado != EST_DECRETO)
            {
                _estado = EST_DECRETO;
                _tickEstado = 0;
                _rayo = 0;
                NPC.netUpdate = true;
            }
        }

        /// <summary>LA ESCALA DEL ESTALLIDO POR FASE (v6.50.54 — «ser un
        /// poco más grande»: 1.15 en P1 → 1.39 en P5 — LA MISMA fórmula que
        /// lee el proyectil desde la fase que viaja en su ai[2]).</summary>
        internal static float EscalaEstallido(int fase) =>
            1.15f + 0.06f * Math.Max(0, fase - 1);

        /// <summary>v6.210 — LA VOZ DEL RECUERDO (la carta: «con nuevos
        /// efectos de sonido para ese jefe»): los 13 SFX propios de la
        /// familia (tools/sonidos_recuerdos_v6210.py — todos en la puerta de
        /// la forja) con la etiqueta de la casa (MaxInstances 1: nunca se
        /// apilan). Heredada por el gemelo oscuro y el fusionado.</summary>
        protected void SonarRecuerdo(string nombre, float volumen = 0.85f, float pitch = 0f)
        {
            if (Main.dedServ) return;
            Terraria.Audio.SoundEngine.PlaySound(
                new Terraria.Audio.SoundStyle("AethonModPrueba/Content/Sounds/" + nombre)
                { Volume = volumen, MaxInstances = 1, Pitch = pitch }, NPC.Center);
        }

        protected string PhaseName() => Phase switch
        {
            1 => Language.GetTextValue("Mods.AethonModPrueba.Jefe.Aethon.Nombre1"),
            2 => Language.GetTextValue("Mods.AethonModPrueba.Jefe.Aethon.Nombre2"),
            3 => Language.GetTextValue("Mods.AethonModPrueba.Jefe.Aethon.Nombre3"),
            4 => Language.GetTextValue("Mods.AethonModPrueba.Jefe.Aethon.Nombre4"),
            5 => Language.GetTextValue("Mods.AethonModPrueba.Jefe.Aethon.Nombre5"),
            _ => "?",
        };

        // ==================================================================
        //  LA MUERTE — LA CONTRACCIÓN Y EL ESTALLIDO FINAL
        // ==================================================================

        /// <summary>
        /// CheckDead → false: la luz NO muere por el camino normal —
        /// COLAPSA: 120 t de contracción total (TODO el brillo se
        /// recoge hacia el punto — el render lo dibuja) y EL ESTALLIDO:
        /// v6.50.80 — LA GRAN EXPLOSIÓN DE LUZ: su PROPIO Estallido
        /// Radiante a escala 1.85 (la luz más grande de toda la pelea)
        /// y el dios DESAPARECE en el mismo instante.
        /// </summary>
        public override bool CheckDead()
        {
            // v6.51.2 — LA MUERTE REAL AL FINAL DEL CINE (la cura del
            // bestiario): mientras agoniza, el cine manda (false)… PERO
            // cuando el CineMuerte ya pagó su estallido y puso la vida
            // en 0, la muerte de vanilla CORRE (true) — NPCLoot registra
            // la kill (la ficha del bestiario, con quickUnlock de jefe),
            // los banners y los downed. El OnKill de respaldo tiene el
            // guard _yaDropeo: nada se paga dos veces.
            if (_muriendo) return NPC.life <= 0;
            // v6.50.117 — EL GUARD DE LA FUSIÓN: en plena órbita o cine el
            // fragmento NO muere (la fusión apaga a los dos por su propio
            // cauce — sin botín, sin muerte doble).
            if (_fusionando) return false;

            // v6.50.119 — EL RESCATE DE LA FUSIÓN (la letra: «nunca se
            // fusionaron los jefes ni se hizo todo eso de quedar con 1000
            // de vida para una fusion y comenzar una nueva fase»). LA
            // CAUSA: la .117 solo veía la ventana de la fusión si un tick
            // de la IA pillaba la vida en (0,1000] — pero el golpe de
            // gracia de un arma grande SALTA de >1000 a ≤0 en el MISMO
            // impacto (checkDead corre dentro del daño, ANTES del
            // siguiente AI): el gemelo moría limpio… y el otro, ya SIN
            // hermano, tampoco fusionaba jamás. LA CURA: mientras el
            // hermano viva, el golpe de gracia NO mata — el fragmento
            // QUEDA A MIL (la letra exacta: «quedar con 1000 de vida»)
            // y entra en órbita; al tick siguiente la fusión SE DECRETA
            // y la nueva fase nace como estaba escrita.
            if (!EsFusion)
            {
                NPC hermano = BuscarHermano();
                if (hermano != null && hermano.ai[0] != EST_MURIENDO)
                {
                    NPC.life = VidaFusion;          // queda a MIL, no muere
                    if (_estado != EST_ORBITANDO)
                    {
                        _estado = EST_ORBITANDO;
                        _tickEstado = 0;
                        _fusionando = true;
                        _angHermano = Main.rand.NextFloat(MathHelper.TwoPi);
                        NPC.netUpdate = true;      // MP: el rescate viaja YA
                    }
                    NPC.dontTakeDamage = true;
                    NPC.netUpdate = true;
                    return false;                  // NO muere: la fusión lo espera
                }
            }
            IniciarCineMuerte();
            return false;
        }

        /// <summary>v6.50.117 — EL ARRANQUE DEL CINE DE MUERTE (extraído de
        /// CheckDead: el FUSIONADO lo fuerza al final de su ÚLTIMO ALIENTO
        /// sin necesidad de un golpe de gracia).</summary>
        protected void IniciarCineMuerte()
        {
            _muriendo = true;
            _tickMuerte = 0;
            NPC.life = 1;
            NPC.dontTakeDamage = true;
            _estado = EST_MURIENDO;
            _rayo = 0;
            // v6.50.79 — LA MUERTE NACE EN EL CABLE (el contrato MP): el
            // 99 viaja DESDE EL PRIMER TICK — el cliente remoto adopta la
            // agonía en su próxima IA sin esperar el primer netUpdate del
            // cine (y el reloj del sistema de llegada la ve venir).
            NPC.ai[0] = EST_MURIENDO;
            NPC.ai[1] = 0f;
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
            // v6.210 — LA DESPEDIDA CON SU SFX (la carta): el lamento del
            // recuerdo que se apaga (4,2 s).
            SonarRecuerdo("Recuerdo_Muerte", 1.0f);
            EcoRed.AnunciarMundo("Mods.AethonModPrueba.Jefe.Aethon.Muerte", PaletaOro);
            NPC.netUpdate = true;
        }

        private void CineMuerte()
        {
            _tickMuerte++;

            // v6.50.79 — LA MUERTE VIAJA (el contrato MP de la casa): el
            // 99 y el tick de la agonía van POR EL CABLE cada tick — el
            // cliente remoto que aún no ha adoptado la ve AQUÍ, y el reloj
            // del sistema de llegada (que lee ai[0]==99) suelta el mediodía
            // eterno CUANDO el dios muere, no dos segundos después. La
            // difusión respira cada 6 t (la pelea usa 12 — la muerte es
            // más urgente).
            NPC.ai[0] = EST_MURIENDO;
            NPC.ai[1] = _tickMuerte;
            if (Main.netMode == NetmodeID.Server && (Main.GameUpdateCount % 6u) == 0u)
                NPC.netUpdate = true;

            // v6.50.79 — LA RED DE SEGURIDAD DEL CLIENTE: si el remoto
            // lleva MÁS de 200 t agonizando (el estallido fue a los 120
            // — sobran 80 de margen para cualquier desfase del cable),
            // se apaga SOLO: jamás un fantasma, aunque el 23 de la
            // despedida se perdiera por el camino (nunca pasa — TCP es
            // fiable — pero el seguro es gratis). SOLO el cliente: la
            // autoridad manda y su apagado es el de los 120 t de siempre.
            if (Main.netMode == NetmodeID.MultiplayerClient && _tickMuerte > 200)
            {
                NPC.active = false;
                return;
            }

            // v6.50.80 — DETENIDO EN EL ACTO (la letra: «sigue moviéndose
            // hacia abajo después de morir»): la v6.50.57 dejaba 20 t de
            // aquietarse — a un dios en pleno picado eso se VEÍA como
            // «sigue moviéndose tras morir». AHORA: 4 t y CLAVADO — la
            // mitad de la velocidad cada tick y a la cuarta tick ni un
            // píxel: el dios muere DONDE murió.
            if (_tickMuerte >= 4) NPC.velocity = Vector2.Zero;
            else NPC.velocity *= 0.5f;

            // v6.50.56 — LA AGONÍA YA NO SE OSCURECE (la letra: «al final
            // de la muerte del jefe, este se oscurece, no, lo que debe
            // hacer es lanzar un ataque de brillo aun mayor»): el dios
            // muerto SE ENCIENDE — la luz del mundo CRECE hasta el
            // disparo final (×3 al límite) y las motas de fuego CAEN a su
            // cuerpo desde todas partes (la carga del último aliento).
            float carga = Math.Min(1f, _tickMuerte / 110f);
            Lighting.AddLight(NPC.Center,
                1.6f + 2.2f * carga, 1.45f + 2.0f * carga, 1.05f + 1.5f * carga);

            if (!Main.dedServ && _tickMuerte < 110 && Main.rand.NextBool(2))
            {
                float angM = Main.rand.NextFloat(MathHelper.TwoPi);
                float rM = 380f + Main.rand.NextFloat(220f);
                Vector2 posM = NPC.Center + new Vector2(MathF.Cos(angM), MathF.Sin(angM)) * rM;
                Dust dm = Dust.NewDustPerfect(posM, DustID.GoldFlame,
                    -posM.DirectionTo(NPC.Center) * (rM / 22f), 180,
                    new Color(255, 248, 220), 0.9f);
                dm.noGravity = true;
            }

            if (_tickMuerte >= 120)
            {
                // v6.50.80 — LA GRAN EXPLOSIÓN DE LUZ (la letra: «debe
                // hacer una gran explosión de luz y desaparecer, así es
                // como debe ser su muerte»): el estallido de la v6.50.79
                // (90 polvos + truenos) se quedaba PEQUEÑO — la muerte de
                // un dios tiene que ser LA MÁS GRANDE LUZ DE LA PELEA.
                // Temblor de terremoto, la lluvia dorada duplicada…
                LibreriaDeOndas.Kick(20f, 45);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item74, NPC.Center);
                Terraria.Audio.SoundEngine.PlaySound(SoundID.NPCDeath55, NPC.Center);

                if (!Main.dedServ)
                {
                    for (int d = 0; d < 160; d++)
                    {
                        int idx = Dust.NewDust(NPC.Center, 200, 200, DustID.GoldFlame,
                            Main.rand.NextFloat(-17f, 17f), Main.rand.NextFloat(-18f, 6f),
                            0, default, Main.rand.NextFloat(1.1f, 2.1f));
                        Main.dust[idx].noGravity = true;
                    }
                }

                // v6.50.79 — LO QUE SOLO LA AUTORIDAD DECIDE: el estallido
                // de la muerte, el botín y la manada disuelta — el cliente
                // NUNCA dropea (nada de botín fantasma local: los ítems ya
                // llegan por su propio sync desde el servidor).
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    // v6.50.80 — …Y EL ESTALLIDO RADIANTE DE SU PROPIA
                    // MUERTE: el ataque que el dios llevaba desde la
                    // v6.50.53, en su versión definitiva — ESCALA 1.85
                    // (un 45 % más grande que su máximo de combate), los 44
                    // rayos, el anillo segmentado, la cruz anamórfica, 80
                    // chispas y la luz que INUNDA el mundo… y PURA LUZ:
                    // jamás daña (la victoria no se cobra con un golpe de
                    // gracia a quemarropa). Nace de la AUTORIDAD y el
                    // cable la lleva a TODAS las pantallas: el estallido
                    // VIVE mientras el dios ya no está — así la explosión y
                    // la desaparición son EL MISMO INSTANTE, en todas las
                    // máquinas.
                    //
                    // v6.50.81 — EL ESTALLIDO ES EL ADIÓS (la letra: «el
                    // sol explota, pero se sigue disparando una bola de
                    // luz hacia algun lado, esa bola de luz dura varios
                    // segundos antes de desaparecer»): LA BOLA FINAL de la
                    // v6.50.56 — el último aliento que salía volando 7 s
                    // hacia el asesino — RETIRADA del cine de muerte. La
                    // muerte del dios es UN SOLO ACTO: la GRAN EXPLOSIÓN
                    // DE LUZ y desaparecer — nada sale disparado, nada
                    // queda brillando por ahí varios segundos después de
                    // la victoria. El que mató al dios se queda con el
                    // cielo limpio.
                    Projectile.NewProjectile(NPC.GetSource_FromAI(),
                        NPC.Center, Vector2.Zero,
                        ModContent.ProjectileType<AtaqueDelJefeProyectil>(),
                        0, 0f, Main.myPlayer,
                        AtaqueDelJefeProyectil.EstiloMuerteFinal,
                        0f, NPC.whoAmI * 79 + 999);

                    DropBotin();
                    DisolverManada();   // v6.50.45 — sin luz que los mande, los cazadores se apagan

                    // v6.51.2 — LA MUERTE DE VERDAD (la letra: «el jefe
                    // Aethon debe estar también en el bestiario»): la
                    // vida a 0 + el checkDead de vanilla corren TODO el
                    // funeral del motor — RegisterKill (bestiario,
                    // quickUnlock de jefe: 1 kill = ficha completa),
                    // banners, downed, la voz del libro (GlobalNPCDeExperiencia) y
                    // la XP del grimorio. Nuestro CheckDead devuelve
                    // true (muriendo + vida pagada) y el OnKill de
                    // respaldo calla por _yaDropeo: el botín ya cayó.
                    NPC.life = 0;
                    NPC.netUpdate = true;
                    try { NPC.checkDead(); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("AethonRecuerdo", exRegistro); }
                }

                // v6.50.79 — LA DESPEDIDA DE VERDAD (la cura del jefe
                // fantasma): el flush del cable vive DENTRO de UpdateNPC
                // — que vuelve ANTES de tocar un NPC inactivo — así que
                // el netUpdate que aquí se ponía era CÓDIGO MUERTO y los
                // clientes se quedaban con el dios VIVO corriendo su
                // propia IA, atravesando el mundo hasta caer bajo el
                // mapa. EL PATRÓN VANILLA (el mismo de la v6.50.1 de
                // GrimorioFuria y del decompile): apagar y DIFUNDIR EL 23
                // A MANO — el SyncNPC de un slot apagado viaja a TODOS
                // los clientes (verificado en NetMessage: «boss ||
                // netAlways || townNPC || !active → broadcast») y cada
                // pantalla despide a su dios. En SP es un no-op (no hay
                // cable); en el host de «Host & Play» el servidor interno
                // difunde y la pantalla del host ve la despedida.
                NPC.active = false;
                if (Main.netMode == NetmodeID.Server)
                    Terraria.NetMessage.SendData(MessageID.SyncNPC,
                        -1, -1, null, NPC.whoAmI);
            }
        }

        /// <summary>
        /// v6.50.45 — LA MANADA SE APAGA CON SU LUZ: al morir el jefe, los
        /// cazadores astrales vivos se DESHACEN en polvo estelar (nada de
        /// huérfanos persiguiendo al jugador toda la sesión).
        /// </summary>
        private void DisolverManada()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            int tipo = ModContent.NPCType<CazadorAstral>();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC c = Main.npc[i];
                if (c == null || !c.active || c.type != tipo) continue;
                if (!Main.dedServ)
                {
                    for (int d = 0; d < 8; d++)
                    {
                        Dust dd = Dust.NewDustPerfect(c.Center, DustID.PurpleTorch,
                            new Vector2(Main.rand.NextFloat(-3f, 3f),
                                Main.rand.NextFloat(-3f, 1f)), 180,
                            new Color(150, 200, 255), 1.0f);
                        dd.noGravity = true;
                    }
                }
                c.active = false;
                // v6.50.79 — LA MANADA TAMBIÉN SE DESPIDE (la misma cura del
                //     jefe fantasma: sin el 23 explícito, los clientes
                //     seguían viendo cazadores orbitando a un dios muerto).
                if (Main.netMode == NetmodeID.Server)
                    Terraria.NetMessage.SendData(MessageID.SyncNPC,
                        -1, -1, null, c.whoAmI);
            }
        }

        /// <summary>EL BOTÍN ES DEL FUSIONADO (v6.51.10 — la letra del
        /// usuario: «quien debe dar loot es aethon Fusionado ya que es
        /// el ultimo que siempre tendremos que vencer»): el Aethon
        /// normal YA NO PAGA — el botín completo (su mascota de luz,
        /// 20 esencia corruptas y 10 platino — la carta de la v6.51.2)
        /// lo paga SOLO EL RECUERDO RECOMPUESTO en SU override
        /// (AethonRecuerdoCompleto.DropBotin): es el último eslabón, al
        /// que siempre hay que vencer. El gemelo oscuro NUNCA pagó.
        /// Este método queda VACÍO a propósito: el fragmento que cae
        /// sin fusión solo cuenta la victoria (bestiario/XP/downed).</summary>
        protected virtual void DropBotin()
        {
            if (_yaDropeo) return;
            _yaDropeo = true;
            // v6.51.10 — SIN BOTÍN: el que paga es Aethon Fusionado (su
            // override) — «el último que siempre tendremos que vencer».
        }

        /// <summary>Fallback exótico (si algo mata por fuera del cine).</summary>
        public override void OnKill()
        {
            if (_yaDropeo) return;
            if (_fusionando) return;   // v6.50.117 — la fusión no paga botín
            DropBotin();
        }


        // EL TEMPO LOCAL del rayo (el cliente cuenta su propio tick para
        // el crescendo — ai[1] viaja por paquetes cada 12 ticks).
        private float _tickRayoLocal = 0f;
        private float _rayoPrevio = 0f;

    }
}
