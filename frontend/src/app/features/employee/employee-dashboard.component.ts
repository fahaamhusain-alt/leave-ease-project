import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators
} from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { forkJoin } from 'rxjs';
import { LeaveService } from '../../core/services/leave.service';
import { LeaveBalance, LeaveRequestItem, LeaveType } from '../../core/models/leave.models';

export const dateRangeValidator: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const start = group.get('startDate')?.value as string | null;
  const end = group.get('endDate')?.value as string | null;
  if (!start || !end) {
    return null;
  }
  return end < start ? { dateRangeInvalid: true } : null;
};

@Component({
  selector: 'app-employee-dashboard',
  standalone: true,
  imports: [ReactiveFormsModule, DatePipe],
  template: `
    <div class="d-flex flex-wrap justify-content-between align-items-center mb-4 gap-2">
      <div>
        <h1 class="h3 fw-bold mb-1">My Leave Portal</h1>
        <p class="text-secondary mb-0">Check remaining leave balances, apply for leave, and track approval status.</p>
      </div>
      <button type="button" class="btn btn-outline-secondary btn-sm" (click)="loadDashboard()" [disabled]="isLoading()">
        <i class="bi bi-arrow-clockwise me-1"></i>Refresh
      </button>
    </div>

    @if (accessDeniedWarning()) {
      <div class="alert alert-warning d-flex align-items-center gap-2" role="alert">
        <i class="bi bi-shield-exclamation fs-5"></i>
        <div>
          <strong>Role Guard Active:</strong> Only users with the <code>Manager</code> role can access the Manager Approvals portal.
        </div>
      </div>
    }

    @if (errorMessage()) {
      <div class="alert alert-danger alert-dismissible fade show" role="alert">
        <i class="bi bi-exclamation-circle me-2"></i>{{ errorMessage() }}
        <button type="button" class="btn-close" aria-label="Close" (click)="errorMessage.set(null)"></button>
      </div>
    }

    @if (successMessage()) {
      <div class="alert alert-success alert-dismissible fade show" role="alert">
        <i class="bi bi-check-circle-fill me-2"></i>{{ successMessage() }}
        <button type="button" class="btn-close" aria-label="Close" (click)="successMessage.set(null)"></button>
      </div>
    }

    <!-- Leave Balance Cards -->
    <section aria-label="Leave balances" class="row g-3 mb-4">
      @for (bal of balances(); track bal.id) {
        <div class="col-12 col-md-4">
          <div class="le-card p-3 h-100">
            <div class="d-flex justify-content-between align-items-start mb-2">
              <div>
                <span class="text-uppercase small fw-semibold text-secondary">{{ bal.leaveType }} Leave</span>
                <div class="display-6 fw-bold text-primary mb-0">{{ bal.remainingDays }}</div>
                <div class="small text-secondary">days remaining</div>
              </div>
              <span class="badge bg-primary bg-opacity-10 text-primary px-2 py-1">
                {{ bal.usedDays }} / {{ bal.totalAllocatedDays }} used
              </span>
            </div>
            <div class="progress" style="height: 6px;" role="progressbar" [attr.aria-valuenow]="bal.remainingDays" [attr.aria-valuemax]="bal.totalAllocatedDays">
              <div
                class="progress-bar bg-primary"
                [style.width.%]="bal.totalAllocatedDays > 0 ? (bal.remainingDays / bal.totalAllocatedDays) * 100 : 0">
              </div>
            </div>
          </div>
        </div>
      }
    </section>

    <div class="row g-4">
      <!-- Submit Leave Form -->
      <div class="col-12 col-lg-5">
        <section class="le-card p-4" aria-label="Apply for leave">
          <h2 class="h5 fw-bold mb-3">
            <i class="bi bi-pencil-square text-primary me-2"></i>Apply for Leave
          </h2>

          <form [formGroup]="leaveForm" (ngSubmit)="onSubmit()" novalidate>
            <div class="mb-3">
              <label for="leaveType" class="form-label fw-semibold">Leave Type</label>
              <select id="leaveType" class="form-select" formControlName="leaveType">
                <option value="Annual">Annual Leave</option>
                <option value="Sick">Sick Leave</option>
                <option value="Casual">Casual Leave</option>
              </select>
            </div>

            <div class="row g-2 mb-3">
              <div class="col-6">
                <label for="startDate" class="form-label fw-semibold">Start Date</label>
                <input
                  id="startDate"
                  type="date"
                  class="form-control"
                  formControlName="startDate"
                  [class.is-invalid]="isFieldInvalid('startDate')" />
                @if (isFieldInvalid('startDate')) {
                  <div class="invalid-feedback">Start date is required.</div>
                }
              </div>
              <div class="col-6">
                <label for="endDate" class="form-label fw-semibold">End Date</label>
                <input
                  id="endDate"
                  type="date"
                  class="form-control"
                  formControlName="endDate"
                  [class.is-invalid]="isFieldInvalid('endDate') || leaveForm.hasError('dateRangeInvalid')" />
                @if (leaveForm.hasError('dateRangeInvalid')) {
                  <div class="invalid-feedback">End date must be on or after start date.</div>
                } @else if (isFieldInvalid('endDate')) {
                  <div class="invalid-feedback">End date is required.</div>
                }
              </div>
            </div>

            @if (requestedDays() > 0) {
              <div
                class="alert py-2 px-3 small mb-3"
                [class.alert-info]="!exceedsSelectedBalance()"
                [class.alert-danger]="exceedsSelectedBalance()">
                <strong>Duration:</strong> {{ requestedDays() }} day(s) &middot;
                <strong>Available {{ selectedLeaveType() }}:</strong> {{ selectedBalanceRemaining() }} day(s)
                @if (exceedsSelectedBalance()) {
                  <div class="mt-1 fw-semibold">Requested days exceed your remaining balance.</div>
                }
              </div>
            }

            <div class="mb-3">
              <label for="reason" class="form-label fw-semibold">Reason</label>
              <textarea
                id="reason"
                rows="3"
                class="form-control"
                formControlName="reason"
                placeholder="Briefly describe the reason for your leave (min 5 characters)..."
                [class.is-invalid]="isFieldInvalid('reason')"></textarea>
              @if (isFieldInvalid('reason')) {
                <div class="invalid-feedback">Please provide a reason (5–500 characters).</div>
              }
            </div>

            <button
              type="submit"
              class="btn btn-primary w-100 fw-semibold"
              [disabled]="isSubmitting() || exceedsSelectedBalance()">
              @if (isSubmitting()) {
                <span class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
                Submitting...
              } @else {
                <i class="bi bi-send me-2"></i>Submit Leave Request
              }
            </button>
          </form>
        </section>
      </div>

      <!-- My Requests History -->
      <div class="col-12 col-lg-7">
        <section class="le-card p-4 h-100" aria-label="My leave requests">
          <div class="d-flex justify-content-between align-items-center mb-3">
            <h2 class="h5 fw-bold mb-0">
              <i class="bi bi-clock-history text-primary me-2"></i>My Leave History
            </h2>
            <span class="badge bg-secondary-subtle text-dark">{{ requests().length }} request(s)</span>
          </div>

          @if (isLoading()) {
            <div class="text-center py-5 text-secondary">
              <div class="spinner-border text-primary mb-2" role="status"></div>
              <div>Loading leave records...</div>
            </div>
          } @else if (requests().length === 0) {
            <div class="text-center py-5 text-secondary">
              <i class="bi bi-inbox fs-2 d-block mb-2"></i>
              No leave requests submitted yet.
            </div>
          } @else {
            <div class="table-responsive">
              <table class="table table-hover align-middle mb-0">
                <thead class="table-light">
                  <tr>
                    <th>Type</th>
                    <th>Dates</th>
                    <th>Days</th>
                    <th>Reason &amp; Review</th>
                    <th>Status</th>
                  </tr>
                </thead>
                <tbody>
                  @for (req of requests(); track req.id) {
                    <tr>
                      <td class="fw-semibold">{{ req.leaveType }}</td>
                      <td class="small text-nowrap">
                        {{ req.startDate | date:'MMM d, y' }} &rarr; {{ req.endDate | date:'MMM d, y' }}
                      </td>
                      <td>
                        <span class="badge bg-light text-dark border">{{ req.totalDays }}d</span>
                      </td>
                      <td class="small">
                        <div>{{ req.reason }}</div>
                        @if (req.managerComment) {
                          <div class="text-secondary mt-1">
                            <i class="bi bi-chat-left-text me-1"></i>
                            <strong>{{ req.reviewedByName }}:</strong> {{ req.managerComment }}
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
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </section>
      </div>
    </div>
  `
})
export class EmployeeDashboardComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly leaveService = inject(LeaveService);
  private readonly route = inject(ActivatedRoute);

  readonly balances = signal<LeaveBalance[]>([]);
  readonly requests = signal<LeaveRequestItem[]>([]);
  readonly isLoading = signal(false);
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);
  readonly accessDeniedWarning = signal(false);

  private readonly formValuesSignal = signal<{ leaveType: LeaveType; startDate: string; endDate: string }>({
    leaveType: 'Annual',
    startDate: this.toIsoDate(new Date()),
    endDate: this.toIsoDate(new Date())
  });

  readonly leaveForm = this.fb.nonNullable.group(
    {
      leaveType: ['Annual' as LeaveType, [Validators.required]],
      startDate: [this.toIsoDate(new Date()), [Validators.required]],
      endDate: [this.toIsoDate(new Date()), [Validators.required]],
      reason: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(500)]]
    },
    { validators: [dateRangeValidator] }
  );

  readonly selectedLeaveType = computed(() => this.formValuesSignal().leaveType);

  readonly requestedDays = computed(() => {
    const { startDate, endDate } = this.formValuesSignal();
    if (!startDate || !endDate || endDate < startDate) {
      return 0;
    }
    const start = new Date(`${startDate}T00:00:00Z`).getTime();
    const end = new Date(`${endDate}T00:00:00Z`).getTime();
    return Math.floor((end - start) / 86_400_000) + 1;
  });

  readonly selectedBalanceRemaining = computed(() => {
    const type = this.selectedLeaveType();
    return this.balances().find((b) => b.leaveType === type)?.remainingDays ?? 0;
  });

  readonly exceedsSelectedBalance = computed(
    () => this.requestedDays() > 0 && this.requestedDays() > this.selectedBalanceRemaining()
  );

  constructor() {
    this.leaveForm.valueChanges.subscribe(() => {
      const raw = this.leaveForm.getRawValue();
      this.formValuesSignal.set({
        leaveType: raw.leaveType,
        startDate: raw.startDate,
        endDate: raw.endDate
      });
    });
  }

  ngOnInit(): void {
    this.route.queryParamMap.subscribe((params) => {
      this.accessDeniedWarning.set(params.get('accessDenied') === 'managerOnly');
    });
    this.loadDashboard();
  }

  loadDashboard(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    forkJoin({
      balances: this.leaveService.getMyBalances(),
      requests: this.leaveService.getMyRequests()
    }).subscribe({
      next: ({ balances, requests }) => {
        this.balances.set(balances);
        this.requests.set(requests);
        this.isLoading.set(false);
      },
      error: (err: Error) => {
        this.errorMessage.set(err.message);
        this.isLoading.set(false);
      }
    });
  }

  isFieldInvalid(name: 'startDate' | 'endDate' | 'reason'): boolean {
    const ctrl = this.leaveForm.controls[name];
    return ctrl.invalid && (ctrl.dirty || ctrl.touched);
  }

  onSubmit(): void {
    if (this.leaveForm.invalid || this.exceedsSelectedBalance()) {
      this.leaveForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.leaveService.createLeaveRequest(this.leaveForm.getRawValue()).subscribe({
      next: (created) => {
        this.isSubmitting.set(false);
        this.successMessage.set(
          `Leave request #${created.id} (${created.totalDays} day(s) of ${created.leaveType}) submitted and awaiting manager approval.`
        );
        this.leaveForm.patchValue({ reason: '' });
        this.leaveForm.markAsPristine();
        this.leaveForm.markAsUntouched();
        this.loadDashboard();
      },
      error: (err: Error) => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.message);
      }
    });
  }

  private toIsoDate(date: Date): string {
    return date.toISOString().slice(0, 10);
  }
}
