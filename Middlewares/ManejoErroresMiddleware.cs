using System.Net;
using System.Text.Json;
using GimnasioApi.Excepciones;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Middlewares;

/// <summary>Manejo centralizado de errores: convierte las excepciones en respuestas JSON con el código HTTP correcto.</summary>
public class ManejoErroresMiddleware
{
    private readonly RequestDelegate _siguiente;
    private readonly ILogger<ManejoErroresMiddleware> _logger;

    public ManejoErroresMiddleware(RequestDelegate siguiente, ILogger<ManejoErroresMiddleware> logger)
    {
        _siguiente = siguiente;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _siguiente(context);
        }
        catch (Exception ex)
        {
            var (codigo, mensaje) = ex switch
            {
                KeyNotFoundException => (HttpStatusCode.NotFound, ex.Message),
                ArgumentException => (HttpStatusCode.BadRequest, ex.Message),
                UnauthorizedAccessException => (HttpStatusCode.Unauthorized, ex.Message),
                AccesoProhibidoException => (HttpStatusCode.Forbidden, ex.Message),
                InvalidOperationException => (HttpStatusCode.Conflict, ex.Message),
                DbUpdateException bd when EsErrorDeIntegridad(bd) => (HttpStatusCode.Conflict, MensajeBd(bd)),
                _ => (HttpStatusCode.InternalServerError, "Ocurrió un error inesperado.")
            };

            if (codigo == HttpStatusCode.InternalServerError)
                _logger.LogError(ex, "Error no controlado");

            context.Response.StatusCode = (int)codigo;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                status = (int)codigo,
                error = mensaje
            }));
        }
    }

    // Códigos extendidos de SQLite: 2067 = UNIQUE, 1555 = clave primaria duplicada, 787 = llave foránea.
    private static bool EsErrorDeIntegridad(DbUpdateException ex) =>
        ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 or 1555 or 787 };

    private static string MensajeBd(DbUpdateException ex) =>
        ex.InnerException is SqliteException { SqliteExtendedErrorCode: 787 }
            ? "La operación viola una relación con otros datos (llave foránea)."
            : "Ya existe un registro con ese valor único (por ejemplo, documento o correo duplicado).";
}
