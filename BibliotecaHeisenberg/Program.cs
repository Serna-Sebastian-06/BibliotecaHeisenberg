using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using BibliotecaHeisenberg.Data;
using BibliotecaHeisenberg.Exceptions;
using BibliotecaHeisenberg.Models;
using BibliotecaHeisenberg.Repositories;
using BibliotecaHeisenberg.Services;

Database database;

try
{
    database = new Database();
    database.Initialize();
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error crítico al inicializar SQLite: {ex.Message}");
    return;
}

ILibroRepository libroRepository = new LibroRepository(database);
IUsuarioRepository usuarioRepository = new UsuarioRepository(database);
IPrestamoRepository prestamoRepository = new PrestamoRepository(database);

var libroService = new LibroService(libroRepository);
var usuarioService = new UsuarioService(usuarioRepository);
var prestamoService = new PrestamoService(prestamoRepository, libroRepository, usuarioRepository);

Console.WriteLine("=== SISTEMA DE BIBLIOTECA HEISENBERG (SQLite) ===");
Console.WriteLine($"Base de datos: {database.DatabasePath}");

while (true)
{
    MostrarMenuPrincipal();

    try
    {
        string? opcion = Console.ReadLine();

        switch (opcion)
        {
            case "1":
                MenuLibros();
                break;
            case "2":
                MenuUsuarios();
                break;
            case "3":
                MenuPrestamos();
                break;
            case "4":
                MostrarEstadisticas();
                break;
            case "0":
            case null:
                Console.WriteLine("Cerrando Sistema de Biblioteca. ¡Hasta luego!");
                return;
            default:
                Console.WriteLine("Opción no válida.");
                break;
        }
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("Operación cancelada.");
    }
    catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
    {
        Console.WriteLine("Error de integridad en SQLite: ya existe un registro con ese ISBN o documento, o hay registros asociados.");
    }
    catch (SqliteException ex) when (ex.SqliteErrorCode is 5 or 6)
    {
        Console.WriteLine("La base de datos está ocupada. Intente nuevamente.");
    }
    catch (SqliteException ex)
    {
        Console.WriteLine($"Error de SQLite ({ex.SqliteErrorCode}): {ex.Message}");
    }
    catch (LibroNoDisponibleException ex)
    {
        Console.WriteLine($"Aviso de disponibilidad: {ex.Message}");
    }
    catch (UsuarioInactivoException ex)
    {
        Console.WriteLine($"Aviso de usuario: {ex.Message}");
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"Validación: {ex.Message}");
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($"Operación inválida: {ex.Message}");
    }

    PausarYLimpiar();
}

void MostrarMenuPrincipal()
{
    Console.WriteLine();
    Console.WriteLine("==========================================");
    Console.WriteLine("          MENÚ PRINCIPAL BIBLIOTECA       ");
    Console.WriteLine("==========================================");
    Console.WriteLine("1. Gestión de Libros");
    Console.WriteLine("2. Gestión de Usuarios");
    Console.WriteLine("3. Gestión de Préstamos y Devoluciones");
    Console.WriteLine("4. Estadísticas y KPIs (SQLite)");
    Console.WriteLine("0. Salir");
    Console.WriteLine("==========================================");
    Console.Write("Seleccione una opción: ");
}

void MenuLibros()
{
    Console.WriteLine("\n--- GESTIÓN DE LIBROS ---");
    Console.WriteLine("1. Registrar libro");
    Console.WriteLine("2. Listar todos los libros");
    Console.WriteLine("3. Buscar libro por ISBN");
    Console.WriteLine("4. Buscar libros por título");
    Console.WriteLine("5. Buscar libros por autor");
    Console.WriteLine("6. Listar libros ordenados por título");
    Console.WriteLine("7. Actualizar libro");
    Console.WriteLine("8. Eliminar libro");
    Console.Write("Opción: ");

    string? op = Console.ReadLine();
    switch (op)
    {
        case "1":
            var nuevoLibro = new Libro(
                id: 0,
                isbn: LeerTexto("ISBN"),
                titulo: LeerTexto("Título"),
                autor: LeerTexto("Autor"),
                anio: (int)LeerEntero("Año de publicación", 1, DateTime.Now.Year + 1),
                categoria: LeerTexto("Categoría")
            );
            long idCreado = libroService.RegistrarLibro(nuevoLibro);
            Console.WriteLine($"Libro registrado con ID: {idCreado}");
            break;

        case "2":
            MostrarListaLibros(libroService.ObtenerTodos());
            break;

        case "3":
            string isbn = LeerTexto("ISBN a buscar");
            Libro? porIsbn = libroService.BuscarPorIsbn(isbn);
            Console.WriteLine(porIsbn is null ? "Libro no encontrado." : porIsbn.DetalleCompleto());
            break;

        case "4":
            MostrarListaLibros(libroService.BuscarPorTitulo(LeerTexto("Texto en título")));
            break;

        case "5":
            MostrarListaLibros(libroService.BuscarPorAutor(LeerTexto("Texto en autor")));
            break;

        case "6":
            MostrarListaLibros(libroService.OrdenarPorTitulo());
            break;

        case "7":
            long idEditar = LeerEntero("ID del libro a actualizar", 1);
            Libro? libroEditar = libroService.BuscarPorId(idEditar);
            if (libroEditar is null)
            {
                Console.WriteLine("Libro no encontrado.");
                return;
            }
            Console.WriteLine(libroEditar.ResumenCorto());
            libroEditar.ISBN = LeerTexto("Nuevo ISBN");
            libroEditar.Titulo = LeerTexto("Nuevo título");
            libroEditar.Autor = LeerTexto("Nuevo autor");
            libroEditar.Anio = (int)LeerEntero("Nuevo año", 1, DateTime.Now.Year + 1);
            libroEditar.Categoria = LeerTexto("Nueva categoría");
            Console.WriteLine(libroService.ActualizarLibro(libroEditar)
                ? "Libro actualizado correctamente."
                : "No se pudo actualizar el libro.");
            break;

        case "8":
            long idEliminar = LeerEntero("ID del libro a eliminar", 1);
            Console.WriteLine(libroService.EliminarLibro(idEliminar)
                ? "Libro eliminado correctamente."
                : "Libro no encontrado.");
            break;

        default:
            Console.WriteLine("Opción inválida.");
            break;
    }
}

void MenuUsuarios()
{
    Console.WriteLine("\n--- GESTIÓN DE USUARIOS ---");
    Console.WriteLine("1. Registrar usuario");
    Console.WriteLine("2. Listar todos los usuarios");
    Console.WriteLine("3. Buscar usuario por documento");
    Console.WriteLine("4. Buscar usuarios por nombre");
    Console.WriteLine("5. Listar usuarios ordenados por nombre");
    Console.WriteLine("6. Actualizar usuario");
    Console.WriteLine("7. Eliminar usuario");
    Console.Write("Opción: ");

    string? op = Console.ReadLine();
    switch (op)
    {
        case "1":
            var nuevoUsuario = new Usuario(
                id: 0,
                documento: LeerTexto("Documento"),
                nombre: LeerTexto("Nombre completo"),
                contacto: LeerTexto("Contacto (correo o teléfono)")
            );
            long idUsuario = usuarioService.RegistrarUsuario(nuevoUsuario);
            Console.WriteLine($"Usuario registrado con ID: {idUsuario}");
            break;

        case "2":
            MostrarListaUsuarios(usuarioService.ObtenerTodos());
            break;

        case "3":
            Usuario? porDoc = usuarioService.BuscarPorDocumento(LeerTexto("Documento"));
            Console.WriteLine(porDoc is null ? "Usuario no encontrado." : porDoc.DetalleCompleto());
            break;

        case "4":
            MostrarListaUsuarios(usuarioService.BuscarPorNombre(LeerTexto("Texto en nombre")));
            break;

        case "5":
            MostrarListaUsuarios(usuarioService.OrdenarPorNombre());
            break;

        case "6":
            long idEditar = LeerEntero("ID del usuario a actualizar", 1);
            Usuario? usuarioEditar = usuarioService.BuscarPorId(idEditar);
            if (usuarioEditar is null)
            {
                Console.WriteLine("Usuario no encontrado.");
                return;
            }
            Console.WriteLine(usuarioEditar.ResumenCorto());
            usuarioEditar.Documento = LeerTexto("Nuevo documento");
            usuarioEditar.Nombre = LeerTexto("Nuevo nombre");
            usuarioEditar.Contacto = LeerTexto("Nuevo contacto");
            Console.Write("¿Usuario activo? (s/n): ");
            usuarioEditar.Activo = string.Equals(Console.ReadLine()?.Trim(), "s", StringComparison.OrdinalIgnoreCase);
            Console.WriteLine(usuarioService.ActualizarUsuario(usuarioEditar)
                ? "Usuario actualizado correctamente."
                : "No se pudo actualizar el usuario.");
            break;

        case "7":
            long idEliminar = LeerEntero("ID del usuario a eliminar", 1);
            Console.WriteLine(usuarioService.EliminarUsuario(idEliminar)
                ? "Usuario eliminado correctamente."
                : "Usuario no encontrado.");
            break;

        default:
            Console.WriteLine("Opción inválida.");
            break;
    }
}

void MenuPrestamos()
{
    Console.WriteLine("\n--- GESTIÓN DE PRÉSTAMOS (TRANSACCIONES ACID) ---");
    Console.WriteLine("1. Registrar préstamo");
    Console.WriteLine("2. Registrar devolución");
    Console.WriteLine("3. Listar todos los préstamos");
    Console.WriteLine("4. Buscar préstamos por estado (Activo/Devuelto/Vencido)");
    Console.WriteLine("5. Listar préstamos ordenados por fecha límite");
    Console.Write("Opción: ");

    string? op = Console.ReadLine();
    switch (op)
    {
        case "1":
            long libroId = LeerEntero("ID del libro", 1);
            long usuarioId = LeerEntero("ID del usuario", 1);
            int dias = (int)LeerEntero("Días de plazo", 1, 90);
            long idPrestamo = prestamoService.RegistrarPrestamo(libroId, usuarioId, dias);
            Console.WriteLine($"Préstamo #{idPrestamo} registrado y libro marcado como no disponible.");
            break;

        case "2":
            long prestamoId = LeerEntero("ID del préstamo a devolver", 1);
            if (prestamoService.RegistrarDevolucion(prestamoId))
            {
                Console.WriteLine($"Devolución del préstamo #{prestamoId} confirmada y libro liberado.");
            }
            break;

        case "3":
            MostrarListaPrestamos(prestamoService.ObtenerTodos());
            break;

        case "4":
            string estadoTexto = LeerTexto("Estado (Activo, Devuelto, Vencido)");
            if (Enum.TryParse<EstadoPrestamo>(estadoTexto, true, out EstadoPrestamo estado))
            {
                MostrarListaPrestamos(prestamoService.BuscarPorEstado(estado));
            }
            else
            {
                Console.WriteLine("Estado inválido. Valores permitidos: Activo, Devuelto, Vencido.");
            }
            break;

        case "5":
            MostrarListaPrestamos(prestamoService.OrdenarPorFechaLimite());
            break;

        default:
            Console.WriteLine("Opción inválida.");
            break;
    }
}

void MostrarEstadisticas()
{
    Console.WriteLine("\n==========================================");
    Console.WriteLine("     ESTADÍSTICAS PERSISTIDAS (SQLite)    ");
    Console.WriteLine("==========================================");
    Console.WriteLine($"Total de libros registrados:   {libroService.ObtenerTotalLibros()}");
    Console.WriteLine($"Libros disponibles:            {libroService.ObtenerTotalDisponibles()}");
    Console.WriteLine($"Libros prestados:              {libroService.ObtenerTotalPrestados()}");
    Console.WriteLine($"Total de usuarios registrados: {usuarioService.ObtenerTotalUsuarios()}");
    Console.WriteLine($"Usuarios activos:              {usuarioService.ObtenerTotalActivos()}");
    Console.WriteLine($"Total de préstamos históricos: {prestamoService.ObtenerTotalPrestamos()}");
    Console.WriteLine($"Préstamos activos:             {prestamoService.ObtenerTotalPrestamosActivos()}");
    Console.WriteLine("==========================================");
}

void MostrarListaLibros(IReadOnlyList<Libro> libros)
{
    if (libros.Count == 0)
    {
        Console.WriteLine("No hay libros para mostrar.");
        return;
    }
    foreach (var libro in libros)
    {
        Console.WriteLine(libro.ResumenCorto());
    }
}

void MostrarListaUsuarios(IReadOnlyList<Usuario> usuarios)
{
    if (usuarios.Count == 0)
    {
        Console.WriteLine("No hay usuarios para mostrar.");
        return;
    }
    foreach (var usuario in usuarios)
    {
        Console.WriteLine(usuario.ResumenCorto());
    }
}

void MostrarListaPrestamos(IReadOnlyList<Prestamo> prestamos)
{
    if (prestamos.Count == 0)
    {
        Console.WriteLine("No hay préstamos para mostrar.");
        return;
    }
    foreach (var prestamo in prestamos)
    {
        Console.WriteLine(prestamo.ResumenCorto());
    }
}

string LeerTexto(string mensaje)
{
    while (true)
    {
        Console.Write($"{mensaje}: ");
        string? valor = Console.ReadLine();
        if (valor is null)
        {
            throw new OperationCanceledException();
        }
        if (!string.IsNullOrWhiteSpace(valor))
        {
            return valor.Trim();
        }
        Console.WriteLine("El valor no puede estar vacío.");
    }
}

long LeerEntero(string mensaje, long minimo, long maximo = long.MaxValue)
{
    while (true)
    {
        Console.Write($"{mensaje}: ");
        string? entrada = Console.ReadLine();
        if (entrada is null)
        {
            throw new OperationCanceledException();
        }
        if (long.TryParse(entrada, out long valor) && valor >= minimo && valor <= maximo)
        {
            return valor;
        }
        Console.WriteLine($"Ingrese un número entero entre {minimo} y {maximo}.");
    }
}

void PausarYLimpiar()
{
    if (Console.IsInputRedirected || Console.IsOutputRedirected)
    {
        return;
    }

    Console.Write("\nPresione cualquier tecla para continuar...");
    Console.ReadKey(intercept: true);
    Console.Clear();
}