using System;

namespace BibliotecaHeisenberg.Exceptions
{
    public class LibroNoDisponibleException : Exception
    {
        public LibroNoDisponibleException()
            : base("El libro solicitado no se encuentra disponible para préstamo.")
        {
        }

        public LibroNoDisponibleException(string mensaje)
            : base(mensaje)
        {
        }

        public LibroNoDisponibleException(string mensaje, Exception innerException)
            : base(mensaje, innerException)
        {
        }
    }
}