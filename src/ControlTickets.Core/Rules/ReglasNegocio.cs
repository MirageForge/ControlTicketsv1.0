namespace ControlTickets.Core.Rules;

/// <summary>Parámetros de negocio centralizados para calibrarlos sin tocar la lógica.</summary>
public static class ReglasNegocio
{
    /// <summary>Si el ticket se cierra fuera de SLA, solo se reconoce esta fracción de horas protegidas.</summary>
    public const double FactorFueraDeSla = 0.5;

    /// <summary>Multiplicador cuando la falla detuvo trabajo directo de un cliente o auditoría.</summary>
    public const double FactorImpactoCliente = 1.5;

    public const int CalificacionMinima = 1;
    public const int CalificacionMaxima = 5;
}