import { TestBed } from '@angular/core/testing';
import {
  HttpClient,
  provideHttpClient,
  withInterceptors
} from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    sessionStorage.clear();

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting()
      ]
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    sessionStorage.clear();
  });

  it('should attach the Bearer token to API requests', () => {
    sessionStorage.setItem('ecommerce_access_token', 'test-jwt-token');

    http.get('http://localhost:5102/api/Products').subscribe();

    const request = httpMock.expectOne(
      'http://localhost:5102/api/Products'
    );

    expect(request.request.headers.get('Authorization'))
      .toBe('Bearer test-jwt-token');

    request.flush([]);
  });

  it('should not attach a token to external requests', () => {
    sessionStorage.setItem('ecommerce_access_token', 'test-jwt-token');

    http.get('https://example.com/data').subscribe();

    const request = httpMock.expectOne('https://example.com/data');

    expect(request.request.headers.has('Authorization')).toBe(false);

    request.flush({});
  });

  it('should not attach a token when no token is stored', () => {
    http.get('http://localhost:5102/api/Products').subscribe();

    const request = httpMock.expectOne(
      'http://localhost:5102/api/Products'
    );

    expect(request.request.headers.has('Authorization')).toBe(false);

    request.flush([]);
  });

  it('should not attach a token to a URL outside the API path', () => {
    sessionStorage.setItem('ecommerce_access_token', 'test-jwt-token');

    http.get('http://localhost:5102/api-evil/data').subscribe();

    const request = httpMock.expectOne(
      'http://localhost:5102/api-evil/data'
    );

    expect(request.request.headers.has('Authorization')).toBe(false);

    request.flush({});
  });
});
