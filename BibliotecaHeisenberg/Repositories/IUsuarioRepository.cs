using System.Collections.Generic;
using BibliotecaHeisenberg.Models;

namespace BibliotecaHeisenberg.Repositories
{
    public interface IUsuarioRepository
    {
        long Crear(Usuario usuario);
        IReadOnlyList<Usuario> ObtenerTodos();
        Usuario? ObtenerPorId(long id);
        Usuario? ObtenerPorDocumento(string documento);
        IReadOnlyList<Usuario> BuscarPorNombre(string texto);
        bool Actualizar(Usuario usuario);
        bool Eliminar(long id);
        long ContarTotal();
        long ContarActivos();
    }
}