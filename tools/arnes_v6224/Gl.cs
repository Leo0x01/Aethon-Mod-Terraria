// ============================================================================
//  Gl.cs — EL CONTEXTO GRÁFICO HEADLESS DEL ARNÉS (reconstruido v6.208).
//
//  El servidor dedicado NO tiene gráficos: tML no crea GraphicsDevice y
//  AssetRepository queda sin lectores. El arnés LEVANTA SU PROPIO
//  dispositivo FNA3D (OpenGL del sandbox, sin ventana — FNA3D crea su
//  contexto oculto solo) para ejecutar los PreDraw de verdad, medir los
//  píxeles pintados y sacar fotos.
//
//  (El original se perdió con el recycle del sandbox del 5-dic; esta
//  reconstrucción conserva la MISMA superficie pública que usa Sistema:
//  Asegurar() · Dispositivo · Lote · Ancho · Alto · GuardarPng(). Sin
//  SDL2#: la casa habla con FNA3D por P/Invoke — así lo hacemos aquí.)
// ============================================================================
using System;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace AethonArnes
{
    internal static class Gl
    {
        private static GraphicsDevice _dispositivo;
        private static SpriteBatch _lote;
        private static RenderTarget2D _lienzo;
        private static byte[] _buffer;
        private static string _error;
        private static bool _intentado;

        internal const int Ancho = 1280;
        internal const int Alto = 720;

        /// <summary>El dispositivo headless (null si no se pudo crear).</summary>
        internal static GraphicsDevice Dispositivo
        {
            get { Asegurar(); return _dispositivo; }
        }

        /// <summary>El SpriteBatch del arnés: el del juego si ya existe
        /// (tML lo crea con el device prestado), o uno propio si no. Si
        /// NO se puede (el Effect de FNA no vive en servidor), devuelve
        /// null SIN reintentar cada fotograma.</summary>
        internal static SpriteBatch Lote
        {
            get
            {
                Asegurar();
                if (_dispositivo == null || _sinLote) return null;
                if (_lote == null || _lote.IsDisposed)
                {
                    if (Main.spriteBatch != null && !Main.spriteBatch.IsDisposed
                        && !ReferenceEquals(Main.spriteBatch, _lote))
                        _lote = Main.spriteBatch;      // el del juego, ya con Effect vivo
                    else
                    {
                        try { _lote = new SpriteBatch(_dispositivo); }
                        catch { _lote = null; _sinLote = true; }   // una vez, no cada tick
                    }
                }
                return _lote;
            }
        }
        private static bool _sinLote;

        /// <summary>El render target del arnés (on-demand: puede fallar el
        /// Effect y sin embargo el device seguir vivo para las texturas).</summary>
        internal static RenderTarget2D Lienzo
        {
            get
            {
                Asegurar();
                if (_dispositivo == null) return null;
                if (_lienzo == null || _lienzo.IsDisposed)
                {
                    try
                    {
                        _lienzo = new RenderTarget2D(_dispositivo, Ancho, Alto, false,
                            SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.DiscardContents);
                    }
                    catch { _lienzo = null; }
                }
                return _lienzo;
            }
        }

        /// <summary>Crea el contexto la primera vez. Devuelve null si todo
        /// bien, o el mensaje de error para el aviso del informe.</summary>
        internal static string Asegurar()
        {
            if (_intentado) return _error;
            _intentado = true;
            try
            {
                // OpenGL software (llvmpipe): sin GPU, pero dibuja de verdad
                Environment.SetEnvironmentVariable("LIBGL_ALWAYS_SOFTWARE", "1");
                Environment.SetEnvironmentVariable("FNA3D_BACKEND", "OpenGL");
                Environment.SetEnvironmentVariable("FNA3D_FORCE_DRIVER", "OpenGL");
                Environment.SetEnvironmentVariable("DISPLAY", ":99");

                var presentación = new PresentationParameters
                {
                    BackBufferWidth = Ancho,
                    BackBufferHeight = Alto,
                    BackBufferFormat = SurfaceFormat.Color,
                    DepthStencilFormat = DepthFormat.Depth24,
                    PresentationInterval = PresentInterval.Immediate,
                };
                // SIN GraphicsAdapter (exige ventana SDL): el adapter null
                // vale — FNA3D crea su propio contexto oculto (OpenGL
                // llvmpipe aquí, software).
                _dispositivo = new GraphicsDevice(null, GraphicsProfile.HiDef, presentación);
                // SIN new SpriteBatch NI RenderTarget aquí: el Effect
                // compilado de FNA muere en servidor. El lote y el lienzo
                // se fabrican ON-DEMAND (Lote/Lienzo); si no pueden, el
                // arnés sigue midiendo IA y CargarTexturas sigue teniendo
                // el device para crear las Texture2D de verdad (la prueba
                // del client.log: ninguna textura puede pasar de 16384).
                _lote = null;
                _lienzo = null;
                _buffer = new byte[Ancho * Alto * 4];
                _error = null;
            }
            catch (Exception ex)
            {
                _error = ex.GetType().Name + ": " + ex.Message;
                _dispositivo = null;
            }
            return _error;
        }

        /// <summary>Lee el render target, cuenta los píxeles pintados (la
        /// métrica de la casa: 0 pintados = render en blanco) y lo guarda
        /// como PNG. Devuelve el conteo (0 si no hay lienzo: el server
        /// sigue midiendo la IA igual).</summary>
        internal static int GuardarPng(string ruta)
        {
            try
            {
                var lienzo = Lienzo;
                if (_dispositivo == null || lienzo == null) return 0;
                lienzo.GetData(_buffer);

                int pintados = 0;
                for (int i = 0; i < _buffer.Length; i += 4)
                    if (_buffer[i] > 8 || _buffer[i + 1] > 8 || _buffer[i + 2] > 8) pintados++;
                GuardarPngNativo(ruta);
                return pintados;
            }
            catch { return 0; }
        }

        // PNG mínimo: cabecera + IHDR + IDAT (zlib del propio .NET) + IEND
        private static void GuardarPngNativo(string ruta)
        {
            int w = Ancho, h = Alto;
            var ihdr = new byte[13];
            EscribirU32(ihdr, 0, w); EscribirU32(ihdr, 4, h);
            ihdr[8] = 8;      // profundidad de bits
            ihdr[9] = 6;      // RGBA
            var crudo = new byte[(w * 4 + 1) * h];
            for (int y = 0; y < h; y++)
            {
                crudo[y * (w * 4 + 1)] = 0;   // filtro None
                Array.Copy(_buffer, y * w * 4, crudo, y * (w * 4 + 1) + 1, w * 4);
            }
            using var fs = new System.IO.FileStream(ruta, System.IO.FileMode.Create);
            fs.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
            EscribirChunk(fs, new byte[] { (byte)'I', (byte)'H', (byte)'D', (byte)'R' }, ihdr);
            EscribirChunk(fs, new byte[] { (byte)'I', (byte)'D', (byte)'A', (byte)'T' }, Comprimir(crudo));
            EscribirChunk(fs, new byte[] { (byte)'I', (byte)'E', (byte)'N', (byte)'D' }, new byte[0]);
        }

        private static byte[] Comprimir(byte[] datos)
        {
            using var ms = new System.IO.MemoryStream();
            using (var zlib = new System.IO.Compression.ZLibStream(ms,
                System.IO.Compression.CompressionLevel.Fastest, leaveOpen: true))
                zlib.Write(datos, 0, datos.Length);
            return ms.ToArray();
        }

        private static void EscribirChunk(System.IO.Stream s, byte[] tipo, byte[] datos)
        {
            var len = new byte[4]; EscribirU32(len, 0, datos.Length);
            s.Write(len); s.Write(tipo); s.Write(datos);
            uint crc = Crc32(tipo, datos);
            var crcB = new byte[4];
            crcB[0] = (byte)(crc >> 24); crcB[1] = (byte)(crc >> 16);
            crcB[2] = (byte)(crc >> 8); crcB[3] = (byte)crc;
            s.Write(crcB);
        }

        private static uint[] _tablaCrc;
        private static uint Crc32(byte[] tipo, byte[] datos)
        {
            if (_tablaCrc == null)
            {
                _tablaCrc = new uint[256];
                for (int n = 0; n < 256; n++)
                {
                    uint c = (uint)n;
                    for (int k = 0; k < 8; k++)
                        c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                    _tablaCrc[n] = c;
                }
            }
            uint crc = 0xFFFFFFFFu;
            foreach (byte b in tipo) crc = _tablaCrc[crc ^ b] ^ (crc >> 8);
            foreach (byte b in datos) crc = _tablaCrc[crc ^ b] ^ (crc >> 8);
            return crc ^ 0xFFFFFFFFu;
        }

        private static void EscribirU32(byte[] b, int o, int v)
        {
            b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16);
            b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v;
        }
    }
}
