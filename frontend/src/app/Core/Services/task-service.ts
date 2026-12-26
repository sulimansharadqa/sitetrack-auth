import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../../environments/environment';
import { SaveTaskDto, TaskAction, TaskDto, TaskFilter } from '../../Models/task';

@Service()
export class TaskService {
    private http = inject(HttpClient);
    private baseUrl = `${environment.apiUrl}/Tasks`;
    private projectUrl = (projectId: number) => `${environment.apiUrl}/projects/${projectId}/tasks`;

    getByProject(projectId: number, filter?: TaskFilter) {
        let params = new HttpParams();
        if (filter?.assigneeId) params = params.set('assigneeId', filter.assigneeId);
        if (filter?.phase) params = params.set('phase', filter.phase);
        if (filter?.status) params = params.set('status', filter.status);
        if (filter?.overdueOnly) params = params.set('overdueOnly', true);
        return this.http.get<TaskDto[]>(this.projectUrl(projectId), { params });
    }

    getMine() {
        return this.http.get<TaskDto[]>(`${this.baseUrl}/my`);
    }

    getById(id: number) {
        return this.http.get<TaskDto>(`${this.baseUrl}/${id}`);
    }

    create(projectId: number, body: SaveTaskDto) {
        return this.http.post<TaskDto>(this.projectUrl(projectId), body);
    }

    update(id: number, body: SaveTaskDto) {
        return this.http.put<void>(`${this.baseUrl}/${id}`, body);
    }

    transition(id: number, action: TaskAction, reason: string | null = null) {
        return this.http.post<void>(`${this.baseUrl}/${id}/transition`, { action, reason });
    }

    delete(id: number) {
        return this.http.delete<void>(`${this.baseUrl}/${id}`);
    }
}