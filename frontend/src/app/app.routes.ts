import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';
import { LoginComponent } from './features/login/login.component';
import { EmployeeDashboardComponent } from './features/employee/employee-dashboard.component';
import { ManagerDashboardComponent } from './features/manager/manager-dashboard.component';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  { path: 'login', component: LoginComponent, title: 'Login — LeaveEase' },
  {
    path: 'employee',
    component: EmployeeDashboardComponent,
    canActivate: [authGuard],
    title: 'My Leaves — LeaveEase'
  },
  {
    path: 'manager',
    component: ManagerDashboardComponent,
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Manager'] },
    title: 'Team Approvals — LeaveEase'
  },
  { path: '**', redirectTo: 'login' }
];
