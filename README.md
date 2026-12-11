# LeaveEase — Employee Leave & Approval Portal

Full-stack corporate leave management portal built with **ASP.NET Core 8**, **Entity Framework Core (SQLite)**, **JWT & Role-Based Access Control (RBAC)**, **Angular 19**, **TypeScript**, **RxJS**, and **Bootstrap 5**.

## Architecture & HCL Syllabus Alignment

- **Backend (`backend/LeaveEase.Api`)**:
  - **REST API & DTOs**: Attribute-routed `/api/v1/auth` and `/api/v1/leaves` controllers, Data Annotations + `IValidatableObject`, Swagger/OpenAPI 3.0 with Bearer JWT support.
  - **3-Table Normalized Schema (`Data/LeaveEaseDbContext.cs` & `database/schema_and_queries.sql`)**:
    1. `Users` (`Employee` / `Manager` roles, PBKDF2 password hashes via `IPasswordHasher<User>`)
    2. `LeaveBalances` (`Annual`, `Sick`, `Casual`, optimistic concurrency `RowVersion`)
    3. `LeaveRequests` (`Pending`, `Approved`, `Rejected`, FK to applicant & reviewer, optimistic concurrency `RowVersion`)
  - **Atomic EF Core Transactions (`Services/LeaveService.cs`)**: Approving a leave updates `LeaveRequests.Status` and deducts `LeaveBalances.UsedDays` inside a single `BeginTransactionAsync` / `CommitAsync` block.
  - **Security & Error Handling**: JWT Bearer auth, `[Authorize(Roles = "Manager")]`, self-approval guard (`request.UserId == managerId -> 403 Forbidden`), CORS, Serilog structured logging (no PII/secrets), and RFC 7807 `ProblemDetails` global exception middleware.
- **Frontend (`frontend`)**:
  - Standalone Angular 19 components, Signals + RxJS, Bootstrap 5 responsive UI with ARIA accessibility.
  - Reactive Forms with cross-field `dateRangeValidator` and live balance checks.
  - Functional `authInterceptor`, `errorInterceptor`, `authGuard`, and `roleGuard`.
- **Testing & DevOps**:
  - `backend/LeaveEase.Tests`: xUnit + Moq unit tests & `WebApplicationFactory` RBAC/transaction integration tests.
  - `frontend/src/**/*.spec.ts`: Jasmine/Karma unit tests (`AuthService`, `roleGuard`, `EmployeeDashboardComponent`).
  - `backend/Dockerfile`, `frontend/Dockerfile`, `docker-compose.yml`, and `.github/workflows/ci.yml`.

## Quick Start (Local Development)

> **One-Command Launcher (Windows PowerShell):**
> ```powershell
> .\start-dev.ps1
> ```
> Or run the backend and frontend in separate terminals:

### 1. Start the ASP.NET Core 8 API
```powershell
# If dotnet is not yet in your global PATH, use "$env:USERPROFILE\.dotnet\dotnet.exe"
dotnet run --project backend/LeaveEase.Api --urls http://localhost:5150
```
- Swagger UI: `http://localhost:5150/swagger`
- SQLite DB (`leaveease.db`) is automatically created and seeded on first startup.

### 2. Start the Angular Frontend
```powershell
cd frontend
npm install
npm start
```
- App URL: `http://localhost:4200` (proxies `/api/*` to `http://localhost:5150`).

## Demo Credentials

| Role | Name | Email | Password |
| :--- | :--- | :--- | :--- |
| Employee | Aarav Sharma | `employee@leaveease.com` | `Employee@123` |
| Employee | Priya Nair | `priya@leaveease.com` | `Employee@123` |
| Manager | Vikram Mehta | `manager@leaveease.com` | `Manager@123` |

## Panel Q&A Cheat Sheet

- **Q: How did you prevent an employee from approving their own leave?**
  1. **API Layer**: Manager endpoints (`GET /api/v1/leaves/team-requests`, `POST /api/v1/leaves/requests/{id}/approve`, `POST /api/v1/leaves/requests/{id}/reject`) are decorated with `[Authorize(Roles = "Manager")]`, returning `403 Forbidden` for employees.
  2. **Service Layer (Defense-in-Depth)**: `LeaveService.ReviewLeaveRequestAsync` checks `if (request.UserId == managerId) throw new ForbiddenException(...)` so even a Manager cannot approve their own leave request.
  3. **Frontend Layer**: Angular `roleGuard` (`data: { roles: ['Manager'] }`) prevents navigation to `/manager`, and the UI locks own pending requests.
- **Q: How do you ensure leave balance deduction never gets out of sync?**
  - `LeaveService.ReviewLeaveRequestAsync` opens a single EF Core transaction (`BeginTransactionAsync`), verifies `RemainingDays >= TotalDays`, updates both `LeaveRequests` and `LeaveBalances` with `RowVersion` concurrency tokens, and commits atomically (`CommitAsync`).
