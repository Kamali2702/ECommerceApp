import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  provideRouter,
  Router,
  RouterStateSnapshot,
  UrlTree
} from '@angular/router';
import { AuthService } from '../services/auth.service';
import { roleGuard } from './role.guard';
import { AuthUser } from '../models/auth.model';

describe('roleGuard', () => {
  let authenticated: boolean;
  let currentUser: AuthUser | null;
  let router: Router;

  beforeEach(() => {
    authenticated = false;
    currentUser = null;

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: {
            isAuthenticated: () => authenticated,
            currentUser: () => currentUser
          }
        }
      ]
    });

    router = TestBed.inject(Router);
  });

  function checkRole(roles: string[]): boolean | UrlTree {
    const route = {
      data: { roles }
    } as unknown as ActivatedRouteSnapshot;

    const state = {
      url: '/protected'
    } as RouterStateSnapshot;

    return TestBed.runInInjectionContext(() =>
      roleGuard(route, state)
    ) as boolean | UrlTree;
  }

  it('should allow an Admin to access an Admin route', () => {
    authenticated = true;
    currentUser = {
      userId: 1,
      customerId: null,
      email: 'admin@example.com',
      role: 'Admin'
    };

    expect(checkRole(['Admin'])).toBe(true);
  });

  it('should allow a Customer to access a Customer route', () => {
    authenticated = true;
    currentUser = {
      userId: 2,
      customerId: 10,
      email: 'customer@example.com',
      role: 'Customer'
    };

    expect(checkRole(['Customer'])).toBe(true);
  });

  it('should redirect unauthenticated users to login', () => {
    const result = checkRole(['Admin']);

    expect(result instanceof UrlTree).toBe(true);
    expect(router.serializeUrl(result as UrlTree)).toBe('/login');
  });

  it('should redirect a Customer away from an Admin route', () => {
    authenticated = true;
    currentUser = {
      userId: 2,
      customerId: 10,
      email: 'customer@example.com',
      role: 'Customer'
    };

    const result = checkRole(['Admin']);

    expect(result instanceof UrlTree).toBe(true);
    expect(router.serializeUrl(result as UrlTree)).toBe('/forbidden');
  });

  it('should redirect when the authenticated user has no matching role', () => {
    authenticated = true;
    currentUser = null;

    const result = checkRole(['Admin']);

    expect(result instanceof UrlTree).toBe(true);
    expect(router.serializeUrl(result as UrlTree)).toBe('/forbidden');
  });
});
