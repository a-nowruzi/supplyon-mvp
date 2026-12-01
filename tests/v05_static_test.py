#!/usr/bin/env python3
"""Static checks for the additive v0.5 foundation; does not replace runtime tests."""
from pathlib import Path
import json

root = Path(__file__).resolve().parents[1]
entities = (root / "Models/Entities.cs").read_text(encoding="utf-8")
appdb = (root / "Data/AppDb.cs").read_text(encoding="utf-8")
initializer = (root / "Data/V05SchemaInitializer.cs").read_text(encoding="utf-8")
endpoints = (root / "Api/EvidenceEndpoints.cs").read_text(encoding="utf-8")
program = (root / "Program.cs").read_text(encoding="utf-8")
migration = (root / "Database/Migrations/V0.5.0__additive_intelligence_foundation.sql").read_text(encoding="utf-8")
migration_051 = (root / "Database/Migrations/V0.5.1__procurement_request_and_purchase_history.sql").read_text(encoding="utf-8")
compose = (root / "docker-compose.yml").read_text(encoding="utf-8")
env_example = (root / ".env.example").read_text(encoding="utf-8")
settings = json.loads((root / "appsettings.json").read_text(encoding="utf-8"))

for entity in ("Organization", "UserOrganizationMembership", "SupplierProduct", "SupplierCapability",
               "EvidenceClaim", "EvidenceDocument", "VerificationReview", "AuditEvent"):
    assert f"class {entity}" in entities, entity
    assert f"DbSet<{entity}>" in appdb, entity
for table in ("Organizations", "UserOrganizationMemberships", "SupplierProducts", "SupplierCapabilities",
              "EvidenceClaims", "EvidenceDocuments", "VerificationReviews", "AuditEvents", "SchemaVersions"):
    assert f"`{table}`" in initializer, table
    assert f"`{table}`" in migration, table
assert "LegacyImported" in initializer
assert "Evidence" in initializer
assert "GetOrganizationIdAsync" in endpoints
assert "MapEvidenceEndpoints" in program
assert settings["DemoData"]["Enabled"] is False
assert "O2BAN_DEMO_DATA_ENABLED=false" in env_example
assert 'O2BAN_DEMO_DATA_ENABLED:-false' in compose
assert "DROP TABLE" not in migration.upper()
assert "DROP COLUMN" not in migration.upper()
# v0.5.1 procurement-feedback checks
assert "class PurchaseHistory" in entities
assert "DbSet<PurchaseHistory>" in appdb
assert "Phone" in entities and "RequiredDeliveryDate" in entities and "RequestedDate" in entities
assert "ProductDescription" in entities and "ProductId" in entities
assert "PurchaseHistory" in initializer and "0.5.1" in initializer
assert "latestPurchasePrice" in program and "OrderByDescending(x => x.PurchasedAt)" in program
assert 'MapPost("/purchase-history"' in program
assert "data-purchase" in (root / "wwwroot/app.js").read_text(encoding="utf-8")
assert "آخرین قیمت خرید قطعی" in (root / "wwwroot/app.js").read_text(encoding="utf-8")
assert "PurchaseHistory" in migration_051 and "ProductId" in migration_051
assert "schemaVersion = \"0.5.2\"" in program
print("v0.5 baseline compatibility checks: PASS")
