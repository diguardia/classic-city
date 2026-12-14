namespace LosCocos.Juguetes
{
    /// <summary>
    /// Azar fijo por semilla (FNV + mezcla): la misma semilla da siempre el mismo árbol, el mismo color o el mismo
    /// desvío, en cualquier juego y en cualquier máquina. Usar esto en vez de <c>Random</c> para todo lo que arma el mundo.
    /// </summary>
    public static class ToyHash
    {
        public static uint Hash(int a, int b = 0, int c = 0)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)a) * 16777619u;
                h = (h ^ (uint)b) * 16777619u;
                h = (h ^ (uint)c) * 16777619u;
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return h;
            }
        }

        /// <summary>Número en [0, 1) a partir de la semilla.</summary>
        public static float Hash01(int a, int b = 0, int c = 0) => (Hash(a, b, c) & 0xFFFFFF) / (float)0x1000000;
    }
}
