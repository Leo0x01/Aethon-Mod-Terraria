using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace AethonArnes
{
    // ======================================================================
    //  V6252 — LA CARTA DEL MENÚ Y DEL SELLO (la letra de hoy, sesión 34).
    //
    //  «en el menu tanto la luna como el sol estan fijos en el cielo al
    //  mismo tiempo, eso esta mal, ellos deben cumplir con el ciclo dia y
    //  noche normal de terraria […] en la primera capa del fondo deben
    //  estar el sol y la luna haciendo su respectivo ciclo dia y noche, en
    //  la siguiente capa deben estar las sombras de la pagina […] su
    //  textura esta al revez, o sea esta vertical cuando la textura debe
    //  ser horizontal, luego en la siguiente capa de fondo debe estar un
    //  paisaje aleatorio de terraria de la superficie, y luego toda la
    //  bruma del mundo interior asi como el filtro de color».
    //
    //  «en la pantalla de carga del mundo interior el filtro que usas para
    //  el mundo interior esta corrido hacia arriba a la izquierda».
    //
    //  «todas las sombras de la pagina deben ser la misma que las sombras
    //  de la pagina que usa el grimorio del eterno al salir a cazar […]
    //  no deben tener texturas extras, deben ser lisas, por algo son las
    //  sombras de la pagina, asi que creo que lo mejor es que todas tengan
    //  la misma textura que usa Aethon Sellado […] no toques las sombras
    //  de la pagina de Aethon Sellado, solo usalas para cambiar las otras».
    //
    //  «Aethon sellado hace la cinematica de ataque 2 veces esta solo la
    //  debe hacer una vez y 10 segundos despues de llegar a la fase 3 […]
    //  al lanzar siempre su ataque de ira este ataque en su lugar de
    //  nacimiento debe tener bruma […] los Aethon Recurdo no se ven bien,
    //  hagamos que estos esten deambulando y persiguiendo al jugador, ambos
    //  Aethon recuerdo luz y oscuridad deben hacerlo a partir de ahora y
    //  atacar al jugador mientras lo hacen».
    //
    //  «recuerda que existe una probabilidad de 1% de que Aethon Sellado
    //  aparezca enfrente de un jefe y lo elimine con su ataque de ira con
    //  shader de universo haciendo 11% de daño por cada tick y luego dejar
    //  un comentario sobre el tema, estos comentarios deben ir a la mente
    //  del jugador con la libreria que usa el grimorio del eterno para
    //  hablar, nada de usar el chat, de hecho todos los mensajes que dice
    //  el grimorio sellado deben mostrarse con los mensajes que usa a la
    //  mente del jugador, nada de usar el chat».
    //
    //  Un modo, de servidor, TODO estático (las cuentas puras del cielo por
    //  reflexión + las cuentas del fuente): corre una vez y cierra. Lo que
    //  vive en el mundo (la visita del 1 %, el definitivo único, los
    //  recuerdos que cazan) lo miden SUS bancos de siempre: pelea251 (la
    //  visita y los puestos de los recuerdos) y definitivo238 (la única
    //  ira a los 10 s de la fase 3), ya actualizados a esta carta.
    // ======================================================================
    public partial class ArnesSistema
    {
        private static bool _v252Cerrado;
        private static int _v252Bien, _v252Mal;

        private static void C252(string que, bool bien, string detalle = "")
        {
            _v252Bien += bien ? 1 : 0;
            _v252Mal += bien ? 0 : 1;
            Registrar("[v6.252] CARTA252 · " + (bien ? "BIEN" : "MAL") + " — " + que + (detalle.Length > 0 ? " · " + detalle : ""));
        }

        private static void PasoCarta252()
        {
            if (_v252Cerrado) return;
            try
            {
                Estaticas252();
            }
            catch (Exception ex252)
            {
                C252("el banco de la carta corre sin caerse", false, ex252.GetType().Name + ": " + ex252.Message);
            }
            finally
            {
                _v252Cerrado = true;
                Registrar("v6.252 · CARTA252 · RESUMEN: " + (_v252Bien + _v252Mal) + " comprobaciones · BIEN "
                    + _v252Bien + " · MAL " + _v252Mal + " · resultado: " + (_v252Mal == 0 ? "VERDE" : "ROJO"));
                try { Informe(null); } catch { }
                Terminar(_v252Mal == 0 ? 0 : 7);
            }
        }

        /// <summary>Las comprobaciones de la carta: el cielo del menú, el
        /// paisaje, el filtro del mundo interior, las sombras de página y
        /// los mensajes del sello.</summary>
        private static void Estaticas252()
        {
            Type cielo = typeof(global::AethonMod.Content.Effects.CieloInteriorEterno);

            // ── EL CICLO DÍA/NOCHE DEL MENÚ (la carta: «ellos deben cumplir
            //    con el ciclo dia y noche normal de terraria») ──
            float ciclo = 86400f;
            float dia = (float)Estatica251(cielo, "RelojDelCicloDelMenu", 0f);
            float mediodia = (float)Estatica251(cielo, "RelojDelCicloDelMenu", 720f);
            bool esDia0 = (bool)Estatica251(cielo, "EsDeDiaEnElMenu", 0f);
            bool esDiaFin = (bool)Estatica251(cielo, "EsDeDiaEnElMenu", 53999f);
            bool esNoche = (bool)Estatica251(cielo, "EsDeDiaEnElMenu", 54000f);
            C252("el reloj del ciclo del menú: 15 min de día y 9 de noche como Terraria (86400 ticks por vuelta, 24 min)",
                Math.Abs(dia) < 0.01f && Math.Abs(mediodia - ciclo * 0.5f) < 1f
                && esDia0 && esDiaFin && !esNoche,
                "t=0 → " + ((int)dia) + " · t=720 s → " + ((int)mediodia) + " · día 0/53999 " + esDia0 + "/" + esDiaFin
                + " · noche " + !esNoche);

            // ── EL ARCO DE LOS ASTROS: el sol de día, la luna de noche ──
            Vector2 amanecer = (Vector2)Estatica251(cielo, "PosicionDelSolDelMenu", 0f, 1920f, 1080f);
            Vector2 mediodiaSol = (Vector2)Estatica251(cielo, "PosicionDelSolDelMenu", 27000f, 1920f, 1080f);
            Vector2 atardecer = (Vector2)Estatica251(cielo, "PosicionDelSolDelMenu", 54000f, 1920f, 1080f);
            bool naceFuera = amanecer.X < 0f;
            bool cenit = mediodiaSol.X > 1920f * 0.45f && mediodiaSol.X < 1920f * 0.55f
                && mediodiaSol.Y < 1080f * 0.30f;
            bool muereFuera = atardecer.X > 1920f;
            C252("el sol de día recorre su arco: nace FUERA por la izquierda, cenit al mediodía y muere fuera por la derecha (el decompile de DrawSunAndMoon)",
                naceFuera && cenit && muereFuera,
                "amanecer x " + ((int)amanecer.X) + " · mediodía " + ((int)mediodiaSol.X) + "," + ((int)mediodiaSol.Y)
                + " · atardecer x " + ((int)atardecer.X));
            Vector2 medianoche = (Vector2)Estatica251(cielo, "PosicionDeLaLunaDelMenu", 70200f, 1920f, 1080f);
            Vector2 lunaAmanecer = (Vector2)Estatica251(cielo, "PosicionDeLaLunaDelMenu", 54000f, 1920f, 1080f);
            C252("la luna de noche recorre su propio arco (su mitad del ciclo), nunca junto al sol",
                medianoche.X > 1920f * 0.45f && medianoche.X < 1920f * 0.55f && lunaAmanecer.X < 0f,
                "medianoche " + ((int)medianoche.X) + "," + ((int)medianoche.Y) + " · nace x " + ((int)lunaAmanecer.X));
            float escalaCenit = (float)Estatica251(cielo, "EscalaDelAstroDelMenu", 27000f, false);
            float escalaAmanecer = (float)Estatica251(cielo, "EscalaDelAstroDelMenu", 0f, false);
            C252("la escala del astro es la de vanilla (1,2 en el cenit, más grande al nacer: 1,2 − 0,4·parábola)",
                Math.Abs(escalaCenit - 1.2f) < 0.01f && Math.Abs(escalaAmanecer - 0.8f) < 0.01f,
                "cenit " + escalaCenit.ToString("0.00") + " · amanecer " + escalaAmanecer.ToString("0.00"));

            // ── EL PAISAJE DE SUPERFICIE (la carta: «un paisaje aleatorio de
            //    terraria de la superficie») ──
            int[] bosque = (int[])Estatica251(cielo, "PaisajeDelMenu", 0);
            int[] otro = (int[])Estatica251(cielo, "PaisajeDelMenu", 1);
            int[] tercero = (int[])Estatica251(cielo, "PaisajeDelMenu", 1000004);
            bool semillasBien = bosque != null && bosque.Length == 4
                && bosque[0] == 1 && bosque[1] == 2 && bosque[2] == 4 && bosque[3] == 3
                && otro != null && otro[0] == 40 && tercero != null && tercero[0] == 77;
            bool indicesVanilla = true;
            int[][] sets = new[] { bosque, otro, tercero };
            for (int s = 0; s < sets.Length; s++)
                for (int c = 0; sets[s] != null && c < sets[s].Length; c++)
                    if (sets[s][c] < 0 || sets[s][c] > 290) indicesVanilla = false;
            C252("el paisaje del menú: UNO de los sets de superficie de vanilla al azar por sesión (bosque, nieve, desierto, jungla o sagrado), con sus índices de siempre",
                semillasBien && indicesVanilla,
                "semilla 0 → " + (bosque == null ? "?" : string.Join(",", bosque))
                + " · 1 → " + (otro == null ? "?" : otro[0] + "…")
                + " · 1000004 → " + (tercero == null ? "?" : tercero[0] + "…"));

            // ── EL FILTRO DE LA PANTALLA DE CARGA (la carta: «el filtro…
            //    esta corrido hacia arriba a la izquierda») ──
            string fuenteSubmundo = Fuente251("SubmundoGrimorio.cs");
            C252("la inundación del mundo interior pinta al TAMAÑO REAL DEL VIEWPORT (la cura del cuadro corrido arriba-izquierda de la pantalla de carga)",
                fuenteSubmundo != null && fuenteSubmundo.Contains("GraphicsDevice.Viewport")
                && fuenteSubmundo.Contains("vista.Width"),
                "el faro de la devoración lee los píxeles reales del objetivo, no el tamaño lógico de la vista");

            // ── LAS SOMBRAS DE PÁGINA DEL JUGADOR (la carta: «todas deben ser
            //    la misma que las que usa el grimorio al salir a cazar») ──
            string fuenteSombra = Fuente251("SombraPaginaProyectil.cs");
            int cuerpoCaza = Veces251(fuenteSombra, "Masa(col, 7f, 11f, 0.92f");
            C252("las sombras del portador (las dos ramas) son EL CUERPO DE LA CAZA del Eterno: la masa lisa 7/11 con su panza de 34",
                cuerpoCaza >= 2 && Veces251(fuenteSombra, "Masa(col, 9f, 13f") == 0,
                "el cuerpo de la caza aparece " + cuerpoCaza + " veces · el viejo garrote 9/13 " + (Veces251(fuenteSombra, "Masa(col, 9f, 13f") == 0));
            C252("la tira de papel y sus garras MURIERON (la carta: «no deben tener texturas extras, deben ser lisas»)",
                Veces251(fuenteSombra, "DibujarTiraDePagina(") == 0
                && Veces251(fuenteSombra, "Procedural/TiraPagina") == 0,
                "llamadas a la tira " + Veces251(fuenteSombra, "DibujarTiraDePagina(")
                + " · cargas de su textura " + Veces251(fuenteSombra, "Procedural/TiraPagina")
                + " (sólo su defunción documentada queda)");

            // ── LA CINTA DEL TELÓN (la carta: «su textura esta al revez…
            //    debe ser horizontal») ──
            string fuenteCielo = Fuente251("CieloInteriorEterno.cs");
            C252("el telón viste sus sombras con LA CINTA DEL MODELO (la copia fiel del Ribbon de VFXCore: la textura fluye A LO LARGO del cuerpo, horizontal)",
                fuenteCielo != null && Veces251(fuenteCielo, "CintaDePagina(sb, espina, anchos") == 3
                && Veces251(fuenteCielo, "TiraDeCarne(") == 0,
                "las tres pasadas (carne, velo y borde de energía) · la copia traspuesta " + (Veces251(fuenteCielo, "TiraDeCarne(") == 0));
            C252("las sombras de Aethon Sellado NO se tocan (la carta: «no toques las sombras de la pagina de Aethon Sellado»)",
                Fuente251("SombraDeLaPaginaJefeProyectil.cs") != null
                && Veces251(Fuente251("SombraDeLaPaginaJefeProyectil.cs"), "Masa(col, 6f") == 1,
                "el modelo sigue siendo el modelo");

            // ── LOS MENSAJES DEL SELLO A LA MENTE (la carta: «todos los
            //    mensajes que dice el grimorio sellado deben mostrarse con
            //    los mensajes que usa a la mente del jugador, nada de usar
            //    el chat») ──
            string fuenteSellado = Fuente251("AethonSellado.cs");
            C252("el dios sellado ya no habla por el chat: sus líneas van a la MENTE con la voz del grimorio (EcoRed)",
                Veces251(fuenteSellado, "Main.NewText") == 0
                && Veces251(fuenteSellado, "HablarAlPortador") >= 2
                && Veces251(Fuente251("LlegadaDelDiosSistema.cs"), "HablarAlPortador") >= 1,
                "NewText " + Veces251(fuenteSellado, "Main.NewText") + " · voces a la mente "
                + Veces251(fuenteSellado, "HablarAlPortador"));
            C252("la voz con argumentos viaja por SU paquete (el aviso de la llamada nombra al jugador que abrió el libro)",
                Fuente251("EcoRed.cs") != null
                && Veces251(Fuente251("EcoRed.cs"), "HablarTextoAlPortador") >= 1
                && Veces251(Fuente251("EcoRed.cs"), "MsgVozTexto") >= 2,
                "HablarTextoAlPortador + MsgVozTexto en EcoRed");

            // ── LA BRUMA DEL NACIMIENTO DE LA IRA (la carta: «al lanzar
            //    siempre su ataque de ira este ataque en su lugar de
            //    nacimiento debe tener bruma») ──
            string fuenteIras = Fuente251("ConductasDelUniverso.cs");
            C252("cada ira de universo deja SU BRUMA en su lugar de nacimiento (los barridos, el estallido y el juicio del exterior)",
                fuenteIras != null && Veces251(fuenteIras, "BRUMA_DEL_NACIMIENTO_T") >= 3
                && Veces251(fuenteIras, "_guardoElNacimiento") >= 2,
                "la marca de nacimiento vive en las dos conductas");

            // ── LA VISITA DEL JUEZ Y SU ÚNICA IRA ──
            string fuenteVisita = Fuente251("AethonSelladoVisitaDelJuez.cs");
            string fuenteTomaV = Fuente251("TomaDelGrimorioSistema.cs");
            float porTick = ConstF251(typeof(global::AethonMod.Content.NPCs.AethonSellado), "JUEZ_POR_CADA_TICK");
            C252("la visita del juez (el 1 %): EL DIOS EN PERSONA nace ENFRENTE del jefe, sin cine y sin pelea, y su juez lo elimina con el 11 % por tick",
                fuenteVisita != null && Veces251(fuenteVisita, "AparecerAnteElJefe") >= 1
                && Veces251(fuenteVisita, "DesvanecerLaVisita") >= 1
                && Veces251(fuenteTomaV, "AparecerAnteElJefe") >= 1
                && Veces251(fuenteTomaV, "DesvanecerLaVisita") >= 1
                && Math.Abs(porTick - 0.11f) < 0.001f,
                "la aparición nace y se disuelve (la toma la llama) · el cobro " + porTick.ToString("0.##"));
            float iraFase3 = ConstF251(typeof(global::AethonMod.Content.NPCs.AethonSellado), "IRA_FASE3_DESPUES");
            bool iraFase2Muerta = fuenteIras != null && !fuenteIras.Contains("IRA_FASE2_");
            C252("la cinematográfica de ataque: UNA sola vez, 600 t (10 s) después de llegar a la fase 3 — la cadencia de 60 s de la fase 2 MURIÓ",
                Math.Abs(iraFase3 - 600f) < 0.01f && iraFase2Muerta,
                "tras la fase 3 " + ((int)iraFase3) + " t · restos de la fase 2 " + (!iraFase2Muerta));
        }
    }
}
