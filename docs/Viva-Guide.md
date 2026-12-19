# Viva Guide — Project Samjho, Phir Explain Karo

Ye guide is liye hai taake aap har hissa **khud explain** kar saken aur demo ke
doran choti change bhi kar saken. Har section: pehle Roman Urdu mein simple
samajh, phir English line jo viva mein bol sakte ho.

---

## 1. Project kya hai?
**Roman Urdu:** Ye "Aftab Fashion Store" hai — fashion/clothing ki e-commerce
website. Customer register karke products dekhta hai, size/colour choose karke
cart mein dalta hai, Cash on Delivery par order karta hai aur order track karta
hai. Admin dashboard se products, categories, orders, customers, reviews aur
sales reports manage karta hai.

**English:** "It is a database-driven e-commerce web application for a fashion
store, built with ASP.NET Core MVC 10, SQL Server and EF Core, containerized
with Docker and built/tested/published through GitHub Actions CI/CD."

## 2. MVC architecture
- **Model** (`Models/`) — database tables ki C# classes: Product, Order, Cart…
- **View** (`Views/`) — Razor pages jo user ko dikhti hain (HTML + Bootstrap).
- **Controller** (`Controllers/`) — beech wala logic: request leta hai, database
  se data lata hai, sahi View ko deta hai.
- **ViewModel** (`ViewModels/`) — form ke liye alag class, taake database model
  seedha form se bind na ho (security + validation).
- **Dependency Injection** — `Program.cs` mein DbContext aur Identity register
  hote hain; controllers constructor mein mangte hain. Khud `new` nahi karte.

**English:** "Controllers handle requests, Models represent data, Views render
UI, and services like DbContext are injected through dependency injection."

## 3. Database aur EF Core Code-First
- Pehle C# classes (entities) likhi, phir `ApplicationDbContext` mein DbSets
  aur relationships (Fluent API) define ki.
- **Migration** = database schema ki version history. `Data/Migrations/` mein
  `InitialCreate` migration hai jo saari tables banati hai.
- App start par `Database.MigrateAsync()` chalti hai, is liye pehli dafa F5
  dabane se database khud ban jata hai. Phir `DbInitializer` roles, demo users,
  categories aur 12 products seed karta hai.
- Nayi field add karni ho to: model change → Package Manager Console mein
  `Add-Migration Naam` → app run (migration khud apply ho jayegi).

**English:** "We used EF Core Code-First: entities first, then migrations
generate the SQL Server schema. Migrations are applied automatically on startup."

## 4. Authentication aur roles
- **ASP.NET Core Identity** use hua hai: password kabhi plain text mein save
  nahi hota, hash hota hai. 5 ghalat attempts par account 10 minute lock.
- Do roles: **Admin** aur **Customer**. Register hone wala hamesha Customer.
- Admin pages par `[Authorize(Roles = "Admin")]` hai — customer ya guest
  khole to Login/Access Denied.
- `ApplicationUser` IdentityUser se inherit karta hai, usmein FullName add hai.

**English:** "Identity handles secure password hashing and role-based
authorization; admin controllers require the Admin role."

## 5. Cart, checkout, inventory (sab se important logic)
- Cart database mein save hota hai (har customer ka ek cart), session mein nahi.
- Cart item **variant** (size/colour) se link hai, sirf product se nahi.
- Add/update/checkout — teeno jagah stock check hota hai
  (`StoreLogic.CanFulfill`), taake zyada order na ho jaye.
- Order place hote hi: unique order number banta hai (`AFS-20261216-XXXXXX`),
  har variant ka stock kam hota hai, cart khali ho jata hai, Payment record
  Cash on Delivery + Pending status ke saath banta hai. Ye sab ek
  **database transaction** mein hota hai — beech mein error aaye to rollback.
- Order cancel ho to stock wapas barh jata hai.
- Delivery fee: Rs. 5,000 se kam par Rs. 250, us se zyada par free.
  Ye rules `Services/StoreLogic.cs` mein hain aur unit tests se verified hain.

**English:** "Checkout validates stock, reduces inventory, creates the order
and a COD payment record inside one transaction; cancelling restores stock."

## 6. Reviews
- Sirf wohi customer review de sakta hai jis ne product **khareeda** ho
  (order items mein check hota hai, cancelled orders count nahi hote).
- Ek customer ek product ka ek hi review — database unique index bhi hai.
- Admin inappropriate review delete kar sakta hai (moderation).

## 7. Admin dashboard aur reports
- Dashboard: total customers/products/orders/sales, pending orders, low stock.
- Reports: product-wise sales (GROUP BY product), order-status report,
  average order value. Cancelled orders sales mein count nahi hote.

## 8. Docker
- `Dockerfile` **multi-stage** hai: pehle SDK image mein build/publish, phir
  choti runtime image mein sirf published app. Final image halki aur safe hai,
  non-root user se chalti hai, port 8080.
- `docker-compose.yml` do services chalata hai: `web` (app) aur `db`
  (SQL Server 2022). Database ka data **named volume** mein rehta hai,
  healthcheck se web tab start hota hai jab DB ready ho.
- Connection string environment variable se aati hai
  (`ConnectionStrings__DefaultConnection`) — code mein secret nahi hai.

**English:** "Docker packages the app with its runtime; Compose runs the app
and SQL Server together with volumes, healthchecks and env-based secrets."

## 9. CI/CD (GitHub Actions)
- Har push/PR par pipeline: checkout → .NET 10 install → restore → build →
  **tests** → Docker image build.
- `main` par push ho to image **GHCR** (GitHub Container Registry) par publish
  hoti hai: `ghcr.io/<username>/aftab-fashion-store:latest`.
- Deployment: kisi bhi Docker host par compose file mein image ka naam likho,
  strong SA password set karo, `docker compose pull && docker compose up -d`.
- **Azure kyun nahi?** Hamare paas Azure account nahi tha, is liye deployment
  Docker image ke through hai — ye kisi bhi server par chal sakti hai.
  Ye baat viva mein saaf bolna, chupana nahi.

**English:** "CI builds and tests every push; CD publishes a Docker image to
GHCR, which can be deployed to any Docker host with Docker Compose."

## 10. Demo ke doran possible changes (practice kar lo)
| Mam kahein | Kahan change hoga |
|------------|-------------------|
| Delivery fee Rs. 300 kar do | `Services/StoreLogic.cs` → `StandardDeliveryFee` |
| Free delivery Rs. 3,000 se | `StoreLogic.FreeDeliveryThreshold` |
| Naya order status add karo | `Models/Enums.cs` → `OrderStatus` (+ migration) |
| Product mein "Brand" field | `Models/Product.cs` + `Add-Migration` + form view |
| Home page par zyada products | `HomeController.Index` → `Take(8)` |
| Admin email/password change | Login karke Profile → Change Password |

## 11. Common viva sawal — short jawab
- **Code-First kya hai?** Pehle C# models, phir EF Core unse database banata hai.
- **Migration kyun?** Schema changes ki history; har developer/server par same
  database banane ke liye.
- **Password secure kesy hai?** Identity hash karta hai (salted), plain kabhi nahi.
- **SQL injection?** EF Core parameterized queries use karta hai, string jod kar
  SQL nahi banate.
- **OrderItem mein price alag kyun save hai?** Taake product ki price badalne se
  purane order ka total na badle (snapshot).
- **Stock variant par kyun, product par kyun nahi?** Size M available ho sakta
  hai lekin L khatam — stock size/colour ke hisaab se hota hai.
- **Transaction kyun?** Order + stock + payment ya to sab save hon, ya kuch bhi
  nahi — aadha order database mein na jaye.
- **Docker ka faida?** "Mere laptop par chal raha tha" wala masla khatam — har
  jagah same environment.
- **CI/CD ka faida?** Har push par automatic build + test, ghalti foran pakri
  jati hai; image ready milti hai deployment ke liye.
