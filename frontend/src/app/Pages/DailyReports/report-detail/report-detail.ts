import { Component, inject, input, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { errorMessage } from '../../../Core/Services/api-error';
import { DailyReportService } from '../../../Core/Services/daily-report-service';
import { ReportDto } from '../../../Models/report';
import { Dialog } from '../../../Shared/Components/dialog/dialog';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

@Component({
  imports: [RouterLink, Dialog, FileUrlPipe, SiteDatePipe],
  selector: 'app-report-detail',
  styleUrl: './report-detail.css',
  templateUrl: './report-detail.html',
})
export class ReportDetail implements OnInit {
  private reportService = inject(DailyReportService);

  readonly projectId = input.required<string>();
  readonly reportId = input.required<string>();
  report = signal<ReportDto | null>(null);
  error = signal('');
  openPhoto = signal('');

  weekday(date: string) {
    return new Intl.DateTimeFormat('en-GB', { timeZone: 'Asia/Amman', weekday: 'long' }).format(new Date(date));
  }

  ngOnInit(): void {
    this.reportService.getById(Number(this.projectId()), Number(this.reportId())).subscribe({
      next: (report) => this.report.set(report),
      error: (error) => this.error.set(errorMessage(error, 'Could not load the report.')),
    });
  }
}