using Microsoft.EntityFrameworkCore;
using Samadhan.API.Data;
using Samadhan.API.DTOs;
using Samadhan.API.Models;

namespace Samadhan.API.Services;

/// <summary>
/// Service for audit logging and retrieval of system events.
/// </summary>
public class AuditService
{
    private readonly AppDbContext _db;

    public AuditService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Logs an event to the audit trail.
    /// </summary>
    /// <param name="userId">ID of the user performing the action</param>
    /// <param name="eventType">Type of event (e.g., "Login", "CreateCase")</param>
    /// <param name="refNo">Optional reference number (e.g., Case number)</param>
    /// <param name="status">Event status (Success/Failed)</param>
    /// <param name="details">Optional additional details about the event</param>
    public async Task LogAsync(int userId, string eventType, string? refNo = null, string status = "Success", string? details = null)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            EventType = eventType,
            RefNo = refNo,
            Status = status,
            Details = details,
            Timestamp = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }

    /// <summary>
    /// Retrieves audit logs with pagination.
    /// </summary>
    /// <param name="page">Page number (1-based)</param>
    /// <param name="size">Number of records per page</param>
    /// <returns>List of audit log DTOs</returns>
    public async Task<List<AuditDto>> GetAsync(int page, int size)
    {
        return await _db.AuditLogs
                .Include(a => a.User)
                .OrderByDescending(a => a.Timestamp)
                .Skip((page - 1) * size).Take(size)
                .Select(a => new AuditDto
                {
                    Id = a.Id,
                    UserId = a.UserId,
                    UserEmail = a.User!.Email,
                    EventType = a.EventType,
                    RefNo = a.RefNo,
                    Status = a.Status,
                    Details = a.Details,
                    Timestamp = a.Timestamp
                }).ToListAsync();
    }
}