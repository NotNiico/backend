namespace Application.Organizations;

public record OrganizationMoneyHistory(int LedgerEntries, int PaidInvoices);

public static class OrganizationRemoval
{
    public const string DeletedMessage = "Organización eliminada.";
    public const string ArchivedMessage = "La organización se quitó del panel. Sus registros de dinero se conservan.";

    public static IReadOnlyList<string> Blockers(OrganizationMoneyHistory history)
    {
        var blockers = new List<string>();

        if (history.LedgerEntries > 0)
            blockers.Add(history.LedgerEntries == 1
                ? "1 movimiento de dinero del coworking (cobros, comisiones o liquidaciones)"
                : $"{history.LedgerEntries} movimientos de dinero del coworking (cobros, comisiones o liquidaciones)");

        if (history.PaidInvoices > 0)
            blockers.Add(history.PaidInvoices == 1
                ? "1 factura de suscripción pagada"
                : $"{history.PaidInvoices} facturas de suscripción pagadas");

        return blockers;
    }

    public static bool CanDelete(OrganizationMoneyHistory history) => Blockers(history).Count == 0;
}
