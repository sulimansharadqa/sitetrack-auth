import { afterRenderEffect, Component, computed, ElementRef, inject, input, OnInit, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { DailyReportService } from '../../../Core/Services/daily-report-service';
import { NetworkService } from '../../../Core/Services/network-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { ProjectDetail } from '../../../Models/project';
import { ReportDto } from '../../../Models/report';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';
import { Pagination } from '../../../Shared/Components/pagination/pagination';
import { weatherIcon } from '../weather';

const dayKey = (date: Date) => new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Amman' }).format(date);

@Component({
  imports: [RouterLink, SiteDatePipe, FileUrlPipe, Pagination],
  selector: 'app-report-list',
  styleUrl: './report-list.css',
  templateUrl: './report-list.html',
})
export class ReportList implements OnInit {
  private reportService = inject(DailyReportService);
  private auth = inject(AuthService);
  private projectService = inject(ProjectService);
  network = inject(NetworkService);
  icon = weatherIcon;
  private grid = viewChild<ElementRef<HTMLElement>>('grid');

  constructor() {
    afterRenderEffect((onCleanup) => {
      this.shown();
      const grid = this.grid()?.nativeElement;
      if (!grid || typeof ResizeObserver === 'undefined') return;
      const observer = new ResizeObserver(() => this.pack(grid));
      observer.observe(grid);
      grid.querySelectorAll('.st-card, img').forEach((el) => observer.observe(el));
      onCleanup(() => observer.disconnect());
    });
  }

  // Masonry packing, as in the template (ui.js packMasonry).
  private pack(grid: HTMLElement) {
    const cards = [...grid.querySelectorAll<HTMLElement>(':scope > .st-card')];
    if (getComputedStyle(grid).gridTemplateColumns.trim().split(/\s+/).length <= 1) {
      grid.classList.remove('packed');
      cards.forEach((c) => (c.style.gridRowEnd = ''));
      return;
    }
    const heights = cards.map((c) => c.offsetHeight);
    grid.classList.add('packed');
    cards.forEach((c, i) => (c.style.gridRowEnd = `span ${Math.ceil(heights[i]) + 10}`));
  }
  readonly pageSize = 10;

  readonly projectId = input.required<string>();
  reports = signal<ReportDto[]>([]);
  loading = signal(false);
  error = signal('');
  // The brief does not allow an Admin to send a daily report.
  canSend = computed(() => !this.auth.isAdmin() && !this.readOnly());
  project = signal<ProjectDetail | null>(null);
  readOnly = computed(() => this.project()?.status === 'Completed');

  month = signal('');
  page = signal(1);
  months = computed(() => [...new Set(this.reports().map((r) => r.reportDate.slice(0, 7)))]);
  filtered = computed(() => this.reports().filter((r) => !this.month() || r.reportDate.startsWith(this.month())));
  totalPages = computed(() => Math.max(1, Math.ceil(this.filtered().length / this.pageSize)));
  first = computed(() => (this.page() - 1) * this.pageSize);
  shown = computed(() => this.filtered().slice(this.first(), this.first() + this.pageSize));

  monthLabel(month: string) {
    return new Intl.DateTimeFormat('en-GB', { month: 'long', year: 'numeric', timeZone: 'UTC' }).format(new Date(month + '-01'));
  }

  pickMonth(event: Event) {
    this.month.set((event.target as HTMLSelectElement).value);
    this.page.set(1);
  }

  firstLine(text: string) {
    return text.split('\n')[0];
  }

  todayReport = computed(() => this.reports().find((r) => r.reportDate.slice(0, 10) === dayKey(new Date())));

  // Late: sent on a later day than the day it covers.
  isLate(report: ReportDto) {
    return dayKey(new Date(report.createdAt)) > report.reportDate.slice(0, 10);
  }

  daysLate(report: ReportDto) {
    return Math.round((Date.parse(dayKey(new Date(report.createdAt))) - Date.parse(report.reportDate.slice(0, 10))) / 864e5);
  }

  ngOnInit(): void {
    this.projectService.getById(Number(this.projectId())).subscribe({ next: (project) => this.project.set(project), error: () => {} });
    this.load();
  }

  load() {
    this.error.set('');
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