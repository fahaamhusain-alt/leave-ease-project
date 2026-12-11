import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, provideRouter, RouterStateSnapshot, UrlTree } from '@angular/router';
import { roleGuard } from './role.guard';
import { AuthService } from '../services/auth.service';

describe('roleGuard', () => {
  let authStub: jasmine.SpyObj<AuthService>;

  beforeEach(() => {
    authStub = jasmine.createSpyObj<AuthService>('AuthService', ['isAuthenticated', 'hasRole']);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: authStub }
      ]
    });
  });

  it('should block Employee from Manager route and redirect to /employee', () => {
    authStub.isAuthenticated.and.returnValue(true);
    authStub.hasRole.and.returnValue(false);

    const route = { data: { roles: ['Manager'] } } as unknown as ActivatedRouteSnapshot;
    const state = {} as RouterStateSnapshot;

    const result = TestBed.runInInjectionContext(() => roleGuard(route, state));
    expect(result instanceof UrlTree).toBeTrue();
    expect((result as UrlTree).toString()).toContain('/employee?accessDenied=managerOnly');
  });

  it('should allow Manager onto Manager route', () => {
    authStub.isAuthenticated.and.returnValue(true);
    authStub.hasRole.and.returnValue(true);

    const route = { data: { roles: ['Manager'] } } as unknown as ActivatedRouteSnapshot;
    const state = {} as RouterStateSnapshot;

    const result = TestBed.runInInjectionContext(() => roleGuard(route, state));
    expect(result).toBeTrue();
  });
});
