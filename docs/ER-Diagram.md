# Database Design — ER Diagram

SQL Server database, designed Code-First with Entity Framework Core.
Migration files live in `src/AftabFashionStore/Data/Migrations/`.

```mermaid
erDiagram
    AspNetUsers ||--o| CustomerProfiles : "has profile"
    AspNetUsers ||--o{ Addresses : "saved addresses"
    AspNetUsers ||--o| Carts : "has cart"
    AspNetUsers ||--o{ Orders : "places"
    AspNetUsers ||--o{ Reviews : "writes"
    AspNetRoles ||--o{ AspNetUserRoles : "assigned via"
    AspNetUsers ||--o{ AspNetUserRoles : "has roles"

    Categories ||--o{ Products : "contains"
    Products ||--o{ ProductVariants : "size/colour variants"
    Products ||--o{ Reviews : "reviewed in"

    Carts ||--o{ CartItems : "contains"
    ProductVariants ||--o{ CartItems : "added as"

    Orders ||--o{ OrderItems : "contains"
    Orders ||--|| Payments : "paid by (COD)"
    Addresses ||--o{ Orders : "delivered to"
    ProductVariants ||--o{ OrderItems : "ordered as"
```

## Tables

| Table | Purpose | Key fields |
|-------|---------|------------|
| `AspNetUsers` (ApplicationUser) | Login users (Admin + Customer) | Id (PK), Email, PasswordHash, FullName, CreatedAt |
| `AspNetRoles` / `AspNetUserRoles` | Role-based authorization | Admin, Customer |
| `CustomerProfiles` | Extra customer info | Id, UserId (FK, unique), FullName, Phone, DateOfBirth |
| `Addresses` | Delivery addresses | Id, UserId (FK), FullName, Phone, Line1, City, PostalCode, Country, IsDefault |
| `Categories` | Product categories | Id, Name (unique), Description, IsActive |
| `Products` | Catalogue products | Id, Name, Description, Price, CompareAtPrice, ImageUrl, CategoryId (FK), IsActive, IsFeatured |
| `ProductVariants` | Size/colour + stock per variant | Id, ProductId (FK), Size, Colour, Sku, StockQuantity — unique (ProductId, Size, Colour) |
| `Carts` | One cart per customer | Id, UserId (FK, unique) |
| `CartItems` | Cart lines (per variant) | Id, CartId (FK), ProductVariantId (FK), Quantity — unique (CartId, ProductVariantId) |
| `Orders` | Customer orders | Id, OrderNumber (unique), UserId (FK), AddressId (FK, nullable), shipping snapshot, Status, Subtotal, DeliveryFee, Total, PlacedAt |
| `OrderItems` | Order lines with price snapshot | Id, OrderId (FK), ProductVariantId (FK, nullable), ProductId, ProductName, Size, Colour, UnitPrice, Quantity |
| `Payments` | Cash-on-Delivery payment record | Id, OrderId (FK, unique), Method, Status, Amount, PaidAt |
| `Reviews` | Product ratings/reviews | Id, ProductId (FK), UserId (FK), Rating 1–5, Comment — unique (ProductId, UserId) |

## Design decisions (viva points)

- **OrderItem stores a snapshot** (product name, size, colour, unit price) so
  editing or deleting a product later never changes old order history/totals.
- **Stock lives on ProductVariant**, not Product, because a shirt can be in
  stock in size M but out of stock in size L.
- **Delete behaviours:** category delete is blocked while products exist
  (`Restrict`); cart items cascade with the cart; order items keep history
  when a variant is deleted (`SetNull` on the variant FK).
- **Unique indexes** enforce business rules in the database itself:
  category name, order number, one cart per user, one review per
  customer per product, one payment per order.
- Money columns use `decimal(18,2)` precision.
