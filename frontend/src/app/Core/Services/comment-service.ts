import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../../environments/environment';
import { AdminCommentDto, CommentDto } from '../../Models/comment';
import { PageResult } from '../../Models/common';

@Service()
export class CommentService {
  private http = inject(HttpClient);
  private api = environment.apiUrl;

  getForTask(taskId: number) {
    return this.http.get<CommentDto[]>(`${this.api}/tasks/${taskId}/comments`);
  }

  create(taskId: number, text: string) {
    return this.http.post<CommentDto>(`${this.api}/tasks/${taskId}/comments`, { text });
  }

  update(commentId: number, text: string) {
    return this.http.patch<void>(`${this.api}/comments/${commentId}`, { text });
  }

  delete(commentId: number) {
    return this.http.delete<void>(`${this.api}/comments/${commentId}`);
  }

  getAll(page: number, search: string, projectId = '', authorId = '', taskId = '') {
    let params = new HttpParams().set('page', page).set('pageSize', 10);
    if (search) params = params.set('search', search);
    if (projectId) params = params.set('projectId', projectId);
    if (authorId) params = params.set('authorId', authorId);
    if (taskId) params = params.set('taskId', taskId);
    return this.http.get<PageResult<AdminCommentDto>>(`${this.api}/admin/task-comments`, { params });
  }
}