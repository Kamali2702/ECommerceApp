import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, BehaviorSubject, tap } from 'rxjs';
import {
  AddCartItemRequest,
  Cart,
  UpdateCartItemRequest
} from '../models/cart.model';

@Injectable({
  providedIn: 'root'
})
export class CartService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = 'http://localhost:5102/api/Cart';

  private readonly cartSubject = new BehaviorSubject<Cart | null>(null);

  readonly cart$ = this.cartSubject.asObservable();

  get cartSnapshot(): Cart | null {
    return this.cartSubject.value;
  }

  loadCart(): Observable<Cart> {
    return this.http.get<Cart>(this.apiUrl).pipe(
      tap(cart => this.cartSubject.next(cart))
    );
  }

  addItem(request: AddCartItemRequest): Observable<Cart> {
    return this.http.post<Cart>(
      `${this.apiUrl}/items`,
      request
    ).pipe(
      tap(cart => this.cartSubject.next(cart))
    );
  }

  updateItem(
    cartItemId: number,
    request: UpdateCartItemRequest
  ): Observable<Cart> {
    return this.http.put<Cart>(
      `${this.apiUrl}/items/${cartItemId}`,
      request
    ).pipe(
      tap(cart => this.cartSubject.next(cart))
    );
  }

  removeItem(cartItemId: number): Observable<Cart> {
    return this.http.delete<Cart>(
      `${this.apiUrl}/items/${cartItemId}`
    ).pipe(
      tap(cart => this.cartSubject.next(cart))
    );
  }

  clearCartState(): void {
    this.cartSubject.next(null);
  }
}
