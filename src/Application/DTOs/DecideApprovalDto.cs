namespace Application.DTOs;

using System.ComponentModel.DataAnnotations;

public class DecideApprovalDto
{
    [MaxLength(500)]
    public string? Comments { get; set; }
}
