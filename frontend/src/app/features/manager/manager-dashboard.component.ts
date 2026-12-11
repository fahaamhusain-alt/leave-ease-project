import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../core/services/auth.service';
import { LeaveService } from '../../core/services/leave.service';
import { LeaveRequestItem, LeaveStatus } from '../../core/models/leave.models';

@Component({
  selector: 'app-manager-dashboard',
  standalone: true,
  imports: [DatePipe, FormsModule],
  template: `
    <div class="d-flex flex-wrap justify-content-between align-items-center mb-4 gap-2">
      <div>
        <h1 class="h3 fw-bold mb-1">Manager Approval Console</h1>
        <p class="text-secondary mb-0">
          Review team leave requests. Approving deducts the employee's balance in a single atomic EF Core transaction.
        </p>
      </div>
      <button type="button" class="btn btn-outline-secondary btn-sm" (click)="loadTeamRequests()" [disabled]="isLoading()">
        <i class="bi bi-arrow-clockwise me-1"></i>Refresh Queue
      </button>
    </div>

    <!-- KPI Summary -->
    <section class="row g-3 mb-4" aria-label="Approval summary">
      <div class="col-12 col-md-4">
        <div class="le-card p-3">
          <div class="small text-uppercase fw-semibold text-secondary">Pending Approval</div>
          <div class="display-6 fw-bold text-warning-emphasis">{{ pendingCount() }}</div>
        </div>
      </div>
      <div class="col-12 col-md-4">
        <div class="le-card p-3">
          <div class="small text-uppercase fw-semibold text-secondary">Approved</div>
          <div class="display-6 fw-bold text-success">{{ approvedCount() }}</div>
        </div>
      </div>
      <div class="col-12 col-md-4">
        <div class="le-card p-3">
          <div class="small text-uppercase fw-semibold text-secondary">Rejected</div>
          <div class="display-6 fw-bold text-danger">{{ rejectedCount() }}</div>
        </div>
      </div>
    </section>

    @if (errorMessage()) {
      <div class="alert alert-danger alert-dismissible fade show" role="alert">
        <i class="bi bi-exclamation-triangle-fill me-2"></i>{{ errorMessage() }}
        <button type="button" class="btn-close" aria-label="Close" (click)="errorMessage.set(null)"></button>
      </div>
    }

    @if (successMessage()) {
      <div class="alert alert-success alert-dismissible fade show" role="alert">
        <i class="bi bi-check-circle-fill me-2"></i>{{ successMessage() }}
        <button type="button" class="btn-close" aria-label="Close" (click)="successMessage.set(null)"></button>
      </div>
    }

    <section class="le-card p-4" aria-label="Team leave requests">
      <div class="d-flex flex-wrap justify-content-between align-items-center mb-3 gap-2">
        <div class="btn-group" role="group" aria-label="Filter requests by status">
          @for (filter of filters; track filter.label) {
            <button
              type="button"
              class="btn btn-sm"
              [class.btn-primary]="activeFilter() === filter.value"
              [class.btn-outline-primary]="activeFilter() !== filter.value"
              (click)="activeFilter.set(filter.value)">
              {{ filter.label }}
            </button>
          }
        </div>

        <span class="small text-secondary">
          Showing {{ filteredRequests().length }} of {{ allRequests().length }} request(s)
        </span>
      </div>

      @if (isLoading()) {
        <div class="text-center py-5 text-secondary">
          <div class="spinner-border text-primary mb-2" role="status"></div>
          <div>Loading team requests...</div>
        </div>
      } @else if (filteredRequests().length === 0) {
        <div class="text-center py-5 text-secondary">
          <i class="bi bi-check2-all fs-2 d-block mb-2"></i>
          No leave requests match this filter.
        </div>
      } @else {
        <div class="table-responsive">
          <table class="table table-hover align-middle mb-0">
            <thead class="table-light">
              <tr>
                <th>Employee</th>
                <th>Type</th>
                <th>Dates</th>
                <th>Days</th>
                <th>Reason</th>
                <th>Status</th>
                <th class="text-end">Action</th>
              </tr>
            </thead>
            <tbody>
              @for (req of filteredRequests(); track req.id) {
                <tr>
                  <td>
                    <div class="fw-semibold">{{ req.employeeName }}</div>
                    <div class="small text-secondary">{{ req.department }}</div>
                  </td>
                  <td><span class="fw-semibold">{{ req.leaveType }}</span></td>
                  <td class="small text-nowrap">
                    {{ req.startDate | date:'MMM d, y' }} &rarr; {{ req.endDate | date:'MMM d, y' }}
                  </td>
                  <td><span class="badge bg-light text-dark border">{{ req.totalDays }}d</span></td>
                  <td class="small" style="max-width: 240px;">
                    <div>{{ req.reason }}</div>
                    @if (req.managerComment) {
                      <div class="text-secondary mt-1">
                        <i class="bi bi-chat-left-text me-1"></i>{{ req.managerComment }}
                      </div>
                    }
                  </td>
                  <td>
                    <span
                      class="badge rounded-pill px-3 py-1"
                      [class.badge-status-pending]="req.status === 'Pending'"
                      [class.badge-status-approved]="req.status === 'Approved'"
                      [class.badge-status-rejected]="req.status === 'Rejected'">
                      {{ req.status }}
                    </span>
                  </td>
                  <td class="text-end">
                    @if (req.status === 'Pending') {
                      @if (isOwnRequest(req)) {
                        <span class="badge bg-secondary-subtle text-dark border" title="Self-approval is blocked by both UI and API">
                          <i class="bi bi-lock-fill me-1"></i>Own Request
                        </span>
                      } @else if (reviewingRequestId() === req.id) {
                        <div class="d-flex flex-column gap-2 align-items-end">
                          <input
                            type="text"
                            class="form-control form-control-sm"
                            style="min-width: 210px;"
                            placeholder="Optional manager note..."
                            [(ngModel)]="commentDraft" />
                          <div class="d-flex gap-1">
                            <button
                              type="button"
                              class="btn btn-success btn-sm"
                              [disabled]="processingId() === req.id"
                              (click)="submitReview(req.id, true)">
                              Confirm Approve
                            </button>
                            <button
                              type="button"
                              class="btn btn-danger btn-sm"
                              [disabled]="processingId() === req.id"
                              (click)="submitReview(req.id, false)">
                              Confirm Reject
                            </button>
                            <button
                              type="button"
                              class="btn btn-outline-secondary btn-sm"
                              (click)="cancelReview()">
                              Cancel
                            </button>
                          </div>
                        </div>
                      } @else {
                        <div class="btn-group btn-group-sm">
                          <button
                            type="button"
                            class="btn btn-outline-success"
                            (click)="startReview(req.id)">
                            <i class="bi bi-check-lg me-1"></i>Approve
                          </button>
                          <button
                            type="button"
                            class="btn btn-outline-danger"
                            (click)="startReview(req.id)">
                            <i class="bi bi-x-lg me-1"></i>Reject
                          </button>
                        </div>
                      }
                    } @else {
                      <span class="small text-secondary">
                        Reviewed by {{ req.reviewedByName ?? 'Manager' }}
                      </span>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </section>
  `
})
export class ManagerDashboardComponent implements OnInit {
  private readonly leaveService = inject(LeaveService);
  private readonly authService = inject(AuthService);

  readonly allRequests = signal<LeaveRequestItem[]>([]);
  readonly activeFilter = signal<LeaveStatus | 'All'>('Pending');
  readonly isLoading = signal(false);
  readonly processingId = signal<number | null>(null);
  readonly reviewingRequestId = signal<number | null>(null);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  commentDraft = '';

  readonly filters: ReadonlyArray<{ label: string; value: LeaveStatus | 'All' }> = [
    { label: 'Pending', value: 'Pending' },
    { label: 'Approved', value: 'Approved' },
    { label: 'Rejected', value: 'Rejected' },
    { label: 'All', value: 'All' }
  ];

  readonly pendingCount = computed(
    () => this.allRequests().filter((r) => r.status === 'Pending').length
  );
  readonly approvedCount = computed(
    () => this.allRequests().filter((r) => r.status === 'Approved').length
  );
  readonly rejectedCount = computed(
    () => this.allRequests().filter((r) => r.status === 'Rejected').length
  );

  readonly filteredRequests = computed(() => {
    const filter = this.activeFilter();
    const list = this.allRequests();
    return filter === 'All' ? list : list.filter((r) => r.status === filter);
  });

  ngOnInit(): void {
    this.loadTeamRequests();
  }

  loadTeamRequests(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.leaveService.getTeamRequests().subscribe({
      next: (items) => {
        this.allRequests.set(items);
        this.isLoading.set(false);
      },
      error: (err: Error) => {
        this.errorMessage.set(err.message);
        this.isLoading.set(false);
      }
    });
  }

  isOwnRequest(req: LeaveRequestItem): boolean {
    return req.userId === this.authService.user()?.id;
  }

  startReview(requestId: number): void {
    this.reviewingRequestId.set(requestId);
    this.commentDraft = '';
  }

  cancelReview(): void {
    this.reviewingRequestId.set(null);
    this.commentDraft = '';
  }

  submitReview(requestId: number, approve: boolean): void {
    this.processingId.set(requestId);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    const payload = { managerComment: this.commentDraft.trim() || null };
    const call$ = approve
      ? this.leaveService.approveRequest(requestId, payload)
      : this.leaveService.rejectRequest(requestId, payload);

    call$.subscribe({
      next: (updated) => {
        this.processingId.set(null);
        this.reviewingRequestId.set(null);
        this.commentDraft = '';
        this.successMessage.set(
          approve
            ? `Request #${updated.id} approved for ${updated.employeeName}. ${updated.totalDays} ${updated.leaveType} day(s) deducted atomically.`
            : `Request #${updated.id} rejected for ${updated.employeeName}.`
        );
        this.loadTeamRequests();
      },
      error: (err: Error) => {
        this.processingId.set(null);
        this.errorMessage.set(err.message);
      }
    });
  }
}
