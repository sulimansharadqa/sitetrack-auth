import { Role } from './common';

export interface LoginRequest {
    email: string;
    password: string;
}

export interface LoginResponse {
    token: string;
    email: string;
    fullName: string;
    role: Role;
}