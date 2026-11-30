namespace Application.DTOs.Organizations;

using Application.Organizations;

public class OrganizationRemovalDto
{
    public bool CanDelete { get; set; }
    public IReadOnlyList<string> Blockers { get; set; } = [];

    public static OrganizationRemovalDto From(OrganizationMoneyHistory history) => new()
    {
        CanDelete = OrganizationRemoval.CanDelete(history),
        Blockers = OrganizationRemoval.Blockers(history)
    };
}
