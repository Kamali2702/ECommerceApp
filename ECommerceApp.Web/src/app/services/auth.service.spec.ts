import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { AuthService } from './auth.service';
import {
  LoginRequest,
  LoginResponse,
  RegisterRequest,
  RegisterResponse
} from '../models/auth.model';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;

  const loginResponse: LoginResponse = {
    accessToken: 'test-jwt-token',
    tokenType: 'Bearer',
    expiresAtUtc: '2026-12-08T12:00:00Z',
    userId: 1,
    customerId: 10,
    email: 'customer@example.com',
    role: 'Customer'
  };

  beforeEach(() => {
    sessionStorage.clear();

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    sessionStorage.clear();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should register a customer', () => {
    const payload: RegisterRequest = {
      name: 'Test Customer',
      email: 'customer@example.com',
      phone: '9876543210',
      password: 'Password@123'
    };

    const response: RegisterResponse = {
      userId: 1,
      customerId: 10,
      email: payload.email,
      role: 'Customer',
      message: 'Registration successful.'
    };

    service.register(payload).subscribe(result => {
      expect(result).toEqual(response);
    });

    const request = httpMock.expectOne(
      'http://localhost:5102/api/Auth/register'
    );

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(payload);
    request.flush(response);
  });

  it('should store the JWT and user after successful login', () => {
    const payload: LoginRequest = {
      email: 'customer@example.com',
      password: 'Password@123'
    };

    service.login(payload).subscribe(response => {
      expect(response).toEqual(loginResponse);
    });

    const request = httpMock.expectOne(
      'http://localhost:5102/api/Auth/login'
    );

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(payload);

    request.flush(loginResponse);

    expect(sessionStorage.getItem('ecommerce_access_token'))
      .toBe('test-jwt-token');

    expect(service.currentUser()).toEqual({
      userId: 1,
      customerId: 10,
      email: 'customer@example.com',
      role: 'Customer'
    });

    expect(service.isAuthenticated()).toBe(true);
  });

  it('should not store credentials when login fails', () => {
    service.login({
      email: 'customer@example.com',
      password: 'WrongPassword'
    }).subscribe({
      error: () => {
        expect(service.isAuthenticated()).toBe(false);
        expect(service.currentUser()).toBeNull();
      }
    });

    const request = httpMock.expectOne(
      'http://localhost:5102/api/Auth/login'
    );

    request.flush(
      { message: 'Invalid email or password.' },
      { status: 401, statusText: 'Unauthorized' }
    );
  });

  it('should clear the authentication state on logout', () => {
    sessionStorage.setItem('ecommerce_access_token', 'test-token');
    sessionStorage.setItem(
      'ecommerce_auth_user',
      JSON.stringify({
        userId: 1,
        customerId: 10,
        email: 'customer@example.com',
        role: 'Customer'
      })
    );

    service.logout();

    expect(sessionStorage.getItem('ecommerce_access_token')).toBeNull();
    expect(sessionStorage.getItem('ecommerce_auth_user')).toBeNull();
    expect(service.currentUser()).toBeNull();
    expect(service.isAuthenticated()).toBe(false);
  });

  it('should identify the current user role', () => {
    service.login({
      email: 'customer@example.com',
      password: 'Password@123'
    }).subscribe();

    const request = httpMock.expectOne(
      'http://localhost:5102/api/Auth/login'
    );

    request.flush(loginResponse);

    expect(service.hasRole('Customer')).toBe(true);
    expect(service.hasRole('Admin')).toBe(false);
  });

  it('should clear invalid stored user data', () => {
    sessionStorage.setItem('ecommerce_access_token', 'test-token');
    sessionStorage.setItem('ecommerce_auth_user', '{invalid-json');

    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    const freshService = TestBed.inject(AuthService);

    expect(freshService.currentUser()).toBeNull();
    expect(sessionStorage.getItem('ecommerce_access_token')).toBeNull();
    expect(sessionStorage.getItem('ecommerce_auth_user')).toBeNull();
  });
});
