import { UserStatus, UserType } from "../../api/auth-client";

export interface AuthUser {
  id: string;
  userName: string;
  email: string;
  firstName: string;
  lastName: string;
  fullName: string;
  userType: UserType;
  status: UserStatus;
  roles: string[];
  createdAt: Date;
  lastLoginAt?: Date;
  profilePictureUrl?: string;
}

export interface AuthState {
  user: AuthUser | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  token: string | null;
}

export interface RegisterRequest {
  email: string;
  userName: string;
  password: string;
  confirmPassword: string;
  firstName: string;
  lastName: string;
  userType: UserType;
}

export interface LoginRequest {
  emailOrUserName: string;
  password: string;
}

export interface ChangePasswordRequest {
  userId: string;
  currentPassword: string;
  newPassword: string;
  confirmNewPassword: string;
}

export interface ResetPasswordRequest {
  email: string;
  token: string;
  newPassword: string;
  confirmNewPassword: string;
}

export interface AuthError {
  message: string;
  errors: string[];
  status?: number;
}

export interface RegistrationError {
  message: string;
  errors: string[];
  status?: number;
}

export interface TokenResponse {
  access_token: string;
  id_token: string,
  token_type: string;
  expires_in: number;
  refresh_token?: string;
  scope: string;
}

export interface ClientIdResponse {
  succeeded: boolean;
  message: string;
  data: string | null;
  errors: string[];
}
