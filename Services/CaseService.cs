using Microsoft.EntityFrameworkCore;
using Samadhan.API.Data;
using Samadhan.API.DTOs;
using Samadhan.API.Models;

namespace Samadhan.API.Services;

/// <summary>
/// Service for case management including CRUD operations and workflow management.
/// </summary>
public class CaseService
{
    private readonly AppDbContext _db;
    private readonly AuditService _audit;

    public CaseService(AppDbContext db, AuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    private string NextCaseNo()
    {
        var n = _db.Cases.Count() + 1;
        return $"C{n:D5}";
    }

    private string MakeInvoiceNo(int seq)
        => $"INV{DateTime.UtcNow:ddMM}/{DateTime.UtcNow.Year}{seq:D3}";

    /// <summary>
    /// Creates a new case with initial checklist and history entry.
    /// </summary>
    /// <param name="r">Case creation request with buyer and seller details</param>
    /// <param name="userId">ID of the user creating the case</param>
    /// <returns>ApiResult containing the created case details</returns>
    public async Task<ApiResult<CaseDetailDto>> CreateAsync(CreateCaseRequest r, int userId)
    {
        var seq = _db.Cases.Count() + 1;
        var c = new Case
        {
            CaseNo = NextCaseNo(),
            InvoiceNo = MakeInvoiceNo(seq),
            BuyerId = userId,
            BuyerName = r.BuyerName,
            BuyerGst = r.BuyerGst,
            BuyerSme = r.BuyerSme,
            BuyerJurisdiction = r.BuyerJurisdiction,
            BuyerPhone = r.BuyerPhone,
            BuyerEmail = r.BuyerEmail,
            SellerId = userId,
            SellerName = r.SellerName,
            SellerGst = r.SellerGst,
            SellerSme = r.SellerSme,
            SellerJurisdiction = r.SellerJurisdiction,
            SellerPhone = r.SellerPhone,
            SellerEmail = r.SellerEmail,
            Amount = r.Amount,
            Currency = r.Currency ?? "INR",
            CpoDetails = r.CpoDetails,
            SamadhanAppNo = r.SamadhanAppNo,
            Status = "Pending",
            CurrentStatus = "Filed",
            CL1_SellerInfo = r.CL1,
            CL2_BuyerInfo = r.CL2,
            CL3_EmOrUdyam = r.CL3,
            CL4_AnnexureI = r.CL4,
            CL5_AnnexureII = r.CL5,
            CL6_Agreement = r.CL6,
            CL7_PurchaseOrder = r.CL7,
            CL8_Invoices = r.CL8,
            CL9_QualitySeller = r.CL9,
            CL10_QualityBuyer = r.CL10,
            CL11_DeliveryChallan = r.CL11,
            CL12_PaymentDetails = r.CL12,
            CL13_OutstandingAmt = r.CL13,
            CL14_InterestDetails = r.CL14,
            CL15_RpadSlip = r.CL15,
            CL16_BalanceSheet = r.CL16,
            CL17_SamadhanAppNo = r.CL17
        };

        _db.Cases.Add(c);
        await _db.SaveChangesAsync();

        _db.CaseHistory.Add(new CaseHistory
        {
            CaseId = c.Id,
            Status = "Pending",
            Remarks = "Case filed",
            ChangedBy = userId
        });
        await _db.SaveChangesAsync();
        await _audit.LogAsync(userId, "CreateCase", c.CaseNo, "Success");

        return ApiResult<CaseDetailDto>.Ok(ToDetail(c), $"Case {c.CaseNo} created.");
    }

    /// <summary>
    /// Retrieves a list of cases with pagination and optional filtering.
    /// </summary>
    /// <param name="status">Optional status filter</param>
    /// <param name="userId">Optional user ID filter (buyer or seller)</param>
    /// <param name="page">Page number (1-based)</param>
    /// <param name="size">Number of records per page</param>
    /// <returns>List of case summaries</returns>
    public async Task<List<CaseListDto>> ListAsync(string? status, int? userId, int page, int size)
    {
        var q = _db.Cases.AsQueryable();
        if (!string.IsNullOrEmpty(status)) q = q.Where(c => c.Status == status);
        if (userId.HasValue) q = q.Where(c => c.BuyerId == userId || c.SellerId == userId);

        // OFFSET ni jagye ToList() pachhi manually paginate kariye
        var all = await q
            .OrderByDescending(c => c.Id)
            .Select(c => new CaseListDto
            {
                Id = c.Id,
                CaseNo = c.CaseNo,
                BuyerName = c.BuyerName,
                SellerName = c.SellerName,
                Amount = c.Amount,
                Currency = c.Currency,
                Status = c.Status,
                CurrentStatus = c.CurrentStatus,
                FiledAt = c.FiledAt
            }).ToListAsync();

        // In-memory pagination
        return all.Skip((page - 1) * size).Take(size).ToList();
    }

    /// <summary>
    /// Retrieves full case details including related queries and history.
    /// </summary>
    /// <param name="id">Case ID</param>
    /// <returns>Detailed case information or null if not found</returns>
    public async Task<CaseDetailDto?> GetAsync(int id)
    {
        var c = await _db.Cases
            .Include(x => x.Queries)
            .Include(x => x.History)
            .FirstOrDefaultAsync(x => x.Id == id);
        return c == null ? null : ToDetail(c);
    }

    /// <summary>
    /// Updates case status and creates history entry.
    /// </summary>
    /// <param name="id">Case ID</param>
    /// <param name="r">Status update request</param>
    /// <param name="userId">ID of user making the change</param>
    /// <returns>ApiResult indicating success or failure</returns>
    public async Task<ApiResult> UpdateStatusAsync(int id, UpdateStatusRequest r, int userId)
    {
        var c = await _db.Cases.FindAsync(id);
        if (c == null) return ApiResult.Fail("Case not found.");

        c.Status = r.Status;
        c.CurrentStatus = r.Status;
        c.UpdatedAt = DateTime.UtcNow;

        _db.CaseHistory.Add(new CaseHistory
        {
            CaseId = id,
            Status = r.Status,
            Remarks = r.Remarks,
            ChangedBy = userId
        });
        await _db.SaveChangesAsync();
        await _audit.LogAsync(userId, "UpdateStatus", c.CaseNo, "Success", r.Status);
        return ApiResult.Ok("Status updated.");
    }

    /// <summary>
    /// Updates the 17-point checklist items for a case.
    /// </summary>
    /// <param name="id">Case ID</param>
    /// <param name="r">Checklist update request</param>
    /// <param name="userId">ID of user making the change</param>
    /// <returns>ApiResult indicating success or failure</returns>
    public async Task<ApiResult> UpdateChecklistAsync(int id, UpdateChecklistRequest r, int userId)
    {
        var c = await _db.Cases.FindAsync(id);
        if (c == null) return ApiResult.Fail("Case not found.");

        c.CL1_SellerInfo = r.CL1; c.CL2_BuyerInfo = r.CL2;
        c.CL3_EmOrUdyam = r.CL3; c.CL4_AnnexureI = r.CL4;
        c.CL5_AnnexureII = r.CL5; c.CL6_Agreement = r.CL6;
        c.CL7_PurchaseOrder = r.CL7; c.CL8_Invoices = r.CL8;
        c.CL9_QualitySeller = r.CL9; c.CL10_QualityBuyer = r.CL10;
        c.CL11_DeliveryChallan = r.CL11; c.CL12_PaymentDetails = r.CL12;
        c.CL13_OutstandingAmt = r.CL13; c.CL14_InterestDetails = r.CL14;
        c.CL15_RpadSlip = r.CL15; c.CL16_BalanceSheet = r.CL16;
        c.CL17_SamadhanAppNo = r.CL17; c.SamadhanAppNo = r.SamadhanAppNo;
        c.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ApiResult.Ok("Checklist updated.");
    }

    private static CaseDetailDto ToDetail(Case c) => new()
    {
        Id = c.Id,
        CaseNo = c.CaseNo,
        InvoiceNo = c.InvoiceNo,
        BuyerName = c.BuyerName,
        BuyerGst = c.BuyerGst,
        BuyerSme = c.BuyerSme,
        BuyerJurisdiction = c.BuyerJurisdiction,
        BuyerPhone = c.BuyerPhone,
        BuyerEmail = c.BuyerEmail,
        SellerName = c.SellerName,
        SellerGst = c.SellerGst,
        SellerSme = c.SellerSme,
        SellerJurisdiction = c.SellerJurisdiction,
        SellerPhone = c.SellerPhone,
        SellerEmail = c.SellerEmail,
        Amount = c.Amount,
        Currency = c.Currency,
        Status = c.Status,
        CurrentStatus = c.CurrentStatus,
        FiledAt = c.FiledAt,
        CpoDetails = c.CpoDetails,
        SamadhanAppNo = c.SamadhanAppNo,
        Checklist = new ChecklistDto
        {
            CL1 = c.CL1_SellerInfo,
            CL2 = c.CL2_BuyerInfo,
            CL3 = c.CL3_EmOrUdyam,
            CL4 = c.CL4_AnnexureI,
            CL5 = c.CL5_AnnexureII,
            CL6 = c.CL6_Agreement,
            CL7 = c.CL7_PurchaseOrder,
            CL8 = c.CL8_Invoices,
            CL9 = c.CL9_QualitySeller,
            CL10 = c.CL10_QualityBuyer,
            CL11 = c.CL11_DeliveryChallan,
            CL12 = c.CL12_PaymentDetails,
            CL13 = c.CL13_OutstandingAmt,
            CL14 = c.CL14_InterestDetails,
            CL15 = c.CL15_RpadSlip,
            CL16 = c.CL16_BalanceSheet,
            CL17 = c.CL17_SamadhanAppNo,
            SamadhanAppNo = c.SamadhanAppNo
        },
        Queries = c.Queries.Select(q => new QueryDto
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
        }).ToList(),
        History = c.History.OrderByDescending(h => h.ChangedAt).Select(h => new HistoryDto
        {
            Status = h.Status,
            Remarks = h.Remarks,
            ChangedAt = h.ChangedAt
        }).ToList()
    };
}