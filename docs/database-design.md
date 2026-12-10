# ECommerceDB â€“ Database Design

## 1. Overview

ECommerceDB is the SQL Server database for ECommerceApp. Entity Framework Core manages its schema and migrations.

The database currently contains nine main tables:

- **Users** â€“ authentication accounts, normalized email addresses, and roles.
- **Customers** â€“ customer profile information.
- **Categories** â€“ product categories.
- **Products** â€“ product details, prices, and available stock.
- **Carts** â€“ shopping carts belonging to users.
- **CartItems** â€“ products and quantities stored in shopping carts.
- **Orders** â€“ customer order records.
- **OrderItems** â€“ products and quantities associated with orders.
- **Payments** â€“ payment records, methods, amounts, and payment statuses.

## 2. Entity Relationship Diagram

```mermaid
erDiagram
    CUSTOMERS ||--o{ ORDERS : places
    CUSTOMERS o|--o| USERS : account
    USERS ||--o| CARTS : owns
    CATEGORIES ||--o{ PRODUCTS : contains
    CARTS ||--o{ CART_ITEMS : contains
    PRODUCTS ||--o{ CART_ITEMS : added_to
    ORDERS ||--o{ ORDER_ITEMS : includes
    ORDERS ||--o| PAYMENTS : has
    PRODUCTS ||--o{ ORDER_ITEMS : referenced_by

    USERS {
        int UserId PK
        int CustomerId FK, UK
        nvarchar Email
        nvarchar NormalizedEmail UK
        nvarchar PasswordHash
        nvarchar Role
        bit IsActive
        datetime2 CreatedAt
    }

    CUSTOMERS {
        int CustomerId PK
        nvarchar Name
        nvarchar Email UK
        nvarchar Phone
        datetime2 CreatedAt
    }

    CATEGORIES {
        int CategoryId PK
        nvarchar CategoryName UK
        nvarchar Description
    }

    PRODUCTS {
        int ProductId PK
        int CategoryId FK
        nvarchar ProductName
        nvarchar Description
        decimal Price
        int StockQuantity
        datetime2 CreatedAt
    }

    CARTS {
        int CartId PK
        int UserId FK, UK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    CART_ITEMS {
        int CartItemId PK
        int CartId FK
        int ProductId FK
        int Quantity
        datetime2 AddedAt
    }

    ORDERS {
        int OrderId PK
        int CustomerId FK
        datetime2 OrderDate
        nvarchar OrderStatus
        decimal TotalAmount
    }

    ORDER_ITEMS {
        int OrderItemId PK
        int OrderId FK
        int ProductId FK
        int Quantity
        decimal UnitPrice
    }

    PAYMENTS {
        int PaymentId PK
        int OrderId FK, UK
        nvarchar PaymentMethod
        decimal Amount
        nvarchar PaymentStatus
        nvarchar TransactionReference
        datetime2 PaymentDate
        datetime2 CreatedAt
    }
```

## 3. Table Design

### 3.1 Users

- Primary key: `UserId`.
- Foreign key: `CustomerId` references `Customers(CustomerId)`.
- `CustomerId` has a unique index, allowing at most one user account per customer.
- `Email` and `NormalizedEmail` are required.
- `NormalizedEmail` has a unique index.
- `PasswordHash` is required.
- `Role` defaults to `Customer` and is restricted to `Customer` or `Admin`.
- `IsActive` defaults to `true`.
- `CreatedAt` defaults to the UTC database time.

### 3.2 Customers

- Primary key: `CustomerId`.
- `Name` and `Email` are required.
- `Email` has a unique index.
- `Phone` is optional.
- `CreatedAt` defaults to the UTC database time.

### 3.3 Categories

- Primary key: `CategoryId`.
- `CategoryName` is required and unique.
- `Description` is optional.
- A category can contain multiple products.

### 3.4 Products

- Primary key: `ProductId`.
- Foreign key: `CategoryId` references `Categories(CategoryId)`.
- `ProductName` is required (maximum 150 characters).
- `Description` is required (maximum 1,000 characters).
- `Price` uses `decimal(18,2)` and must be greater than zero.
- `StockQuantity` must be zero or greater.
- Category deletion is restricted while products reference that category.
- `CreatedAt` defaults to the UTC database time.

### 3.5 Carts

- Primary key: `CartId`.
- Foreign key: `UserId` references `Users(UserId)`.
- `UserId` has a unique index, enforcing at most one cart per user.
- `CreatedAt` and `UpdatedAt` are required and default to the UTC database time.
- Deleting a user cascades to that user's cart.

### 3.6 CartItems

- Primary key: `CartItemId`.
- Foreign keys:
  - `CartId` references `Carts(CartId)`.
  - `ProductId` references `Products(ProductId)`.
- `Quantity` is required and must be greater than zero.
- `AddedAt` defaults to the UTC database time.
- A unique composite index on `(CartId, ProductId)` prevents the same product from appearing in multiple rows within one cart.
- `ProductId` has an additional index for product lookups.
- Deleting a cart cascades to its cart items.
- Deleting a product referenced by a cart item is restricted.
- Cart items store the product reference and quantity, not a price snapshot. Cart totals use the product's current price.

### 3.7 Orders

- Primary key: `OrderId`.
- Foreign key: `CustomerId` references `Customers(CustomerId)`.
- `OrderDate` defaults to the UTC database time.
- `OrderStatus` defaults to `Pending`.
- Allowed statuses: `Pending`, `Paid`, `Shipped`, `Delivered`, and `Cancelled`.
- `TotalAmount` uses `decimal(18,2)` and must be zero or greater.
- Customer deletion is restricted while orders reference that customer.

### 3.8 OrderItems

- Primary key: `OrderItemId`.
- Foreign keys:
  - `OrderId` references `Orders(OrderId)`.
  - `ProductId` references `Products(ProductId)`.
- `Quantity` and `UnitPrice` must be greater than zero.
- `UnitPrice` uses `decimal(18,2)`.
- A unique composite index on `(OrderId, ProductId)` prevents duplicate product rows within one order.
- Deleting an order cascades to its order items.
- Deleting a product referenced by an order item is restricted.
- `UnitPrice` stores the price used for the order item, preserving the order-time price if the product price changes later.

### 3.9 Payments

- Primary key: `PaymentId`.
- Foreign key: `OrderId` references `Orders(OrderId)`.
- `OrderId` has a unique index, enforcing at most one payment per order.
- `PaymentMethod` is required. Allowed values: `CashOnDelivery` and `SimulatedOnline`.
- `Amount` uses `decimal(18,2)` and must be greater than zero.
- `PaymentStatus` defaults to `Pending`.
- Allowed payment statuses: `Pending`, `Successful`, `Failed`, and `Refunded`.
- `TransactionReference` is optional (maximum 100 characters).
- `PaymentDate` is optional.
- `CreatedAt` defaults to the UTC database time.
- Deleting an order cascades to its payment record.

## 4. Relationships and Cardinality

| Parent | Child | Relationship | Delete behavior |
|---|---|---|---|
| Customers | Users | One customer to zero-or-one user account | Restrict |
| Users | Carts | One user to zero-or-one cart | Cascade |
| Categories | Products | One category to many products | Restrict |
| Carts | CartItems | One cart to many cart items | Cascade |
| Products | CartItems | One product to many cart items | Restrict |
| Customers | Orders | One customer to many orders | Restrict |
| Orders | OrderItems | One order to many order items | Cascade |
| Orders | Payments | One order to zero-or-one payment | Cascade |
| Products | OrderItems | One product to many order items | Restrict |

## 5. Indexes and Constraints

### Unique indexes

- `Users.NormalizedEmail`
- `Users.CustomerId`
- `Customers.Email`
- `Categories.CategoryName`
- `Carts.UserId`
- `CartItems(CartId, ProductId)`
- `OrderItems(OrderId, ProductId)`
- `Payments.OrderId`

### Additional indexes

- `CartItems.ProductId`

### Check constraints

- `Users.Role`: only `Customer` or `Admin`.
- `Products.Price`: greater than zero.
- `Products.StockQuantity`: zero or greater.
- `CartItems.Quantity`: greater than zero.
- `Orders.OrderStatus`: one of the supported order statuses.
- `Orders.TotalAmount`: zero or greater.
- `OrderItems.Quantity`: greater than zero.
- `OrderItems.UnitPrice`: greater than zero.
- `Payments.Amount`: greater than zero.
- `Payments.PaymentMethod`: `CashOnDelivery` or `SimulatedOnline`.
- `Payments.PaymentStatus`: `Pending`, `Successful`, `Failed`, or `Refunded`.

Primary keys and foreign keys enforce entity identity and referential integrity. Required fields and maximum lengths are configured in the EF Core model.

## 6. Design Notes

- Customer profile information is separated from authentication credentials.
- Categories and Products use a one-to-many relationship.
- CartItems resolves the many-to-many relationship between Carts and Products and stores the selected quantity.
- A unique `(CartId, ProductId)` index ensures one row per product in a cart. Adding an existing product increases its quantity.
- Cart totals use the current product price.
- OrderItems stores `UnitPrice` as an order-time price snapshot.
- Each order can have at most one payment record, enforced by a unique index on `Payments.OrderId`.
- Payment records preserve the payment method, amount, status, and optional transaction reference.
- Schema changes are maintained through Entity Framework Core migrations.
