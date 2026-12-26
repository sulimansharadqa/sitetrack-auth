import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../../environments/environment';
import { DocumentDto } from '../../Models/document';

@Service()
export class DocumentService {
    private http = inject(HttpClient);
    private url = (projectId: number) => `${environment.apiUrl}/projects/${projectId}/documents`;

    getByProject(projectId: number) {
        return this.http.get<DocumentDto[]>(this.url(projectId));
    }

    upload(projectId: number, category: string, file: File) {
        const data = new FormData();
        data.append('category', category);
        data.append('file', file);
        return this.http.post<DocumentDto>(this.url(projectId), data);
    }
}