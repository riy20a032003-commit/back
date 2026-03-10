namespace Samadhan.API.Models;

// ═══════════════════════════════════════════════════════════════
// USER
// ═══════════════════════════════════════════════════════════════
public class User
{
    public int    Id                      { get; set; }
    public string Name                    { get; set; } = "";
    public string Email                   { get; set; } = "";
    public string PasswordHash            { get; set; } = "";
    public string Role                    { get; set; } = "ExternalUser";
    public string? GstNo                  { get; set; }
    public string? MobileNo               { get; set; }
    public bool   IsEmailVerified         { get; set; }
    public string? VerificationToken      { get; set; }
    public DateTime? TokenExpiry          { get; set; }
    public bool   IsActive                { get; set; } = true;
    public DateTime CreatedAt             { get; set; } = DateTime.UtcNow;

    // nav
    public List<Case>     CasesAsBuyer  { get; set; } = new();
    public List<Case>     CasesAsSeller { get; set; } = new();
    public List<AuditLog> AuditLogs     { get; set; } = new();
    public List<Grievance> Grievances   { get; set; } = new();
}

// ═══════════════════════════════════════════════════════════════
// CASE
// ═══════════════════════════════════════════════════════════════
public class Case
{
    public int    Id          { get; set; }
    public string CaseNo      { get; set; } = "";  // C00001
    public string InvoiceNo   { get; set; } = "";  // INV2601/2026001

    // Buyer
    public int    BuyerId           { get; set; }
    public string BuyerName         { get; set; } = "";
    public string BuyerGst          { get; set; } = "";
    public string BuyerSme          { get; set; } = "";
    public string BuyerJurisdiction { get; set; } = "";
    public string BuyerPhone        { get; set; } = "";
    public string BuyerEmail        { get; set; } = "";

    // Seller
    public int    SellerId           { get; set; }
    public string SellerName         { get; set; } = "";
    public string SellerGst          { get; set; } = "";
    public string SellerSme          { get; set; } = "";
    public string SellerJurisdiction { get; set; } = "";
    public string SellerPhone        { get; set; } = "";
    public string SellerEmail        { get; set; } = "";

    // Financials
    public decimal Amount   { get; set; }
    public string  Currency { get; set; } = "INR";

    // Status
    public string Status        { get; set; } = "Pending";
    public string CurrentStatus { get; set; } = "Filed";

    // Samadhan ref
    public string? SamadhanAppNo { get; set; }
    public string? CpoDetails    { get; set; }

    // Dates
    public DateTime FiledAt     { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt  { get; set; }

    // 17-point checklist (Image 5)
    public bool CL1_SellerInfo       { get; set; }
    public bool CL2_BuyerInfo        { get; set; }
    public bool CL3_EmOrUdyam        { get; set; }
    public bool CL4_AnnexureI        { get; set; }
    public bool CL5_AnnexureII       { get; set; }
    public bool CL6_Agreement        { get; set; }
    public bool CL7_PurchaseOrder    { get; set; }
    public bool CL8_Invoices         { get; set; }
    public bool CL9_QualitySeller    { get; set; }
    public bool CL10_QualityBuyer    { get; set; }
    public bool CL11_DeliveryChallan { get; set; }
    public bool CL12_PaymentDetails  { get; set; }
    public bool CL13_OutstandingAmt  { get; set; }
    public bool CL14_InterestDetails { get; set; }
    public bool CL15_RpadSlip        { get; set; }
    public bool CL16_BalanceSheet    { get; set; }
    public bool CL17_SamadhanAppNo   { get; set; }

    // nav
    public User?              Buyer        { get; set; }
    public User?              Seller       { get; set; }
    public List<CaseHistory>  History      { get; set; } = new();
    public List<Query>        Queries      { get; set; } = new();
    public List<Attachment>   Attachments  { get; set; } = new();
}

// ═══════════════════════════════════════════════════════════════
// CASE HISTORY
// ═══════════════════════════════════════════════════════════════
public class CaseHistory
{
    public int    Id        { get; set; }
    public int    CaseId    { get; set; }
    public string Status    { get; set; } = "";
    public string? Remarks  { get; set; }
    public int    ChangedBy { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    public Case? Case { get; set; }
}

// ═══════════════════════════════════════════════════════════════
// QUERY
// ═══════════════════════════════════════════════════════════════
public class Query
{
    public int    Id         { get; set; }
    public int    CaseId     { get; set; }
    public string Text       { get; set; } = "";
    public string Status     { get; set; } = "Open";
    public int    RaisedBy   { get; set; }
    public DateTime RaisedAt { get; set; } = DateTime.UtcNow;
    public string? Reply     { get; set; }
    public int?   RepliedBy  { get; set; }
    public DateTime? RepliedAt { get; set; }
    public string? PhoneNote { get; set; }
    public string? EmailNote { get; set; }
    public Case? Case { get; set; }
}

// ═══════════════════════════════════════════════════════════════
// ATTACHMENT
// ═══════════════════════════════════════════════════════════════
public class Attachment
{
    public int    Id           { get; set; }
    public int    CaseId       { get; set; }
    public string FileName     { get; set; } = "";
    public string DocumentType { get; set; } = "";
    public bool   IsValid      { get; set; } = true;
    public string? Reason      { get; set; }
    public int    UploadedBy   { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public Case? Case { get; set; }
}

// ═══════════════════════════════════════════════════════════════
// AUDIT LOG  (Image 2 – LogId, UserId, EventType, RefNo, Status, Date)
// ═══════════════════════════════════════════════════════════════
public class AuditLog
{
    public int    Id        { get; set; }
    public int    UserId    { get; set; }
    public string EventType { get; set; } = "";
    public string? RefNo    { get; set; }
    public string Status    { get; set; } = "Success";
    public string? Details  { get; set; }
    public string? IpAddr   { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public User? User { get; set; }
}

// ═══════════════════════════════════════════════════════════════
// GRIEVANCE  (Image 4 – Menu)
// ═══════════════════════════════════════════════════════════════
public class Grievance
{
    public int    Id          { get; set; }
    public int    UserId      { get; set; }
    public string Subject     { get; set; } = "";
    public string Description { get; set; } = "";
    public string Status      { get; set; } = "Open";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
    public User? User { get; set; }
}
