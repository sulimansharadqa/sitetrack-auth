import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../../environments/environment';
import { ChangePasswordDto, CreateUserDto, RoleDto, UpdateProfileDto, UserDto, UserLookupDto } from '../../Models/user';

@Service()
export class UserService {
  private http = inject(HttpClient);
  private baseUrl = `${environment.apiUrl}/Users`;

  getMe() {
    return this.http.get<UserDto>(`${this.baseUrl}/me`);
  }

  getAll() {
    return this.http.get<UserDto[]>(this.baseUrl);
  }

  create(body: CreateUserDto) {
    return this.http.post<UserDto>(this.baseUrl, body);
  }

  changeRole(id: number, roleId: number) {
    return this.http.put<UserDto>(`${this.baseUrl}/${id}/role`, { roleId });
  }

  setActive(id: number, isActive: boolean) {
    return this.http.put(`${this.baseUrl}/${id}/status`, { isActive });
  }

  updateProfile(body: UpdateProfileDto) {
    return this.http.put<UserDto>(`${this.baseUrl}/me/profile`, body);
  }

  uploadPhoto(file: File) {
    const data = new FormData();
    data.append('photo', file);
    return this.http.post<UserDto>(`${this.baseUrl}/me/profile/photo`, data);
  }

  changePassword(body: ChangePasswordDto) {
    return this.http.put<void>(`${this.baseUrl}/me/change-password`, body);
  }

  lookup(role = '', search = '') {
    let params = new HttpParams();
    if (role) params = params.set('role', role);
    if (search) params = params.set('search', search);
    return this.http.get<UserLookupDto[]>(`${this.baseUrl}/lookup`, { params });
  }

  getRoles() {
    return this.http.get<RoleDto[]>(`${environment.apiUrl}/Roles`);
  }
}