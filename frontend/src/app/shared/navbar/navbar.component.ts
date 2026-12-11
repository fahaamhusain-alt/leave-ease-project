import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive],
  template: `
    <nav class="navbar navbar-expand-lg navbar-dark le-navbar shadow-sm" aria-label="Main navigation">
      <div class="container">
        <a class="navbar-brand fw-bold d-flex align-items-center gap-2" routerLink="/employee">
          <i class="bi bi-calendar2-check-fill text-info"></i>
          <span>LeaveEase</span>
        </a>

        <button
          class="navbar-toggler"
          type="button"
          data-bs-toggle="collapse"
          data-bs-target="#leaveEaseNav"
          aria-controls="leaveEaseNav"
          aria-expanded="false"
          aria-label="Toggle navigation">
          <span class="navbar-toggler-icon"></span>
        </button>

        <div class="collapse navbar-collapse" id="leaveEaseNav">
          <ul class="navbar-nav me-auto mb-2 mb-lg-0">
            <li class="nav-item">
              <a class="nav-link" routerLink="/employee" routerLinkActive="active fw-semibold">
                <i class="bi bi-person-badge me-1"></i>My Leave Portal
              </a>
            </li>
            @if (authService.isManager()) {
              <li class="nav-item">
                <a class="nav-link" routerLink="/manager" routerLinkActive="active fw-semibold">
                  <i class="bi bi-shield-check me-1"></i>Manager Approvals
                </a>
              </li>
            }
          </ul>

          @if (authService.user(); as user) {
            <div class="d-flex align-items-center gap-3 text-white">
              <div class="text-end small d-none d-md-block">
                <div class="fw-semibold">{{ user.fullName }}</div>
                <div class="text-white-50">{{ user.department }} &middot; {{ user.email }}</div>
              </div>
              <span
                class="badge rounded-pill px-3 py-2"
                [class.bg-warning]="user.role === 'Manager'"
                [class.text-dark]="user.role === 'Manager'"
                [class.bg-info]="user.role === 'Employee'"
                [class.text-dark]="user.role === 'Employee'">
                {{ user.role }}
              </span>
              <button
                type="button"
                class="btn btn-outline-light btn-sm"
                (click)="authService.logout()">
                <i class="bi bi-box-arrow-right me-1"></i>Sign Out
              </button>
            </div>
          }
        </div>
      </div>
    </nav>
  `
})
export class NavbarComponent {
  readonly authService = inject(AuthService);
}
