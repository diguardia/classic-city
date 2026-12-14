namespace LosCocos.Juguetes
{
    /// <summary>
    /// Escalas de la casa (1 unidad = 1 casillero). Todo lo que es "lo mismo" en dos juegos usa la misma escala:
    /// un auto es un auto en la calle, en el estacionamiento y en cualquier juego.
    /// </summary>
    public static class ToyScale
    {
        /// <summary>Autos (todos: de calle, estacionados, de los visitantes). El modelo base mide 1,7 × 0,82.</summary>
        public const float Car = 0.9f;
        /// <summary>Colectivos. El modelo base mide 3,8 × 1,12.</summary>
        public const float Bus = 0.7f;
    }
}
