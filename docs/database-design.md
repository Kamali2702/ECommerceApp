# ECommerceDB – Database Conceptual & Relational Design

## 1. Normalization Summary

- **1NF (First Normal Form)**: Every column holds atomic values (no repeating groups or comma-separated product lists in `Orders`), and every table has a Primary Key.
- **2NF (Second Normal Form)**: Every non-key column depends on the entire Primary Key. Product details (`ProductName`, `Description`, `Price`) remain in `Products`, not in `OrderItems`.
- **3NF (Third Normal Form)**: No transitive dependencies. Category details (`CategoryName`, `Description`) live in `Categories`, referenced by `Products.CategoryId`.
- **Controlled Snapshot Fields**:
  - `OrderItems.UnitPrice` stores the product's price at the time of purchase so historical orders remain accurate when `Products.Price` changes later.
  - `Orders.TotalAmount` stores the server-calculated order total for fast reporting and payment auditing.

## 2. Entity-Relationship (ER) Diagram

```mermaid
erDiagram
    CUSTOMERS ||--o{ ORDERS : "places (1:N)"
    CATEGORIES ||--o{ PRODUCTS : "contains (1:N)"
    ORDERS ||--|{ ORDER_ITEMS : "includes (1:N)"
    PRODUCTS ||--o{ ORDER_ITEMS : "ordered in (1:N)"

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
```

## 3. Tables, Keys, and Constraints

| Table | Column | SQL Server Type | Constraints |
|---|---|---|---|
| **Customers** | `CustomerId` | `INT IDENTITY(1,1)` | `PRIMARY KEY` |
| | `Name` | `NVARCHAR(100)` | `NOT NULL` |
| | `Email` | `NVARCHAR(255)` | `NOT NULL`, `UNIQUE` |
| | `Phone` | `NVARCHAR(20)` | `NULL` |
| | `CreatedAt` | `DATETIME2` | `NOT NULL`, `DEFAULT SYSUTCDATETIME()` |
| **Categories** | `CategoryId` | `INT IDENTITY(1,1)` | `PRIMARY KEY` |
| | `CategoryName` | `NVARCHAR(100)` | `NOT NULL`, `UNIQUE` |
| | `Description` | `NVARCHAR(500)` | `NULL` |
| **Products** | `ProductId` | `INT IDENTITY(1,1)` | `PRIMARY KEY` |
| | `CategoryId` | `INT` | `NOT NULL`, `FOREIGN KEY -> Categories(CategoryId)` |
| | `ProductName` | `NVARCHAR(150)` | `NOT NULL` |
| | `Description` | `NVARCHAR(1000)` | `NOT NULL`, `DEFAULT ''` |
| | `Price` | `DECIMAL(18,2)` | `NOT NULL`, `CHECK (Price > 0)` |
| | `StockQuantity` | `INT` | `NOT NULL`, `CHECK (StockQuantity >= 0)` |
| | `CreatedAt` | `DATETIME2` | `NOT NULL`, `DEFAULT SYSUTCDATETIME()` |
| **Orders** | `OrderId` | `INT IDENTITY(1,1)` | `PRIMARY KEY` |
| | `CustomerId` | `INT` | `NOT NULL`, `FOREIGN KEY -> Customers(CustomerId)` |
| | `OrderDate` | `DATETIME2` | `NOT NULL`, `DEFAULT SYSUTCDATETIME()` |
| | `OrderStatus` | `NVARCHAR(30)` | `NOT NULL`, `DEFAULT 'Pending'`, `CHECK (OrderStatus IN ('Pending','Paid','Shipped','Delivered','Cancelled'))` |
| | `TotalAmount` | `DECIMAL(18,2)` | `NOT NULL`, `CHECK (TotalAmount >= 0)` |
| **OrderItems** | `OrderItemId` | `INT IDENTITY(1,1)` | `PRIMARY KEY` |
| | `OrderId` | `INT` | `NOT NULL`, `FOREIGN KEY -> Orders(OrderId)` |
| | `ProductId` | `INT` | `NOT NULL`, `FOREIGN KEY -> Products(ProductId)` |
| | `Quantity` | `INT` | `NOT NULL`, `CHECK (Quantity > 0)` |
| | `UnitPrice` | `DECIMAL(18,2)` | `NOT NULL`, `CHECK (UnitPrice > 0)` |
| | *(Composite Index)* | `(OrderId, ProductId)` | `UNIQUE` |
