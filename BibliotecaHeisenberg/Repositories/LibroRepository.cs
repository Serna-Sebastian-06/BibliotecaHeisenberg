using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using BibliotecaHeisenberg.Data;
using BibliotecaHeisenberg.Models;

namespace BibliotecaHeisenberg.Repositories
{
    public sealed class LibroRepository : ILibroRepository
    {
        private readonly Database _database;

        public LibroRepository(Database database)
        {
            _database = database;
        }

        public long Crear(Libro libro)
        {
            ValidarLibro(libro);

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO libros (isbn, titulo, autor, anio, categoria, disponible)
                VALUES ($isbn, $titulo, $autor, $anio, $categoria, $disponible)
                RETURNING id;
                """;

            AgregarParametros(command, libro);

            long id = Convert.ToInt64(command.ExecuteScalar());
            libro.Id = (int)id;
            return id;
        }

        public IReadOnlyList<Libro> ObtenerTodos()
        {
            var libros = new List<Libro>();

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, isbn, titulo, autor, anio, categoria, disponible
                FROM libros
                ORDER BY id;
                """;

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                libros.Add(MapearLibro(reader));
            }

            return libros;
        }

        public Libro? ObtenerPorId(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, isbn, titulo, autor, anio, categoria, disponible
                FROM libros
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", id);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return MapearLibro(reader);
            }

            return null;
        }

        public Libro? ObtenerPorIsbn(string isbn)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, isbn, titulo, autor, anio, categoria, disponible
                FROM libros
                WHERE isbn = $isbn;
                """;

            command.Parameters.AddWithValue("$isbn", isbn.Trim());

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return MapearLibro(reader);
            }

            return null;
        }

        public IReadOnlyList<Libro> BuscarPorTitulo(string texto)
        {
            var libros = new List<Libro>();

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, isbn, titulo, autor, anio, categoria, disponible
                FROM libros
                WHERE titulo LIKE $patron
                ORDER BY titulo;
                """;

            command.Parameters.AddWithValue("$patron", $"%{texto.Trim()}%");

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                libros.Add(MapearLibro(reader));
            }

            return libros;
        }

        public bool Actualizar(Libro libro)
        {
            ValidarLibro(libro);

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                UPDATE libros
                SET
                    isbn = $isbn,
                    titulo = $titulo,
                    autor = $autor,
                    anio = $anio,
                    categoria = $categoria,
                    disponible = $disponible
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", libro.Id);
            AgregarParametros(command, libro);

            return command.ExecuteNonQuery() > 0;
        }

        public bool Eliminar(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                DELETE FROM libros
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", id);

            return command.ExecuteNonQuery() > 0;
        }

        public long ContarTotal()
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = "SELECT COUNT(*) FROM libros;";

            return Convert.ToInt64(command.ExecuteScalar());
        }

        public long ContarDisponibles()
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = "SELECT COUNT(*) FROM libros WHERE disponible = 1;";

            return Convert.ToInt64(command.ExecuteScalar());
        }

        private static void ValidarLibro(Libro libro)
        {
            if (string.IsNullOrWhiteSpace(libro.ISBN))
            {
                throw new ArgumentException("El ISBN del libro es obligatorio.");
            }
            if (string.IsNullOrWhiteSpace(libro.Titulo))
            {
                throw new ArgumentException("El título del libro es obligatorio.");
            }
            if (string.IsNullOrWhiteSpace(libro.Autor))
            {
                throw new ArgumentException("El autor del libro es obligatorio.");
            }
            if (libro.Anio <= 0)
            {
                throw new ArgumentException("El año de publicación debe ser mayor a cero.");
            }
            if (string.IsNullOrWhiteSpace(libro.Categoria))
            {
                throw new ArgumentException("La categoría del libro es obligatoria.");
            }
        }

        private static void AgregarParametros(SqliteCommand command, Libro libro)
        {
            command.Parameters.AddWithValue("$isbn", libro.ISBN.Trim());
            command.Parameters.AddWithValue("$titulo", libro.Titulo.Trim());
            command.Parameters.AddWithValue("$autor", libro.Autor.Trim());
            command.Parameters.AddWithValue("$anio", libro.Anio);
            command.Parameters.AddWithValue("$categoria", libro.Categoria.Trim());
            command.Parameters.AddWithValue("$disponible", libro.Disponible ? 1 : 0);
        }

        private static Libro MapearLibro(SqliteDataReader reader)
        {
            var libro = new Libro(
                id: reader.GetInt32(0),
                isbn: reader.GetString(1),
                titulo: reader.GetString(2),
                autor: reader.GetString(3),
                anio: reader.GetInt32(4),
                categoria: reader.GetString(5)
            );
            libro.Disponible = reader.GetInt32(6) == 1;
            return libro;
        }
    }
}