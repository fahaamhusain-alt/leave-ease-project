import { Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators
} from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

export const passwordsMatchValidator: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const password = group.get('password')?.value as string | null;
  const confirmPassword = group.get('confirmPassword')?.value as string | null;
  if (!password || !confirmPassword) {
    return null;
  }
  return password !== confirmPassword ? { passwordMismatch: true } : null;
};

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="row justify-content-center align-items-center min-vh-100 py-5">
      <div class="col-12 col-md-8 col-lg-5">
        <div class="le-card p-4 p-md-5">
          <div class="text-center mb-4">
            <div class="d-inline-flex align-items-center justify-content-center bg-primary bg-opacity-10 text-primary rounded-circle mb-3" style="width: 56px; height: 56px;">
              <i class="bi bi-calendar2-check-fill fs-3"></i>
            </div>
            <h1 class="h3 fw-bold mb-1">LeaveEase Portal</h1>
            <p class="text-secondary mb-0">Corporate Employee Leave &amp; Approval System</p>
          </div>

          <!-- Sign In / Sign Up Mode Switch -->
          <div class="btn-group w-100 mb-4" role="tablist" aria-label="Authentication mode">
            <button
              type="button"
              role="tab"
              class="btn fw-semibold"
              [attr.aria-selected]="authMode() === 'login'"
              [class.btn-primary]="authMode() === 'login'"
              [class.btn-outline-primary]="authMode() !== 'login'"
              (click)="switchMode('login')">
              <i class="bi bi-box-arrow-in-right me-1"></i>Sign In
            </button>
            <button
              type="button"
              role="tab"
              class="btn fw-semibold"
              [attr.aria-selected]="authMode() === 'register'"
              [class.btn-primary]="authMode() === 'register'"
              [class.btn-outline-primary]="authMode() !== 'register'"
              (click)="switchMode('register')">
              <i class="bi bi-person-plus me-1"></i>Sign Up
            </button>
          </div>

          @if (errorMessage()) {
            <div class="alert alert-danger d-flex align-items-center gap-2" role="alert">
              <i class="bi bi-exclamation-triangle-fill"></i>
              <span>{{ errorMessage() }}</span>
            </div>
          }

          @if (authMode() === 'login') {
            <form [formGroup]="loginForm" (ngSubmit)="onSubmit()" novalidate>
              <div class="mb-3">
                <label for="email" class="form-label fw-semibold">Corporate Email</label>
                <input
                  id="email"
                  type="email"
                  class="form-control"
                  formControlName="email"
                  placeholder="name@leaveease.com"
                  [class.is-invalid]="isLoginInvalid('email')"
                  autocomplete="username" />
                @if (isLoginInvalid('email')) {
                  <div class="invalid-feedback">Please enter a valid corporate email address.</div>
                }
              </div>

              <div class="mb-4">
                <label for="password" class="form-label fw-semibold">Password</label>
                <input
                  id="password"
                  type="password"
                  class="form-control"
                  formControlName="password"
                  placeholder="Enter your password"
                  [class.is-invalid]="isLoginInvalid('password')"
                  autocomplete="current-password" />
                @if (isLoginInvalid('password')) {
                  <div class="invalid-feedback">Password must be at least 6 characters.</div>
                }
              </div>

              <button
                type="submit"
                class="btn btn-primary w-100 py-2 fw-semibold"
                [disabled]="isSubmitting()">
                @if (isSubmitting()) {
                  <span class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
                  Signing in...
                } @else {
                  <i class="bi bi-box-arrow-in-right me-2"></i>Sign In with JWT
                }
              </button>
            </form>

            <div class="text-center mt-3 small text-secondary">
              New to LeaveEase?
              <button type="button" class="btn btn-link btn-sm p-0 align-baseline fw-semibold" (click)="switchMode('register')">
                Create an employee account
              </button>
            </div>
          } @else {
            <form [formGroup]="registerForm" (ngSubmit)="onRegisterSubmit()" novalidate>
              <div class="mb-3">
                <label for="regFullName" class="form-label fw-semibold">Full Name</label>
                <input
                  id="regFullName"
                  type="text"
                  class="form-control"
                  formControlName="fullName"
                  placeholder="e.g., Rohan Verma"
                  [class.is-invalid]="isRegisterInvalid('fullName')"
                  autocomplete="name" />
                @if (isRegisterInvalid('fullName')) {
                  <div class="invalid-feedback">Please enter your full name (2–100 characters).</div>
                }
              </div>

              <div class="mb-3">
                <label for="regEmail" class="form-label fw-semibold">Corporate Email</label>
                <input
                  id="regEmail"
                  type="email"
                  class="form-control"
                  formControlName="email"
                  placeholder="rohan@leaveease.com"
                  [class.is-invalid]="isRegisterInvalid('email')"
                  autocomplete="email" />
                @if (isRegisterInvalid('email')) {
                  <div class="invalid-feedback">Please enter a valid corporate email address.</div>
                }
              </div>

              <div class="mb-3">
                <label for="regDepartment" class="form-label fw-semibold">Department</label>
                <input
                  id="regDepartment"
                  type="text"
                  class="form-control"
                  formControlName="department"
                  placeholder="e.g., Engineering, QA, Product"
                  [class.is-invalid]="isRegisterInvalid('department')" />
                @if (isRegisterInvalid('department')) {
                  <div class="invalid-feedback">Department is required (2–80 characters).</div>
                }
              </div>

              <div class="row g-2 mb-3">
                <div class="col-12 col-sm-6">
                  <label for="regPassword" class="form-label fw-semibold">Password</label>
                  <input
                    id="regPassword"
                    type="password"
                    class="form-control"
                    formControlName="password"
                    placeholder="Min 6 characters"
                    [class.is-invalid]="isRegisterInvalid('password')"
                    autocomplete="new-password" />
                  @if (isRegisterInvalid('password')) {
                    <div class="invalid-feedback">At least 6 characters required.</div>
                  }
                </div>
                <div class="col-12 col-sm-6">
                  <label for="regConfirmPassword" class="form-label fw-semibold">Confirm Password</label>
                  <input
                    id="regConfirmPassword"
                    type="password"
                    class="form-control"
                    formControlName="confirmPassword"
                    placeholder="Re-enter password"
                    [class.is-invalid]="isRegisterInvalid('confirmPassword') || (registerForm.hasError('passwordMismatch') && registerForm.controls.confirmPassword.touched)"
                    autocomplete="new-password" />
                  @if (registerForm.hasError('passwordMismatch') && registerForm.controls.confirmPassword.touched) {
                    <div class="invalid-feedback">Passwords do not match.</div>
                  } @else if (isRegisterInvalid('confirmPassword')) {
                    <div class="invalid-feedback">Please confirm your password.</div>
                  }
                </div>
              </div>

              <div class="alert alert-info py-2 px-3 small mb-3">
                <i class="bi bi-info-circle me-1"></i>
                New accounts are registered with the <strong>Employee</strong> role and provisioned with 18 Annual, 10 Sick, and 6 Casual leave days.
              </div>

              <button
                type="submit"
                class="btn btn-primary w-100 py-2 fw-semibold"
                [disabled]="isSubmitting()">
                @if (isSubmitting()) {
                  <span class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
                  Creating account...
                } @else {
                  <i class="bi bi-person-plus-fill me-2"></i>Sign Up &amp; Continue
                }
              </button>
            </form>

            <div class="text-center mt-3 small text-secondary">
              Already have an account?
              <button type="button" class="btn btn-link btn-sm p-0 align-baseline fw-semibold" (click)="switchMode('login')">
                Sign in here
              </button>
            </div>
          }

          <hr class="my-4" />

          <div>
            <div class="small text-uppercase fw-semibold text-secondary mb-2">
              Quick Demo Credentials (Live Panel Walkthrough)
            </div>
            <div class="d-grid gap-2">
              <button
                type="button"
                class="btn btn-outline-primary btn-sm text-start d-flex justify-content-between align-items-center"
                (click)="quickLogin('employee@leaveease.com', 'Employee@123')">
                <span><i class="bi bi-person me-2"></i>Aarav Sharma (employee&#64;leaveease.com)</span>
                <span class="badge bg-info text-dark">Employee</span>
              </button>
              <button
                type="button"
                class="btn btn-outline-primary btn-sm text-start d-flex justify-content-between align-items-center"
                (click)="quickLogin('priya@leaveease.com', 'Employee@123')">
                <span><i class="bi bi-person me-2"></i>Priya Nair (priya&#64;leaveease.com)</span>
                <span class="badge bg-info text-dark">Employee</span>
              </button>
              <button
                type="button"
                class="btn btn-outline-dark btn-sm text-start d-flex justify-content-between align-items-center"
                (click)="quickLogin('manager@leaveease.com', 'Manager@123')">
                <span><i class="bi bi-shield-lock me-2"></i>Vikram Mehta (manager&#64;leaveease.com)</span>
                <span class="badge bg-warning text-dark">Manager</span>
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  `
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly authMode = signal<'login' | 'register'>('login');
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly loginForm = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(6)]]
  });

  readonly registerForm = this.fb.nonNullable.group(
    {
      fullName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
      email: ['', [Validators.required, Validators.email, Validators.maxLength(150)]],
      department: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(80)]],
      password: ['', [Validators.required, Validators.minLength(6), Validators.maxLength(100)]],
      confirmPassword: ['', [Validators.required]]
    },
    { validators: [passwordsMatchValidator] }
  );

  constructor() {
    if (this.authService.isAuthenticated()) {
      const target = this.authService.isManager() ? '/manager' : '/employee';
      void this.router.navigate([target]);
    }
  }

  switchMode(mode: 'login' | 'register'): void {
    this.authMode.set(mode);
    this.errorMessage.set(null);
  }

  isLoginInvalid(controlName: 'email' | 'password'): boolean {
    const control = this.loginForm.controls[controlName];
    return control.invalid && (control.dirty || control.touched);
  }

  isRegisterInvalid(controlName: 'fullName' | 'email' | 'department' | 'password' | 'confirmPassword'): boolean {
    const control = this.registerForm.controls[controlName];
    return control.invalid && (control.dirty || control.touched);
  }

  quickLogin(email: string, password: string): void {
    this.authMode.set('login');
    this.loginForm.setValue({ email, password });
    this.onSubmit();
  }

  onSubmit(): void {
    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    this.authService.login(this.loginForm.getRawValue()).subscribe({
      next: (res) => {
        this.isSubmitting.set(false);
        const destination = res.user.role === 'Manager' ? '/manager' : '/employee';
        void this.router.navigate([destination]);
      },
      error: (err: Error) => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.message);
      }
    });
  }

  onRegisterSubmit(): void {
    if (this.registerForm.invalid) {
      this.registerForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    const { fullName, email, department, password } = this.registerForm.getRawValue();
    this.authService.register({ fullName, email, department, password }).subscribe({
      next: () => {
        this.isSubmitting.set(false);
        void this.router.navigate(['/employee']);
      },
      error: (err: Error) => {
        this.isSubmitting.set(false);
        this.errorMessage.set(err.message);
      }
    });
  }
}
