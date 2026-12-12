import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { Register } from './register';

describe('Register', () => {
  let component: Register;
  let fixture: ComponentFixture<Register>;
  let authMock: { register: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(async () => {
    authMock = { register: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [Register],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: authMock }
      ]
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);

    fixture = TestBed.createComponent(Register);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.clearAllMocks();
  });

  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  it('should mark fields touched and avoid API call when form is invalid', () => {
    component.onSubmit();

    expect(component.registerForm.controls.name.touched).toBe(true);
    expect(component.registerForm.controls.email.touched).toBe(true);
    expect(component.registerForm.controls.password.touched).toBe(true);
    expect(authMock.register).not.toHaveBeenCalled();
  });

  it('should reject a password shorter than eight characters', () => {
    component.registerForm.setValue({
      name: 'Test User',
      email: 'test@example.com',
      phone: '',
      password: 'short'
    });

    component.onSubmit();

    expect(component.registerForm.invalid).toBe(true);
    expect(authMock.register).not.toHaveBeenCalled();
  });

  it('should register successfully, reset the form and navigate to login', async () => {
    vi.useFakeTimers();
    authMock.register.mockReturnValue(
      of({ message: 'Account created successfully.' })
    );

    component.registerForm.setValue({
      name: 'Test User',
      email: 'test@example.com',
      phone: '9876543210',
      password: 'Password123'
    });

    component.onSubmit();

    expect(authMock.register).toHaveBeenCalledWith({
      name: 'Test User',
      email: 'test@example.com',
      phone: '9876543210',
      password: 'Password123'
    });
    expect(component.successMessage()).toBe('Account created successfully.');
    expect(component.loading()).toBe(false);
    expect(component.registerForm.getRawValue()).toEqual({
      name: '',
      email: '',
      phone: '',
      password: ''
    });

    await vi.advanceTimersByTimeAsync(1200);
    expect(router.navigate).toHaveBeenCalledWith(['/login']);
  });

  it('should show the duplicate email message for a conflict response', () => {
    authMock.register.mockReturnValue(
      throwError(() => ({ status: 409, error: {} }))
    );

    component.registerForm.setValue({
      name: 'Test User',
      email: 'existing@example.com',
      phone: '',
      password: 'Password123'
    });

    component.onSubmit();

    expect(component.errorMessage()).toBe(
      'An account with this email already exists.'
    );
    expect(component.loading()).toBe(false);
  });

  it('should display a server-provided registration error', () => {
    authMock.register.mockReturnValue(
      throwError(() => ({
        status: 500,
        error: { message: 'Registration service unavailable' }
      }))
    );

    component.registerForm.setValue({
      name: 'Test User',
      email: 'test@example.com',
      phone: '',
      password: 'Password123'
    });

    component.onSubmit();

    expect(component.errorMessage()).toBe('Registration service unavailable');
    expect(component.loading()).toBe(false);
  });

  it('should show a fallback message for an unexpected registration error', () => {
    authMock.register.mockReturnValue(
      throwError(() => ({ status: 500, error: {} }))
    );

    component.registerForm.setValue({
      name: 'Test User',
      email: 'test@example.com',
      phone: '',
      password: 'Password123'
    });

    component.onSubmit();

    expect(component.errorMessage()).toBe(
      'Registration failed. Please try again.'
    );
  });
});
