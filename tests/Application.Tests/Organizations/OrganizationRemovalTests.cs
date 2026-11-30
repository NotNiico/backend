namespace Application.Tests.Organizations;

using Application.DTOs.Organizations;
using Application.Organizations;
using Xunit;

public class OrganizationRemovalTests
{
    [Fact]
    public void An_organization_without_money_history_can_be_deleted()
    {
        var history = new OrganizationMoneyHistory(0, 0);

        Assert.True(OrganizationRemoval.CanDelete(history));
        Assert.Empty(OrganizationRemoval.Blockers(history));
    }

    [Fact]
    public void Ledger_entries_block_the_deletion()
    {
        var history = new OrganizationMoneyHistory(28, 0);

        Assert.False(OrganizationRemoval.CanDelete(history));
        Assert.Equal(
            ["28 movimientos de dinero del coworking (cobros, comisiones o liquidaciones)"],
            OrganizationRemoval.Blockers(history));
    }

    [Fact]
    public void Paid_invoices_block_the_deletion()
    {
        var history = new OrganizationMoneyHistory(0, 3);

        Assert.False(OrganizationRemoval.CanDelete(history));
        Assert.Equal(["3 facturas de suscripción pagadas"], OrganizationRemoval.Blockers(history));
    }

    [Fact]
    public void Both_reasons_are_listed_in_singular_when_there_is_one_of_each()
    {
        Assert.Equal(
            [
                "1 movimiento de dinero del coworking (cobros, comisiones o liquidaciones)",
                "1 factura de suscripción pagada"
            ],
            OrganizationRemoval.Blockers(new OrganizationMoneyHistory(1, 1)));
    }

    [Fact]
    public void The_preview_carries_the_decision_and_the_reasons()
    {
        var blocked = OrganizationRemovalDto.From(new OrganizationMoneyHistory(2, 0));
        var free = OrganizationRemovalDto.From(new OrganizationMoneyHistory(0, 0));

        Assert.False(blocked.CanDelete);
        Assert.Single(blocked.Blockers);
        Assert.True(free.CanDelete);
        Assert.Empty(free.Blockers);
    }
}
