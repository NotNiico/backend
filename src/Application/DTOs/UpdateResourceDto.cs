namespace Application.DTOs;

public class UpdateResourceDto
{
    public string Name { get; set; } = null!;
    public string Category { get; set; } = null!;
    public string? Description { get; set; }
    public int Quantity { get; set; }
    public bool RequiresApproval { get; set; }
    public bool IsActive { get; set; }
}
