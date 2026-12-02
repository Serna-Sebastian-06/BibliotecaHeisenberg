# 📚 Sistema de Gestión de Biblioteca Heisenberg (Console App C# + SQLite)

Aplicación de consola desarrollada en **C# (.NET 10)** con persistencia relacional local en **SQLite**, arquitectura por capas y patrón repositorio, siguiendo los lineamientos de la guía **GFPI-F-135 V04** del **SENA – Centro de Tecnología de la Manufactura Avanzada (CTMA)**.

- **Evidencia:** `220501097-04-AA1 – EV10 – Persistencia de datos con SQLite y patrón repositorio en C# aplicada al Sistema de Biblioteca`
- **Programa:** Tecnología en Análisis y Desarrollo de Software (ADSO) — Ficha **3412768**
- **Aprendiz:** Sebastián Serna Gaviria
- **Versión actual:** `v1.1.0`

---

## 📌 Tabla de Contenidos

1. [Descripción General](#-descripción-general)
2. [Características Principales](#-características-principales)
3. [Arquitectura y Estructura del Proyecto](#-arquitectura-y-estructura-del-proyecto)
4. [Diseño y Esquema de la Base de Datos (SQLite)](#-diseño-y-esquema-de-la-base-de-datos-sqlite)
5. [Transacciones ACID y Manejo de Excepciones](#-transacciones-acid-y-manejo-de-excepciones)
6. [Flujo de Trabajo con Git Flow](#-flujo-de-trabajo-con-git-flow)
7. [Instalación y Ejecución](#-instalación-y-ejecución)

---

## 📖 Descripción General

**Sistema de Biblioteca Heisenberg** es una solución de consola para la administración integral de libros, usuarios y préstamos. En esta versión (`v1.1.0`), el sistema sustituye el almacenamiento volátil en memoria (`List<T>`) por una base de datos relacional embebida en disco (**SQLite**) mediante el proveedor oficial **Microsoft.Data.Sqlite (ADO.NET)**, garantizando que toda la información se conserve entre ejecuciones con integridad referencial.

---

## ✨ Características Principales

- **Módulo de Libros:** Registro, consulta general, búsqueda por ISBN, título y autor, ordenamiento alfabético, actualización y eliminación.
- **Módulo de Usuarios:** Registro, listado, búsqueda por documento y nombre, ordenamiento, actualización (incluyendo estado activo/inactivo) y eliminación.
- **Módulo de Préstamos y Devoluciones:** Registro de préstamos con cálculo de fecha límite, devoluciones atómicas, filtrado por estado (`Activo`, `Devuelto`, `Vencido`) y ordenamiento por fecha límite.
- **Estadísticas y KPIs en Tiempo Real:** Cálculo persistente mediante consultas escalares (`COUNT(*)`) de libros totales, disponibles, prestados, usuarios activos y préstamos históricos/activos.
- **Persistencia Automática:** Almacenamiento local en `%LocalAppData%\BibliotecaHeisenberg\biblioteca.db` independiente de recompilaciones (`bin/` y `obj/`).

---

## 🏗️ Arquitectura y Estructura del Proyecto

El proyecto separa responsabilidades en cuatro capas principales, evitando instrucciones SQL en la interfaz de usuario (`Program.cs`) y en la lógica de negocio (`Services/`):

```text
BibliotecaHeisenberg/
├── BibliotecaHeisenberg/
│   ├── Data/
│   │   └── Database.cs                  # Cadena de conexión, apertura y creación del esquema SQLite
│   ├── Exceptions/
│   │   ├── LibroNoDisponibleException.cs # Excepción personalizada cuando un libro está prestado
│   │   └── UsuarioInactivoException.cs   # Excepción personalizada cuando un usuario está inactivo
│   ├── Models/
│   │   ├── EstadoPrestamo.cs            # Enum: Activo, Devuelto, Vencido
│   │   ├── Libro.cs                     # Entidad Libro
│   │   ├── Prestamo.cs                  # Entidad Préstamo (relación Libro - Usuario)
│   │   └── Usuario.cs                   # Entidad Usuario
│   ├── Repositories/
│   │   ├── ILibroRepository.cs          # Contrato CRUD y consultas de Libros
│   │   ├── LibroRepository.cs           # Implementación ADO.NET parametrizada para Libros
│   │   ├── IUsuarioRepository.cs        # Contrato CRUD y consultas de Usuarios
│   │   ├── UsuarioRepository.cs         # Implementación ADO.NET parametrizada para Usuarios
│   │   ├── IPrestamoRepository.cs       # Contrato CRUD y transacciones de Préstamos
│   │   └── PrestamoRepository.cs        # Implementación ADO.NET con INNER JOIN y transacciones
│   ├── services/
│   │   ├── LibroService.cs              # Reglas de negocio, ordenamientos y KPIs de Libros
│   │   ├── UsuarioService.cs            # Reglas de negocio, ordenamientos y KPIs de Usuarios
│   │   └── PrestamoService.cs           # Validaciones de negocio y coordinación de préstamos
│   ├── evidencias/                      # Capturas de pruebas en consola e inspección SQLite
│   ├── .gitignore                       # Exclusión de bin/, obj/ y archivos *.db
│   ├── BibliotecaHeisenberg.csproj      # Configuración .NET 10 + Microsoft.Data.Sqlite
│   └── Program.cs                       # Menú interactivo de consola y captura global de errores
├── BibliotecaHeisenberg.sln
└── README.MD
```

### Responsabilidad de cada capa

| Capa                | Responsabilidad                                                                                                                                                               |
| :------------------ | :---------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **`Data/`**         | Construye la cadena de conexión con `SqliteConnectionStringBuilder` (`Mode = ReadWriteCreate`, `ForeignKeys = true`), abre conexiones bajo demanda y ejecuta `Initialize()`.  |
| **`Models/`**       | Representa las entidades del dominio (`Libro`, `Usuario`, `Prestamo`, `EstadoPrestamo`).                                                                                      |
| **`Repositories/`** | Ejecuta consultas SQL parametrizadas (`Parameters.AddWithValue`), mapea registros con `SqliteDataReader`, recupera IDs con `RETURNING id` y libera recursos mediante `using`. |
| **`Services/`**     | Recibe las interfaces de repositorio por inyección en el constructor, aplica validaciones de negocio, ordena resultados con LINQ y expone KPIs.                               |
| **`Exceptions/`**   | Define excepciones de dominio específicas para reglas de préstamo.                                                                                                            |

---

## 🗄️ Diseño y Esquema de la Base de Datos (SQLite)

- **Motor:** SQLite embebido (`Microsoft.Data.Sqlite` 10.0.\*)
- **Ubicación del archivo:** `%LocalAppData%\BibliotecaHeisenberg\biblioteca.db`
- **Configuración:** Tablas declaradas en modo **`STRICT`** para tipado rígido, claves foráneas habilitadas (`ForeignKeys = true`), valores booleanos almacenados como `INTEGER` (`0` o `1`), fechas en formato **ISO 8601** (`TEXT`) y enumeraciones almacenadas como `TEXT`.

### Diagrama Relacional

```text
+-----------------------+          +---------------------------+          +-------------------------+
|        libros         |          |         prestamos         |          |        usuarios         |
+-----------------------+          +---------------------------+          +-------------------------+
| PK id (INTEGER)       |<---+     | PK id (INTEGER)           |     +--->| PK id (INTEGER)         |
| UNIQUE isbn (TEXT)    |    +-----| FK libro_id (INTEGER)     |     |    | UNIQUE documento (TEXT) |
| titulo (TEXT)         |          | FK usuario_id (INTEGER)   |-----+    | nombre (TEXT)           |
| autor (TEXT)          |          | fecha_prestamo (TEXT)     |          | contacto (TEXT)         |
| anio (INTEGER)        |          | fecha_limite (TEXT)       |          | activo (INTEGER 0/1)    |
| categoria (TEXT)      |          | fecha_devolucion (TEXT)   |          +-------------------------+
| disponible (INT 0/1)  |          | estado (TEXT)             |
+-----------------------+          +---------------------------+
```

### Script SQL de Creación (`Database.Initialize()`)

```sql
CREATE TABLE IF NOT EXISTS libros (
    id INTEGER PRIMARY KEY,
    isbn TEXT NOT NULL UNIQUE CHECK(length(trim(isbn)) > 0),
    titulo TEXT NOT NULL CHECK(length(trim(titulo)) > 0),
    autor TEXT NOT NULL CHECK(length(trim(autor)) > 0),
    anio INTEGER NOT NULL CHECK(anio > 0),
    categoria TEXT NOT NULL CHECK(length(trim(categoria)) > 0),
    disponible INTEGER NOT NULL DEFAULT 1 CHECK(disponible IN (0, 1))
) STRICT;

CREATE TABLE IF NOT EXISTS usuarios (
    id INTEGER PRIMARY KEY,
    documento TEXT NOT NULL UNIQUE CHECK(length(trim(documento)) > 0),
    nombre TEXT NOT NULL CHECK(length(trim(nombre)) > 0),
    contacto TEXT NOT NULL CHECK(length(trim(contacto)) > 0),
    activo INTEGER NOT NULL DEFAULT 1 CHECK(activo IN (0, 1))
) STRICT;

CREATE TABLE IF NOT EXISTS prestamos (
    id INTEGER PRIMARY KEY,
    libro_id INTEGER NOT NULL,
    usuario_id INTEGER NOT NULL,
    fecha_prestamo TEXT NOT NULL,
    fecha_limite TEXT NOT NULL,
    fecha_devolucion TEXT NULL,
    estado TEXT NOT NULL CHECK(estado IN ('Activo', 'Devuelto', 'Vencido')),
    FOREIGN KEY (libro_id) REFERENCES libros(id),
    FOREIGN KEY (usuario_id) REFERENCES usuarios(id)
) STRICT;
```

---

## 🔒 Transacciones ACID y Manejo de Excepciones

### Operaciones Atómicas (`PrestamoRepository`)

1. **Registro de préstamo (`RegistrarPrestamoConTransaccion`):** Inicia una transacción (`BeginTransaction()`), actualiza `libros.disponible = 0` verificando disponibilidad e inserta el registro en `prestamos`. Si alguna operación falla, ejecuta `Rollback()`; si ambas tienen éxito, ejecuta `Commit()`.
2. **Registro de devolución (`RegistrarDevolucionConTransaccion`):** Actualiza el préstamo a `estado = 'Devuelto'` con la fecha actual (`fecha_devolucion`) y restablece `libros.disponible = 1` dentro de la misma transacción.

### Control de Errores

- **`SqliteException` con filtros de código:** Captura `SqliteErrorCode == 19` (`SQLITE_CONSTRAINT`) para informar al usuario sobre ISBN o documentos duplicados, o restricciones de integridad referencial, y `SqliteErrorCode is 5 or 6` cuando la base está bloqueada.
- **Excepciones de dominio:** `LibroNoDisponibleException` y `UsuarioInactivoException` impiden préstamos inválidos antes de afectar la base de datos.

---

## 🌿 Flujo de Trabajo con Git Flow

El desarrollo se gestionó de forma incremental siguiendo la metodología **Git Flow**:

````text
## 🌿 Flujo de Trabajo con Git Flow

El desarrollo se gestionó de forma incremental sobre ramas `feature/*` partiendo de e integrándose en `develop` (manteniendo `main` protegida sin intervención directa según las directrices de entrega):

```text
main (protegida)

develop (v1.1.0) ◄──┬── feature/sqlite-setup
                    ├── feature/database-schema
                    ├── feature/libro-repository
                    ├── feature/usuario-repository
                    ├── feature/prestamo-repository
                    ├── feature/prestamo-transactions
                    └── feature/services-refactor
````

### Ramas desarrolladas

- `feature/sqlite-setup`: Instalación de `Microsoft.Data.Sqlite`, exclusiones en `.gitignore` (`*.db`) y creación de `Data/Database.cs`.
- `feature/database-schema`: Definición de tablas `libros`, `usuarios` y `prestamos` con restricciones `STRICT`, `CHECK` y `FOREIGN KEY`.
- `feature/libro-repository`: Interfaz `ILibroRepository` e implementación `LibroRepository` con consultas parametrizadas y `ExecuteScalar()`.
- `feature/usuario-repository`: Interfaz `IUsuarioRepository` e implementación `UsuarioRepository`.
- `feature/prestamo-repository`: Interfaz `IPrestamoRepository` e implementación `PrestamoRepository` con mapeo relacional (`INNER JOIN`).
- `feature/prestamo-transactions`: Transacciones en préstamos/devoluciones y excepciones personalizadas (`LibroNoDisponibleException`, `UsuarioInactivoException`).
- `feature/services-refactor`: Refactorización de `LibroService`, `UsuarioService` y `PrestamoService` con inyección de repositorios e integración en `Program.cs`.
- `release/1.1.0`: Consolidación final integrada en `main` (etiquetada como **`v1.1.0`**) y sincronizada con `develop`.

---

## 🚀 Instalación y Ejecución

### Requisitos previos

- **.NET SDK 10.0** o superior.
- _(Opcional)_ **DB Browser for SQLite** o CLI `sqlite3` para inspeccionar `biblioteca.db`.

### Pasos para ejecutar

```bash
# 1. Clonar el repositorio
git clone <URL_DEL_REPOSITORIO>
cd BibliotecaHeisenberg

# 2. Restaurar paquetes y compilar
dotnet restore
dotnet build

# 3. Ejecutar la aplicación de consola
dotnet run --project BibliotecaHeisenberg
```
