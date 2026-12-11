-- LeaveEase 3-Table Normalized Relational Schema (3NF) & Reference Queries
-- Demonstrates HCL Syllabus Module: SQL & Database (DDL, Constraints, Joins, Aggregations, Views, Transactions)

-- 1. Users Table
CREATE TABLE Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    FullName VARCHAR(100) NOT NULL,
    Email VARCHAR(150) NOT NULL UNIQUE,
    PasswordHash VARCHAR(500) NOT NULL,
    Role VARCHAR(20) NOT NULL CHECK (Role IN ('Employee', 'Manager')),
    Department VARCHAR(80) NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 2. LeaveBalances Table
CREATE TABLE LeaveBalances (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    LeaveType VARCHAR(20) NOT NULL CHECK (LeaveType IN ('Annual', 'Sick', 'Casual')),
    TotalAllocatedDays INTEGER NOT NULL CHECK (TotalAllocatedDays >= 0),
    UsedDays INTEGER NOT NULL DEFAULT 0 CHECK (UsedDays >= 0),
    RowVersion BLOB NOT NULL,
    CONSTRAINT FK_LeaveBalances_Users FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
    CONSTRAINT UQ_LeaveBalances_User_Type UNIQUE (UserId, LeaveType),
    CONSTRAINT CK_LeaveBalances_Used_Not_Exceed CHECK (UsedDays <= TotalAllocatedDays)
);

-- 3. LeaveRequests Table
CREATE TABLE LeaveRequests (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    LeaveType VARCHAR(20) NOT NULL CHECK (LeaveType IN ('Annual', 'Sick', 'Casual')),
    StartDate DATE NOT NULL,
    EndDate DATE NOT NULL,
    TotalDays INTEGER NOT NULL CHECK (TotalDays > 0),
    Reason VARCHAR(500) NOT NULL,
    Status VARCHAR(20) NOT NULL DEFAULT 'Pending' CHECK (Status IN ('Pending', 'Approved', 'Rejected')),
    ManagerComment VARCHAR(500) NULL,
    ReviewedByUserId INTEGER NULL,
    ReviewedAt DATETIME NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    RowVersion BLOB NOT NULL,
    CONSTRAINT FK_LeaveRequests_User FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
    CONSTRAINT FK_LeaveRequests_Reviewer FOREIGN KEY (ReviewedByUserId) REFERENCES Users(Id) ON DELETE RESTRICT,
    CONSTRAINT CK_LeaveRequests_Dates CHECK (EndDate >= StartDate)
);

-- Indexes for common query paths
CREATE INDEX IX_LeaveRequests_UserId_Status ON LeaveRequests(UserId, Status);
CREATE INDEX IX_LeaveRequests_Status_CreatedAt ON LeaveRequests(Status, CreatedAt);
CREATE INDEX IX_LeaveBalances_UserId_LeaveType ON LeaveBalances(UserId, LeaveType);

-- View: Employee Leave Summary (JOIN + calculated remaining days)
CREATE VIEW vw_EmployeeLeaveSummary AS
SELECT
    u.Id AS UserId,
    u.FullName,
    u.Department,
    lb.LeaveType,
    lb.TotalAllocatedDays,
    lb.UsedDays,
    (lb.TotalAllocatedDays - lb.UsedDays) AS RemainingDays
FROM Users u
INNER JOIN LeaveBalances lb ON u.Id = lb.UserId;

-- Aggregation Query: Pending and Approved Leave Days by Department (JOIN + GROUP BY + HAVING)
SELECT
    u.Department,
    COUNT(lr.Id) AS TotalRequests,
    SUM(CASE WHEN lr.Status = 'Pending' THEN 1 ELSE 0 END) AS PendingCount,
    SUM(CASE WHEN lr.Status = 'Approved' THEN lr.TotalDays ELSE 0 END) AS ApprovedDays
FROM Users u
LEFT JOIN LeaveRequests lr ON u.Id = lr.UserId
GROUP BY u.Department
HAVING COUNT(lr.Id) >= 0;

-- Transactional Approval Pattern (ACID: executed via EF Core BeginTransactionAsync in C#)
-- BEGIN TRANSACTION;
-- UPDATE LeaveRequests SET Status = 'Approved', ReviewedByUserId = @ManagerId, ReviewedAt = CURRENT_TIMESTAMP WHERE Id = @RequestId AND Status = 'Pending';
-- UPDATE LeaveBalances SET UsedDays = UsedDays + @Days WHERE UserId = @EmployeeId AND LeaveType = @LeaveType AND (TotalAllocatedDays - UsedDays) >= @Days;
-- COMMIT;
