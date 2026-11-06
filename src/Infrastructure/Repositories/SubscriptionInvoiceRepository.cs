namespace Infrastructure.Repositories;

using Application.Interfaces;
using Dapper;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class SubscriptionInvoiceRepository : ISubscriptionInvoiceRepository
{
    private readonly string _connectionString;

    public SubscriptionInvoiceRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    private SqlConnection CreateConnection() => new(_connectionString);

    private const string SelectColumns = @"
        SELECT i.Id, i.SubscriptionId, i.OrganizationId, i.Number, i.PlanId, i.Kind, i.PeriodStart, i.PeriodEnd,
               i.Amount, i.Currency, i.Status, i.Provider, i.ProviderPaymentId, i.StatusDetail, i.CardBrand,
               i.CardLast4, i.AttemptCount, i.DueAt, i.PaidAt, i.PaidOutOfBand, i.MarkedPaidByUserId, i.CreatedAt,
               p.Name AS PlanName, o.Name AS OrganizationName
        FROM SubscriptionInvoices i
        INNER JOIN Plans p ON p.Id = i.PlanId
        INNER JOIN Organizations o ON o.Id = i.OrganizationId";

    public async Task<int> CreateAsync(SubscriptionInvoice invoice)
    {
        using var conn = CreateConnection();
        invoice.Id = await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO SubscriptionInvoices
                (SubscriptionId, OrganizationId, Number, PlanId, Kind, PeriodStart, PeriodEnd, Amount, Currency,
                 Status, DueAt)
            OUTPUT INSERTED.Id
            VALUES
                (@SubscriptionId, @OrganizationId, @Number, @PlanId, @Kind, @PeriodStart, @PeriodEnd, @Amount, @Currency,
                 @Status, @DueAt)",
            new
            {
                invoice.SubscriptionId,
                invoice.OrganizationId,
                invoice.Number,
                invoice.PlanId,
                Kind = invoice.Kind.ToString(),
                invoice.PeriodStart,
                invoice.PeriodEnd,
                invoice.Amount,
                invoice.Currency,
                Status = invoice.Status.ToString(),
                invoice.DueAt
            });
        return invoice.Id;
    }

    public async Task<SubscriptionInvoice?> GetByIdAsync(int id)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<SubscriptionInvoice>($"{SelectColumns} WHERE i.Id = @Id", new { Id = id });
    }

    public async Task<SubscriptionInvoice?> GetPendingAsync(int subscriptionId)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<SubscriptionInvoice>(
            $"{SelectColumns} WHERE i.SubscriptionId = @SubscriptionId AND i.Status = 'Pending'",
            new { SubscriptionId = subscriptionId });
    }

    public async Task<bool> MarkPaidAsync(SubscriptionInvoice invoice)
    {
        using var conn = CreateConnection();
        var rows = await conn.ExecuteAsync(@"
            UPDATE SubscriptionInvoices
            SET Status = 'Paid', PaidAt = @PaidAt, ProviderPaymentId = @ProviderPaymentId, StatusDetail = @StatusDetail,
                CardBrand = @CardBrand, CardLast4 = @CardLast4, AttemptCount = @AttemptCount,
                PaidOutOfBand = @PaidOutOfBand, MarkedPaidByUserId = @MarkedPaidByUserId
            WHERE Id = @Id AND Status = 'Pending'",
            new
            {
                invoice.Id,
                invoice.PaidAt,
                invoice.ProviderPaymentId,
                invoice.StatusDetail,
                invoice.CardBrand,
                invoice.CardLast4,
                invoice.AttemptCount,
                invoice.PaidOutOfBand,
                invoice.MarkedPaidByUserId
            });
        return rows > 0;
    }

    public async Task RecordFailedAttemptAsync(SubscriptionInvoice invoice)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(@"
            UPDATE SubscriptionInvoices
            SET AttemptCount = @AttemptCount, StatusDetail = @StatusDetail, CardBrand = @CardBrand, CardLast4 = @CardLast4
            WHERE Id = @Id AND Status = 'Pending'",
            new { invoice.Id, invoice.AttemptCount, invoice.StatusDetail, invoice.CardBrand, invoice.CardLast4 });
    }

    public async Task VoidAsync(int invoiceId)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE SubscriptionInvoices SET Status = 'Void' WHERE Id = @Id AND Status = 'Pending'",
            new { Id = invoiceId });
    }

    public async Task<IEnumerable<SubscriptionInvoice>> GetByOrganizationAsync(int organizationId)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<SubscriptionInvoice>(
            $"{SelectColumns} WHERE i.OrganizationId = @OrgId AND i.Status <> 'Void' ORDER BY i.CreatedAt DESC, i.Id DESC",
            new { OrgId = organizationId });
    }

    public async Task<IEnumerable<SubscriptionInvoice>> GetAllAsync(DateTime fromUtc, DateTime toUtc)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<SubscriptionInvoice>($@"
            {SelectColumns}
            WHERE i.Status <> 'Void'
              AND (i.Status = 'Pending'
                   OR (i.CreatedAt >= @From AND i.CreatedAt < @To)
                   OR (i.PaidAt >= @From AND i.PaidAt < @To))
            ORDER BY CASE WHEN i.Status = 'Pending' THEN 0 ELSE 1 END, i.CreatedAt DESC, i.Id DESC",
            new { From = fromUtc, To = toUtc });
    }
}
