
namespace AethonModPrueba.Content.SistemaDeParticulas
{
    /// <summary>
    /// Buffer pre-asignado de partículas con estrategia round-robin.
    /// Evita presión sobre el Garbage Collector al no asignar/liberar objetos.
    ///
    /// Sección 11: Buffers Pre-asignados y Gestión de Memoria
    /// </summary>
    public class BuferDeParticulas
    {
        private readonly DatosDeParticula[] _particles;
        private readonly int _capacity;
        private int _activeCount;
        private int _nextSlot; // Round-robin para buscar slots libres

        public int Capacity => _capacity;
        public int ActiveCount => _activeCount;
        public DatosDeParticula[] RawData => _particles;

        public BuferDeParticulas(int capacity)
        {
            _capacity = capacity;
            _particles = new DatosDeParticula[capacity];
            _activeCount = 0;
            _nextSlot = 0;
        }

        /// <summary>
        /// Intenta spawnear una nueva partícula. Devuelve false si el buffer está lleno.
        /// </summary>
        public bool TrySpawn(DatosDeParticula data)
        {
            // Buscar slot libre empezando en _nextSlot (round-robin)
            for (int i = 0; i < _capacity; i++)
            {
                int idx = (_nextSlot + i) % _capacity;
                if (!_particles[idx].IsActive)
                {
                    data.SetActive(true);
                    _particles[idx] = data;
                    _nextSlot = (idx + 1) % _capacity;
                    _activeCount++;
                    return true;
                }
            }
            return false; // Buffer lleno
        }

        /// <summary>
        /// Desactiva una partícula por índice.
        /// </summary>
        public void Kill(int index)
        {
            if (index >= 0 && index < _capacity && _particles[index].IsActive)
            {
                ref DatosDeParticula p = ref _particles[index];
                p.SetActive(false);
                _activeCount--;
            }
        }

        /// <summary>
        /// Desactiva todas las partículas.
        /// </summary>
        public void Clear()
        {
            for (int i = 0; i < _capacity; i++)
            {
                ref DatosDeParticula p = ref _particles[i];
                p.SetActive(false);
            }
            _activeCount = 0;
            _nextSlot = 0;
        }
    }
}
