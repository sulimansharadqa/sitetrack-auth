import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../../environments/environment';
import { DashboardCharts, DashboardKpis } from '../../Models/dashboard';

@Service()
export class DashboardService {
  private http = inject(HttpClient);
  private baseUrl = `${environment.apiUrl}/Dashboard`;

  getKpis() {
    return this.http.get<DashboardKpis>(`${this.baseUrl}/kpis`);
  }

  getCharts() {
    return this.http.get<DashboardCharts>(`${this.baseUrl}/charts`);
  }
}
