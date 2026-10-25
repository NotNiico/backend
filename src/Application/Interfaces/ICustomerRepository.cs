namespace Application.Interfaces;

using Application.DTOs;
using Application.DTOs.Customers;
using Domain.Enums;

public interface ICustomerRepository
{
    Task<PagedResult<CustomerDto>> GetPagedAsync(int organizationId, string? search, CustomerSortField sortBy, SortDirection sortDir, DateTime utcNow, int page, int pageSize);
    Task<CustomerDto?> GetByIdAsync(int organizationId, int userId, DateTime utcNow);
}
