using System.ComponentModel.DataAnnotations;

namespace Samadhan.API.DTOs;

// ── Auth ──────────────────────────────────────────────────────────────────────
public record RegisterRequest(
    [Required] string Name,
    [Required][EmailAddress] string Email,
    [Required] string GstNo,
    [Required] string MobileNo
);

public record VerifyRequest(
    [Required][EmailAddress] string Email,
    [Required] string Token,
    [Required][MinLength(8)] string Password
);

public record LoginRequest(
    [Required][EmailAddress] string Email,
    [Required] string Password
);

public record AuthResponse(
    string Token,
    string Email,
    string Name,
    string Role,
    int UserId,
    DateTime Expiry
);

// ── Case ──────────────────────────────────────────────────────────────────────
public record CreateCaseRequest(
    [Required] string BuyerName,
    [Required] string BuyerGst,
    string BuyerSme,
    string BuyerJurisdiction,
    [Required] string BuyerPhone,
    [Required][EmailAddress] string BuyerEmail,
    [Required] string SellerName,
    [Required] string SellerGst,
    string SellerSme,
    string SellerJurisdiction,
    [Required] string SellerPhone,
    [Required][EmailAddress] string SellerEmail,
    [Required][Range(1, double.MaxValue)] decimal Amount,
    string Currency,
    string? CpoDetails,
    string? SamadhanAppNo,
    // Checklist
    bool CL1, bool CL2, bool CL3, bool CL4,  bool CL5,
    bool CL6, bool CL7, bool CL8, bool CL9,  bool CL10,
    bool CL11,bool CL12,bool CL13,bool CL14, bool CL15,
    bool CL16,bool CL17
);

public record UpdateStatusRequest(
    [Required] string Status,
    string? Remarks
);

public record UpdateChecklistRequest(
    bool CL1, bool CL2, bool CL3, bool CL4,  bool CL5,
    bool CL6, bool CL7, bool CL8, bool CL9,  bool CL10,
    bool CL11,bool CL12,bool CL13,bool CL14, bool CL15,
    bool CL16,bool CL17, string? SamadhanAppNo
);

// Case DTOs
public class CaseListDto
{
    public int    Id            { get; init; }
    public string CaseNo        { get; init; } = "";
    public string BuyerName     { get; init; } = "";
    public string SellerName    { get; init; } = "";
    public decimal Amount       { get; init; }
    public string Currency      { get; init; } = "";
    public string Status        { get; init; } = "";
    public string CurrentStatus { get; init; } = "";
    public DateTime FiledAt     { get; init; }
}

public class CaseDetailDto : CaseListDto
{
    public string InvoiceNo          { get; init; } = "";
    public string BuyerGst           { get; init; } = "";
    public string BuyerSme           { get; init; } = "";
    public string BuyerJurisdiction  { get; init; } = "";
    public string BuyerPhone         { get; init; } = "";
    public string BuyerEmail         { get; init; } = "";
    public string SellerGst          { get; init; } = "";
    public string SellerSme          { get; init; } = "";
    public string SellerJurisdiction { get; init; } = "";
    public string SellerPhone        { get; init; } = "";
    public string SellerEmail        { get; init; } = "";
    public string? CpoDetails        { get; init; }
    public string? SamadhanAppNo     { get; init; }
    public ChecklistDto Checklist    { get; init; } = new();
    public List<QueryDto>   Queries  { get; init; } = new();
    public List<HistoryDto> History  { get; init; } = new();
}

public class ChecklistDto
{
    public bool CL1  { get; init; } public bool CL2  { get; init; }
    public bool CL3  { get; init; } public bool CL4  { get; init; }
    public bool CL5  { get; init; } public bool CL6  { get; init; }
    public bool CL7  { get; init; } public bool CL8  { get; init; }
    public bool CL9  { get; init; } public bool CL10 { get; init; }
    public bool CL11 { get; init; } public bool CL12 { get; init; }
    public bool CL13 { get; init; } public bool CL14 { get; init; }
    public bool CL15 { get; init; } public bool CL16 { get; init; }
    public bool CL17 { get; init; }
    public string? SamadhanAppNo { get; init; }
    public int CompletedCount => new[]{ CL1,CL2,CL3,CL4,CL5,CL6,CL7,CL8,CL9,CL10,CL11,CL12,CL13,CL14,CL15,CL16,CL17 }.Count(x=>x);
}

// ── Query ─────────────────────────────────────────────────────────────────────
public record CreateQueryRequest(
    [Required] int CaseId,
    [Required] string Text,
    string? PhoneNote,
    string? EmailNote
);

public record ReplyQueryRequest([Required] string Reply);

public class QueryDto
{
    public int    Id         { get; init; }
    public int    CaseId     { get; init; }
    public string Text       { get; init; } = "";
    public string Status     { get; init; } = "";
    public DateTime RaisedAt { get; init; }
    public string? Reply     { get; init; }
    public DateTime? RepliedAt { get; init; }
    public string? PhoneNote { get; init; }
    public string? EmailNote { get; init; }
}

// ── History ───────────────────────────────────────────────────────────────────
public class HistoryDto
{
    public string Status    { get; init; } = "";
    public string? Remarks  { get; init; }
    public DateTime ChangedAt { get; init; }
}

// ── Dashboard ─────────────────────────────────────────────────────────────────
public class DashboardDto
{
    public int     TotalCases    { get; init; }
    public int     ActiveCases   { get; init; }
    public int     InProcess     { get; init; }
    public int     TotalQueries  { get; init; }
    public int     Settled       { get; init; }
    public int     Pending       { get; init; }
    public decimal TotalAmount   { get; init; }
    public List<MonthlyDto> Monthly { get; init; } = new();
    public List<StatusChartDto> StatusChart { get; init; } = new();
}

public record MonthlyDto(string Month, int Count, decimal Amount);
public record StatusChartDto(string Status, int Count);

// ── Audit ─────────────────────────────────────────────────────────────────────
public class AuditDto
{
    public int    Id        { get; init; }
    public int    UserId    { get; init; }
    public string UserEmail { get; init; } = "";
    public string EventType { get; init; } = "";
    public string? RefNo    { get; init; }
    public string Status    { get; init; } = "";
    public string? Details  { get; init; }
    public DateTime Timestamp { get; init; }
}

// ── Grievance ─────────────────────────────────────────────────────────────────
public record CreateGrievanceRequest(
    [Required] string Subject,
    [Required] string Description
);

public class GrievanceDto
{
    public int    Id          { get; init; }
    public string Subject     { get; init; } = "";
    public string Description { get; init; } = "";
    public string Status      { get; init; } = "";
    public DateTime CreatedAt { get; init; }
}

// ── Users ─────────────────────────────────────────────────────────────────────
public class UserDto
{
    public int    Id        { get; init; }
    public string Name      { get; init; } = "";
    public string Email     { get; init; } = "";
    public string Role      { get; init; } = "";
    public string? GstNo    { get; init; }
    public string? MobileNo { get; init; }
    public bool   IsActive  { get; init; }
    public bool   IsEmailVerified { get; init; }
    public DateTime CreatedAt { get; init; }
}

public record UpdateRoleRequest([Required] string Role);

// ── Common ────────────────────────────────────────────────────────────────────
public class ApiResult<T>
{
    public bool    Success { get; init; }
    public string  Message { get; init; } = "";
    public T?      Data    { get; init; }

    public static ApiResult<T> Ok(T data, string msg = "Success")
        => new() { Success = true, Message = msg, Data = data };

    public static ApiResult<T> Fail(string msg)
        => new() { Success = false, Message = msg };
}

public class ApiResult
{
    public bool   Success { get; init; }
    public string Message { get; init; } = "";

    public static ApiResult Ok(string msg = "Success")   => new() { Success = true,  Message = msg };
    public static ApiResult Fail(string msg)              => new() { Success = false, Message = msg };
}
