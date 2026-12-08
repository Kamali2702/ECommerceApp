export interface RegisterRequest {
  name: string;
  email: string;
  phone: string;
  password: string;
}

export interface RegisterResponse {
  userId: number;
  customerId: number;
  email: string;
  role: string;
  message: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  tokenType: string;
  expiresAtUtc: string;
  userId: number;
  customerId: number | null;
  email: string;
  role: string;
}

export interface AuthUser {
  userId: number;
  customerId: number | null;
  email: string;
  role: string;
}
