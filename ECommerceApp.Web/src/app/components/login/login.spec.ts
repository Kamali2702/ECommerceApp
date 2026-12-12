import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { Login } from './login';

describe('Login', () => {
  let component: Login;
  let fixture: ComponentFixture<Login>;
  let authMock: { login: ReturnType<typeof vi.fn> };
  let routerMock: { navigateByUrl: ReturnType<typeof vi.fn> };
  let returnUrl: string | null;

  beforeEach(async () => {
    authMock = { login: vi.fn() };
    routerMock = { navigateByUrl: vi.fn().mockResolvedValue(true) };
    returnUrl = null;

    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        { provide: AuthService, useValue: authMock },
        { provide: Router, useValue: routerMock },
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              queryParamMap: {
                get: vi.fn(() => returnUrl)
              }
            }
          }
        }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Login);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.clearAllMocks();
  });

  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  it('should mark fields touched and avoid API call when form is invalid', () => {
    component.onSubmit();

    expect(component.loginForm.controls.email.touched).toBe(true);
    expect(component.loginForm.controls.password.touched).toBe(true);
    expect(authMock.login).not.toHaveBeenCalled();
  });

  it('should login successfully and navigate Admin to dashboard', () => {
    authMock.login.mockReturnValue(of({ role: 'Admin' }));
    component.loginForm.setValue({
      email: 'admin@example.com',
      password: 'Password123'
    });

    component.onSubmit();

    expect(authMock.login).toHaveBeenCalledWith({
      email: 'admin@example.com',
      password: 'Password123'
    });
    expect(component.loading()).toBe(false);
    expect(routerMock.navigateByUrl).toHaveBeenCalledWith('/admin-dashboard');
  });

  it('should navigate Customer to customer dashboard', () => {
    authMock.login.mockReturnValue(of({ role: 'Customer' }));
    component.loginForm.setValue({
      email: 'customer@example.com',
      password: 'Password123'
    });

    component.onSubmit();

    expect(routerMock.navigateByUrl).toHaveBeenCalledWith('/customer-dashboard');
  });

  it('should use a safe internal return URL after login', () => {
    returnUrl = '/orders';
    authMock.login.mockReturnValue(of({ role: 'Customer' }));
    component.loginForm.setValue({
      email: 'customer@example.com',
      password: 'Password123'
    });

    component.onSubmit();

    expect(routerMock.navigateByUrl).toHaveBeenCalledWith('/orders');
  });

  it('should reject an external return URL and use role dashboard', () => {
    returnUrl = '//malicious.example';
    authMock.login.mockReturnValue(of({ role: 'Customer' }));
    component.loginForm.setValue({
      email: 'customer@example.com',
      password: 'Password123'
    });

    component.onSubmit();

    expect(routerMock.navigateByUrl).toHaveBeenCalledWith('/customer-dashboard');
  });

  it('should display an authentication error for invalid credentials', () => {
    authMock.login.mockReturnValue(
      throwError(() => ({ status: 401 }))
    );
    component.loginForm.setValue({
      email: 'wrong@example.com',
      password: 'WrongPassword'
    });

    component.onSubmit();

    expect(component.errorMessage()).toBe('Invalid email or password.');
    expect(component.loading()).toBe(false);
  });

  it('should display the server message for other login errors', () => {
    authMock.login.mockReturnValue(
      throwError(() => ({
        status: 500,
        error: { message: 'Server unavailable' }
      }))
    );
    component.loginForm.setValue({
      email: 'customer@example.com',
      password: 'Password123'
    });

    component.onSubmit();

    expect(component.errorMessage()).toBe('Server unavailable');
    expect(component.loading()).toBe(false);
  });
});
