import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../../environments/environment';
import { AuditLogDto } from '../../Models/audit';
import { PageResult } from '../../Models/common';

export interface AuditFilters {
  search: string;
  userId: string;
  action: string;
  entityName: string;
  fromDate: string;
  toDate: string;
}

// The page shows Amman time, so a picked day must start and end in Amman.
export const ammanToUtc = (day: string, time: string) => new Date(`${day}T${time}+03:00`).toISOString();

@Service()
export class AuditService {
  private http = inject(HttpClient);

  getPage(page: number, filters: AuditFilters) {
    let params = new HttpParams().set('page', page).set('pageSize', 10);
    const { search, userId, action, entityName, fromDate, toDate } = filters;
    if (search) params = params.set('search', search);
    if (userId) params = params.set('userId', userId);
    if (action) params = params.set('action', action);
    if (entityName) params = params.set('entityName', entityName);
    if (fromDate) params = params.set('fromDate', ammanToUtc(fromDate, '00:00:00.000'));
    if (toDate) params = params.set('toDate', ammanToUtc(toDate, '23:59:59.999'));
    return this.http.get<PageResult<AuditLogDto>>(`${environment.apiUrl}/audit-logs`, { params });
  }
}
