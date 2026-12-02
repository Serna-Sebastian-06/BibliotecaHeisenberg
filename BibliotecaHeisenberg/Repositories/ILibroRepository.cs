using System.Collections.Generic;
using BibliotecaHeisenberg.Models;

namespace BibliotecaHeisenberg.Repositories
{
    public interface ILibroRepository
    {
        long Crear(Libro libro);
        IReadOnlyList<Libro> ObtenerTodos();
        Libro? ObtenerPorId(long id);
        Libro? ObtenerPorIsbn(string isbn);
        IReadOnlyList<Libro> BuscarPorTitulo(string texto);
        bool Actualizar(Libro libro);
        bool Eliminar(long id);
        long ContarTotal();
        long ContarDisponibles();
    }
}