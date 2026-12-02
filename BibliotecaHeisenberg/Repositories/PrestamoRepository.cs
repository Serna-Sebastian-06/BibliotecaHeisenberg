using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using BibliotecaHeisenberg.Data;
using BibliotecaHeisenberg.Models;
using BibliotecaHeisenberg.Exceptions;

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

        public long RegistrarPrestamoConTransaccion(Prestamo prestamo)
        {
            ValidarPrestamo(prestamo);

            using var connection = _database.GetConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                // 1. Marcar el libro como no disponible verificando que esté disponible
                using var cmdLibro = connection.CreateCommand();
                cmdLibro.Transaction = transaction;
                cmdLibro.CommandText = """
                    UPDATE libros
                    SET disponible = 0
                    WHERE id = $libroId AND disponible = 1;
                    """;
                cmdLibro.Parameters.AddWithValue("$libroId", prestamo.LibroPrestado.Id);

                int filasLibro = cmdLibro.ExecuteNonQuery();
                if (filasLibro == 0)
                {
                    throw new LibroNoDisponibleException(
                        $"El libro '{prestamo.LibroPrestado.Titulo}' no existe o ya se encuentra prestado."
                    );
                }

                // 2. Insertar el registro del préstamo
                using var cmdPrestamo = connection.CreateCommand();
                cmdPrestamo.Transaction = transaction;
                cmdPrestamo.CommandText = """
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

                AgregarParametros(cmdPrestamo, prestamo);

                long idGenerado = Convert.ToInt64(cmdPrestamo.ExecuteScalar());

                transaction.Commit();

                prestamo.Id = (int)idGenerado;
                prestamo.LibroPrestado.Disponible = false;
                return idGenerado;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public bool RegistrarDevolucionConTransaccion(long prestamoId)
        {
            using var connection = _database.GetConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                // 1. Consultar el libro_id asociado al préstamo activo
                using var cmdConsulta = connection.CreateCommand();
                cmdConsulta.Transaction = transaction;
                cmdConsulta.CommandText = """
                    SELECT libro_id
                    FROM prestamos
                    WHERE id = $prestamoId AND estado != 'Devuelto';
                    """;
                cmdConsulta.Parameters.AddWithValue("$prestamoId", prestamoId);

                object? resultadoLibroId = cmdConsulta.ExecuteScalar();
                if (resultadoLibroId == null || resultadoLibroId == DBNull.Value)
                {
                    throw new InvalidOperationException(
                        $"El préstamo #{prestamoId} no existe o ya fue devuelto."
                    );
                }

                long libroId = Convert.ToInt64(resultadoLibroId);

                // 2. Actualizar el préstamo a estado Devuelto con la fecha actual
                using var cmdPrestamo = connection.CreateCommand();
                cmdPrestamo.Transaction = transaction;
                cmdPrestamo.CommandText = """
                    UPDATE prestamos
                    SET
                        estado = 'Devuelto',
                        fecha_devolucion = $fechaDevolucion
                    WHERE id = $prestamoId;
                    """;
                cmdPrestamo.Parameters.AddWithValue("$fechaDevolucion", DateTime.Now.ToString("O"));
                cmdPrestamo.Parameters.AddWithValue("$prestamoId", prestamoId);
                cmdPrestamo.ExecuteNonQuery();

                // 3. Liberar el libro marcándolo como disponible
                using var cmdLibro = connection.CreateCommand();
                cmdLibro.Transaction = transaction;
                cmdLibro.CommandText = """
                    UPDATE libros
                    SET disponible = 1
                    WHERE id = $libroId;
                    """;
                cmdLibro.Parameters.AddWithValue("$libroId", libroId);
                cmdLibro.ExecuteNonQuery();

                transaction.Commit();
                return true;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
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