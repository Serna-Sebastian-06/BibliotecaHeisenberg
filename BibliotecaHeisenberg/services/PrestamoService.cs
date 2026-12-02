using System;
using System.Collections.Generic;
using System.Linq;
using BibliotecaHeisenberg.Exceptions;
using BibliotecaHeisenberg.Models;
using BibliotecaHeisenberg.Repositories;

namespace BibliotecaHeisenberg.Services
{
    public class PrestamoService
    {
        private readonly IPrestamoRepository _prestamoRepositorio;
        private readonly ILibroRepository _libroRepositorio;
        private readonly IUsuarioRepository _usuarioRepositorio;

        public PrestamoService(
            IPrestamoRepository prestamoRepositorio,
            ILibroRepository libroRepositorio,
            IUsuarioRepository usuarioRepositorio)
        {
            _prestamoRepositorio = prestamoRepositorio;
            _libroRepositorio = libroRepositorio;
            _usuarioRepositorio = usuarioRepositorio;
        }

        public long RegistrarPrestamo(long libroId, long usuarioId, int diasPlazo = 15)
        {
            if (diasPlazo <= 0)
            {
                throw new ArgumentException("Los días de plazo deben ser mayores a cero.");
            }

            Libro? libro = _libroRepositorio.ObtenerPorId(libroId);
            if (libro is null)
            {
                throw new ArgumentException($"No existe ningún libro con el ID {libroId}.");
            }

            if (!libro.Disponible)
            {
                throw new LibroNoDisponibleException(
                    $"El libro '{libro.Titulo}' no está disponible para préstamo."
                );
            }

            Usuario? usuario = _usuarioRepositorio.ObtenerPorId(usuarioId);
            if (usuario is null)
            {
                throw new ArgumentException($"No existe ningún usuario con el ID {usuarioId}.");
            }

            if (!usuario.Activo)
            {
                throw new UsuarioInactivoException(
                    $"El usuario '{usuario.Nombre}' está inactivo y no puede solicitar préstamos."
                );
            }

            DateTime ahora = DateTime.Now;
            var prestamo = new Prestamo(
                id: 0,
                libro: libro,
                usuario: usuario,
                fechaPrestamo: ahora,
                fechaLimite: ahora.AddDays(diasPlazo)
            );

            return _prestamoRepositorio.RegistrarPrestamoConTransaccion(prestamo);
        }

        public bool RegistrarDevolucion(long prestamoId)
        {
            return _prestamoRepositorio.RegistrarDevolucionConTransaccion(prestamoId);
        }

        public IReadOnlyList<Prestamo> ObtenerTodos()
        {
            return _prestamoRepositorio.ObtenerTodos();
        }

        public Prestamo? BuscarPorId(long id)
        {
            return _prestamoRepositorio.ObtenerPorId(id);
        }

        public IReadOnlyList<Prestamo> BuscarPorEstado(EstadoPrestamo estado)
        {
            return _prestamoRepositorio.ObtenerPorEstado(estado);
        }

        public IReadOnlyList<Prestamo> OrdenarPorFechaLimite()
        {
            return _prestamoRepositorio.ObtenerTodos()
                .OrderBy(p => p.FechaLimite)
                .ToList();
        }

        public bool EliminarPrestamo(long id)
        {
            return _prestamoRepositorio.Eliminar(id);
        }

        // KPIs resueltos con ExecuteScalar() desde el repositorio
        public long ObtenerTotalPrestamos() => _prestamoRepositorio.ContarTotal();
        public long ObtenerTotalPrestamosActivos() => _prestamoRepositorio.ContarActivos();
    }
}