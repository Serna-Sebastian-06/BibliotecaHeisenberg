using System;
using System.Collections.Generic;
using System.Linq;
using BibliotecaHeisenberg.Models;
using BibliotecaHeisenberg.Repositories;

namespace BibliotecaHeisenberg.Services
{
    public class UsuarioService
    {
        private readonly IUsuarioRepository _repositorio;

        public UsuarioService(IUsuarioRepository repositorio)
        {
            _repositorio = repositorio;
        }

        public long RegistrarUsuario(Usuario usuario)
        {
            return _repositorio.Crear(usuario);
        }

        public IReadOnlyList<Usuario> ObtenerTodos()
        {
            return _repositorio.ObtenerTodos();
        }

        public Usuario? BuscarPorId(long id)
        {
            return _repositorio.ObtenerPorId(id);
        }

        public Usuario? BuscarPorDocumento(string documento)
        {
            return _repositorio.ObtenerPorDocumento(documento);
        }

        public IReadOnlyList<Usuario> BuscarPorNombre(string texto)
        {
            return _repositorio.BuscarPorNombre(texto);
        }

        public IReadOnlyList<Usuario> OrdenarPorNombre()
        {
            return _repositorio.ObtenerTodos()
                .OrderBy(u => u.Nombre)
                .ToList();
        }

        public bool ActualizarUsuario(Usuario usuario)
        {
            return _repositorio.Actualizar(usuario);
        }

        public bool EliminarUsuario(long id)
        {
            return _repositorio.Eliminar(id);
        }

        // KPIs resueltos con ExecuteScalar() desde el repositorio
        public long ObtenerTotalUsuarios() => _repositorio.ContarTotal();
        public long ObtenerTotalActivos() => _repositorio.ContarActivos();
    }
}