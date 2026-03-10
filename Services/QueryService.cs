using Microsoft.EntityFrameworkCore;
using Samadhan.API.Data;
using Samadhan.API.DTOs;
using Samadhan.API.Models;

namespace Samadhan.API.Services;

/// <summary>
/// Service for managing case queries and replies.
/// </summary>
public class QueryService
{
    private readonly AppDbContext _db;
    private readonly AuditService _audit;

    public QueryService(AppDbContext db, AuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    /// <summary>
    /// Creates a new query on a case.
    /// </summary>
    /// <param name="r">Query creation request with case ID and question text</param>
    /// <param name="userId">ID of user raising the query</param>
    /// <returns>ApiResult containing the created query</returns>
    public async Task<ApiResult<QueryDto>> CreateAsync(CreateQueryRequest r, int userId)
    {
        var q = new Query
        {
            CaseId = r.CaseId,
            Text = r.Text,
            PhoneNote = r.PhoneNote,
            EmailNote = r.EmailNote,
            RaisedBy = userId,
            Status = "Open"
        };
        _db.Queries.Add(q);
        await _db.SaveChangesAsync();
        await _audit.LogAsync(userId, "CreateQuery", $"Case:{r.CaseId}");

        return ApiResult<QueryDto>.Ok(new QueryDto
        {
            Id = q.Id,
            CaseId = q.CaseId,
            Text = q.Text,
            Status = q.Status,
            RaisedAt = q.RaisedAt,
            PhoneNote = q.PhoneNote,
            EmailNote = q.EmailNote
        });
    }

    /// <summary>
    /// Adds a reply to a query and marks it as replied.
    /// </summary>
    /// <param name="id">Query ID</param>
    /// <param name="r">Reply request with response text</param>
    /// <param name="userId">ID of user replying</param>
    /// <returns>ApiResult indicating success or failure</returns>
    public async Task<ApiResult> ReplyAsync(int id, ReplyQueryRequest r, int userId)
    {
        var q = await _db.Queries.FindAsync(id);
        if (q == null) return ApiResult.Fail("Query not found.");

        q.Reply = r.Reply;
        q.RepliedBy = userId;
        q.RepliedAt = DateTime.UtcNow;
        q.Status = "Replied";

        await _db.SaveChangesAsync();
        return ApiResult.Ok("Reply added.");
    }

    /// <summary>
    /// Retrieves all queries for a specific case.
    /// </summary>
    /// <param name="caseId">Case ID</param>
    /// <returns>List of queries for the case</returns>
    public async Task<List<QueryDto>> GetByCaseAsync(int caseId)
        => await _db.Queries
            .Where(q => q.CaseId == caseId)
            .OrderByDescending(q => q.RaisedAt)
            .Select(q => new QueryDto
            {
                Id = q.Id,
                CaseId = q.CaseId,
                Text = q.Text,
                Status = q.Status,
                RaisedAt = q.RaisedAt,
                Reply = q.Reply,
                RepliedAt = q.RepliedAt,
                PhoneNote = q.PhoneNote,
                EmailNote = q.EmailNote
            }).ToListAsync();

    /// <summary>
    /// Retrieves queries raised by the current user.
    /// </summary>
    /// <param name="userId">User ID</param>
    /// <returns>List of user's queries</returns>
    public async Task<List<QueryDto>> GetMyAsync(int userId)
        => await _db.Queries
            .Where(q => q.RaisedBy == userId)
            .OrderByDescending(q => q.RaisedAt)
            .Select(q => new QueryDto
            {
                Id = q.Id,
                CaseId = q.CaseId,
                Text = q.Text,
                Status = q.Status,
                RaisedAt = q.RaisedAt,
                Reply = q.Reply,
                RepliedAt = q.RepliedAt
            }).ToListAsync();
}