using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace BibliotecaHeisenberg.Data
{
    public sealed class Database
    {
        private readonly string _connectionString;

        public string DatabasePath { get; }

        public Database()
        {
            string directorio = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BibliotecaHeisenberg"
            );

            Directory.CreateDirectory(directorio);

            DatabasePath = Path.Combine(directorio, "biblioteca.db");

            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = DatabasePath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                ForeignKeys = true,
                Pooling = true,
                DefaultTimeout = 30
            };

            _connectionString = builder.ToString();
        }

        public SqliteConnection GetConnection()
        {
            var connection = new SqliteConnection(_connectionString);

            try
            {
                connection.Open();
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        public void Initialize()
        {
            using var connection = GetConnection();
        }
    }
}