# Gimnasio API — .NET 8 + Entity Framework Core + SQLite (migraciones)

API REST para administrar socios, entrenadores, membresías, asistencias y planes de entrenamiento de un
gimnasio, con autenticación **JWT** y roles **ADMIN, ENTRENADOR, SOCIO**.
Base de datos relacional **SQLite** (un archivo `gimnasio.db`, no requiere instalar servidor) creada con
**migraciones de Entity Framework Core**.

## Requisitos
- .NET SDK 8
- Herramienta de EF Core: `dotnet tool install --global dotnet-ef --version 8.0.10`
- Postman

## Instalación y ejecución
1. (Opcional) Cambia `Jwt:Clave` en `appsettings.json` por una clave propia de 32 caracteres o más.
2. Restaura y genera la migración inicial (una sola vez; crea la carpeta `Migrations/`):
   ```bash
   dotnet restore
   dotnet ef migrations add InitialCreate
   ```
3. Ejecuta la API. Al arrancar aplica las migraciones (crea `gimnasio.db` con todas las tablas) y siembra datos mínimos:
   ```bash
   dotnet run --urls "http://localhost:5080"
   ```
   (Manual: `dotnet ef database update`.)
4. Abre Swagger en `http://localhost:5080/`. Si usas otro puerto, cambia la variable `baseUrl` en Postman.

Si cambias las entidades: `dotnet ef migrations add NombreDelCambio` y vuelve a ejecutar.
Para empezar de cero borra `gimnasio.db`.

### Datos iniciales (se crean solos)
| Dato | Valor |
|---|---|
| Usuario ADMIN | `admin@gimnasio.com` / `Admin123*` (configurable en `AdminInicial`) |
| Membresías | Mensual, Trimestral, Anual |
| Ejercicios | 6 ejercicios de ejemplo |

## Roles y permisos
| Recurso | ADMIN | ENTRENADOR | SOCIO |
|---|---|---|---|
| Registrar/modificar/baja de entrenadores | ✅ | ❌ | ❌ |
| Registrar/modificar membresías | ✅ | ❌ (solo consulta) | ❌ |
| Registrar/modificar socios, asignar entrenador, renovar membresía | ✅ | ❌ | ❌ |
| Listar socios | Todos | Solo sus socios asignados | ❌ |
| Registrar asistencia | ✅ | Solo a sus socios | ❌ |
| Crear plan de entrenamiento | ✅ | Solo a sus socios | ❌ |
| Ver historial de asistencias y plan | Cualquier socio | Sus socios | Solo los propios |

Respuestas de seguridad: **401** sin token / token inválido o vencido, **403** rol insuficiente o recurso ajeno.

## Endpoints
| Método | Ruta | Acceso |
|---|---|---|
| POST | /api/auth/login | Público |
| POST | /api/auth/refresh | Público (con refresh token) |
| POST | /api/auth/logout | Autenticado |
| POST | /api/entrenadores | ADMIN |
| GET | /api/entrenadores?pagina=1&tamanio=5&buscar= | ADMIN |
| GET / PUT / DELETE | /api/entrenadores/{id} | ADMIN |
| POST | /api/membresias | ADMIN |
| GET | /api/membresias, /api/membresias/{id} | ADMIN, ENTRENADOR |
| PUT / DELETE | /api/membresias/{id} | ADMIN |
| POST | /api/socios | ADMIN |
| GET | /api/socios?pagina=1&tamanio=5&buscar=&soloVigentes= | ADMIN, ENTRENADOR |
| GET | /api/socios/{id} | ADMIN, ENTRENADOR (suyo), SOCIO (él mismo) |
| GET | /api/socios/mi-perfil | SOCIO |
| PUT | /api/socios/{id} | ADMIN |
| PUT | /api/socios/{id}/entrenador | ADMIN |
| PUT | /api/socios/{id}/membresia | ADMIN |
| DELETE | /api/socios/{id} | ADMIN |
| POST | /api/asistencias | ADMIN, ENTRENADOR (suyo) |
| GET | /api/asistencias/mi-historial | SOCIO |
| GET | /api/socios/{id}/asistencias?desde=&hasta= | ADMIN, ENTRENADOR (suyo), SOCIO (él mismo) |
| GET | /api/socios/{id}/asistencias/resumen | idem |
| POST | /api/planes | ADMIN, ENTRENADOR (suyo) |
| GET | /api/planes/mi-plan | SOCIO |
| GET | /api/socios/{id}/planes, /api/socios/{id}/plan-activo | ADMIN, ENTRENADOR (suyo), SOCIO (él mismo) |
| GET / POST | /api/ejercicios | GET: autenticado · POST: ADMIN, ENTRENADOR |

### Ejemplo de login
```json
POST /api/auth/login
{ "email": "admin@gimnasio.com", "password": "Admin123*" }
```
Respuesta: `accessToken`, `refreshToken`, `rol`, `perfilId`. Usa el token como `Authorization: Bearer <accessToken>`
(en Swagger, botón **Authorize**).

### Paginación
```json
{ "pagina": 1, "tamanioPagina": 5, "totalRegistros": 12, "totalPaginas": 3, "datos": [ ... ] }
```
Se hace en la base de datos (`COUNT` + `LIMIT/OFFSET`). `tamanio` admite de 1 a 50.

### Formato de errores (middleware central)
```json
{ "status": 409, "error": "El socio ya registró su asistencia el día de hoy." }
```
400 validación · 401 no autenticado · 403 sin permiso · 404 no existe · 409 conflicto / duplicado / regla de negocio.

## Qué demuestra cada parte (rúbrica)
- **EF Core y BD**: entidades y relaciones con Fluent API, migraciones, relación muchos a muchos (`PlanEjercicio`),
  consultas LINQ con proyecciones y agregaciones, **transacciones explícitas** (registrar socio/entrenador y crear plan)
  y manejo de errores de la base de datos (valor único duplicado y llave foránea → 409).
- **JWT y roles**: autenticación sin estado, validación de emisor/audiencia/firma/vencimiento, refresh token con rotación
  y detección de reutilización (solo se guarda su hash), roles por endpoint.
- **Control de acceso**: política personalizada `AccesoSocio` (autorización por recurso) y respuestas 401/403 en JSON.
- **Calidad**: capas Controller → Servicio → Repositorio, DTOs con validaciones, middleware de errores, Swagger documentado.

## Pruebas con Postman
Importa `Gimnasio.postman_collection.json` (variable `baseUrl`, por defecto `http://localhost:5000`; cámbiala a
`http://localhost:5080` si usas el comando de arriba) y ejecuta las carpetas **en orden** (1 a 5) con el
*Collection Runner*. Guarda las capturas para el informe técnico.
Para repetir la prueba completa borra `gimnasio.db` y vuelve a ejecutar.

## Estructura
```
Controllers/  Dtos/  Servicios/  Repositorios/  Seguridad/  Middlewares/  Excepciones/
Models/       Data/ (GimnasioDbContext, InicializadorBD, DatosIniciales)   Migrations/ (la generas tú)
```

## Diagrama de entidades
```mermaid
erDiagram
    Usuario ||--o| Entrenador : "tiene perfil"
    Usuario ||--o| Socio : "tiene perfil"
    Usuario ||--o{ RefreshToken : emite
    Entrenador |o--o{ Socio : "asignado a"
    Membresia |o--o{ Socio : "contratada por"
    Socio ||--o{ Asistencia : registra
    Entrenador |o--o{ Asistencia : "registra"
    Socio ||--o{ PlanEntrenamiento : tiene
    Entrenador ||--o{ PlanEntrenamiento : crea
    PlanEntrenamiento ||--o{ PlanEjercicio : contiene
    Ejercicio ||--o{ PlanEjercicio : "se usa en"
```
