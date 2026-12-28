import { Component, computed, inject, input, OnChanges, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { errorMessage } from '../../../Core/Services/api-error';
import { NetworkService } from '../../../Core/Services/network-service';
import { AuthService } from '../../../Core/Services/auth-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { DailyReportService } from '../../../Core/Services/daily-report-service';
import { ReportDto } from '../../../Models/report';
import { viewPhotos } from '../../../Shared/template-ui/template-ui';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';
import { weatherIcon } from '../weather';

@Component({
  imports: [RouterLink, FileUrlPipe, SiteDatePipe],
  selector: 'app-report-detail',
  styleUrl: './report-detail.css',
  templateUrl: './report-detail.html',
})
export class ReportDetail implements OnChanges {
  private reportService = inject(DailyReportService);
  private projectService = inject(ProjectService);
  private auth = inject(AuthService);
  canSnag = signal(false);
  network = inject(NetworkService);
  icon = weatherIcon;
  private timeline = signal<ReportDto[]>([]);
  private index = computed(() => this.timeline().findIndex((r) => r.id === Number(this.reportId())));
  older = computed(() => (this.index() < 0 ? undefined : this.timeline()[this.index() + 1]));
  newer = computed(() => this.timeline()[this.index() - 1]);

  readonly projectId = input.required<string>();
  readonly reportId = input.required<string>();
  report = signal<ReportDto | null>(null);
  error = signal('');
  private files = new FileUrlPipe();
  private dates = new SiteDatePipe();

  view(report: ReportDto, index: number) {
    const caption = `Site photo, ${this.dates.transform(report.reportDate)}`;
    viewPhotos(report.photoUrls.map((url) => ({ url: this.files.transform(url), caption })), index);
  }

  weekday(date: string) {
    return new Intl.DateTimeFormat('en-GB', { timeZone: 'Asia/Amman', weekday: 'long' }).format(new Date(date));
  }

  // Runs again when Older or Newer changes the id on the same component.
  ngOnChanges(): void {
    const projectId = Number(this.projectId());
    this.report.set(null);
    this.error.set('');
    this.reportService.getById(projectId, Number(this.reportId())).subscribe({
      next: (report) => this.report.set(report),
      error: (error) => this.error.set(errorMessage(error, 'Could not load the report.')),
    });
    this.reportService.getTimeline(projectId).subscribe({ next: (list) => this.timeline.set(list), error: () => {} });
    // Same rule as the snag list: a member or Admin, on an open project.
    this.canSnag.set(false);
    this.projectService.getById(projectId).subscribe({
      next: (project) => {
        const me = this.auth.userId();
        const member = project.managerId === me || !!project.members?.some((m) => m.userId === me);
        this.canSnag.set((member || this.auth.isAdmin()) && project.status !== 'Completed');
      },
      error: () => {},
    });
  }
}
