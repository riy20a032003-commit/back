using Microsoft.EntityFrameworkCore;
using Samadhan.API.Data;
using Samadhan.API.DTOs;

namespace Samadhan.API.Services;

/// <summary>
/// Service for generating dashboard statistics and analytics.
/// </summary>
public class DashboardService
{
    private readonly AppDbContext _db;

    public DashboardService(AppDbContext db) => _db = db;

    /// <summary>
    /// Retrieves dashboard statistics with optional user filter.
    /// </summary>
    /// <param name="userId">Optional user ID to filter cases for that user</param>
    /// <returns>Dashboard DTO with all statistics</returns>
    public async Task<DashboardDto> GetAsync(int? userId = null)
    {
        var cases = _db.Cases.AsQueryable();
        if (userId.HasValue)
            cases = cases.Where(c => c.BuyerId == userId || c.SellerId == userId);

        var all = await cases.ToListAsync();

        var monthly = all
            .GroupBy(c => c.FiledAt.ToString("MMM yy"))
            .Select(g => new MonthlyDto(g.Key, g.Count(), g.Sum(c => c.Amount)))
            .ToList();

        var statusChart = all
            .GroupBy(c => c.Status)
            .Select(g => new StatusChartDto(g.Key, g.Count()))
            .ToList();

        return new DashboardDto
        {
            TotalCases = all.Count,
            ActiveCases = all.Count(c => c.Status is "Pending" or "InProcess"),
            InProcess = all.Count(c => c.Status == "InProcess"),
            TotalQueries = await _db.Queries.CountAsync(),
            Settled = all.Count(c => c.Status == "Settled"),
            Pending = all.Count(c => c.Status == "Pending"),
            TotalAmount = all.Sum(c => c.Amount),
            Monthly = monthly,
            StatusChart = statusChart
        };
    }
}