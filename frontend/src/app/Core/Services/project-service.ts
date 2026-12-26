import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../../environments/environment';
import { PageResult } from '../../Models/common';
import { CreateProjectDto, ProjectDetail, ProjectListItem, ProjectQuery, ProjectStatus, UpdateProjectDto } from '../../Models/project';

@Service()
export class ProjectService {
    private http = inject(HttpClient);
    private baseUrl = `${environment.apiUrl}/Projects`;

    getPage(query: ProjectQuery) {
        let params = new HttpParams()
            .set('page', query.page)
            .set('pageSize', query.pageSize)
            .set('sortBy', query.sortBy)
            .set('sortDesc', query.sortDesc);
        if (query.search) params = params.set('search', query.search);
        if (query.status) params = params.set('status', query.status);
        return this.http.get<PageResult<ProjectListItem>>(this.baseUrl, { params });
    }

    getById(id: number) {
        return this.http.get<ProjectDetail>(`${this.baseUrl}/${id}`);
    }

    create(body: CreateProjectDto) {
        return this.http.post<ProjectDetail>(this.baseUrl, body);
    }

    update(id: number, body: UpdateProjectDto) {
        return this.http.put<void>(`${this.baseUrl}/${id}`, body);
    }

    changeStatus(id: number, status: ProjectStatus) {
        return this.http.patch<void>(`${this.baseUrl}/${id}/status`, { status });
    }

    uploadCover(file: File) {
        const data = new FormData();
        data.append('file', file);
        return this.http.post<{ coverPhotoUrl: string }>(`${this.baseUrl}/upload-cover`, data);
    }

    deleteCover(id: number) {
        return this.http.delete<void>(`${this.baseUrl}/${id}/cover`);
    }

    delete(id: number) {
        return this.http.delete<void>(`${this.baseUrl}/${id}`);
    }
}