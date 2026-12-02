using System;

namespace BibliotecaHeisenberg.Exceptions
{
    public class UsuarioInactivoException : Exception
    {
        public UsuarioInactivoException()
            : base("El usuario se encuentra inactivo y no puede realizar préstamos.")
        {
        }

        public UsuarioInactivoException(string mensaje)
            : base(mensaje)
        {
        }

        public UsuarioInactivoException(string mensaje, Exception innerException)
            : base(mensaje, innerException)
        {
        }
    }
}