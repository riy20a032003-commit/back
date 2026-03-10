using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Samadhan.API.Data;
using Samadhan.API.DTOs;
using Samadhan.API.Services;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace Samadhan.API.Controllers;

// ── helpers ───────────────────────────────────────────────────────────────────
public abstract class BaseController : ControllerBase
{
    protected int    UserId   => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
    protected string UserRole => User.FindFirstValue(ClaimTypes.Role) ?? "";
    protected bool   IsAdmin  => UserRole is "Admin" or "InvestigatorLayer" or "Lawyer";
}

// ═══════════════════════════════════════════════════════════════
// AUTH
// ═══════════════════════════════════════════════════════════════
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    public AuthController(AuthService auth) => _auth = auth;

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest r)
        => Ok(await _auth.RegisterAsync(r));

    [HttpPost("verify-email")]
    public async Task<IActionResult> Verify([FromBody] VerifyRequest r)
        => Ok(await _auth.VerifyAsync(r));

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest r)
        => Ok(await _auth.LoginAsync(r));
}

// ═══════════════════════════════════════════════════════════════
// CASES
// ═══════════════════════════════════════════════════════════════
[ApiController]
[Route("api/cases")]
[Authorize]
public class CasesController : BaseController
{
    private readonly CaseService _cases;
    public CasesController(CaseService cases) => _cases = cases;

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20)
    {
        var uid = IsAdmin ? null : (int?)UserId;
        return Ok(ApiResult<List<CaseListDto>>.Ok(
            await _cases.ListAsync(status, uid, page, size)));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var c = await _cases.GetAsync(id);
        if (c == null) return NotFound(ApiResult.Fail("Case not found."));
        return Ok(ApiResult<CaseDetailDto>.Ok(c));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCaseRequest r)
        => Ok(await _cases.CreateAsync(r, UserId));

    [HttpPut("{id:int}/status")]
    [Authorize(Roles = "Admin,InvestigatorLayer,Lawyer")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusRequest r)
        => Ok(await _cases.UpdateStatusAsync(id, r, UserId));

    [HttpPut("{id:int}/checklist")]
    [Authorize(Roles = "Admin,InvestigatorLayer")]
    public async Task<IActionResult> UpdateChecklist(int id, [FromBody] UpdateChecklistRequest r)
        => Ok(await _cases.UpdateChecklistAsync(id, r, UserId));
}

// ═══════════════════════════════════════════════════════════════
// QUERIES
// ═══════════════════════════════════════════════════════════════
[ApiController]
[Route("api/queries")]
[Authorize]
public class QueriesController : BaseController
{
    private readonly QueryService _qs;
    public QueriesController(QueryService qs) => _qs = qs;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateQueryRequest r)
        => Ok(await _qs.CreateAsync(r, UserId));

    [HttpPut("{id:int}/reply")]
    [Authorize(Roles = "Admin,InvestigatorLayer,Lawyer")]
    public async Task<IActionResult> Reply(int id, [FromBody] ReplyQueryRequest r)
        => Ok(await _qs.ReplyAsync(id, r, UserId));

    [HttpGet("by-case/{caseId:int}")]
    public async Task<IActionResult> ByCase(int caseId)
        => Ok(ApiResult<List<QueryDto>>.Ok(await _qs.GetByCaseAsync(caseId)));

    [HttpGet("my")]
    public async Task<IActionResult> Mine()
        => Ok(ApiResult<List<QueryDto>>.Ok(await _qs.GetMyAsync(UserId)));
}

// ═══════════════════════════════════════════════════════════════
// DASHBOARD
// ═══════════════════════════════════════════════════════════════
[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : BaseController
{
    private readonly DashboardService _ds;
    public DashboardController(DashboardService ds) => _ds = ds;

    [HttpGet("stats")]
    public async Task<IActionResult> Stats()
    {
        var uid = IsAdmin ? null : (int?)UserId;
        return Ok(ApiResult<DashboardDto>.Ok(await _ds.GetAsync(uid)));
    }
}

// ═══════════════════════════════════════════════════════════════
// AUDIT
// ═══════════════════════════════════════════════════════════════
[ApiController]
[Route("api/audit")]
[Authorize(Roles = "Admin")]
public class AuditController : ControllerBase
{
    private readonly AuditService _audit;
    public AuditController(AuditService audit) => _audit = audit;

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int size = 30)
        => Ok(ApiResult<List<AuditDto>>.Ok(await _audit.GetAsync(page, size)));
}

// ═══════════════════════════════════════════════════════════════
// USERS  (Admin – Image 2 accounts/roles)
// ═══════════════════════════════════════════════════════════════
[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    public UsersController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? role)
    {
        var q = _db.Users.AsQueryable();
        if (!string.IsNullOrEmpty(role)) q = q.Where(u => u.Role == role);

        var list = await q.Select(u => new UserDto
        {
            Id = u.Id, Name = u.Name, Email = u.Email, Role = u.Role,
            GstNo = u.GstNo, MobileNo = u.MobileNo,
            IsActive = u.IsActive, IsEmailVerified = u.IsEmailVerified, CreatedAt = u.CreatedAt
        }).ToListAsync();

        return Ok(ApiResult<List<UserDto>>.Ok(list));
    }

    [HttpPut("{id:int}/role")]
    public async Task<IActionResult> UpdateRole(int id, [FromBody] UpdateRoleRequest r)
    {
        var u = await _db.Users.FindAsync(id);
        if (u == null) return NotFound(ApiResult.Fail("User not found."));
        u.Role = r.Role;
        await _db.SaveChangesAsync();
        return Ok(ApiResult.Ok("Role updated."));
    }

    [HttpPut("{id:int}/toggle")]
    public async Task<IActionResult> Toggle(int id)
    {
        var u = await _db.Users.FindAsync(id);
        if (u == null) return NotFound(ApiResult.Fail("User not found."));
        u.IsActive = !u.IsActive;
        await _db.SaveChangesAsync();
        return Ok(ApiResult.Ok(u.IsActive ? "Activated." : "Deactivated."));
    }
}

// ═══════════════════════════════════════════════════════════════
// GRIEVANCES  (Image 4 – Menu)
// ═══════════════════════════════════════════════════════════════
[ApiController]
[Route("api/grievances")]
[Authorize]
public class GrievancesController : BaseController
{
    private readonly AppDbContext _db;
    public GrievancesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var q = _db.Grievances.AsQueryable();
        if (!IsAdmin) q = q.Where(g => g.UserId == UserId);
        var list = await q.OrderByDescending(g => g.CreatedAt)
            .Select(g => new GrievanceDto
            {
                Id = g.Id, Subject = g.Subject, Description = g.Description,
                Status = g.Status, CreatedAt = g.CreatedAt
            }).ToListAsync();
        return Ok(ApiResult<List<GrievanceDto>>.Ok(list));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateGrievanceRequest r)
    {
        var g = new Samadhan.API.Models.Grievance
        {
            UserId = UserId, Subject = r.Subject, Description = r.Description
        };
        _db.Grievances.Add(g);
        await _db.SaveChangesAsync();
        return Ok(ApiResult<GrievanceDto>.Ok(new GrievanceDto
        {
            Id = g.Id, Subject = g.Subject, Description = g.Description,
            Status = g.Status, CreatedAt = g.CreatedAt
        }));
    }
}
