import { Role } from './common';

export interface LoginRequest {
    email: string;
    password: string;
}

export interface RegisterRequest {
    fullName: string;
    email: string;
    phoneNumber: string;
    jobTitle: string;
    password: string;
    confirmPassword: string;
}

export interface ResetPasswordRequest {
    token: string;
    password: string;
    confirmPassword: string;
}

export interface LoginResponse {
    token: string;
    email: string;
    fullName: string;
    role: Role;
}