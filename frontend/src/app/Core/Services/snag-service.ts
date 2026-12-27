import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../../environments/environment';
import { SnagDto } from '../../Models/snag';

@Service()
export class SnagService {
  private http = inject(HttpClient);
  private baseUrl = `${environment.apiUrl}/Snags`;
  private projectUrl = (projectId: number) => `${environment.apiUrl}/projects/${projectId}/snags`;

  getByProject(projectId: number, status: string, severity: string) {
    let params = new HttpParams();
    if (status) params = params.set('status', status);
    if (severity) params = params.set('severity', severity);
    return this.http.get<SnagDto[]>(this.projectUrl(projectId), { params });
  }

  getMine() {
    return this.http.get<SnagDto[]>(`${this.baseUrl}/my`);
  }

  getById(id: number) {
    return this.http.get<SnagDto>(`${this.baseUrl}/${id}`);
  }

  create(projectId: number, data: FormData) {
    return this.http.post<SnagDto>(this.projectUrl(projectId), data);
  }

  assign(id: number, assignedToId: number, dueDate: string) {
    return this.http.post<SnagDto>(`${this.baseUrl}/${id}/assign`, { assignedToId, dueDate });
  }

  markFixed(id: number, afterPhoto: File) {
    const data = new FormData();
    data.append('afterPhoto', afterPhoto);
    return this.http.post<SnagDto>(`${this.baseUrl}/${id}/mark-fixed`, data);
  }

  verify(id: number) {
    return this.http.post<SnagDto>(`${this.baseUrl}/${id}/verify`, {});
  }

  reopen(id: number, reason: string) {
    return this.http.post<SnagDto>(`${this.baseUrl}/${id}/reopen`, { reason });
  }
}
