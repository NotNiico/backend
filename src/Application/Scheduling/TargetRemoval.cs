namespace Application.Scheduling;

public record TargetHistory(int Reservations, int Upcoming);

public enum TargetRemovalKind
{
    Blocked,
    Delete,
    Archive
}

public static class TargetRemoval
{
    public const string ActiveStatuses = "'Pending', 'Confirmed', 'PendingPayment'";

    public static TargetRemovalKind Decide(TargetHistory history)
    {
        if (history.Upcoming > 0) return TargetRemovalKind.Blocked;
        return history.Reservations == 0 ? TargetRemovalKind.Delete : TargetRemovalKind.Archive;
    }

    public static string BlockedMessage(TargetHistory history) =>
        history.Upcoming == 1
            ? "No se puede eliminar porque tiene 1 reserva próxima. Primero hay que cancelarla o esperar a que termine."
            : $"No se puede eliminar porque tiene {history.Upcoming} reservas próximas. Primero hay que cancelarlas o esperar a que terminen.";
}
