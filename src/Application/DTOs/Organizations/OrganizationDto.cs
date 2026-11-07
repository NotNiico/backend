namespace Application.DTOs.Organizations;

using Application.DTOs.Subscriptions;
using Domain.Entities;

public class OrganizationDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Type { get; set; } = null!;
    public bool IsActive { get; set; }
    public bool CoworkingPublicEnabled { get; set; }
    public bool CheckinEnabled { get; set; }
    public string TimeZoneId { get; set; } = null!;
    public string? Address { get; set; }
    public string? Neighborhood { get; set; }
    public string? City { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public decimal? CommissionPercent { get; set; }
    public DateTime CreatedAt { get; set; }
    public int UserCount { get; set; }
    public SubscriptionSummaryDto? Subscription { get; set; }

    public static OrganizationDto From(Organization o, Subscription? subscription)
    {
        var dto = From(o);
        dto.Subscription = subscription is null ? null : SubscriptionSummaryDto.From(subscription);
        return dto;
    }

    public static OrganizationDto From(Organization o) => new()
    {
        Id = o.Id,
        Name = o.Name,
        Type = o.Type,
        IsActive = o.IsActive,
        CoworkingPublicEnabled = o.CoworkingPublicEnabled,
        CheckinEnabled = o.CheckinEnabled,
        TimeZoneId = o.TimeZoneId,
        Address = o.Address,
        Neighborhood = o.Neighborhood,
        City = o.City,
        Latitude = o.Latitude,
        Longitude = o.Longitude,
        CommissionPercent = o.CommissionPercent,
        CreatedAt = o.CreatedAt,
        UserCount = o.UserCount
    };
}
