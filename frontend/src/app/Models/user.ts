export interface UserDto {
    id: number;
    fullName: string;
    email: string;
    phoneNumber: string;
    jobTitle: string;
    photoUrl: string | null;
    role: string;
    isActive: boolean;
    createdAt: string;
}

export interface UserLookupDto {
    id: number;
    fullName: string;
    email: string;
    jobTitle: string;
    role: string;
    photoUrl: string | null;
}

export interface CreateUserDto {
    fullName: string;
    email: string;
    phoneNumber: string;
    jobTitle: string;
    roleId: number;
    password: string;
}

export interface UpdateProfileDto {
    fullName: string;
    email: string;
    phoneNumber: string;
    jobTitle: string;
}

export interface ChangePasswordDto {
    currentPassword: string;
    newPassword: string;
    confirmNewPassword: string;
}

export interface RoleDto {
    id: number;
    name: string;
}