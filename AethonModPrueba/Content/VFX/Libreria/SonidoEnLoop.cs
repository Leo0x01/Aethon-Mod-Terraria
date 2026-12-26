using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>
    /// SonidoEnLoop — EL SONIDO EN LAZO de la librería única de efectos
    /// (v6.222: vivía dentro del proyectil del Rayo Concentrado 2; al borrar
    /// ese arma pasó aquí, con los demás recursos de la casa).
    ///
    /// Un lazo que se actualiza cada frame con posición, volumen y tono, y
    /// muere solo cuando su condición deja de cumplirse (el proyectil que lo
    /// porta ya no está activo). Lo usan los haces de la librería y los haces
    /// del jefe.
    /// </summary>
    internal sealed class SonidoEnLoop
    {
        private readonly SoundStyle _estilo;
        private ReLogic.Utilities.SlotId _slot;
        private readonly Func<bool> _condicion;

        public SonidoEnLoop(SoundStyle estilo, Func<bool> condicionViva)
        {
            _estilo = estilo with { IsLooped = true };
            _condicion = condicionViva;
            _slot = ReLogic.Utilities.SlotId.Invalid;
        }

        public void PlaySound(Func<Vector2> posicion, Func<float> volumen, Func<float> pitch)
        {
            bool activo = SoundEngine.TryGetActiveSound(_slot, out ActiveSound sonidoActivo);
            if ((!activo || !_slot.IsValid) && _condicion.Invoke())
            {
                _slot = SoundEngine.PlaySound(_estilo, posicion.Invoke(), sonido =>
                {
                    if (sonido != null)
                    {
                        sonido.Position = posicion.Invoke();
                        sonido.Volume = volumen.Invoke();
                        sonido.Pitch = pitch.Invoke();
                    }
                    return _condicion.Invoke();
                });
            }
            if (activo && sonidoActivo != null)
            {
                sonidoActivo.Position = posicion.Invoke();
                sonidoActivo.Volume = volumen.Invoke();
                sonidoActivo.Pitch = pitch.Invoke();
            }
        }

        public void StopSound()
        {
            if (SoundEngine.TryGetActiveSound(_slot, out ActiveSound sonidoActivo) && sonidoActivo != null)
                sonidoActivo.Stop();
            _slot = ReLogic.Utilities.SlotId.Invalid;
        }
    }
}
