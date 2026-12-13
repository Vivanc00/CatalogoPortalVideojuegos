using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Catalogo.Componentes
{
    /// <summary>
    /// Componente reutilizable que muestra un videojuego del catálogo:
    /// carátula, título, plataforma, precio y botón «Añadir al carrito».
    /// Lanza el evento AgregadoAlCarrito (y VerDetalle al pulsar la carátula).
    /// </summary>
    [DefaultEvent(nameof(AgregadoAlCarrito))]
    [DefaultProperty(nameof(Titulo))]
    [Description("Tarjeta de un videojuego del catálogo con botón para añadirlo al carrito.")]
    [ToolboxItem(true)]
    public partial class TarjetaJuego : UserControl
    {
        private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");
        private readonly DispatcherTimer timerAviso = new() { Interval = TimeSpan.FromSeconds(1.2) };

        public TarjetaJuego()
        {
            InitializeComponent();
            timerAviso.Tick += (s, e) => { timerAviso.Stop(); btnAgregar.Content = TextoBoton; };
            ActualizarVista();
        }

        // ------------------------------------------------------------------
        // Propiedades públicas (DependencyProperty) con valores por defecto
        // ------------------------------------------------------------------

        public static readonly DependencyProperty JuegoIdProperty =
            DependencyProperty.Register(nameof(JuegoId), typeof(int), typeof(TarjetaJuego), new PropertyMetadata(0));

        [Category("Juego"), Description("Identificador del juego en la tabla Juegos de la base de datos.")]
        public int JuegoId
        {
            get => (int)GetValue(JuegoIdProperty);
            set => SetValue(JuegoIdProperty, value);
        }

        public static readonly DependencyProperty TituloProperty =
            DependencyProperty.Register(nameof(Titulo), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata("Título del juego", AlCambiarDato));

        [Category("Juego"), Description("Título del juego que se muestra en la tarjeta.")]
        public string Titulo
        {
            get => (string)GetValue(TituloProperty);
            set => SetValue(TituloProperty, value);
        }

        public static readonly DependencyProperty PlataformaProperty =
            DependencyProperty.Register(nameof(Plataforma), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata("PC", AlCambiarDato));

        [Category("Juego"), Description("Plataforma del juego (PC, PS5, Nintendo Switch...).")]
        public string Plataforma
        {
            get => (string)GetValue(PlataformaProperty);
            set => SetValue(PlataformaProperty, value);
        }

        public static readonly DependencyProperty PrecioProperty =
            DependencyProperty.Register(nameof(Precio), typeof(decimal), typeof(TarjetaJuego),
                new PropertyMetadata(0m, AlCambiarDato), v => (decimal)v >= 0);

        [Category("Juego"), Description("Precio del juego en euros. No puede ser negativo.")]
        public decimal Precio
        {
            get => (decimal)GetValue(PrecioProperty);
            set => SetValue(PrecioProperty, value);
        }

        public static readonly DependencyProperty CaratulaProperty =
            DependencyProperty.Register(nameof(Caratula), typeof(ImageSource), typeof(TarjetaJuego),
                new PropertyMetadata(null, AlCambiarDato));

        [Category("Juego"), Description("Imagen de la carátula. Si se deja vacía se dibuja una carátula por defecto con las iniciales.")]
        public ImageSource? Caratula
        {
            get => (ImageSource?)GetValue(CaratulaProperty);
            set => SetValue(CaratulaProperty, value);
        }

        public static readonly DependencyProperty TextoBotonProperty =
            DependencyProperty.Register(nameof(TextoBoton), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata("Añadir al carrito", AlCambiarDato));

        [Category("Apariencia"), Description("Texto del botón para añadir el juego al carrito.")]
        public string TextoBoton
        {
            get => (string)GetValue(TextoBotonProperty);
            set => SetValue(TextoBotonProperty, value);
        }

        public static readonly DependencyProperty SeleccionadaProperty =
            DependencyProperty.Register(nameof(Seleccionada), typeof(bool), typeof(TarjetaJuego),
                new PropertyMetadata(false, AlCambiarDato));

        [Category("Apariencia"), Description("Resalta la tarjeta (por ejemplo, el juego elegido con la interfaz de voz).")]
        public bool Seleccionada
        {
            get => (bool)GetValue(SeleccionadaProperty);
            set => SetValue(SeleccionadaProperty, value);
        }

        // ------------------------------------------------------------------
        // Eventos propios
        // ------------------------------------------------------------------

        [Category("Juego"), Description("Se lanza al pulsar «Añadir al carrito», con los datos del juego.")]
        public event EventHandler<CarritoEventArgs>? AgregadoAlCarrito;

        [Category("Juego"), Description("Se lanza al pulsar la carátula para ver el detalle del juego.")]
        public event EventHandler<CarritoEventArgs>? VerDetalle;

        // ------------------------------------------------------------------
        // Métodos públicos
        // ------------------------------------------------------------------

        /// <summary>Añade el juego al carrito: lanza AgregadoAlCarrito (lo usa el botón y la interfaz de voz).</summary>
        public void AgregarAlCarrito()
        {
            AgregadoAlCarrito?.Invoke(this, CrearArgs());
            btnAgregar.Content = "✓ Añadido";
            timerAviso.Stop();
            timerAviso.Start();
        }

        private CarritoEventArgs CrearArgs() => new(JuegoId, Titulo, Plataforma, Precio);

        private void btnAgregar_Click(object sender, RoutedEventArgs e) => AgregarAlCarrito();

        private void zonaCaratula_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) =>
            VerDetalle?.Invoke(this, CrearArgs());

        // ------------------------------------------------------------------
        // Refresco de la vista cuando cambia cualquier propiedad
        // ------------------------------------------------------------------

        private static void AlCambiarDato(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
            ((TarjetaJuego)d).ActualizarVista();

        private void ActualizarVista()
        {
            if (txtTitulo == null) return;   // aún no se ha llamado a InitializeComponent

            txtTitulo.Text = Titulo;
            ToolTip = Titulo;
            txtPlataforma.Text = Plataforma;
            txtPrecio.Text = Precio.ToString("N2", Es) + " €";
            if (!timerAviso.IsEnabled) btnAgregar.Content = TextoBoton;

            imgCaratula.Source = Caratula;
            imgCaratula.Visibility = Caratula == null ? Visibility.Collapsed : Visibility.Visible;
            txtIniciales.Text = Iniciales(Titulo);
            caratulaPorDefecto.Background = GradientePara(Titulo);

            borde.BorderBrush = new SolidColorBrush(Seleccionada ? Color.FromRgb(0x00, 0xD2, 0xFF) : Color.FromRgb(0x2A, 0x35, 0x5A));
            borde.BorderThickness = new Thickness(Seleccionada ? 3 : 1.5);
            sombra.Color = Seleccionada ? Color.FromRgb(0x00, 0xD2, 0xFF) : Colors.Black;
            sombra.Opacity = Seleccionada ? 0.8 : 0.4;
        }

        private static string Iniciales(string titulo)
        {
            var palabras = titulo.Split(new[] { ' ', ':', '-' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Concat(palabras.Take(2).Select(p => char.ToUpper(p[0])));
        }

        // Carátula por defecto: un degradado cuyo color depende del título (siempre el mismo para un juego)
        private static Brush GradientePara(string titulo)
        {
            int h = 0;
            foreach (char c in titulo) h = (h * 31 + c) & 0x7FFFFFFF;
            Color[] paleta = { Color.FromRgb(0x3A, 0x2A, 0x7A), Color.FromRgb(0x0F, 0x4C, 0x75), Color.FromRgb(0x7A, 0x1F, 0x3D),
                               Color.FromRgb(0x1F, 0x6F, 0x50), Color.FromRgb(0x8A, 0x4B, 0x08), Color.FromRgb(0x2C, 0x3E, 0x8C) };
            return new LinearGradientBrush(paleta[h % paleta.Length], paleta[(h / 7 + 1) % paleta.Length], 45);
        }
    }
}
