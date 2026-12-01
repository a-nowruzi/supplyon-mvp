from pathlib import Path
root = Path(__file__).resolve().parents[1]
program = (root / "Program.cs").read_text(encoding="utf-8")
entities = (root / "Models/Entities.cs").read_text(encoding="utf-8")
initializer = (root / "Data/V05SchemaInitializer.cs").read_text(encoding="utf-8")
ui = (root / "wwwroot/app.js").read_text(encoding="utf-8")
migration = (root / "Database/Migrations/V0.5.2__unified_procurement_feedback.sql").read_text(encoding="utf-8")
assert "public string Phone { get; set; }" in entities
assert "public DateTime RequestedDate" in entities and "public DateTime? RequiredDeliveryDate" in entities
assert "public string Brand" in entities
assert "public decimal Quantity" in entities and "public string Currency" in entities
assert 'api.MapPost("/purchase-history"' in program
assert 'api.MapGet("/products/{productId:int}/last-purchase"' in program
assert 'x.Currency == "IRR"' in program
assert "productIds.Contains(x.ProductId)" not in program
assert "db.Offers.Any(o => o.ProductId == x.ProductId)" in program
assert 'x.Unit, x.Currency' in program
assert 'schemaVersion = "0.5.2"' in program
assert "PurchaseHistories" in initializer and "PurchaseHistory" in initializer
assert "ALTER TABLE `Requirements` ADD COLUMN IF NOT EXISTS `Brand`" in initializer
assert "شماره تماس تأمین‌کننده" in ui
assert "برند موردنظر" in ui
assert "ثبت سابقه خرید قطعی" in ui
assert "سابقه خرید ندارد" in ui
assert "CREATE TABLE IF NOT EXISTS `PurchaseHistory`" in migration
assert "`ConfirmationReference`" in migration and "`Quantity`" in migration
print("v0.5.2 unified procurement checks: PASS")
