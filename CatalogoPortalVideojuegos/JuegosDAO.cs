using MySql.Data.MySqlClient;

namespace CatalogoPortalVideojuegos
{
    /// <summary>Un videojuego de la tabla Juegos.</summary>
    public record Juego(int Id, string Titulo, string Plataforma, decimal Precio, string? Caratula);

    /// <summary>Consultas a la tabla Juegos (la conexión la abre y cierra DatabaseHelper).</summary>
    public static class JuegosDAO
    {
        public static List<Juego> ObtenerTodos()
        {
            var juegos = new List<Juego>();
            MySqlConnection? conexion = null;
            try
            {
                conexion = DatabaseHelper.AbrirConexion();
                const string sql = "SELECT id, titulo, plataforma, precio, caratula FROM Juegos ORDER BY id";
                using var comando = new MySqlCommand(sql, conexion);
                using var lector = comando.ExecuteReader();
                while (lector.Read())
                {
                    juegos.Add(new Juego(
                        lector.GetInt32("id"),
                        lector.GetString("titulo"),
                        lector.GetString("plataforma"),
                        lector.GetDecimal("precio"),
                        lector.IsDBNull(lector.GetOrdinal("caratula")) ? null : lector.GetString("caratula")));
                }
            }
            finally
            {
                DatabaseHelper.CerrarConexion(conexion);
            }
            return juegos;
        }
    }
}
