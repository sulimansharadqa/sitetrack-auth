import { Component, inject, input, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { ReportExportService } from '../../../Core/Services/report-export-service';
import { ToastService } from '../../../Core/Services/toast-service';

@Component({
  imports: [],
  selector: 'app-export-buttons',
  styleUrl: './export-buttons.css',
  templateUrl: './export-buttons.html',
})
export class ExportButtons {
  private exportService = inject(ReportExportService);
  private toast = inject(ToastService);

  readonly projectId = input.required<number>();
  busy = signal(false);

  download(type: 'pdf' | 'excel') {
    this.busy.set(true);
    this.exportService
      .download(this.projectId(), type)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({ error: () => this.toast.error('The report could not be downloaded.') });
  }
}
