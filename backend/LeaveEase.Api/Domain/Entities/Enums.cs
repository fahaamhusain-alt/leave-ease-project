namespace LeaveEase.Api.Domain.Entities;

public enum UserRole
{
    Employee = 0,
    Manager = 1
}

public enum LeaveType
{
    Annual = 0,
    Sick = 1,
    Casual = 2
}

public enum LeaveStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}
