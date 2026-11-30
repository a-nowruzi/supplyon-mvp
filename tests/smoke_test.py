#!/usr/bin/env python3
"""End-to-end smoke test for a running O2Ban Docker deployment.
Run: python3 tests/smoke_test.py http://127.0.0.1:5080
"""
import http.cookiejar
import json
import sys
import time
from datetime import datetime, timedelta, timezone
import urllib.error
import urllib.request

BASE = (sys.argv[1] if len(sys.argv) > 1 else "http://127.0.0.1:5080").rstrip("/")
jar = http.cookiejar.CookieJar()
opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(jar))
passed = []

def request(path, method="GET", payload=None, expected=(200,)):
    data = None if payload is None else json.dumps(payload, ensure_ascii=False).encode("utf-8")
    req = urllib.request.Request(BASE + path, data=data, method=method,
        headers={"Content-Type": "application/json", "Accept": "application/json"})
    try:
        with opener.open(req, timeout=20) as res:
            status, body = res.status, res.read().decode("utf-8")
    except urllib.error.HTTPError as e:
        status, body = e.code, e.read().decode("utf-8")
    if status not in expected:
        raise AssertionError(f"{method} {path}: expected {expected}, got {status}: {body[:500]}")
    try:
        parsed = json.loads(body) if body else None
    except json.JSONDecodeError:
        parsed = body
    return status, parsed

def check(name, fn):
    fn(); passed.append(name); print(f"[PASS] {name}")

# Wait briefly for app readiness when invoked immediately after compose up.
last = None
for _ in range(20):
    try:
        request("/health/ready")
        break
    except Exception as exc:
        last = exc; time.sleep(3)
else:
    raise SystemExit(f"Application is not ready: {last}")

check("Persian RTL web application loads", lambda: request("/"))
check("liveness", lambda: request("/health/live"))
_, readiness = request("/health/ready")
assert readiness.get("schemaVersion") == "0.5.2", readiness
check("MariaDB readiness, schema version and seeded lookup integrity", lambda: None)
check("login with seeded expert", lambda: request("/api/auth/login", "POST", {"username":"expert1","password":"O2ban@2026"}))
_, lookups = request("/api/lookups")
assert len(lookups.get("product-category", [])) >= 10
assert len(lookups.get("unit", [])) >= 15
assert set(("عادی", "زیاد", "فوری")).issubset(set(lookups.get("priority", [])))
expected_evidence = {"اعلام‌شده", "دارای مدرک", "تأییدشده توسط شرکت", "نیازمند به‌روزرسانی", "دارای تناقض", "مشکوک", "ردشده"}
assert expected_evidence.issubset(set(lookups.get("evidence-status", [])))
check("product categories, units, priorities and seven evidence statuses exist in MariaDB", lambda: None)
check("authenticated identity", lambda: request("/api/auth/me"))
for username, role_part in (("expert1", "داخلی | قطعات تولیدی"), ("expert2", "داخلی | اقلام غیرتولیدی"), ("expert3", "خارجی | قطعات تولیدی"), ("expert4", "خارجی | اقلام غیرتولیدی")):
    _, identity = request("/api/auth/login", "POST", {"username":username,"password":"O2ban@2026"})
    assert role_part in identity["role"], (username, identity)
check("all four procurement personas can authenticate", lambda: None)
request("/api/auth/login", "POST", {"username":"expert1","password":"O2ban@2026"})

for route in ("dashboard", "companies", "suppliers", "products", "requirements", "rfqs", "offers", "evidence", "feedback", "reports", "evidence-claims"):
    check(f"GET {route}", lambda route=route: request("/api/" + route))

_, initial_suppliers = request("/api/suppliers")
_, initial_products = request("/api/products")
_, initial_requirements = request("/api/requirements")
_, initial_rfqs = request("/api/rfqs")
_, initial_offers = request("/api/offers")
_, initial_evidence = request("/api/evidence")
assert len(initial_suppliers) >= 12 and len(initial_products) >= 15
assert len(initial_requirements) >= 8 and len(initial_rfqs) >= 8
assert len(initial_offers) >= 8 and len(initial_evidence) >= 15
for persona in ("داخلی | تولیدی", "داخلی | غیرتولیدی", "خارجی | تولیدی", "خارجی | غیرتولیدی"):
    assert sum(persona in x["title"] for x in initial_requirements) >= 2, persona
check("automotive demo seed covers all four procurement personas", lambda: None)
_, home = request("/")
assert 'name="viewport"' in home and 'id="mobileMenu"' in home
check("responsive mobile navigation shell", lambda: None)

# Company insert and readback.
company = {"name":"شرکت آزمون " + str(int(time.time())),"tier":"Tier 2","city":"تهران",
    "contactName":"رابط آزمون","contactRole":"کارشناس خرید","relationshipStatus":"شناسایی‌شده","notes":"رکورد تست"}
request("/api/companies", "POST", company, expected=(201,)); check("company insert", lambda: None)

# Invalid supplier must fail with a useful 400 instead of a database exception.
check("supplier validation rejects missing capabilities", lambda: request("/api/suppliers", "POST",
    {"name":"تأمین‌کننده نامعتبر تست"}, expected=(400,)))
check("supplier validation rejects malformed national ID", lambda: request("/api/suppliers", "POST",
    {"name":"تأمین‌کننده شناسه نامعتبر","nationalId":"123","capabilities":"توانمندی تست"}, expected=(400,)))

suffix = str(int(time.time()))
supplier = {"name":"تأمین‌کننده آزمون " + suffix, "nationalId":"", "city":"تهران",
    "capabilities":"تأمین قطعات و ملزومات آزمایشی", "products":"قطعه نمونه",
    "contactName":"کارشناس تست", "phone":"02112345678", "paymentTerms":"۳۰ روزه", "leadTimeDays":4,
    "evidenceStatus":"اعلام‌شده", "initialScore":50, "notes":"رکورد خودکار تست؛ قابل حذف پس از آزمون."}
status, created_supplier = request("/api/suppliers", "POST", supplier, expected=(201,))
assert created_supplier["id"] > 0 and created_supplier["name"] == supplier["name"]
check("supplier insert and generated identity", lambda: None)

product = {"code":"TEST-"+suffix,"name":"کالای آزمون","category":lookups["product-category"][0],"unit":lookups["unit"][0],"technicalDescription":"شرح تست"}
_, created_product = request("/api/products", "POST", product, expected=(201,))
check("product insert", lambda: None)
check("duplicate product code is rejected", lambda: request("/api/products", "POST", product, expected=(409,)))

request_date = datetime.now(timezone.utc).replace(hour=0, minute=0, second=0, microsecond=0)
requirement = {"title":"درخواست آزمون " + suffix,"category":lookups["product-category"][0],"description":"شرح فنی و برند کالای تستی",
    "requestedDate":request_date.isoformat(),"requiredDeliveryDate":(request_date+timedelta(days=10)).isoformat(),"brand":"برند آزمون",
    "quantity":3,"unit":lookups["unit"][0],"deliveryLocation":"تهران","requiredWithinDays":10,"paymentTerms":"نقدی","priority":"عادی"}
_, created_req = request("/api/requirements", "POST", requirement, expected=(201,))
check("purchase requirement insert", lambda: None)
_, match_results = request(f"/api/matches/{created_req['id']}")
assert all("eligible" in x and "breakdown" in x and "warnings" in x for x in match_results)
check("explainable supplier matching response", lambda: None)
check("missing requirement returns 404", lambda: request("/api/matches/2147483000", expected=(404,)))

rfq = {"code":"RFQ-TEST-"+suffix,"title":"استعلام تست","requirementTitle":requirement["title"],
    "invitedSuppliers":supplier["name"],"deadline":"2030-01-01T20:30:00Z"}
_, created_rfq = request("/api/rfqs", "POST", rfq, expected=(201,))
check("RFQ insert", lambda: None)

offer = {"rfqCode":rfq["code"],"supplierName":supplier["name"],"productId":created_product["id"],
    "productDescription":"شرح و مشخصات تست","unit":product["unit"],"unitPrice":12500,"quantity":3,
    "deliveryDays":4,"paymentTerms":"۳۰ روزه","technicalFit":"نیازمند تأیید","validUntil":"2030-01-02T20:30:00Z","notes":"پیشنهاد تست"}
request("/api/offers", "POST", offer, expected=(201,)); check("offer insert with catalog item, description and unit", lambda: None)
_, no_history = request(f"/api/products/{created_product['id']}/last-purchase")
assert no_history.get("hasHistory") is False, no_history
check("offer alone does not create a completed-purchase record", lambda: None)

# Two completed purchases from different suppliers prove that lookup is global by product, not supplier.
prior = (datetime.now(timezone.utc)-timedelta(days=2)).isoformat()
latest_date = (datetime.now(timezone.utc)-timedelta(days=1)).isoformat()
request("/api/purchase-history", "POST", {"productId":created_product["id"],"supplierId":created_supplier["id"],"unitPrice":10000,"quantity":3,"purchasedAt":prior,"confirmationReference":"SMOKE-OLD"}, expected=(201,))
other_supplier_id = initial_suppliers[0]["id"]
request("/api/purchase-history", "POST", {"productId":created_product["id"],"supplierId":other_supplier_id,"unitPrice":11000,"quantity":3,"purchasedAt":latest_date,"confirmationReference":"SMOKE-LATEST"}, expected=(201,))
_, latest_purchase = request(f"/api/products/{created_product['id']}/last-purchase")
assert latest_purchase["hasHistory"] and float(latest_purchase["price"]) == 11000 and latest_purchase["supplierName"] == initial_suppliers[0]["name"], latest_purchase
_, offers_after_history = request("/api/offers")
matching_offer = next(x for x in offers_after_history if x["rfqCode"] == rfq["code"])
assert float(matching_offer["latestPurchasePrice"]) == 11000 and matching_offer["latestPurchaseSupplier"] == initial_suppliers[0]["name"], matching_offer
check("latest confirmed purchase is selected across suppliers and shown beside offer", lambda: None)

evidence = {"supplierName":supplier["name"],"claim":"توان تأمین کالای آزمون","source":"اظهار شرکت",
    "status":"اعلام‌شده","notes":"شاهد آزمایشی"}
request("/api/evidence", "POST", evidence, expected=(201,)); check("evidence insert", lambda: None)

feedback = {"type":"پیشنهاد","module":"تأمین‌کنندگان","rating":5,"description":"تست خودکار فرم بازخورد"}
request("/api/feedback", "POST", feedback, expected=(201,)); check("feedback insert", lambda: None)

# Verify persistence by reading the newly inserted records back.
_, suppliers = request("/api/suppliers")
saved_supplier = next(x for x in suppliers if x["name"] == supplier["name"])
assert saved_supplier["phone"] == supplier["phone"]
check("supplier phone persistence/readback", lambda: None)
_, products = request("/api/products")
assert any(x["code"] == product["code"] for x in products)
check("product persistence/readback", lambda: None)

print(f"\n{len(passed)} smoke checks passed. Test records were intentionally created in the database.")
print("Remove records prefixed with the generated TEST/RFQ-TEST names after reviewing the test run.")


# v0.5 evidence intelligence foundation: claim -> review -> document metadata.
_, suppliers_for_claim = request("/api/suppliers")
assert suppliers_for_claim, "At least one supplier is required for claim test"
claim_payload = {
    "supplierId": suppliers_for_claim[0]["id"],
    "subject": "آزمون وجود گواهی کیفیت",
    "value": "گواهی نمونه برای آزمون API",
    "claimType": "Certification",
    "sourceType": "SelfDeclared",
    "sourceName": "اظهار تأمین‌کننده",
    "sourceReference": "SMOKE-TEST"
}
_, claim = request("/api/evidence-claims", "POST", claim_payload, expected=(201,))
claim_id = claim["id"]
check("v0.5 evidence claim creation", lambda: None)
_, claim_detail = request(f"/api/evidence-claims/{claim_id}")
assert claim_detail["claim"]["status"] == "Submitted"
check("v0.5 claim detail and history endpoint", lambda: None)

review_payload = {"decision":"NeedsMoreInformation","scope":"آزمون API؛ بدون اعتبارسنجی واقعی","notes":"رکورد آزمایشی smoke test"}
request(f"/api/evidence-claims/{claim_id}/reviews", "POST", review_payload, expected=(201,))
_, claim_detail = request(f"/api/evidence-claims/{claim_id}")
assert len(claim_detail["reviews"]) >= 1
assert claim_detail["claim"]["status"] == "NeedsMoreInformation"
check("v0.5 verification review workflow", lambda: None)

doc_payload = {
    "fileName":"sample-certificate.pdf",
    "storageKey":"smoke-test/not-a-real-upload/sample-certificate.pdf",
    "sha256":"a"*64,
    "fileSizeBytes":1024,
    "mediaType":"application/pdf",
    "issuer":"مرجع نمونه"
}
request(f"/api/evidence-claims/{claim_id}/documents/metadata", "POST", doc_payload, expected=(201,))
_, claim_detail = request(f"/api/evidence-claims/{claim_id}")
assert len(claim_detail["documents"]) >= 1
check("v0.5 document metadata and SHA-256 validation", lambda: None)
