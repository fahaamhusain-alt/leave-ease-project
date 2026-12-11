import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { EmployeeDashboardComponent } from './employee-dashboard.component';
import { LeaveService } from '../../core/services/leave.service';

describe('EmployeeDashboardComponent', () => {
  let fixture: ComponentFixture<EmployeeDashboardComponent>;
  let component: EmployeeDashboardComponent;
  let leaveServiceSpy: jasmine.SpyObj<LeaveService>;

  beforeEach(async () => {
    leaveServiceSpy = jasmine.createSpyObj<LeaveService>('LeaveService', [
      'getMyBalances',
      'getMyRequests',
      'createLeaveRequest'
    ]);

    leaveServiceSpy.getMyBalances.and.returnValue(
      of([{ id: 1, leaveType: 'Annual', totalAllocatedDays: 18, usedDays: 3, remainingDays: 15 }])
    );
    leaveServiceSpy.getMyRequests.and.returnValue(of([]));

    await TestBed.configureTestingModule({
      imports: [EmployeeDashboardComponent],
      providers: [
        provideRouter([]),
        { provide: LeaveService, useValue: leaveServiceSpy }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(EmployeeDashboardComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should mark form invalid when endDate is before startDate', () => {
    component.leaveForm.patchValue({
      leaveType: 'Annual',
      startDate: '2026-12-15',
      endDate: '2026-12-10',
      reason: 'Vacation break'
    });

    expect(component.leaveForm.hasError('dateRangeInvalid')).toBeTrue();
    expect(component.leaveForm.invalid).toBeTrue();
  });

  it('should display remaining balance fetched from service', () => {
    expect(component.balances().length).toBe(1);
    expect(component.balances()[0].remainingDays).toBe(15);
  });
});
