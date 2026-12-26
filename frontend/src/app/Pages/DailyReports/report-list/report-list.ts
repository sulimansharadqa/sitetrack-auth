import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { DailyReportService } from '../../../Core/Services/daily-report-service';
import { ReportDto } from '../../../Models/report';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

@Component({
  imports: [RouterLink, SiteDatePipe],
  selector: 'app-report-list',
  styleUrl: './report-list.css',
  templateUrl: './report-list.html',
})
export class ReportList implements OnInit {
  private reportService = inject(DailyReportService);
  private auth = inject(AuthService);

  readonly projectId = input.required<string>();
  reports = signal<ReportDto[]>([]);
  loading = signal(false);
  error = signal('');
  // The brief does not allow an Admin to send a daily report.
  canSend = computed(() => !this.auth.isAdmin());

  ngOnInit(): void {
    this.loading.set(true);
    this.reportService
      .getTimeline(Number(this.projectId()))
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (reports) => this.reports.set(reports),
        error: (error) => this.error.set(errorMessage(error, 'Could not load reports.')),
      });
  }
}