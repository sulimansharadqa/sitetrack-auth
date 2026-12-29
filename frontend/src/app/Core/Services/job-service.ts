import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../../environments/environment';

export type JobName = 'trigger-overdue-check' | 'trigger-missing-reports' | 'trigger-weekly-summary';

@Service()
export class JobService {
  private http = inject(HttpClient);

  trigger(job: JobName) {
    return this.http.post<{ message: string; jobId?: string }>(`${environment.apiUrl}/admin/jobs/${job}`, {});
  }
}
