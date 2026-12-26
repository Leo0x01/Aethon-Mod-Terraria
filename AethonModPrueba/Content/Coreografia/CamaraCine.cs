using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Coreografia
{
    // ======================================================================
    //  v6.52.0 — CAMARACINE: LA CÁMARA CINEMÁTICA (el «FocusOn»
    //  del video del usuario, re-implementado con
    //  las reglas de la casa).
    //
    //  LA RECETA (R3 §2.1 — FocusOn + Screen_Black): en los
    //  momentos clave (transiciones de fase, el nuke, la muerte), la
    //  cámara SE ACERCA al jefe — SmoothStep 0.05/t hacia el objetivo,
    //  sostiene, y vuelve suave. Nunca si el jugador está muerto o el
    //  foco lejos (> 2000 px — la cámara no abandona al jugador).
    //
    //  LA IMPLEMENTACIÓN CASA: ModifyScreenPosition (el hook oficial) +
    //  marcas de frame (PantallaLib contract: deriva, sin timers) y
    //  ADITIVO con la sacudida de PantallaLib (primero el foco, luego
    //  el temblor encima).
    // ======================================================================
    public class CamaraCine : ModSystem
    {
        // === EL ESTADO (marcas de frame — todo derivado) ===
        private static Vector2 _objetivo;
        private static uint _frameInicio;
        private static uint _duracion;
        private static bool _activa;

        // === v6.234 — LA CÁMARA FIJA (el ataque definitivo) ===
        private static bool _fijada;          // el bloqueo manda: la cámara vive en el foco
        private static bool _liberando;       // ya soltó: vuelve a su sitio en 25 t
        private static Vector2 _foco;         // dónde vive la cámara (mundo)
        private static uint _fijadaEn;        // el frame en que se fijó (la entrada suave y el tope)
        private static uint _renovadaEn;      // el último frame en que su dueño la renovó
        private static uint _soltadaEn;       // el frame en que se soltó (la salida suave)
        private static uint _tope;            // los ticks que aguanta como máximo
        private static Vector2 _ultimoDesvio; // el último desvío aplicado (la salida lo funde)

        /// <summary>
        /// ENFOCA la cámara en un punto del mundo durante N segundos
        /// (con ease-in/out suave — el «FocusOn» del video del usuario).
        /// </summary>
        public static void Enfocar(Vector2 posMundo, float segundos)
        {
            if (Main.netMode == NetmodeID.Server) return;
            _objetivo = posMundo;
            _frameInicio = Main.GameUpdateCount;
            _duracion = (uint)MathHelper.Max(30f, segundos * 60f);
            _activa = true;
        }

        public static void Cancelar() => _activa = false;

        /// <summary>
        /// v6.234 — FIJA la cámara en un punto del mundo (el ataque definitivo:
        /// «con la cámara fija en él»). Su dueño la llama cada frame mientras
        /// dura; si ya está fijada solo renueva el foco y el plazo. Si deja de
        /// recibir la llamada (el ataque murió con su dueño), se suelta sola.
        /// </summary>
        public static void Fijar(Vector2 posMundo, int maximoDeTicks = 2400)
        {
            if (Main.netMode == NetmodeID.Server) return;
            _tope = (uint)MathHelper.Max(60, maximoDeTicks);
            if (_fijada)
            {
                _foco = posMundo;
                _renovadaEn = Main.GameUpdateCount;
                return;
            }
            _activa = false;          // el encuadre suave de siempre espera
            _liberando = false;
            _foco = posMundo;
            _fijadaEn = Main.GameUpdateCount;
            _renovadaEn = Main.GameUpdateCount;
            _fijada = true;
        }

        /// <summary>v6.234 — suelta la cámara fija («la cámara vuelve a la
        /// normalidad»): vuelve a su sitio en 25 ticks, sin un salto.</summary>
        public static void Soltar()
        {
            if (!_fijada) return;
            _fijada = false;
            _liberando = true;
            _soltadaEn = Main.GameUpdateCount;
        }

        private static void SoltarTodo()
        {
            _fijada = false;
            _liberando = false;
            _ultimoDesvio = Vector2.Zero;
        }

        public override void ModifyScreenPosition()
        {
            // v6.234 — LA CÁMARA FIJA MANDA
            if (_fijada || _liberando)
            {
                ModifyDelBloqueo();
                if (_fijada) return;   // manda el bloqueo: el encuadre suave espera
            }
            if (!_activa || Main.gameMenu) return;

            Player p = Main.LocalPlayer;
            if (p == null || !p.active || p.dead)
            {
                _activa = false;
                return;
            }

            uint edad = Main.GameUpdateCount - _frameInicio;
            if (edad >= _duracion)
            {
                // El regreso termina solo cuando el offset VOLVIÓ (el
                // ease-out de la última fase ya está en ~0 aquí).
                _activa = false;
                return;
            }

            // NUNCA abandonar al jugador: el foco lejos no engancha.
            Vector2 centroPantalla = Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) * 0.5f;
            if (Vector2.Distance(centroPantalla, _objetivo) > 2000f) return;

            // LA ENVOLVENTE: ease-in (primer 15%) → sostener → ease-out
            // (último 30%) — la curva del cine.
            float t = edad / (float)_duracion;
            float envolvente;
            if (t < 0.15f) envolvente = Suave(t / 0.15f);
            else if (t > 0.70f) envolvente = Suave((1f - t) / 0.30f);
            else envolvente = 1f;

            // EL DESPLAZAMIENTO: hacia el objetivo, JAMÁS más de 420 px
            // (el centro se acerca, no se entrega).
            Vector2 delta = _objetivo - centroPantalla;
            if (delta.LengthSquared() > 1f)
            {
                float clamp = MathHelper.Min(delta.Length(), 420f);
                delta = Vector2.Normalize(delta) * clamp;
            }
            Main.screenPosition += delta * (0.55f * envolvente);
        }

        /// <summary>v6.234 — el paso de la cámara fija: entra en 25 ticks, se
        /// queda clavada en el foco y, al soltarse, vuelve en 25 ticks fundiendo
        /// el último desvío. Sin jugador vivo o en el menú, se suelta.</summary>
        private static void ModifyDelBloqueo()
        {
            Player p = Main.LocalPlayer;
            if (Main.gameMenu || p == null || !p.active || p.dead)
            {
                SoltarTodo();
                return;
            }
            Vector2 centroPantalla = Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) * 0.5f;
            if (_fijada)
            {
                // EL PLAZO: nadie la renueva (el ataque murió con su dueño) o
                // pasó su tope → se suelta sola
                uint edad = Main.GameUpdateCount - _fijadaEn;
                if (Main.GameUpdateCount - _renovadaEn > 90u || edad > _tope)
                {
                    Soltar();
                    return;
                }
                float entrada = Suave(MathHelper.Clamp(edad / 25f, 0f, 1f));
                _ultimoDesvio = (_foco - centroPantalla) * entrada;
                Main.screenPosition += _ultimoDesvio;
                return;
            }
            float salida = 1f - Suave(MathHelper.Clamp((Main.GameUpdateCount - _soltadaEn) / 25f, 0f, 1f));
            if (salida <= 0f)
            {
                _liberando = false;
                _ultimoDesvio = Vector2.Zero;
                return;
            }
            Main.screenPosition += _ultimoDesvio * salida;
        }

        private static float Suave(float p)
        {
            p = MathHelper.Clamp(p, 0f, 1f);
            return p * p * (3f - 2f * p);
        }

        public override void OnWorldUnload()
        {
            _activa = false;
            SoltarTodo();   // v6.234: la cámara fija también se suelta
        }

        public override void Unload()
        {
            _activa = false;
            SoltarTodo();
        }
    }
}
