using System.Collections.ObjectModel;
using System.Globalization;
using Catalogo.Componentes;

namespace CatalogoPortalVideojuegos
{
    /// <summary>Una línea del carrito (un juego añadido).</summary>
    public class LineaCarrito
    {
        public int JuegoId { get; init; }
        public string Titulo { get; init; } = "";
        public string Plataforma { get; init; } = "";
        public decimal Precio { get; init; }
        public string PrecioTexto => Carrito.Euros(Precio);
    }

    /// <summary>Carrito de la compra de la sesión: contador, total y operaciones.</summary>
    public class Carrito
    {
        private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

        public ObservableCollection<LineaCarrito> Lineas { get; } = new();
        public int Cantidad => Lineas.Count;
        public decimal Total => Lineas.Sum(l => l.Precio);

        /// <summary>Se lanza cada vez que cambia el contenido (para refrescar contador y total).</summary>
        public event EventHandler? Cambiado;

        public Carrito() => Lineas.CollectionChanged += (s, e) => Cambiado?.Invoke(this, EventArgs.Empty);

        public void Agregar(CarritoEventArgs juego) => Lineas.Add(new LineaCarrito
        {
            JuegoId = juego.JuegoId,
            Titulo = juego.Titulo,
            Plataforma = juego.Plataforma,
            Precio = juego.Precio
        });

        public void Quitar(LineaCarrito linea) => Lineas.Remove(linea);

        public void Vaciar() => Lineas.Clear();

        public static string Euros(decimal importe) => importe.ToString("N2", Es) + " €";
    }
}
