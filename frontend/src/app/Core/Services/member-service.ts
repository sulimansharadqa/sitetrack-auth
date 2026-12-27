import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../../environments/environment';
import { AddMemberDto, MemberDto } from '../../Models/member';

@Service()
export class MemberService {
  private http = inject(HttpClient);

  private url(projectId: number) {
    return `${environment.apiUrl}/projects/${projectId}/members`;
  }

  getMembers(projectId: number) {
    return this.http.get<MemberDto[]>(this.url(projectId));
  }

  add(projectId: number, body: AddMemberDto) {
    return this.http.post<void>(this.url(projectId), body);
  }

  remove(projectId: number, userId: number) {
    return this.http.delete<void>(`${this.url(projectId)}/${userId}`);
  }
}