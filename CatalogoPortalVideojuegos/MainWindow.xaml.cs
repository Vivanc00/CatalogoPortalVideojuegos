using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Catalogo.Componentes;
using MySql.Data.MySqlClient;

namespace CatalogoPortalVideojuegos
{
    public partial class MainWindow : Window
    {
        private readonly Carrito carrito = new();
        private readonly List<TarjetaJuego> tarjetas = new();
        private List<Juego> juegos = new();
        private int seleccion = -1;            // tarjeta elegida con la voz
        private ControlVoz? voz;
        private CarritoWindow? ventanaCarrito;

        public MainWindow()
        {
            InitializeComponent();
            carrito.Cambiado += (s, e) => ActualizarContador();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            CargarJuegos();
            IniciarVoz();
        }

        // ------------------------------------------------------------------
        // Catálogo: una TarjetaJuego por cada juego de la tabla Juegos (TC04, TC05)
        // ------------------------------------------------------------------

        private void CargarJuegos()
        {
            try
            {
                juegos = JuegosDAO.ObtenerTodos();
            }
            catch (MySqlException)
            {
                MessageBox.Show("No se puede conectar con la base de datos. Compruebe que el servidor MySQL está en marcha.",
                                "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                juegos = new List<Juego>();
            }

            panelJuegos.Children.Clear();
            tarjetas.Clear();
            seleccion = -1;
            foreach (var juego in juegos)
            {
                var tarjeta = new TarjetaJuego
                {
                    Width = 170, Height = 300,   // tamaño compacto para ver todo el catálogo
                    JuegoId = juego.Id,
                    Titulo = juego.Titulo,
                    Plataforma = juego.Plataforma,
                    Precio = juego.Precio,
                    Caratula = CargarCaratula(juego.Caratula)
                };
                System.Windows.Automation.AutomationProperties.SetName(tarjeta, juego.Titulo);
                tarjeta.AgregadoAlCarrito += Tarjeta_AgregadoAlCarrito;   // el catálogo se suscribe al evento del componente
                tarjeta.VerDetalle += Tarjeta_VerDetalle;
                tarjetas.Add(tarjeta);
                panelJuegos.Children.Add(tarjeta);
            }
            voz?.CargarGramatica(juegos);
        }

        private static ImageSource? CargarCaratula(string? archivo)
        {
            if (string.IsNullOrWhiteSpace(archivo)) return null;
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri($"pack://application:,,,/Assets/{archivo}");
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.DecodePixelWidth = 400;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch (Exception)
            {
                return null;   // la TarjetaJuego dibuja su carátula por defecto
            }
        }

        private void btnActualizar_Click(object sender, RoutedEventArgs e) => CargarJuegos();

        // ------------------------------------------------------------------
        // Carrito (TC06 - TC10)
        // ------------------------------------------------------------------

        private void Tarjeta_AgregadoAlCarrito(object? sender, CarritoEventArgs e)
        {
            carrito.Agregar(e);
            Estado($"«{e.Titulo}» añadido al carrito", true);
        }

        private void Tarjeta_VerDetalle(object? sender, CarritoEventArgs e)
        {
            MessageBox.Show($"{e.Titulo}\nPlataforma: {e.Plataforma}\nPrecio: {Carrito.Euros(e.Precio)}",
                            "Detalle del juego", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ActualizarContador()
        {
            txtContador.Text = carrito.Cantidad.ToString();
            txtTotal.Text = Carrito.Euros(carrito.Total);
        }

        private void btnCarrito_Click(object sender, RoutedEventArgs e) => AbrirCarrito();

        private void AbrirCarrito()
        {
            if (ventanaCarrito == null)
            {
                ventanaCarrito = new CarritoWindow(carrito) { Owner = this };
                ventanaCarrito.Closed += (s, e) => ventanaCarrito = null;
                ventanaCarrito.Show();
            }
            else
            {
                ventanaCarrito.Activate();
            }
        }

        // ------------------------------------------------------------------
        // Interfaz natural: voz (TC01 - TC03)
        // ------------------------------------------------------------------

        private void IniciarVoz()
        {
            try
            {
                voz = new ControlVoz();
                voz.CargarGramatica(juegos);
                voz.OrdenReconocida += (s, e) => Dispatcher.Invoke(() => EjecutarOrden(e));
                voz.NoReconocida += (s, texto) => Dispatcher.Invoke(() => InteraccionNoReconocida(texto));
                voz.Iniciar();
                ActualizarBotonVoz();
                Estado("🎤 Escuchando... di «ayuda» para ver las órdenes", null);
            }
            catch (Exception ex)
            {
                voz = null;
                btnVoz.IsEnabled = false;
                btnVoz.Content = "🎤 Voz no disponible";
                Estado("No se puede iniciar el reconocimiento de voz: " + ex.Message, false);
            }
        }

        private void btnVoz_Click(object sender, RoutedEventArgs e)
        {
            if (voz == null) return;
            if (voz.Escuchando) { voz.Detener(); Estado("Voz desactivada", null); }
            else { voz.Iniciar(); Estado("🎤 Escuchando... di «ayuda» para ver las órdenes", null); }
            ActualizarBotonVoz();
        }

        private void ActualizarBotonVoz()
        {
            bool on = voz?.Escuchando == true;
            btnVoz.Content = on ? "🎤 Voz activada" : "🔇 Voz desactivada";
            btnVoz.Background = new SolidColorBrush(on ? Color.FromRgb(0x00, 0xFF, 0xA3) : Color.FromRgb(0x55, 0x62, 0x85));
        }

        // TC03: lo oído no corresponde a ninguna orden -> se avisa y no se hace nada
        private void InteraccionNoReconocida(string texto)
        {
            Estado("❌ Interacción no reconocida", false);
        }

        // TC01 + TC02: orden reconocida -> se indica al usuario y se ejecuta la acción en el catálogo
        private void EjecutarOrden(OrdenVozEventArgs o)
        {
            string reconocido = $"🎤 Reconocido: «{o.Texto}» ({o.Confianza:P0})";
            switch (o.Orden)
            {
                case OrdenVoz.Siguiente:
                    Seleccionar(seleccion + 1);
                    Responder(reconocido, Seleccionada is { } s1 ? $"{s1.Titulo}, {PrecioHablado(s1.Precio)}" : "No hay juegos");
                    break;

                case OrdenVoz.Anterior:
                    Seleccionar(seleccion <= 0 ? tarjetas.Count - 1 : seleccion - 1);
                    Responder(reconocido, Seleccionada is { } s2 ? $"{s2.Titulo}, {PrecioHablado(s2.Precio)}" : "No hay juegos");
                    break;

                case OrdenVoz.AnadirSeleccionado:
                    if (Seleccionada is { } s3)
                    {
                        s3.AgregarAlCarrito();   // lanza AgregadoAlCarrito igual que el botón
                        Responder(reconocido + $" → «{s3.Titulo}» añadido al carrito",
                                  $"{s3.Titulo} añadido al carrito. Llevas {carrito.Cantidad} {(carrito.Cantidad == 1 ? "juego" : "juegos")}.");
                    }
                    else
                    {
                        Responder(reconocido + " → primero elige un juego (di «siguiente»)", "Primero elige un juego. Di siguiente.");
                    }
                    break;

                case OrdenVoz.AnadirJuego:
                case OrdenVoz.BuscarJuego:
                    int i = tarjetas.FindIndex(t => t.JuegoId == o.JuegoId);
                    if (i < 0) { InteraccionNoReconocida(o.Texto); break; }
                    Seleccionar(i);
                    if (o.Orden == OrdenVoz.AnadirJuego)
                    {
                        tarjetas[i].AgregarAlCarrito();
                        Responder(reconocido + $" → «{tarjetas[i].Titulo}» añadido al carrito",
                                  $"{tarjetas[i].Titulo} añadido al carrito.");
                    }
                    else
                    {
                        Responder(reconocido + $" → «{tarjetas[i].Titulo}»",
                                  $"{tarjetas[i].Titulo}, para {tarjetas[i].Plataforma}, {PrecioHablado(tarjetas[i].Precio)}");
                    }
                    break;

                case OrdenVoz.VerCarrito:
                    AbrirCarrito();
                    Responder(reconocido + " → carrito abierto",
                              carrito.Cantidad == 0 ? "El carrito está vacío" : $"Tienes {carrito.Cantidad} juegos. Total, {PrecioHablado(carrito.Total)}");
                    break;

                case OrdenVoz.CerrarCarrito:
                    ventanaCarrito?.Close();
                    Responder(reconocido + " → carrito cerrado", "Carrito cerrado");
                    break;

                case OrdenVoz.VaciarCarrito:
                    carrito.Vaciar();
                    Responder(reconocido + " → carrito vaciado", "Carrito vaciado");
                    break;

                case OrdenVoz.Actualizar:
                    CargarJuegos();
                    Responder(reconocido + " → catálogo actualizado", $"Catálogo actualizado. Hay {juegos.Count} juegos.");
                    break;

                case OrdenVoz.Ayuda:
                    Responder(reconocido, "Puedes decir: siguiente, anterior, añadir al carrito, buscar y el nombre de un juego, ver carrito o vaciar carrito.");
                    break;
            }
        }

        private TarjetaJuego? Seleccionada => seleccion >= 0 && seleccion < tarjetas.Count ? tarjetas[seleccion] : null;

        private void Seleccionar(int indice)
        {
            if (tarjetas.Count == 0) return;
            seleccion = ((indice % tarjetas.Count) + tarjetas.Count) % tarjetas.Count;
            for (int k = 0; k < tarjetas.Count; k++) tarjetas[k].Seleccionada = k == seleccion;
            tarjetas[seleccion].BringIntoView();
        }

        private void Responder(string textoPantalla, string textoHablado)
        {
            Estado(textoPantalla, true);
            voz?.Decir(textoHablado);
        }

        private static string PrecioHablado(decimal precio)
        {
            int euros = (int)precio;
            int cent = (int)Math.Round((precio - euros) * 100);
            return cent == 0 ? $"{euros} euros" : $"{euros} euros con {cent}";
        }

        private void Estado(string texto, bool? ok)
        {
            txtEstadoVoz.Text = texto;
            txtEstadoVoz.Foreground = new SolidColorBrush(ok switch
            {
                true => Color.FromRgb(0x00, 0xFF, 0xA3),
                false => Color.FromRgb(0xFF, 0x6B, 0x6B),
                _ => Color.FromRgb(0xC2, 0xCC, 0xE6)
            });
        }

        // ------------------------------------------------------------------
        // Sesión
        // ------------------------------------------------------------------

        // Cerrar sesión y volver al login (regresión P2/P3)
        private void btnCerrarSesion_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();   // vuelve al login
            this.Close();               // cierra el catálogo
        }

        private void Window_Closed(object? sender, EventArgs e)
        {
            ventanaCarrito?.Close();
            voz?.Dispose();
            voz = null;
        }
    }
}
