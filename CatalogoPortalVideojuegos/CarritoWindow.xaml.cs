using System.Windows;
using System.Windows.Controls;

namespace CatalogoPortalVideojuegos
{
    /// <summary>Ventana Carrito: lista de juegos, total, quitar un juego y vaciar.</summary>
    public partial class CarritoWindow : Window
    {
        private readonly Carrito carrito;

        public CarritoWindow(Carrito carrito)
        {
            InitializeComponent();
            this.carrito = carrito;
            lstCarrito.ItemsSource = carrito.Lineas;
            carrito.Cambiado += Carrito_Cambiado;
            Closed += (s, e) => carrito.Cambiado -= Carrito_Cambiado;
            Refrescar();
        }

        private void Carrito_Cambiado(object? sender, EventArgs e) => Refrescar();

        private void Refrescar()
        {
            txtTotalCarrito.Text = Carrito.Euros(carrito.Total);
            txtCantidad.Text = carrito.Cantidad == 1 ? "1 juego" : $"{carrito.Cantidad} juegos";
            txtVacio.Visibility = carrito.Cantidad == 0 ? Visibility.Visible : Visibility.Collapsed;
            btnVaciar.IsEnabled = carrito.Cantidad > 0;
        }

        // TC09: quitar un juego
        private void btnQuitar_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: LineaCarrito linea })
                carrito.Quitar(linea);
        }

        // TC10: vaciar el carrito
        private void btnVaciar_Click(object sender, RoutedEventArgs e) => carrito.Vaciar();

        private void btnCerrarCarrito_Click(object sender, RoutedEventArgs e) => Close();
    }
}
