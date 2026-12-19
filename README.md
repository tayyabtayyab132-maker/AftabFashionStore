# Aftab Fashion Store

A complete, database-driven **e-commerce web application** for a fashion and clothing
store, built as a semester project with **ASP.NET Core MVC 10**, **C#**, **SQL Server**,
**Entity Framework Core (Code-First + Migrations)**, **Docker**, and a
**GitHub Actions CI/CD pipeline**.

> **Roman Urdu summary:** Ye Aftab Fashion Store ka complete semester project hai.
> Visual Studio Community 2026 mein solution kholo, F5 dabao — database khud ban
> jayega aur demo products bhi aa jayenge. Admin aur customer ke demo logins neeche
> diye hain. Azure deployment nahi hai (account nahi hai), is liye deployment
> Docker image ke through hai: GitHub Actions har push par build + test karta hai
> aur Docker image GHCR par publish kar deta hai, phir kisi bhi Docker host par
> `docker compose up` se live ho jata hai.

## Features (all 12 assignment modules)

| # | Module | Where |
|---|--------|-------|
| 1 | Registration, login/logout, secure hashed passwords, validation, Admin + Customer roles | `AccountController`, ASP.NET Core Identity |
| 2 | Profile view/update, contact details, change password, delivery addresses CRUD | `ProfileController` |
| 3 | Product add/update/delete, image upload, price, stock & availability | `AdminController` (Products) |
| 4 | Category create/update/delete, products by category | `AdminController`, `ShopController` |
| 5 | Browse, product details, search by name, category filter, price sort, availability badges | `ShopController` |
| 6 | Cart add/remove/update quantity, subtotal & total, stock validation | `CartController` |
| 7 | Orders with unique order numbers, details, history, status tracking, admin status updates (Pending → Delivered / Cancelled) | `OrdersController`, `AdminController` |
| 8 | Checkout, address selection, order summary, final payable, **Cash on Delivery**, payment status | `CheckoutController` |
| 9 | Admin dashboard: total customers/products/orders/sales, pending orders, manage everything | `AdminController.Dashboard` |
| 10 | Inventory: stock reduced on order, over-ordering prevented, stock restored on cancel | Checkout / Orders / Admin |
| 11 | Reviews & ratings (purchased products only), display, admin moderation | `ReviewsController`, Admin Reviews |
| 12 | Reports: customer order history/details, sales report, product-wise sales, order-status report | Admin Reports, My Orders |

**Fashion-specific touch:** every product has **size/colour variants**
(`ProductVariant`), each with its own stock. Customers pick a variant on the
product page; cart and orders are per-variant.

## Demo logins (seeded automatically)

| Role | Email | Password |
|------|-------|----------|
| Admin | `admin@aftabfashion.local` | `Admin@123` |
| Customer | `customer@demo.local` | `Customer@123` |

⚠️ **Change these passwords** (Profile → Change Password) before showing the
project anywhere public, and never reuse them on a real site.

Seed data also includes 4 categories (Men, Women, Shoes, Accessories) and
12 products with size/colour variants and local product images.

## Run it in Visual Studio Community 2026 (easiest)

1. Unzip the project and open **`AftabFashionStore.sln`** in Visual Studio.
2. Wait for NuGet restore to finish (bottom status bar).
3. Make sure **SQL Server LocalDB** is installed (it comes with the
   "ASP.NET and web development" workload; or install SQL Server Express — see below).
4. Press **F5** (or the green ▶ button). The browser opens at
   `https://localhost:7080` (or `http://localhost:5080`).
5. On first run the app **creates the database, applies EF Core migrations and
   seeds demo data automatically** — no manual steps.
6. Login as Admin to see the dashboard, or as Customer to shop and place a
   Cash-on-Delivery order.

Default connection string (`src/AftabFashionStore/appsettings.json`) uses LocalDB:

```
Server=(localdb)\MSSQLLocalDB;Database=AftabFashionStoreDb;Trusted_Connection=True;...
```

**Using SQL Server Express instead:** change it to e.g.
`Server=.\SQLEXPRESS;Database=AftabFashionStoreDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true`

**Troubleshooting:** if the home page errors about the database, LocalDB is
probably not installed/running. Install "SQL Server Express LocalDB" from the
Visual Studio Installer (Individual components), or use Docker below. The app
logs the exact database error in the Output window.

## Run it with Docker (app + SQL Server)

Requirements: Docker Desktop.

```bash
docker compose up --build
```

Then open **http://localhost:8080**. SQL Server 2022 runs in its own container
with a named volume and healthcheck; the web app waits for the database, then
migrates + seeds automatically. Stop with `docker compose down`
(add `-v` only if you also want to delete the database volume).

The compose file contains a **local-dev-only** SA password default. Override it
with a real secret anywhere else:

```bash
# PowerShell:  $env:MSSQL_SA_PASSWORD = "YourStrong#Password1"
# bash:        export MSSQL_SA_PASSWORD="YourStrong#Password1"
docker compose up --build
```

## Tests

```bash
dotnet test AftabFashionStore.sln
```

xUnit tests cover cart subtotal/total, delivery-fee rules, stock validation,
order-number format and variant-line parsing (`Services/StoreLogic.cs`).

## Push to GitHub (step by step)

1. Create a new **empty** repository on GitHub (no README/.gitignore — this
   project already has them), e.g. `AftabFashionStore`.
2. In the project folder:
   ```bash
   git init
   git add .
   git commit -m "Initial ASP.NET Core MVC e-commerce project"
   git branch -M main
   git remote add origin https://github.com/YOUR-USERNAME/AftabFashionStore.git
   git push -u origin main
   ```
3. Keep committing after each feature with meaningful messages, e.g.
   `Add shopping cart`, `Add checkout with cash on delivery`,
   `Add Dockerfile and docker-compose`, `Add GitHub Actions CI/CD pipeline`.
   (One single final commit is **not** acceptable for the assignment.)

## CI/CD pipeline (GitHub Actions)

File: `.github/workflows/ci-cd.yml`. On every push / pull request to `main`:

1. **build-and-test** — checkout → install .NET 10 SDK → `dotnet restore` →
   `dotnet build -c Release` → `dotnet test` → `docker build` verification.
2. **publish-image** (main branch only) — builds the Docker image and pushes it
   to **GitHub Container Registry**: `ghcr.io/<your-username>/aftab-fashion-store:latest`
   (uses the built-in `GITHUB_TOKEN`, no extra secrets needed).
3. **deploy** (main branch only) — documents deployment to any Docker host:
   copy `docker-compose.yml`, point `image:` at the GHCR image, set a strong
   `MSSQL_SA_PASSWORD`, then `docker compose pull && docker compose up -d`.

There is **no Azure deployment** in this project (no Azure account available),
so nothing here pretends to deploy to Azure. The Docker image is the deployable
unit and runs on any VPS/university/home server with Docker.

## Project structure

```
AftabFashionStore/
├── AftabFashionStore.sln
├── Dockerfile                  # multi-stage .NET 10 build
├── docker-compose.yml          # web + SQL Server 2022
├── .github/workflows/ci-cd.yml # CI/CD pipeline
├── docs/
│   ├── ER-Diagram.md           # database design (Mermaid)
│   ├── Testing-Report.md       # test cases
│   └── Viva-Guide.md           # explain-it-yourself guide (Roman Urdu + English)
├── src/AftabFashionStore/
│   ├── Controllers/            # Home, Shop, Account, Profile, Cart,
│   │                           # Checkout, Orders, Reviews, Admin
│   ├── Models/                 # entities + enums
│   ├── ViewModels/             # form/report models
│   ├── Data/                   # DbContext, seed data, Migrations/
│   ├── Services/StoreLogic.cs  # pure business rules (unit-tested)
│   ├── Views/                  # Razor views (storefront + admin)
│   └── wwwroot/                # css, js, product images, uploads
└── tests/AftabFashionStore.Tests/   # xUnit tests
```

## Tech stack

HTML5 · CSS3 · JavaScript · Bootstrap 5 · C# · ASP.NET Core MVC 10 ·
SQL Server · Entity Framework Core 10 (Code-First, migrations included) ·
ASP.NET Core Identity · Docker · GitHub Actions · xUnit

## Security notes

- Passwords are hashed by ASP.NET Core Identity; accounts lock after 5 failed logins.
- No card details are collected or stored — Cash on Delivery only.
- `appsettings.json` contains only a local LocalDB trusted connection.
  Docker/production passwords come from environment variables.
- Admin pages are protected with `[Authorize(Roles = "Admin")]`.
