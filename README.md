# E-Commerce Application

A full-stack e-commerce application built with ASP.NET Core Web API, Entity Framework Core, SQL Server, and Angular.

## Technology Stack

- Backend: ASP.NET Core Web API (.NET 10)
- ORM: Entity Framework Core
- Database: Microsoft SQL Server
- Frontend: Angular 22
- Frontend testing: Vitest
- Backend testing: xUnit
- API integration testing: WebApplicationFactory

## Project Structure

```text
ECommerceApp/
├── ECommerceApp.Api/
├── ECommerceApp.Tests/
├── ECommerceApp.Web/
├── ECommerceApp.slnx
└── README.md
```

## Prerequisites

- .NET 10 SDK
- Node.js and npm
- SQL Server
- Angular CLI

## Backend Setup

1. Ensure SQL Server is running.
2. Configure the `DefaultConnection` connection string.
3. Configure JWT settings using .NET User Secrets or environment variables.
4. Restore dependencies:

```powershell
dotnet restore .\ECommerceApp.slnx
```

5. Build the solution:

```powershell
dotnet build .\ECommerceApp.slnx
```

6. Run the API:

```powershell
dotnet run --project .\ECommerceApp.Api
```

The development API runs at:

`http://localhost:5102`

Swagger is available at `/swagger` in the Development environment.

Health endpoint:

`http://localhost:5102/api/health`

## Frontend Setup

Open another terminal:

```powershell
Set-Location E:\AllHclProjects\ECommerceApp\ECommerceApp.Web
npm ci
npm start
```

Frontend URL:

`http://localhost:4200`

## Testing

### Backend tests

```powershell
Set-Location E:\AllHclProjects\ECommerceApp
dotnet test .\ECommerceApp.slnx
```

Backend regression verification: 74 tests passed.

### Backend coverage

```powershell
dotnet test .\ECommerceApp.slnx --collect:"XPlat Code Coverage"
```

### Frontend tests

```powershell
Set-Location E:\AllHclProjects\ECommerceApp\ECommerceApp.Web
npm test -- --watch=false
```

Frontend regression verification: 132 tests passed across 25 test files.

### Frontend coverage

```powershell
npm test -- --watch=false --coverage
```

Latest verified frontend coverage:

| Metric | Coverage |
|---|---:|
| Statements | 82.64% |
| Branches | 76.02% |
| Functions | 68.62% |
| Lines | 85.55% |

## Production Build

```powershell
Set-Location E:\AllHclProjects\ECommerceApp\ECommerceApp.Web
npm run build
```

The production build completed successfully. Some component CSS budget warnings remain.

## Main Application Features

- User registration and login
- Role-based authorization
- Product and category management
- Product search, filtering, and sorting
- Shopping cart
- Order management
- Payment simulation
- Inventory management
- Admin dashboard
- System health status

## Payment Limitation

The application uses simulated payment processing. It is not connected to a real payment gateway. Payment and refund statuses are handled by application logic.

## Deployment Notes

- Configure production connection strings and JWT secrets securely.
- Configure the production frontend origin in the CORS policy.
- Use HTTPS in production.
- Do not publish database backups or secret files.
- Swagger is restricted to the Development environment.
- Dedicated browser-based E2E automation is not currently configured.
