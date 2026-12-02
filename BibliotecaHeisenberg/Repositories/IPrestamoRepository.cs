using System.Collections.Generic;
using BibliotecaHeisenberg.Models;

namespace BibliotecaHeisenberg.Repositories
{
    public interface IPrestamoRepository
    {
        long Crear(Prestamo prestamo);
        IReadOnlyList<Prestamo> ObtenerTodos();
        Prestamo? ObtenerPorId(long id);
        IReadOnlyList<Prestamo> ObtenerPorEstado(EstadoPrestamo estado);
        bool Actualizar(Prestamo prestamo);
        bool Eliminar(long id);
        long ContarTotal();
        long ContarActivos();
    }
}