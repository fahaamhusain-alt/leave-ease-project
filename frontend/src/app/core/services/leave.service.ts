import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateLeaveRequest,
  LeaveBalance,
  LeaveRequestItem,
  LeaveStatus,
  ReviewLeaveRequest
} from '../models/leave.models';

@Injectable({ providedIn: 'root' })
export class LeaveService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/leaves`;

  getMyBalances(): Observable<LeaveBalance[]> {
    return this.http.get<LeaveBalance[]>(`${this.baseUrl}/balances`);
  }

  getMyRequests(): Observable<LeaveRequestItem[]> {
    return this.http.get<LeaveRequestItem[]>(`${this.baseUrl}/my-requests`);
  }

  createLeaveRequest(payload: CreateLeaveRequest): Observable<LeaveRequestItem> {
    return this.http.post<LeaveRequestItem>(`${this.baseUrl}/requests`, payload);
  }

  getTeamRequests(status?: LeaveStatus): Observable<LeaveRequestItem[]> {
    let params = new HttpParams();
    if (status) {
      params = params.set('status', status);
    }
    return this.http.get<LeaveRequestItem[]>(`${this.baseUrl}/team-requests`, { params });
  }

  approveRequest(id: number, payload: ReviewLeaveRequest = {}): Observable<LeaveRequestItem> {
    return this.http.post<LeaveRequestItem>(`${this.baseUrl}/requests/${id}/approve`, payload);
  }

  rejectRequest(id: number, payload: ReviewLeaveRequest = {}): Observable<LeaveRequestItem> {
    return this.http.post<LeaveRequestItem>(`${this.baseUrl}/requests/${id}/reject`, payload);
  }
}
