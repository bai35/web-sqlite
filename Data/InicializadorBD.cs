using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Data;

public static class InicializadorBD
{
    public static async Task EjecutarAsync(IServiceProvider servicios, IConfiguration config)
    {
        using var scope = servicios.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GimnasioDbContext>();

        if (!db.Database.GetMigrations().Any())
            throw new InvalidOperationException(
                "No hay migraciones en el proyecto. Ejecuta primero: dotnet ef migrations add InitialCreate");

        // Crea el archivo gimnasio.db (si no existe) y aplica las migraciones pendientes.
        await db.Database.MigrateAsync();

        await DatosIniciales.SembrarAsync(db, config);
    }
}
