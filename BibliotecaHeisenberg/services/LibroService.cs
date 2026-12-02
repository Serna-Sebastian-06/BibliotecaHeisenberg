using System;
using System.Collections.Generic;
using System.Linq;
using BibliotecaHeisenberg.Models;
using BibliotecaHeisenberg.Repositories;

namespace BibliotecaHeisenberg.Services
{
    public class LibroService
    {
        private readonly ILibroRepository _repositorio;

        public LibroService(ILibroRepository repositorio)
        {
            _repositorio = repositorio;
        }

        public long RegistrarLibro(Libro libro)
        {
            return _repositorio.Crear(libro);
        }

        public IReadOnlyList<Libro> ObtenerTodos()
        {
            return _repositorio.ObtenerTodos();
        }

        public Libro? BuscarPorId(long id)
        {
            return _repositorio.ObtenerPorId(id);
        }

        public Libro? BuscarPorIsbn(string isbn)
        {
            return _repositorio.ObtenerPorIsbn(isbn);
        }

        public IReadOnlyList<Libro> BuscarPorTitulo(string texto)
        {
            return _repositorio.BuscarPorTitulo(texto);
        }

        public IReadOnlyList<Libro> BuscarPorAutor(string texto)
        {
            return _repositorio.ObtenerTodos()
                .Where(l => l.Autor.Contains(texto.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        public IReadOnlyList<Libro> OrdenarPorTitulo()
        {
            return _repositorio.ObtenerTodos()
                .OrderBy(l => l.Titulo)
                .ToList();
        }

        public IReadOnlyList<Libro> OrdenarPorAnio()
        {
            return _repositorio.ObtenerTodos()
                .OrderByDescending(l => l.Anio)
                .ToList();
        }

        public bool ActualizarLibro(Libro libro)
        {
            return _repositorio.Actualizar(libro);
        }

        public bool EliminarLibro(long id)
        {
            return _repositorio.Eliminar(id);
        }

        // KPIs resueltos con ExecuteScalar() desde el repositorio
        public long ObtenerTotalLibros() => _repositorio.ContarTotal();
        public long ObtenerTotalDisponibles() => _repositorio.ContarDisponibles();
        public long ObtenerTotalPrestados() => ObtenerTotalLibros() - ObtenerTotalDisponibles();
    }
}