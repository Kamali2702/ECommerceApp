# ECommerceDB – Database Design

## 1. Overview

ECommerceDB is the SQL Server database for ECommerceApp. Entity Framework Core manages its schema and migrations.

The database contains six main tables:

- Users – authentication accounts and roles.
- Customers – customer profile information.
- Categories – product categories.
- Products – product details, prices, and stock quantities.
- Orders – customer order records.
- OrderItems – products and quantities associated with orders.

## 2. Entity Relationship Diagram

```mermaid
erDiagram
    CUSTOMERS ||--o{ ORDERS : places
    CUSTOMERS o|--o| USERS : account
    CATEGORIES ||--o{ PRODUCTS : contains
    ORDERS ||--o{ ORDER_ITEMS : includes
    PRODUCTS ||--o{ ORDER_ITEMS : referenced_by

    USERS {
        int UserId PK
        int CustomerId FK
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
