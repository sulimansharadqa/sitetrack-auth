import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../../environments/environment';
import { ReportDto, TodayReportStatus } from '../../Models/report';

@Service()
export class DailyReportService {
  private http = inject(HttpClient);
  private url = (projectId: number) => `${environment.apiUrl}/projects/${projectId}/daily-reports`;

  getTimeline(projectId: number) {
    return this.http.get<ReportDto[]>(this.url(projectId));
  }

  getById(projectId: number, reportId: number) {
    return this.http.get<ReportDto>(`${this.url(projectId)}/${reportId}`);
  }

  create(projectId: number, data: FormData) {
    return this.http.post<ReportDto>(this.url(projectId), data);
  }

  getMyToday() {
    return this.http.get<TodayReportStatus[]>(`${environment.apiUrl}/daily-reports/my/today`);
  }
}