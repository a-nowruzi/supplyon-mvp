using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using O2Ban.ValidationWorkspace.Data;
using O2Ban.ValidationWorkspace.Models;

namespace O2Ban.ValidationWorkspace.Api;

public static class EvidenceEndpoints
{
    public static IEndpointRouteBuilder MapEvidenceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/evidence-claims").RequireAuthorization();

        group.MapGet("/", async (AppDb db) =>
            Results.Ok(await db.EvidenceClaims.AsNoTracking()
                .OrderByDescending(x => x.CreatedAt).Take(500).ToListAsync()));

        group.MapGet("/{id:int}", async (int id, ClaimsPrincipal principal, AppDb db) =>
        {
            var organizationId = await GetOrganizationIdAsync(principal, db);
            if (organizationId is null) return (IResult)Results.Forbid();
            var claim = await db.EvidenceClaims.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.OrganizationId == organizationId);
            if (claim is null) return (IResult)Results.NotFound();
            var documents = await db.EvidenceDocuments.AsNoTracking().Where(x => x.ClaimId == id).ToListAsync();
            var reviews = await db.VerificationReviews.AsNoTracking().Where(x => x.ClaimId == id)
                .OrderByDescending(x => x.ReviewedAt).ToListAsync();
            return (IResult)Results.Ok(new { claim, documents, reviews });
        });

        group.MapPost("/", async (CreateClaimRequest request, ClaimsPrincipal principal, AppDb db) =>
        {
            if (request.SupplierId <= 0 || string.IsNullOrWhiteSpace(request.Subject) || string.IsNullOrWhiteSpace(request.Value))
                return (IResult)Results.BadRequest(new { message = "تأمین‌کننده، موضوع ادعا و مقدار ادعا الزامی است." });
            if (request.Subject.Length > 240 || request.Value.Length > 2000 ||
                (request.ClaimType?.Length ?? 0) > 60 || (request.SourceType?.Length ?? 0) > 60 ||
                (request.SourceName?.Length ?? 0) > 180 || (request.SourceReference?.Length ?? 0) > 500 ||
                (request.Unit?.Length ?? 0) > 60 || (request.ValidFrom.HasValue && request.ValidUntil.HasValue && request.ValidUntil < request.ValidFrom))
                return (IResult)Results.BadRequest(new { message = "طول یا بازه زمانی یکی از فیلدهای ادعا معتبر نیست." });
            if (!await db.Suppliers.AnyAsync(x => x.Id == request.SupplierId))
                return (IResult)Results.BadRequest(new { message = "تأمین‌کننده انتخاب‌شده وجود ندارد." });
            var organizationId = await GetOrganizationIdAsync(principal, db);
            if (organizationId is null) return (IResult)Results.Forbid();

            var claim = new EvidenceClaim
            {
                SupplierId = request.SupplierId,
                OrganizationId = organizationId,
                ClaimType = string.IsNullOrWhiteSpace(request.ClaimType) ? "Capability" : request.ClaimType.Trim(),
                Subject = request.Subject.Trim(),
                Value = request.Value.Trim(),
                Unit = request.Unit?.Trim(),
                SourceType = string.IsNullOrWhiteSpace(request.SourceType) ? "SelfDeclared" : request.SourceType.Trim(),
                SourceName = request.SourceName?.Trim(),
                SourceReference = request.SourceReference?.Trim(),
                Status = "Submitted",
                ValidFrom = request.ValidFrom,
                ValidUntil = request.ValidUntil,
                CreatedBy = principal.Identity?.Name ?? "unknown",
                CreatedAt = DateTime.UtcNow
            };
            var organizationCode = await db.Organizations.Where(x => x.Id == organizationId.Value)
                .Select(x => x.Code).SingleAsync();
            db.EvidenceClaims.Add(claim);
            await db.SaveChangesAsync();
            db.AuditEvents.Add(new AuditEvent
            {
                EntityType = "EvidenceClaim", EntityId = claim.Id.ToString(), Action = "Created",
                Actor = claim.CreatedBy, OrganizationCode = organizationCode,
                DetailsJson = JsonSerializer.Serialize(new { claim.SupplierId, claim.ClaimType, claim.Subject }),
                OccurredAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            return (IResult)Results.Created($"/api/evidence-claims/{claim.Id}", claim);
        });

        group.MapPost("/{id:int}/reviews", async (int id, CreateReviewRequest request, ClaimsPrincipal principal, AppDb db) =>
        {
            var organizationId = await GetOrganizationIdAsync(principal, db);
            if (organizationId is null) return (IResult)Results.Forbid();
            var claim = await db.EvidenceClaims.FirstOrDefaultAsync(x => x.Id == id && x.OrganizationId == organizationId);
            if (claim is null) return (IResult)Results.NotFound();
            var allowed = new[] { "VerifiedByBuyer", "NeedsMoreInformation", "Disputed", "Rejected" };
            if (!allowed.Contains(request.Decision))
                return (IResult)Results.BadRequest(new { message = "تصمیم اعتبارسنجی معتبر نیست." });
            if (string.IsNullOrWhiteSpace(request.Scope) || request.Scope.Length > 500 || (request.Notes?.Length ?? 0) > 2000)
                return (IResult)Results.BadRequest(new { message = "محدوده اعتبارسنجی الزامی است و طول فیلدها باید مجاز باشد." });

            var reviewer = principal.Identity?.Name ?? "unknown";
            var review = new VerificationReview
            {
                ClaimId = id, Decision = request.Decision, VerificationScope = request.Scope.Trim(),
                Reviewer = reviewer, Notes = request.Notes?.Trim() ?? "", ReviewedAt = DateTime.UtcNow
            };
            claim.Status = request.Decision;
            db.VerificationReviews.Add(review);
            db.AuditEvents.Add(new AuditEvent
            {
                EntityType = "EvidenceClaim", EntityId = id.ToString(), Action = "VerificationReviewed",
                Actor = reviewer, DetailsJson = JsonSerializer.Serialize(new { request.Decision, Scope = request.Scope }),
                OccurredAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            return (IResult)Results.Created($"/api/evidence-claims/{id}/reviews/{review.Id}", review);
        });

        group.MapPost("/{id:int}/documents/metadata", async (int id, CreateDocumentMetadataRequest request, ClaimsPrincipal principal, AppDb db) =>
        {
            var organizationId = await GetOrganizationIdAsync(principal, db);
            if (organizationId is null) return (IResult)Results.Forbid();
            if (!await db.EvidenceClaims.AnyAsync(x => x.Id == id && x.OrganizationId == organizationId)) return (IResult)Results.NotFound();
            if (string.IsNullOrWhiteSpace(request.FileName) || request.FileName.Length > 255 ||
                string.IsNullOrWhiteSpace(request.StorageKey) || request.StorageKey.Length > 500 ||
                request.StorageKey.Contains("..", StringComparison.Ordinal) || Uri.TryCreate(request.StorageKey, UriKind.Absolute, out _) ||
                string.IsNullOrWhiteSpace(request.Sha256) || request.Sha256.Length != 64 ||
                !request.Sha256.All(Uri.IsHexDigit) || request.FileSizeBytes <= 0 ||
                (request.MediaType?.Length ?? 0) > 180 || (request.Issuer?.Length ?? 0) > 180 ||
                (request.ExpiresAt.HasValue && request.IssuedAt.HasValue && request.ExpiresAt < request.IssuedAt))
                return (IResult)Results.BadRequest(new { message = "نام فایل، کلید ذخیره‌سازی، SHA-256 معتبر و اندازه فایل الزامی است." });

            var document = new EvidenceDocument
            {
                ClaimId = id, OriginalFileName = request.FileName.Trim(), StorageKey = request.StorageKey.Trim(),
                Sha256 = request.Sha256.ToLowerInvariant(), MediaType = request.MediaType ?? "application/octet-stream",
                FileSizeBytes = request.FileSizeBytes, Issuer = request.Issuer?.Trim(),
                IssuedAt = request.IssuedAt, ExpiresAt = request.ExpiresAt,
                Status = "MetadataOnly",
                UploadedBy = principal.Identity?.Name ?? "unknown", CreatedAt = DateTime.UtcNow
            };
            db.EvidenceDocuments.Add(document);
            await db.SaveChangesAsync();
            db.AuditEvents.Add(new AuditEvent
            {
                EntityType = "EvidenceDocument", EntityId = document.Id.ToString(), Action = "MetadataRegistered",
                Actor = document.UploadedBy, DetailsJson = JsonSerializer.Serialize(new { document.ClaimId, document.Sha256, document.FileSizeBytes }),
                OccurredAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            return (IResult)Results.Created($"/api/evidence-claims/{id}", document);
        });

        return endpoints;
    }

    private static async Task<int?> GetOrganizationIdAsync(ClaimsPrincipal principal, AppDb db)
    {
        var userIdText = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdText, out var userId)) return null;
        return await db.UserOrganizationMemberships
            .Where(x => x.UserId == userId && x.IsActive && x.IsDefault)
            .Select(x => (int?)x.OrganizationId)
            .FirstOrDefaultAsync();
    }
}

public sealed record CreateClaimRequest(
    int SupplierId, string Subject, string Value, string? ClaimType = null, string? Unit = null,
    string? SourceType = null, string? SourceName = null, string? SourceReference = null,
    DateTime? ValidFrom = null, DateTime? ValidUntil = null);

public sealed record CreateReviewRequest(string Decision, string Scope, string? Notes = null);

public sealed record CreateDocumentMetadataRequest(
    string FileName, string StorageKey, string Sha256, long FileSizeBytes,
    string? MediaType = null, string? Issuer = null, DateTime? IssuedAt = null, DateTime? ExpiresAt = null);
