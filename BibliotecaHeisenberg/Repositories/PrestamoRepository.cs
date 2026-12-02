using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using BibliotecaHeisenberg.Data;
using BibliotecaHeisenberg.Models;

namespace BibliotecaHeisenberg.Repositories
{
    public sealed class PrestamoRepository : IPrestamoRepository
    {
        private readonly Database _database;

        public PrestamoRepository(Database database)
        {
            _database = database;
        }

        public long Crear(Prestamo prestamo)
        {
            ValidarPrestamo(prestamo);

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO prestamos (
                    libro_id,
                    usuario_id,
                    fecha_prestamo,
                    fecha_limite,
                    fecha_devolucion,
                    estado
                )
                VALUES (
                    $libroId,
                    $usuarioId,
                    $fechaPrestamo,
                    $fechaLimite,
                    $fechaDevolucion,
                    $estado
                )
                RETURNING id;
                """;

            AgregarParametros(command, prestamo);

            long id = Convert.ToInt64(command.ExecuteScalar());
            prestamo.Id = (int)id;
            return id;
        }

        public IReadOnlyList<Prestamo> ObtenerTodos()
        {
            var prestamos = new List<Prestamo>();

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT
                    p.id,
                    p.fecha_prestamo,
                    p.fecha_limite,
                    p.fecha_devolucion,
                    p.estado,
                    l.id,
                    l.isbn,
                    l.titulo,
                    l.autor,
                    l.anio,
                    l.categoria,
                    l.disponible,
                    u.id,
                    u.documento,
                    u.nombre,
                    u.contacto,
                    u.activo
                FROM prestamos p
                INNER JOIN libros l ON p.libro_id = l.id
                INNER JOIN usuarios u ON p.usuario_id = u.id
                ORDER BY p.id;
                """;

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                prestamos.Add(MapearPrestamo(reader));
            }

            return prestamos;
        }

        public Prestamo? ObtenerPorId(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT
                    p.id,
                    p.fecha_prestamo,
                    p.fecha_limite,
                    p.fecha_devolucion,
                    p.estado,
                    l.id,
                    l.isbn,
                    l.titulo,
                    l.autor,
                    l.anio,
                    l.categoria,
                    l.disponible,
                    u.id,
                    u.documento,
                    u.nombre,
                    u.contacto,
                    u.activo
                FROM prestamos p
                INNER JOIN libros l ON p.libro_id = l.id
                INNER JOIN usuarios u ON p.usuario_id = u.id
                WHERE p.id = $id;
                """;

            command.Parameters.AddWithValue("$id", id);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return MapearPrestamo(reader);
            }

            return null;
        }

        public IReadOnlyList<Prestamo> ObtenerPorEstado(EstadoPrestamo estado)
        {
            var prestamos = new List<Prestamo>();

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT
                    p.id,
                    p.fecha_prestamo,
                    p.fecha_limite,
                    p.fecha_devolucion,
                    p.estado,
                    l.id,
                    l.isbn,
                    l.titulo,
                    l.autor,
                    l.anio,
                    l.categoria,
                    l.disponible,
                    u.id,
                    u.documento,
                    u.nombre,
                    u.contacto,
                    u.activo
                FROM prestamos p
                INNER JOIN libros l ON p.libro_id = l.id
                INNER JOIN usuarios u ON p.usuario_id = u.id
                WHERE p.estado = $estado
                ORDER BY p.id;
                """;

            command.Parameters.AddWithValue("$estado", estado.ToString());

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                prestamos.Add(MapearPrestamo(reader));
            }

            return prestamos;
        }

        public bool Actualizar(Prestamo prestamo)
        {
            ValidarPrestamo(prestamo);

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                UPDATE prestamos
                SET
                    libro_id = $libroId,
                    usuario_id = $usuarioId,
                    fecha_prestamo = $fechaPrestamo,
                    fecha_limite = $fechaLimite,
                    fecha_devolucion = $fechaDevolucion,
                    estado = $estado
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", prestamo.Id);
            AgregarParametros(command, prestamo);

            return command.ExecuteNonQuery() > 0;
        }

        public bool Eliminar(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                DELETE FROM prestamos
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", id);

            return command.ExecuteNonQuery() > 0;
        }

        public long ContarTotal()
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = "SELECT COUNT(*) FROM prestamos;";

            return Convert.ToInt64(command.ExecuteScalar());
        }

        public long ContarActivos()
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = "SELECT COUNT(*) FROM prestamos WHERE estado = 'Activo';";

            return Convert.ToInt64(command.ExecuteScalar());
        }

        private static void ValidarPrestamo(Prestamo prestamo)
        {
            if (prestamo.LibroPrestado == null || prestamo.LibroPrestado.Id <= 0)
            {
                throw new ArgumentException("Debe asociar un libro válido al préstamo.");
            }
            if (prestamo.UsuarioPrestatario == null || prestamo.UsuarioPrestatario.Id <= 0)
            {
                throw new ArgumentException("Debe asociar un usuario válido al préstamo.");
            }
        }

        private static void AgregarParametros(SqliteCommand command, Prestamo prestamo)
        {
            command.Parameters.AddWithValue("$libroId", prestamo.LibroPrestado.Id);
            command.Parameters.AddWithValue("$usuarioId", prestamo.UsuarioPrestatario.Id);
            command.Parameters.AddWithValue("$fechaPrestamo", prestamo.FechaPrestamo.ToString("O"));
            command.Parameters.AddWithValue("$fechaLimite", prestamo.FechaLimite.ToString("O"));
            command.Parameters.AddWithValue(
                "$fechaDevolucion",
                prestamo.FechaDevolucion.HasValue ? prestamo.FechaDevolucion.Value.ToString("O") : DBNull.Value
            );
            command.Parameters.AddWithValue("$estado", prestamo.Estado.ToString());
        }

        private static Prestamo MapearPrestamo(SqliteDataReader reader)
        {
            var libro = new Libro(
                id: reader.GetInt32(5),
                isbn: reader.GetString(6),
                titulo: reader.GetString(7),
                autor: reader.GetString(8),
                anio: reader.GetInt32(9),
                categoria: reader.GetString(10)
            );
            libro.Disponible = reader.GetInt32(11) == 1;

            var usuario = new Usuario(
                id: reader.GetInt32(12),
                documento: reader.GetString(13),
                nombre: reader.GetString(14),
                contacto: reader.GetString(15)
            );
            usuario.Activo = reader.GetInt32(16) == 1;

            DateTime fechaPrestamo = DateTime.Parse(reader.GetString(1));
            DateTime fechaLimite = DateTime.Parse(reader.GetString(2));
            DateTime? fechaDevolucion = reader.IsDBNull(3) ? null : DateTime.Parse(reader.GetString(3));
            EstadoPrestamo estado = Enum.Parse<EstadoPrestamo>(reader.GetString(4));

            var prestamo = new Prestamo(
                id: reader.GetInt32(0),
                libro: libro,
                usuario: usuario,
                fechaPrestamo: fechaPrestamo,
                fechaLimite: fechaLimite
            );
            prestamo.FechaDevolucion = fechaDevolucion;
            prestamo.Estado = estado;

            return prestamo;
        }
    }
}