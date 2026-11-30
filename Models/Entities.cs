namespace O2Ban.ValidationWorkspace.Models;

public class AppUser { public int Id { get; set; } public string Username { get; set; } = ""; public string FullName { get; set; } = ""; public string Role { get; set; } = "کارشناس خرید"; public string OrganizationName { get; set; } = "محیط آزمایشی مستقل"; public string PasswordHash { get; set; } = ""; public bool IsActive { get; set; } = true; }
public class Company { public int Id { get; set; } public string Name { get; set; } = ""; public string Tier { get; set; } = "Tier 1"; public string City { get; set; } = ""; public string Industry { get; set; } = "قطعه‌سازی خودرو"; public string ContactName { get; set; } = ""; public string ContactRole { get; set; } = ""; public string Phone { get; set; } = ""; public string Email { get; set; } = ""; public string RelationshipStatus { get; set; } = "شناسایی‌شده"; public string Notes { get; set; } = ""; public DateTime CreatedAt { get; set; } }
public class Supplier { public int Id { get; set; } public string? NationalId { get; set; } public string Name { get; set; } = ""; public string City { get; set; } = ""; public string Capabilities { get; set; } = ""; public string Products { get; set; } = ""; public string ContactName { get; set; } = ""; public string Phone { get; set; } = ""; public string PaymentTerms { get; set; } = ""; public int LeadTimeDays { get; set; } public string EvidenceStatus { get; set; } = "اعلام‌شده"; public int InitialScore { get; set; } = 50; public string Notes { get; set; } = ""; public DateTime CreatedAt { get; set; } }
public class Product { public int Id { get; set; } public string Code { get; set; } = ""; public string Name { get; set; } = ""; public string Category { get; set; } = ""; public string Unit { get; set; } = "عدد"; public string TechnicalDescription { get; set; } = ""; public string Brand { get; set; } = ""; }
public class PurchaseRequirement { public int Id { get; set; } public DateTime RequestedDate { get; set; } public DateTime? RequiredDeliveryDate { get; set; } public string Brand { get; set; } = ""; public string Title { get; set; } = ""; public string Category { get; set; } = ""; public string Description { get; set; } = ""; public decimal Quantity { get; set; } public string Unit { get; set; } = "عدد"; public string DeliveryLocation { get; set; } = ""; public int RequiredWithinDays { get; set; } public string PaymentTerms { get; set; } = ""; public string Priority { get; set; } = "عادی"; public string Status { get; set; } = "جدید"; public string CreatedBy { get; set; } = ""; public DateTime CreatedAt { get; set; } }
public class Rfq { public int Id { get; set; } public string Code { get; set; } = ""; public string Title { get; set; } = ""; public string RequirementTitle { get; set; } = ""; public string InvitedSuppliers { get; set; } = ""; public DateTime Deadline { get; set; } public string Status { get; set; } = "در انتظار پیشنهاد"; public string CreatedBy { get; set; } = ""; public DateTime CreatedAt { get; set; } }
public class Offer { public int Id { get; set; } public string RfqCode { get; set; } = ""; public string SupplierName { get; set; } = ""; public int ProductId { get; set; } public string ProductDescription { get; set; } = ""; public string Unit { get; set; } = "عدد"; public decimal UnitPrice { get; set; } public decimal Quantity { get; set; } public int DeliveryDays { get; set; } public string PaymentTerms { get; set; } = ""; public string TechnicalFit { get; set; } = "نیازمند بررسی"; public DateTime ValidUntil { get; set; } public string Notes { get; set; } = ""; public DateTime CreatedAt { get; set; } }
public class Evidence { public int Id { get; set; } public string SupplierName { get; set; } = ""; public string Claim { get; set; } = ""; public string Source { get; set; } = "اظهار شرکت"; public string Status { get; set; } = "اعلام‌شده"; public DateTime? ReviewDate { get; set; } public string Notes { get; set; } = ""; public DateTime CreatedAt { get; set; } }
public class Feedback { public int Id { get; set; } public string Type { get; set; } = "پیشنهاد"; public string Module { get; set; } = "عمومی"; public int Rating { get; set; } = 3; public string Description { get; set; } = ""; public string UserName { get; set; } = ""; public DateTime CreatedAt { get; set; } }

public class LookupOption { public int Id { get; set; } public string Group { get; set; } = ""; public string Value { get; set; } = ""; public int SortOrder { get; set; } public bool IsActive { get; set; } = true; }

// v0.5 additive architecture foundation. Existing v0.4 entities and API contracts remain intact.
public class Organization
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string OrganizationType { get; set; } = "Buyer";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class UserOrganizationMembership
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int OrganizationId { get; set; }
    public string RoleCode { get; set; } = "Buyer";
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SupplierProduct
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public int ProductId { get; set; }
    public string RelationshipType { get; set; } = "CanSupply";
    public string Notes { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SupplierCapability
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public string CapabilityType { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Value { get; set; }
    public string? Unit { get; set; }
    public string? Notes { get; set; }
    public DateTime? ValidUntil { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class EvidenceClaim
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public int? OrganizationId { get; set; }
    public int? LegacyEvidenceId { get; set; }
    public string ClaimType { get; set; } = "Capability";
    public string Subject { get; set; } = "";
    public string Value { get; set; } = "";
    public string? Unit { get; set; }
    public string SourceType { get; set; } = "SelfDeclared";
    public string? SourceName { get; set; }
    public string? SourceReference { get; set; }
    public string Status { get; set; } = "Submitted";
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidUntil { get; set; }
    public int RevisionNumber { get; set; } = 1;
    public int? PreviousClaimId { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class EvidenceDocument
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public string OriginalFileName { get; set; } = "";
    public string StorageKey { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public string MediaType { get; set; } = "application/octet-stream";
    public long FileSizeBytes { get; set; }
    public string? Issuer { get; set; }
    public DateTime? IssuedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string Status { get; set; } = "MetadataOnly";
    public string UploadedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class VerificationReview
{
    public int Id { get; set; }
    public int ClaimId { get; set; }
    public string Decision { get; set; } = "NeedsMoreInformation";
    public string VerificationScope { get; set; } = "";
    public string Reviewer { get; set; } = "";
    public string Notes { get; set; } = "";
    public DateTime ReviewedAt { get; set; } = DateTime.UtcNow;
}

public class AuditEvent
{
    public long Id { get; set; }
    public string EntityType { get; set; } = "";
    public string EntityId { get; set; } = "";
    public string Action { get; set; } = "";
    public string Actor { get; set; } = "";
    public string? OrganizationCode { get; set; }
    public string? DetailsJson { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}


// Only completed and confirmed purchases are stored here; offers never become purchase history implicitly.
public class PurchaseHistory
{
    public long Id { get; set; }
    public int ProductId { get; set; }
    public int SupplierId { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "عدد";
    public string Currency { get; set; } = "IRR";
    public DateTime PurchasedAt { get; set; }
    public string ConfirmationReference { get; set; } = "";
    public string ConfirmedBy { get; set; } = "";
    public DateTime ConfirmedAt { get; set; } = DateTime.UtcNow;
}
