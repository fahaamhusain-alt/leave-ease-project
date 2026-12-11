export type UserRole = 'Employee' | 'Manager';
export type LeaveType = 'Annual' | 'Sick' | 'Casual';
export type LeaveStatus = 'Pending' | 'Approved' | 'Rejected';

export interface UserInfo {
  id: number;
  fullName: string;
  email: string;
  role: UserRole;
  department: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  fullName: string;
  email: string;
  department: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expiresAtUtc: string;
  user: UserInfo;
}

export interface LeaveBalance {
  id: number;
  leaveType: LeaveType;
  totalAllocatedDays: number;
  usedDays: number;
  remainingDays: number;
}

export interface CreateLeaveRequest {
  leaveType: LeaveType;
  startDate: string;
  endDate: string;
  reason: string;
}

export interface LeaveRequestItem {
  id: number;
  userId: number;
  employeeName: string;
  employeeEmail: string;
  department: string;
  leaveType: LeaveType;
  startDate: string;
  endDate: string;
  totalDays: number;
  reason: string;
  status: LeaveStatus;
  managerComment: string | null;
  reviewedByName: string | null;
  reviewedAt: string | null;
  createdAt: string;
}

export interface ReviewLeaveRequest {
  managerComment?: string | null;
}

export interface ApiProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  errors?: Record<string, string[]>;
}
