using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using BibliotecaHeisenberg.Data;
using BibliotecaHeisenberg.Models;

namespace BibliotecaHeisenberg.Repositories
{
    public sealed class UsuarioRepository : IUsuarioRepository
    {
        private readonly Database _database;

        public UsuarioRepository(Database database)
        {
            _database = database;
        }

        public long Crear(Usuario usuario)
        {
            ValidarUsuario(usuario);

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO usuarios (documento, nombre, contacto, activo)
                VALUES ($documento, $nombre, $contacto, $activo)
                RETURNING id;
                """;

            AgregarParametros(command, usuario);

            long id = Convert.ToInt64(command.ExecuteScalar());
            usuario.Id = (int)id;
            return id;
        }

        public IReadOnlyList<Usuario> ObtenerTodos()
        {
            var usuarios = new List<Usuario>();

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, documento, nombre, contacto, activo
                FROM usuarios
                ORDER BY id;
                """;

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                usuarios.Add(MapearUsuario(reader));
            }

            return usuarios;
        }

        public Usuario? ObtenerPorId(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, documento, nombre, contacto, activo
                FROM usuarios
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", id);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return MapearUsuario(reader);
            }

            return null;
        }

        public Usuario? ObtenerPorDocumento(string documento)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, documento, nombre, contacto, activo
                FROM usuarios
                WHERE documento = $documento;
                """;

            command.Parameters.AddWithValue("$documento", documento.Trim());

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return MapearUsuario(reader);
            }

            return null;
        }

        public IReadOnlyList<Usuario> BuscarPorNombre(string texto)
        {
            var usuarios = new List<Usuario>();

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT id, documento, nombre, contacto, activo
                FROM usuarios
                WHERE nombre LIKE $patron
                ORDER BY nombre;
                """;

            command.Parameters.AddWithValue("$patron", $"%{texto.Trim()}%");

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                usuarios.Add(MapearUsuario(reader));
            }

            return usuarios;
        }

        public bool Actualizar(Usuario usuario)
        {
            ValidarUsuario(usuario);

            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                UPDATE usuarios
                SET
                    documento = $documento,
                    nombre = $nombre,
                    contacto = $contacto,
                    activo = $activo
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", usuario.Id);
            AgregarParametros(command, usuario);

            return command.ExecuteNonQuery() > 0;
        }

        public bool Eliminar(long id)
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                DELETE FROM usuarios
                WHERE id = $id;
                """;

            command.Parameters.AddWithValue("$id", id);

            return command.ExecuteNonQuery() > 0;
        }

        public long ContarTotal()
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = "SELECT COUNT(*) FROM usuarios;";

            return Convert.ToInt64(command.ExecuteScalar());
        }

        public long ContarActivos()
        {
            using var connection = _database.GetConnection();
            using var command = connection.CreateCommand();

            command.CommandText = "SELECT COUNT(*) FROM usuarios WHERE activo = 1;";

            return Convert.ToInt64(command.ExecuteScalar());
        }

        private static void ValidarUsuario(Usuario usuario)
        {
            if (string.IsNullOrWhiteSpace(usuario.Documento))
            {
                throw new ArgumentException("El documento del usuario es obligatorio.");
            }
            if (string.IsNullOrWhiteSpace(usuario.Nombre))
            {
                throw new ArgumentException("El nombre del usuario es obligatorio.");
            }
            if (string.IsNullOrWhiteSpace(usuario.Contacto))
            {
                throw new ArgumentException("El contacto del usuario es obligatorio.");
            }
        }

        private static void AgregarParametros(SqliteCommand command, Usuario usuario)
        {
            command.Parameters.AddWithValue("$documento", usuario.Documento.Trim());
            command.Parameters.AddWithValue("$nombre", usuario.Nombre.Trim());
            command.Parameters.AddWithValue("$contacto", usuario.Contacto.Trim());
            command.Parameters.AddWithValue("$activo", usuario.Activo ? 1 : 0);
        }

        private static Usuario MapearUsuario(SqliteDataReader reader)
        {
            var usuario = new Usuario(
                id: reader.GetInt32(0),
                documento: reader.GetString(1),
                nombre: reader.GetString(2),
                contacto: reader.GetString(3)
            );
            usuario.Activo = reader.GetInt32(4) == 1;
            return usuario;
        }
    }
}