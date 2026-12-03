namespace GimnasioApi.Repositorios;

/// <summary>Resultado del resumen de asistencias de un socio.</summary>
public class ResumenAsistenciaFila
{
    public int TotalAsistencias { get; set; }
    public DateTime? UltimaAsistencia { get; set; }
    public int AsistenciasMesActual { get; set; }
}
