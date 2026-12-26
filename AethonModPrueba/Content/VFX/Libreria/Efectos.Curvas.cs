using Microsoft.Xna.Framework;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>Curvas de animación: la forma con la que un valor va de 0 a 1.</summary>
    public enum CurvaDeEfecto
    {
        /// <summary>A ritmo constante.</summary>
        Lineal,
        /// <summary>Arranca y frena suave (la forma de un péndulo).</summary>
        Seno,
        /// <summary>Acelera cada vez más rápido.</summary>
        Cuadratica,
        /// <summary>Acelera fuerte al final.</summary>
        Cubica,
        /// <summary>Acelera muy fuerte al final.</summary>
        Cuarta,
        /// <summary>Acelera casi todo al final.</summary>
        Quinta,
        /// <summary>Lento al principio, despega al final.</summary>
        Exponencial,
        /// <summary>Acelera en arco.</summary>
        Circular,
        /// <summary>Se echa atrás antes de ir (pasa de 1 al llegar).</summary>
        Retroceso,
        /// <summary>Llega, rebota y se asienta (pasa de 1 al llegar).</summary>
        Rebote,
    }

    /// <summary>En qué lado de la curva está el suavizado.</summary>
    public enum SentidoCurva
    {
        /// <summary>Suave al empezar.</summary>
        Entrada,
        /// <summary>Suave al terminar.</summary>
        Salida,
        /// <summary>Suave en los dos extremos.</summary>
        EntradaYSalida,
    }
    /// <summary>Efectos.Curvas — la antigua CurvasVFX, dentro de la librería única.</summary>
    public static partial class Efectos
    {

        /// <summary>
        /// Efectos.Curvas — v6.220 — LAS CURVAS DE ANIMACIÓN DE LOS EFECTOS.
        ///
        /// En los tres sentidos las curvas van de 0 (en t = 0) a 1 (en t = 1); se
        /// diferencian en dónde van despacio: «Entrada» arranca suave, «Salida»
        /// frena al llegar y «EntradaYSalida» hace las dos cosas (sube de 0 a 1
        /// frenando en los dos extremos). Para apagar algo a lo largo de su vida se
        /// usa al revés: 1 − Evaluar(…). Se usan para el tamaño y la opacidad de una
        /// partícula a lo largo de su vida, el estrechamiento de una estela o el
        /// empuje de una onda. Solo dos se sale del recorrido a propósito:
        /// Retroceso (Rebote da saltos, pero se queda dentro).
        /// </summary>
        public static partial class Curvas
        {
            private const float Retroceso = 1.70158f;

            /// <summary>Valor de la curva (0..1) en el instante t (0..1).</summary>
            public static float Evaluar(CurvaDeEfecto curva, SentidoCurva sentido, float t)
            {
                if (float.IsNaN(t)) t = 0f;
                t = MathHelper.Clamp(t, 0f, 1f);
                switch (sentido)
                {
                    case SentidoCurva.Entrada:
                        return Entrada(curva, t);
                    case SentidoCurva.Salida:
                        return Salida(curva, t);
                    default:
                        return t < 0.5f ? Entrada(curva, t * 2f) * 0.5f : Salida(curva, t * 2f - 1f) * 0.5f + 0.5f;
                }
            }

            /// <summary>Suave al empezar (vale 1 en t = 1).</summary>
            public static float Entrada(CurvaDeEfecto curva, float t)
            {
                t = MathHelper.Clamp(t, 0f, 1f);
                switch (curva)
                {
                    case CurvaDeEfecto.Seno:
                        return 1f - (float)System.Math.Cos(t * MathHelper.PiOver2);
                    case CurvaDeEfecto.Cuadratica:
                        return t * t;
                    case CurvaDeEfecto.Cubica:
                        return t * t * t;
                    case CurvaDeEfecto.Cuarta:
                        return t * t * t * t;
                    case CurvaDeEfecto.Quinta:
                        return t * t * t * t * t;
                    case CurvaDeEfecto.Exponencial:
                        return t <= 0f ? 0f : (float)System.Math.Pow(2f, 10f * (t - 1f));
                    case CurvaDeEfecto.Circular:
                        return 1f - (float)System.Math.Sqrt(1f - t * t);
                    case CurvaDeEfecto.Retroceso:
                        return t * t * ((Retroceso + 1f) * t - Retroceso);
                    case CurvaDeEfecto.Rebote:
                        return 1f - Salida(CurvaDeEfecto.Rebote, 1f - t);
                    default:
                        return t;
                }
            }

            /// <summary>Suave al terminar (vale 0 en t = 0).</summary>
            public static float Salida(CurvaDeEfecto curva, float t)
            {
                t = MathHelper.Clamp(t, 0f, 1f);
                switch (curva)
                {
                    case CurvaDeEfecto.Retroceso:
                        {
                            float u = t - 1f;
                            return u * u * ((Retroceso + 1f) * u + Retroceso) + 1f;
                        }
                    case CurvaDeEfecto.Rebote:
                        {
                            const float n = 7.5625f, d = 2.75f;
                            if (t < 1f / d) return n * t * t;
                            if (t < 2f / d) { float u = t - 1.5f / d; return n * u * u + 0.75f; }
                            if (t < 2.5f / d) { float u = t - 2.25f / d; return n * u * u + 0.9375f; }
                            float v = t - 2.625f / d;
                            return n * v * v + 0.984375f;
                        }
                    default:
                        return 1f - Entrada(curva, 1f - t);
                }
            }
        }
    }
}
