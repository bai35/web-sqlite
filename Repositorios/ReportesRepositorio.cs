using GimnasioApi.Data;
using GimnasioApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GimnasioApi.Repositorios;

/// <summary>Consultas agregadas (reportes) con LINQ.</summary>
public class ReportesRepositorio : IReportesRepositorio
{
    private readonly GimnasioDbContext _db;

    public ReportesRepositorio(GimnasioDbContext db)
    {
        _db = db;
    }

    public async Task<ResumenAsistenciaFila> ObtenerResumenAsistenciasAsync(int socioId)
    {
        var asistencias = _db.Set<Asistencia>().AsNoTracking().Where(a => a.SocioId == socioId);

        var hoy = DateTime.Today;
        var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);

        var total = await asistencias.CountAsync();
        var delMes = await asistencias.CountAsync(a => a.FechaHora >= inicioMes);
        var ultima = await asistencias
            .OrderByDescending(a => a.FechaHora)
            .Select(a => (DateTime?)a.FechaHora)
            .FirstOrDefaultAsync();

        return new ResumenAsistenciaFila
        {
            TotalAsistencias = total,
            AsistenciasMesActual = delMes,
            UltimaAsistencia = ultima
        };
    }
}
