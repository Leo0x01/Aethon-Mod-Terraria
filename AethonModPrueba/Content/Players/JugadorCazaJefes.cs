using System.Collections.Generic;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace AethonModPrueba.Content.Players
{
    // ======================================================================
    //  v6.67 — EL REGISTRO DEL CAZADOR (la letra del usuario: «en caso de
    //  no tener el nivel necesario que lo pida y mates el jefe, este debe
    //  contar»): las puertas de la caza del DESPERTAR exigen que su jefe
    //  haya caído — y el crédito es RETROACTIVO. Este registro guarda,
    //  POR PERSONAJE, las puertas cuyos jefes tiró ESTE cazador con el
    //  mod vivo (viaja con el .plr a cualquier mundo).
    //
    //  LA SEGUNDA FUENTE (la principal): las BANDERAS DEL MUNDO de
    //  vanilla (DespertarGrimorio.BanderaDelMundo — NPC.downed*), que
    //  Terraria escribe SIEMPRE que un jefe muere en el mundo, por
    //  quien sea, incluso ANTES de que el mod existiera. Basta
    //  CUALQUIERA de las dos: mátalo hoy a nivel 1, o lo mataste hace
    //  un año en este mundo — cuando llegues al nivel que lo pide, YA
    //  ESTÁ MARCADO.
    //
    //  LA CLAVE del registro es el NÚMERO DE NIVEL de la puerta (cada
    //  peldaño de la caza pide UN jefe — la llave canónica de la casa).
    // ======================================================================
    public class JugadorCazaJefes : ModPlayer
    {
        /// <summary>LAS PUERTAS PAGAS: los niveles de la caza cuyos jefes
        /// ya tiró ESTE cazador (persiste en el .plr).</summary>
        public readonly HashSet<int> PuertasPagas = new HashSet<int>();

        /// <summary>¿YA CAÍDO el jefe de esta puerta (por ESTE cazador)?</summary>
        public bool Caido(int nivelPuerta) => PuertasPagas.Contains(nivelPuerta);

        /// <summary>LA PUERTA SE PAGA (la llama CazaJefesGlobalNPC al morir
        /// el jefe — en todas las pantallas vivas: una cacería es del que
        /// la ve... y de su escuadrón).</summary>
        public void Pagar(int nivelPuerta)
        {
            if (nivelPuerta > 0) PuertasPagas.Add(nivelPuerta);
        }

        // ================================================================
        //  v6.86 — LOS CONTADORES DE LA IRA (la letra de la cima: «la
        //  Ira o sea el Haz, sera obtenible en el nivel 100 y venciendo
        //  a moon lord al menos 5 veces, y venciendo al fragmento de un
        //  recuerdo lejano Aethon 1 vez»): el despertar 100 YA NO
        //  BASTA — estos dos relojes viajan con el cazador y los paga
        //  CazaJefesGlobalNPC.OnKill (todas las pantallas vivas).
        // ================================================================

        /// <summary>CUÁNTAS VECES tiró ESTE cazador al Señor de la Luna
        /// (la Ira exige 5 — el legacy: el que ya lo tenía muerto al
        /// cargar la v6.86 cobra 1 de las 5, una sola vez).</summary>
        public int VecesMoonLord = 0;

        /// <summary>CUÁNTAS VECES tiró a Aethon (cualquiera de sus tres
        /// formas — el fragmento, el gemelo oscuro o el recompuesto:
        /// TODOS son «el recuerdo lejano»). La puerta 59 Y la Ira (1 vez)
        /// lo leen.</summary>
        public int VecesAethon = 0;

        /// <summary>El LEGADO del Señor de la Luna: cobra la 1.ª de las 5
        /// la PRIMERA vez que este cazador pisa un mundo con la lápida
        /// escrita (una sola vez por cazador — jamás dos veces).</summary>
        public bool LegadoMoonLord = false;

        /// <summary>v6.88 — El LEGADO de la Emperatriz: cobra la 1.ª de
        /// las 5 (una sola vez por cazador).</summary>
        public bool LegadoEmperatriz = false;

        /// <summary>v6.88 — CUÁNTAS VECES tiró ESTE cazador a la Emperatriz
        /// de la Luz (la letra de la cima: «5 emperatris de la luz»).
        /// El legacy: el que ya la tenía muerta al cargar la v6.88 cobra
        /// 1 de las 5, una sola vez.</summary>
        public int VecesEmperatriz = 0;

        /// <summary>v6.244 — CUÁNTAS VECES tiró ESTE cazador a AETHON SELLADO,
        /// el dios del mundo interior (A5): la cima del despertar (la puerta
        /// 120) lo exige ×2 — «el sello del dios se paga con el dios». Lo
        /// paga CazaJefesGlobalNPC.OnKill al morir el dios (todas las
        /// pantallas vivas, como los demás relojes) y viaja en el .plr.</summary>
        public int VecesAethonSellado = 0;

        /// <summary>v6.244 — LA COPIA DE LA AUTORIDAD: el servidor es el único
        /// que ve morir a los jefes (OnKill no corre en los clientes de
        /// multijugador) y manda al dueño sus cuatro relojes por EcoRed
        /// (MsgRelojesDeCaza). El cliente los ASIGNA (no los suma): recibir el
        /// aviso dos veces no cuenta dos veces, y la ventana del Cielo
        /// despierto deja de mostrar «0/10» a quien ya pagó sus diez Señores
        /// de la Luna en un servidor.</summary>
        public void CopiarRelojes(int moonLord, int emperatriz, int aethon, int aethonSellado)
        {
            VecesMoonLord = Math.Max(0, Math.Min(999, moonLord));
            VecesEmperatriz = Math.Max(0, Math.Min(999, emperatriz));
            VecesAethon = Math.Max(0, Math.Min(999, aethon));
            VecesAethonSellado = Math.Max(0, Math.Min(999, aethonSellado));
        }

        // ================================================================
        //  v6.86 — EL LIBRO CORRUPTO (la letra del peldaño 20): «este
        //  solo se consigue... y solo se puede conseguir 1 por jugador,
        //  asi que una vez que un jugador consigue un libro ya no puede
        //  conseguir mas» — el sello viaja con el cazador: CanPickup lo
        //  respeta (nadie levanta su segundo libro) y las fuentes solo
        //  sueltan uno si queda alguien sin el suyo.
        // ================================================================

        /// <summary>¿ESTE cazador ya consiguió (y levantó) SU Libro
        /// Corrupto? (true = el que caiga ya no es suyo: CanPickup lo
        /// bloquea — uno por cazador, para siempre).
        /// v6.91 — LA COMPUTA VIEJA SE RETIRA de los drops (la letra:
        /// «si el jugador no lo ha usado todavia le pueden aparecer
        /// mas, solo cuando el jugador lo usa y el grimorio tiene un
        /// nivel de despertar de 20 o superior es que dejan de salir»)
        /// — queda por compatibilidad de saves, pero los drops ya la
        /// ignoran.</summary>
        public bool YaTuvoLibro = false;

        /// <summary>v6.91 — ¿ESTE jugador ya USÓ (devoró con su
        /// grimorio) un Libro Consagrado? EL CONTADOR INDIVIDUAL de la
        /// letra: «esto es algo individual por jugador, cada jugador
        /// debe tener su propio contador en multijugador» — se marca en
        /// la MESA (al devorar) y viaja en el .plr. Con él + el nivel 20
        /// del grimorio, los libros DEJAN de salir.</summary>
        public bool LibroUsado = false;

        /// <summary>v6.97 — ¿ESTE jugador ya RECIBIÓ su Libro Consagrado
        /// (le cayó el suyo UNA vez)? La letra nueva: «el libro
        /// consagrado solo debe caer 1 vez […] una vez que el jugador
        /// consume el libro consagrado este deja de aparecer en el mundo
        /// para siempre y solo aparece para el jugador que no lo ha
        /// consumido en multijugador y el resto que lo consumio no lo
        /// ven» — UNA sola caída por cazador: cuando el libro entra a SU
        /// bolsa (o se lo entrega la víspera del 20), este sello se pone
        /// y las fuentes del mundo YA NO le sueltan otro. Viaja en el
        /// .plr.</summary>
        public bool LibroRecibido = false;

        /// <summary>v6.188 — LOS DOS AVISOS DE UNA SOLA VEZ (la letra: «ese
        /// mensaje es innecesario, que salga 1 vez y ya no vuelva a salir» ·
        /// «ese mensaje sale muchas veces, que salga 1 vez y no vuelva a
        /// salir»): el de «los once ojos ya llevan sus cuatro mejoras» y el de
        /// «consagra algo antes de consumirlo». Viajan con el jugador.</summary>
        public bool AvisoOjosMaxDado = false;
        public bool AvisoNoConsagradoDado = false;

        /// <summary>v6.188 → v6.190 — EL CONTADOR INVISIBLE DE LA GIGANTE (la
        /// letra v6.190: «recuerda que por cada sol que salga y no es la
        /// gigante roja su contador aumenta y con eso su probabilidad tambien
        /// cuando el contador llegue a 90, esta vez cambialo para que la
        /// probabilidad comience a aumentar cuando el contador llegue a 50
        /// soles que aparecen y no es la gigante roja»): los soles del básico
        /// desde la última Gigante — cada 10 soles suben el contador 0,01 %
        /// (DespertarGrimorio.ContadorGigante / ProbabilidadGigante). Viaja
        /// con el jugador.
        ///
        /// EL ANÁLISIS v6.190 (el umbral al 50 %): con el umbral a la mitad
        /// y la MISMA pendiente (+5 % por punto), la probabilidad de la
        /// Gigante alcanza el 100 % tras ~49 000-68 000 soles desde la
        /// última vez (el 69 % del contador satura la tabla; el sí o sí del
        /// 100 % queda de red de seguridad) — el contador YA NO ESPERA al
        /// 90 % para mover la probabilidad: empieza a subir en el 50 %
        /// (49 000 soles), 40 000 soles antes que en la tabla v6.189.</summary>
        public int SolesDesdeLaGigante = 0;

        /// <summary>v6.189 — EL RELOJ DEL OCIOSO: ticks desde el último sol del
        /// básico. Cada minuto (3600 t) sin alimentar el contador, este baja
        /// 1 punto (SOLES_POR_PUNTO_DE_OCIOSO soles) — nunca por debajo del 1 %.
        /// No se guarda: al entrar al mundo el reloj arranca en cero.</summary>
        private int _ticksSinSol;

        /// <summary>Un sol del básico salió: el reloj del ocioso vuelve a cero
        /// (lo llama DespertarGrimorio.ContarSolLanzado).</summary>
        public void AlimentarGigante() { _ticksSinSol = 0; }

        // ================================================================
        //  v6.195 (T1) — EL CONTADOR INVISIBLE DE LAS SOMBRAS DEL PORTADOR
        //  (el espejo del contador de la Gigante: la tabla vive en
        //  DespertarGrimorio.ProbabilidadSombra). Se guarda en DÉCIMAS de
        //  punto (0…1000 = 0…100 puntos) para que el +0,1 de cada ataque no
        //  pierda nada en un float. Lo alimenta cada ataque básico del
        //  Grimorio del Eterno en el que las sombras NO salen, lo vacía la
        //  aparición de las sombras y lo desgasta el reloj del ocioso (un
        //  punto cada 10 s sin atacar). Viaja con el jugador.
        // ================================================================
        /// <summary>El contador de las sombras, en décimas de punto (0…1000).</summary>
        public int DecimasSombra = 0;

        /// <summary>El reloj del ocioso de las sombras: ticks desde el último
        /// ataque básico del grimorio (no se guarda: arranca en cero).</summary>
        private int _ticksSinBasico;

        /// <summary>El contador en puntos (0…100), para mostrar.</summary>
        public float PuntosSombra => DecimasSombra / 10f;

        /// <summary>Un ataque básico del grimorio: el reloj del ocioso vuelve a cero.</summary>
        public void AtacarConElBasico() { _ticksSinBasico = 0; }

        /// <summary>Un ataque básico en el que las sombras NO salieron: +0,1
        /// punto (tope: 100 puntos).</summary>
        public void AlimentarSombra()
        {
            DecimasSombra = Math.Min(Content.Systems.DespertarGrimorio.SombraTopeDecimas,
                DecimasSombra + Content.Systems.DespertarGrimorio.SombraDecimasPorAtaque);
        }

        /// <summary>Las sombras salieron: el contador vuelve a 0.</summary>
        public void GastarSombra() { DecimasSombra = 0; }

        public override void PostUpdate()
        {
            try
            {
                if (SolesDesdeLaGigante <= 0 || Player.dead) { _ticksSinSol = 0; return; }
                if (++_ticksSinSol < 3600) return;
                _ticksSinSol = 0;
                // v6.191 — LA LETRA nueva: el contador SON SOLES nacidos —
                // un minuto ocioso baja 1 SOL (antes: 1 000 unidades de la
                // escala vieja). Nunca por debajo de 0.
                SolesDesdeLaGigante = System.Math.Max(0, SolesDesdeLaGigante - 1);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JugadorCazaJefes.Ocioso", exRegistro); }
        }

        /// <summary>v6.195 (T1) — EL RELOJ DEL OCIOSO DE LAS SOMBRAS: cada 10 s
        /// (600 t) sin un ataque básico del grimorio el contador pierde 1
        /// punto; nunca por debajo de 0. Corre en cada cliente dueño de su
        /// jugador (el contador es suyo).</summary>
        public override void PostUpdateEquips()
        {
            try
            {
                if (DecimasSombra <= 0 || Player.dead) { _ticksSinBasico = 0; return; }
                if (++_ticksSinBasico < Content.Systems.DespertarGrimorio.SombraTicksDeOcioso) return;
                _ticksSinBasico = 0;
                DecimasSombra = System.Math.Max(0, DecimasSombra - Content.Systems.DespertarGrimorio.SombraDecimasPorOcioso);
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JugadorCazaJefes.OciosoSombras", exRegistro); }
        }

        // ================================================================
        //  LA PERSISTENCIA (el .plr del cazador — la lista viaja con el
        //  personaje a todos los mundos).
        // ================================================================
        public override void SaveData(TagCompound tag)
        {
            try
            {
                if (PuertasPagas.Count > 0)
                    tag["cazaPuertas"] = new List<int>(PuertasPagas);
                tag["mlVeces"] = VecesMoonLord;
                tag["eolVeces"] = VecesEmperatriz;
                // v6.241 — el legado de la Emperatriz viaja: LoadData ya lo
                // leía («eolLegado») pero nunca se escribía, y se perdía
                // al cambiar de mundo o de servidor.
                tag["eolLegado"] = LegadoEmperatriz;
                tag["aethonVeces"] = VecesAethon;
                tag["aethonSelladoVeces"] = VecesAethonSellado;   // v6.244: el reloj del dios viaja con el cazador
                tag["mlLegado"] = LegadoMoonLord;
                tag["libroUno"] = YaTuvoLibro;
                tag["libroUsado"] = LibroUsado;
                tag["libroRecibido"] = LibroRecibido;
                tag["avisoOjosMax"] = AvisoOjosMaxDado;
                tag["avisoNoConsagrado"] = AvisoNoConsagradoDado;
                tag["solesGigante"] = SolesDesdeLaGigante;
                tag["sombrasDecimas"] = DecimasSombra;   // v6.195 (T1): el contador de las sombras viaja
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JugadorCazaJefes", exRegistro); }
        }

        public override void LoadData(TagCompound tag)
        {
            try
            {
                PuertasPagas.Clear();
                var lista = tag.GetList<int>("cazaPuertas");
                foreach (int nivel in lista)
                    if (nivel > 0 && nivel <= Content.Systems.DespertarGrimorio.NivelMax)
                        PuertasPagas.Add(nivel);
                VecesMoonLord = Math.Max(0, Math.Min(999, tag.GetInt("mlVeces")));
                VecesAethon = Math.Max(0, Math.Min(999, tag.GetInt("aethonVeces")));
                VecesEmperatriz = Math.Max(0, Math.Min(999, tag.GetInt("eolVeces")));
                VecesAethonSellado = Math.Max(0, Math.Min(999, tag.GetInt("aethonSelladoVeces")));   // v6.244
                LegadoMoonLord = tag.GetBool("mlLegado");
                LegadoEmperatriz = tag.GetBool("eolLegado");
                YaTuvoLibro = tag.GetBool("libroUno");
                LibroUsado = tag.GetBool("libroUsado");
                LibroRecibido = tag.GetBool("libroRecibido");
                AvisoOjosMaxDado = tag.GetBool("avisoOjosMax");
                AvisoNoConsagradoDado = tag.GetBool("avisoNoConsagrado");
                SolesDesdeLaGigante = tag.GetInt("solesGigante");
                // v6.195 (T1): el contador de las sombras (0…1000 décimas)
                DecimasSombra = Math.Max(0, Math.Min(Content.Systems.DespertarGrimorio.SombraTopeDecimas,
                    tag.GetInt("sombrasDecimas")));
            }
            catch { PuertasPagas.Clear(); }
        }

        /// <summary>v6.86 — EL LEGADO DEL SEÑOR DE LA LUNA (se cobra
        /// UNA vez, al pisar un mundo con la lápida escrita: el que ya
        /// lo mató ANTES de esta versión no arranca de cero — cobra 1
        /// de las 5, las otras cuatro hay que ganárselas).</summary>
        public override void OnEnterWorld()
        {
            try
            {
                if (LegadoMoonLord || VecesMoonLord > 0) { LegadoMoonLord = true; }
                else if (NPC.downedMoonlord)
                {
                    VecesMoonLord = 1;
                    LegadoMoonLord = true;
                }
                // v6.88 — EL LEGADO DE LA EMPERATRIZ (la cima compuesta
                //     exige 5: el que ya la mató ANTES cobra 1 de las 5).
                if (!LegadoEmperatriz && VecesEmperatriz == 0 && NPC.downedEmpressOfLight)
                {
                    VecesEmperatriz = 1;
                    LegadoEmperatriz = true;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("JugadorCazaJefes", exRegistro); }
        }
    }
}
