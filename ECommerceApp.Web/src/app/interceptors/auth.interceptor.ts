import { HttpInterceptorFn } from '@angular/common/http';

const API_BASE_URL = 'http://localhost:5102/api';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = sessionStorage.getItem('ecommerce_access_token');

  const isApiRequest =
    req.url === API_BASE_URL ||
    req.url.startsWith(`${API_BASE_URL}/`);

  if (token && isApiRequest) {
    return next(req.clone({
      setHeaders: {
        Authorization: `Bearer ${token}`,
      },
    }));
  }

  return next(req);
};
