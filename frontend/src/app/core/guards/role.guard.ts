import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { UserRole } from '../models/leave.models';

export const roleGuard: CanActivateFn = (route) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (!authService.isAuthenticated()) {
    return router.createUrlTree(['/login']);
  }

  const allowedRoles = (route.data?.['roles'] as UserRole[] | undefined) ?? [];
  if (allowedRoles.length === 0 || authService.hasRole(allowedRoles)) {
    return true;
  }

  // Prevent employees from entering Manager-only routes in the Angular UI.
  return router.createUrlTree(['/employee'], {
    queryParams: { accessDenied: 'managerOnly' }
  });
};
