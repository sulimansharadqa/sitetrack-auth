import { HttpClient, HttpResponse } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { tap } from 'rxjs';
import { environment } from '../../../environments/environment';

@Service()
export class ReportExportService {
  private http = inject(HttpClient);

  download(projectId: number, type: 'pdf' | 'excel') {
    return this.http
      .get(`${environment.apiUrl}/Reports/projects/${projectId}/${type}`, { observe: 'response', responseType: 'blob' })
      .pipe(tap((response) => this.save(response, `project-${projectId}.${type === 'pdf' ? 'pdf' : 'xlsx'}`)));
  }

  private save(response: HttpResponse<Blob>, fallback: string) {
    // The server sends the file name in the Content-Disposition header.
    const header = response.headers.get('Content-Disposition') ?? '';
    const name = /filename="?([^";]+)"?/.exec(header)?.[1] ?? fallback;
    const link = document.createElement('a');
    link.href = URL.createObjectURL(response.body!);
    link.download = name;
    link.click();
    URL.revokeObjectURL(link.href);
  }
}
