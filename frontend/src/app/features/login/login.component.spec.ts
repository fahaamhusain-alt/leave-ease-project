import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { LoginComponent } from './login.component';
import { AuthService } from '../../core/services/auth.service';
import { LoginResponse } from '../../core/models/leave.models';

describe('LoginComponent', () => {
  let fixture: ComponentFixture<LoginComponent>;
  let component: LoginComponent;
  let authServiceSpy: jasmine.SpyObj<AuthService>;
  let router: Router;

  beforeEach(async () => {
    authServiceSpy = jasmine.createSpyObj<AuthService>('AuthService', [
      'login',
      'register',
      'isAuthenticated',
      'isManager'
    ]);
    authServiceSpy.isAuthenticated.and.returnValue(false);
    authServiceSpy.isManager.and.returnValue(false);

    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: authServiceSpy }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(LoginComponent);
    component = fixture.componentInstance;
    router = TestBed.inject(Router);
    fixture.detectChanges();
  });

  it('should switch to Sign Up mode when Sign Up tab button is clicked', () => {
    const buttons = Array.from(fixture.nativeElement.querySelectorAll('button[role="tab"]')) as HTMLButtonElement[];
    const signUpTab = buttons.find((b) => b.textContent?.includes('Sign Up'));
    expect(signUpTab).toBeDefined();

    signUpTab!.click();
    fixture.detectChanges();

    expect(component.authMode()).toBe('register');
    expect(fixture.nativeElement.querySelector('#regFullName')).not.toBeNull();
  });

  it('should flag passwordMismatch when confirmPassword differs from password', () => {
    component.switchMode('register');
    component.registerForm.setValue({
      fullName: 'Rohan Verma',
      email: 'rohan@leaveease.com',
      department: 'Engineering',
      password: 'Password@123',
      confirmPassword: 'Different@123'
    });

    expect(component.registerForm.hasError('passwordMismatch')).toBeTrue();
    expect(component.registerForm.invalid).toBeTrue();
  });

  it('should call AuthService.register and navigate to /employee on valid sign up', () => {
    spyOn(router, 'navigate').and.returnValue(Promise.resolve(true));
    const mockResponse: LoginResponse = {
      token: 'jwt-token',
      expiresAtUtc: new Date(Date.now() + 3600_000).toISOString(),
      user: {
        id: 10,
        fullName: 'Rohan Verma',
        email: 'rohan@leaveease.com',
        role: 'Employee',
        department: 'Engineering'
      }
    };
    authServiceSpy.register.and.returnValue(of(mockResponse));

    component.switchMode('register');
    component.registerForm.setValue({
      fullName: 'Rohan Verma',
      email: 'rohan@leaveease.com',
      department: 'Engineering',
      password: 'Password@123',
      confirmPassword: 'Password@123'
    });

    component.onRegisterSubmit();

    expect(authServiceSpy.register).toHaveBeenCalledWith({
      fullName: 'Rohan Verma',
      email: 'rohan@leaveease.com',
      department: 'Engineering',
      password: 'Password@123'
    });
    expect(router.navigate).toHaveBeenCalledWith(['/employee']);
  });
});
