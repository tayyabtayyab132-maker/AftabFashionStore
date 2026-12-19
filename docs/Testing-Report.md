# Testing Report — Aftab Fashion Store

## Automated tests (xUnit)

Run: `dotnet test AftabFashionStore.sln`
Location: `tests/AftabFashionStore.Tests/StoreLogicTests.cs`
These run in the GitHub Actions pipeline on every push.

| # | Test | Expected result |
|---|------|-----------------|
| A1 | Cart subtotal = Σ price × quantity | 2×1000 + 3×500 = 3500 |
| A2 | Delivery fee below Rs. 5,000 | Rs. 250 charged; total includes fee |
| A3 | Delivery fee at/above Rs. 5,000 | Free (Rs. 0) |
| A4 | Stock validation (`CanFulfill`) | qty ≤ stock passes; qty > stock / 0 / negative fails |
| A5 | Order number format | `AFS-YYYYMMDD-XXXXXX` |
| A6 | Variant line parsing `Size\|Colour\|Stock` | Parses valid lines, ignores bad lines, bad stock → 0 |

## Manual functional tests

| # | Area | Steps | Expected result |
|---|------|-------|-----------------|
| F1 | Registration | Register with valid data | Account created, auto-login, Customer role, empty cart |
| F2 | Login (Admin) | Login `admin@aftabfashion.local` | Redirected to Admin Dashboard |
| F3 | Login (Customer) | Login `customer@demo.local` | Redirected to Shop |
| F4 | Product create | Admin → Products → Add, upload image, variants `M\|Black\|10` | Product appears in shop with image + variant |
| F5 | Product update/delete | Edit price/stock; delete a product | Shop reflects changes; deleted product gone |
| F6 | Category CRUD | Add/edit category; delete category with products | Delete blocked with message until products removed |
| F7 | Search/filter/sort | Search "kurti", filter Women, sort price low→high | Only matching products, correct order |
| F8 | Product details | Open product, choose variant | Variants, stock, reviews, related products shown |
| F9 | Cart | Add 2 variants, change quantity, remove item | Subtotal/total update; delivery free ≥ Rs. 5,000 |
| F10 | Checkout COD | Checkout with saved address, place order | Unique order number, stock reduced, cart cleared |
| F11 | Checkout new address | Place order with new address + save | Address saved and used for delivery |
| F12 | Order tracking | My Orders → Details | Status timeline, items, totals, payment status |
| F13 | Cancel order | Cancel a Pending order | Status Cancelled, stock restored |
| F14 | Admin order update | Admin → Orders → Manage, set Shipped + Paid | Customer sees new status/payment |
| F15 | Reviews | Review a purchased product; try reviewing non-purchased | First succeeds; second blocked with message |
| F16 | Admin dashboard | Open dashboard after orders | Customers/products/orders/sales/pending counts correct |
| F17 | Reports | Admin → Reports | Product-wise sales + status report match orders |
| F18 | Profile | Edit name/phone, change password, address CRUD | Changes saved; new password works |

## Validation tests

| # | Case | Expected result |
|---|------|-----------------|
| V1 | Empty registration form | Field errors shown, no account created |
| V2 | Invalid email format | "not a valid e-mail" error (client + server) |
| V3 | Weak password (<8, no uppercase/digit) | Identity password errors shown |
| V4 | Confirm password mismatch | "Passwords do not match" |
| V5 | Negative / zero product price | Range validation error |
| V6 | Cart quantity > stock | Error message with available quantity |
| V7 | Checkout with empty cart | Redirected to shop with message |
| V8 | Checkout without address | Error asking for delivery address |
| V9 | Review rating outside 1–5 / empty comment | Validation error |

## Security tests

| # | Case | Expected result |
|---|------|-----------------|
| S1 | Open `/Admin/Dashboard` as guest | Redirected to Login |
| S2 | Open `/Admin/Dashboard` as Customer | Access Denied page |
| S3 | Wrong password 5 times | Account locked for 10 minutes |
| S4 | Password storage | Only Identity hash in `AspNetUsers.PasswordHash` |
| S5 | Secrets in repo | No passwords/connection secrets committed; Docker password via env var |
| S6 | Card details | Never asked or stored (COD only) |

## Database tests

| # | Case | Expected result |
|---|------|-----------------|
| D1 | First run (empty DB) | Migrations apply, tables + seed data created |
| D2 | Foreign keys | Order/cart/review rows always reference valid parents |
| D3 | Unique indexes | Duplicate category name / order number / second review rejected |
| D4 | Stock integrity | Order reduces variant stock; cancel restores it |
| D5 | Price snapshot | Changing product price does not change old order totals |

## Deployment tests

| # | Case | Expected result |
|---|------|-----------------|
| P1 | `docker compose up --build` | DB healthy, web on http://localhost:8080, seeded |
| P2 | GitHub Actions push to main | Restore/build/test/docker-build jobs green |
| P3 | GHCR image | `ghcr.io/<owner>/aftab-fashion-store:latest` published |
| P4 | Run published image on a Docker host | App starts, migrates, serves shop + admin |
