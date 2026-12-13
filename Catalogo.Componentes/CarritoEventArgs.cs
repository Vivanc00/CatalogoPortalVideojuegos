namespace Catalogo.Componentes
{
    /// <summary>
    /// Datos del juego que viajan con los eventos de la TarjetaJuego
    /// (AgregadoAlCarrito y VerDetalle).
    /// </summary>
    public class CarritoEventArgs : EventArgs
    {
        public int JuegoId { get; }
        public string Titulo { get; }
        public string Plataforma { get; }
        public decimal Precio { get; }

        public CarritoEventArgs(int juegoId, string titulo, string plataforma, decimal precio)
        {
            JuegoId = juegoId;
            Titulo = titulo;
            Plataforma = plataforma;
            Precio = precio;
        }
    }
}
