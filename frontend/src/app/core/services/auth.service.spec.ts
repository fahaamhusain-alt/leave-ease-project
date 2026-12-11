import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { LoginResponse } from '../models/leave.models';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([])
      ]
    });
    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('should store JWT and update user state on login', () => {
    const mockResponse: LoginResponse = {
      token: 'jwt-demo-token',
      expiresAtUtc: new Date(Date.now() + 60 * 60 * 1000).toISOString(),
      user: {
        id: 1,
        fullName: 'Aarav Sharma',
        email: 'employee@leaveease.com',
        role: 'Employee',
        department: 'Engineering'
      }
    };

    service.login({ email: 'employee@leaveease.com', password: 'Employee@123' }).subscribe((res) => {
      expect(res.user.role).toBe('Employee');
      expect(service.isAuthenticated()).toBeTrue();
      expect(service.getToken()).toBe('jwt-demo-token');
    });

    const req = httpMock.expectOne('/api/v1/auth/login');
    expect(req.request.method).toBe('POST');
    req.flush(mockResponse);
  });

  it('should store JWT and update user state on register', () => {
    const mockResponse: LoginResponse = {
      token: 'jwt-register-token',
      expiresAtUtc: new Date(Date.now() + 60 * 60 * 1000).toISOString(),
      user: {
        id: 4,
        fullName: 'Rohan Verma',
        email: 'rohan@leaveease.com',
        role: 'Employee',
        department: 'Engineering'
      }
    };

    service
      .register({
        fullName: 'Rohan Verma',
        email: 'rohan@leaveease.com',
        department: 'Engineering',
        password: 'Password@123'
      })
      .subscribe((res) => {
        expect(res.user.email).toBe('rohan@leaveease.com');
        expect(service.isAuthenticated()).toBeTrue();
        expect(service.getToken()).toBe('jwt-register-token');
      });

    const req = httpMock.expectOne('/api/v1/auth/register');
    expect(req.request.method).toBe('POST');
    req.flush(mockResponse);
  });

  it('should clear storage and navigate to login on logout', () => {
    spyOn(router, 'navigate').and.returnValue(Promise.resolve(true));
    localStorage.setItem('leaveease_jwt', 'token');
    service.logout(true);

    expect(localStorage.getItem('leaveease_jwt')).toBeNull();
    expect(service.isAuthenticated()).toBeFalse();
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });
});
