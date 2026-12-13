using System.Globalization;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Text;

namespace CatalogoPortalVideojuegos
{
    /// <summary>Tipo de orden reconocida por la interfaz de voz.</summary>
    public enum OrdenVoz { Siguiente, Anterior, AnadirSeleccionado, AnadirJuego, BuscarJuego, VerCarrito, CerrarCarrito, VaciarCarrito, Actualizar, Ayuda }

    /// <summary>Datos de una orden reconocida.</summary>
    public class OrdenVozEventArgs : EventArgs
    {
        public OrdenVoz Orden { get; init; }
        public string Texto { get; init; } = "";
        public float Confianza { get; init; }
        public int? JuegoId { get; init; }
    }

    /// <summary>
    /// Interfaz natural por voz (UD2): reconoce órdenes en español con System.Speech
    /// y responde hablando con la voz es-ES instalada en Windows.
    /// </summary>
    public sealed class ControlVoz : IDisposable
    {
        private const float CONFIANZA_MINIMA = 0.60f;
        private static readonly CultureInfo Es = new("es-ES");

        private readonly SpeechRecognitionEngine motor;
        private readonly SpeechSynthesizer voz = new();
        private volatile bool hablando;
        private bool escuchando;

        /// <summary>Orden válida reconocida.</summary>
        public event EventHandler<OrdenVozEventArgs>? OrdenReconocida;
        /// <summary>Se ha oído algo que no corresponde a ninguna orden.</summary>
        public event EventHandler<string>? NoReconocida;

        public ControlVoz()
        {
            motor = new SpeechRecognitionEngine(Es);
            motor.SetInputToDefaultAudioDevice();
            motor.SpeechRecognized += Motor_SpeechRecognized;
            motor.SpeechRecognitionRejected += Motor_SpeechRecognitionRejected;

            var helena = voz.GetInstalledVoices(Es).FirstOrDefault();
            if (helena?.VoiceInfo?.Name is string nombreVoz) voz.SelectVoice(nombreVoz);
            voz.SetOutputToDefaultAudioDevice();
            voz.SpeakCompleted += (s, e) => hablando = false;
        }

        /// <summary>Carga la gramática con las órdenes fijas y los títulos de los juegos del catálogo.</summary>
        public void CargarGramatica(IEnumerable<Juego> juegos)
        {
            // SpeechRecognitionEngine permite cambiar las gramáticas mientras escucha
            motor.UnloadAllGrammars();

            var fijas = new (string frase, OrdenVoz orden)[]
            {
                ("siguiente", OrdenVoz.Siguiente), ("siguiente juego", OrdenVoz.Siguiente),
                ("anterior", OrdenVoz.Anterior), ("juego anterior", OrdenVoz.Anterior),
                ("añadir al carrito", OrdenVoz.AnadirSeleccionado), ("añadir este juego", OrdenVoz.AnadirSeleccionado),
                ("comprar", OrdenVoz.AnadirSeleccionado),
                ("ver carrito", OrdenVoz.VerCarrito), ("abrir carrito", OrdenVoz.VerCarrito),
                ("cerrar carrito", OrdenVoz.CerrarCarrito),
                ("vaciar carrito", OrdenVoz.VaciarCarrito),
                ("actualizar catálogo", OrdenVoz.Actualizar),
                ("ayuda", OrdenVoz.Ayuda),
            };
            foreach (var (frase, orden) in fijas)
                motor.LoadGrammar(new Grammar(new GrammarBuilder(frase) { Culture = Es }) { Name = orden.ToString() });

            // "añadir <juego>" y "buscar <juego>": los títulos vienen de la base de datos
            var titulos = new Choices();
            int n = 0;
            foreach (var j in juegos)
                foreach (var alias in AliasDe(j.Titulo))
                {
                    titulos.Add(new SemanticResultValue(alias, j.Id));
                    n++;
                }
            if (n > 0)
            {
                foreach (var (verbo, orden) in new[] { ("añadir", OrdenVoz.AnadirJuego), ("buscar", OrdenVoz.BuscarJuego) })
                {
                    var gb = new GrammarBuilder(verbo) { Culture = Es };
                    gb.Append(new SemanticResultKey("juego", titulos));
                    motor.LoadGrammar(new Grammar(gb) { Name = orden.ToString() });
                }
            }
        }

        // "Hollow Knight: Silksong" -> "hollow knight silksong" y "silksong"
        private static IEnumerable<string> AliasDe(string titulo)
        {
            string limpio = Limpiar(titulo);
            yield return limpio;
            int dosPuntos = titulo.IndexOf(':');
            if (dosPuntos > 0)
            {
                string corto = Limpiar(titulo[(dosPuntos + 1)..]);
                if (corto.Length > 0 && corto != limpio) yield return corto;
            }
        }

        private static string Limpiar(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s.ToLower(Es))
                sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
            return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        public void Iniciar()
        {
            if (escuchando) return;
            motor.RecognizeAsync(RecognizeMode.Multiple);
            escuchando = true;
        }

        public void Detener()
        {
            if (!escuchando) return;
            motor.RecognizeAsyncCancel();
            escuchando = false;
        }

        public bool Escuchando => escuchando;

        /// <summary>Respuesta hablada. Mientras habla se ignora lo que entra por el micrófono.</summary>
        public void Decir(string texto)
        {
            hablando = true;
            voz.SpeakAsyncCancelAll();
            voz.SpeakAsync(texto);
        }

        private void Motor_SpeechRecognized(object? sender, SpeechRecognizedEventArgs e)
        {
            if (hablando) return;
            if (e.Result.Confidence < CONFIANZA_MINIMA)
            {
                NoReconocida?.Invoke(this, e.Result.Text);
                return;
            }
            if (e.Result.Grammar?.Name is not string nombre || !Enum.TryParse(nombre, out OrdenVoz orden)) return;
            var semantica = e.Result.Semantics;
            int? juegoId = semantica != null && semantica.ContainsKey("juego") && semantica["juego"]?.Value is int id ? id : null;
            OrdenReconocida?.Invoke(this, new OrdenVozEventArgs
            {
                Orden = orden, Texto = e.Result.Text, Confianza = e.Result.Confidence, JuegoId = juegoId
            });
        }

        private void Motor_SpeechRecognitionRejected(object? sender, SpeechRecognitionRejectedEventArgs e)
        {
            if (hablando) return;
            // Se ignoran los ruidos muy cortos (golpes, clics...) para no avisar sin que nadie haya hablado
            if (e.Result?.Audio != null && e.Result.Audio.Duration < TimeSpan.FromMilliseconds(700)) return;
            NoReconocida?.Invoke(this, e.Result?.Text ?? "");
        }

        public void Dispose()
        {
            try { Detener(); } catch { }
            motor.Dispose();
            voz.Dispose();
        }
    }
}
