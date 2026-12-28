import { DOCUMENT, isPlatformBrowser } from '@angular/common';
import { Component, computed, ElementRef, inject, OnInit, PLATFORM_ID, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Chart, ChartConfiguration, Plugin } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { catchError, forkJoin, map, Observable, of } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { DashboardService } from '../../../Core/Services/dashboard-service';
import { NetworkService } from '../../../Core/Services/network-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { ReportExportService } from '../../../Core/Services/report-export-service';
import { SnagService } from '../../../Core/Services/snag-service';
import { TaskService } from '../../../Core/Services/task-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { DashboardCharts, DashboardKpis } from '../../../Models/dashboard';
import { ProjectListItem } from '../../../Models/project';
import { SnagDto, SnagSeverity } from '../../../Models/snag';
import { TaskDto } from '../../../Models/task';
import { EnumLabelPipe } from '../../../Shared/Pipes/enum-label-pipe';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';
import { daysUntil, PROJECT_TABS, relativeDue, TASK_TABS } from '../../../Shared/project-ui';
import { setToast, viewPhotos } from '../../../Shared/template-ui/template-ui';

type OpenSnagsBySeverityPoint = DashboardCharts['openSnagsBySeverity'][number];

export type DecisionActionKey = 'approve' | 'return' | 'unblock' | 'verify' | 'reopen';

export type DecisionItem =
  | { kind: 'task'; x: TaskDto }
  | { kind: 'snag'; x: SnagDto };

interface DecisionActionConfig {
  label: string;
  done: string;
  effect: string;
  required?: boolean;
  minlength?: number;
  maxlength?: number;
  hint?: string;
}

interface ProjectWorkRow {
  p: ProjectListItem;
  tasks: TaskDto[];
  snags: SnagDto[];
}

const CAP = 4;
const EXPORT_STORAGE_KEY = 'st-export-project';

const DECISION_ACTIONS: Record<DecisionActionKey, DecisionActionConfig> = {
  approve: { label: 'Approve', done: 'Approved', effect: 'The task moves to Done.' },
  return: {
    label: 'Return',
    done: 'Returned',
    effect: 'The task goes back to In progress.',
    required: true,
    maxlength: 1000,
  },
  unblock: { label: 'Unblock', done: 'Unblocked', effect: 'The task goes back to In progress.' },
  verify: { label: 'Verify and close', done: 'Verified', effect: 'The snag is closed.' },
  reopen: {
    label: 'Reopen',
    done: 'Reopened',
    effect: 'The snag goes back to Assigned.',
    required: true,
    minlength: 3,
    maxlength: 1000,
    hint: 'At least 3 characters.',
  },
};

const SEVS: { label: SnagSeverity; key: 'critical' | 'major' | 'minor'; iconNum: number }[] = [
  { label: 'Critical', key: 'critical', iconNum: 3 },
  { label: 'Major', key: 'major', iconNum: 2 },
  { label: 'Minor', key: 'minor', iconNum: 1 },
];

const SLOTS: {
  key: 'approve' | 'snags' | 'blocked';
  title: string;
  none: string;
  matches: (w: DecisionItem) => boolean;
}[] = [
  {
    key: 'approve',
    title: 'To approve',
    none: 'Nothing to approve.',
    matches: (w) => w.kind === 'task' && w.x.status === 'InReview',
  },
  {
    key: 'snags',
    title: 'Snags to check',
    none: 'No snags to check.',
    matches: (w) => w.kind === 'snag',
  },
  {
    key: 'blocked',
    title: 'Blocked',
    none: 'Nothing is blocked.',
    matches: (w) => w.kind === 'task' && w.x.status === 'Blocked',
  },
];

const weekFmt = new Intl.DateTimeFormat('en-GB', {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
  timeZone: 'UTC',
});

function wrapName(name: string, max = 16): string[] {
  return name.split(' ').reduce<string[]>((lines, word) => {
    const last = lines[lines.length - 1];
    if (last && `${last} ${word}`.length <= max) {
      lines[lines.length - 1] = `${last} ${word}`;
    } else {
      lines.push(word);
    }
    return lines;
  }, []);
}

function snagTotal(r: OpenSnagsBySeverityPoint): number {
  return r.critical + r.major + r.minor;
}

@Component({
  imports: [RouterLink, BaseChartDirective, EnumLabelPipe, FileUrlPipe, SiteDatePipe],
  selector: 'app-dashboard',
  styleUrl: './dashboard.css',
  templateUrl: './dashboard.html',
})
export class Dashboard implements OnInit {
  private dashboardService = inject(DashboardService);
  private projectService = inject(ProjectService);
  private taskService = inject(TaskService);
  private snagService = inject(SnagService);
  private reportExport = inject(ReportExportService);
  private toast = inject(ToastService);
  private auth = inject(AuthService);
  private document = inject(DOCUMENT);
  private isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  readonly network = inject(NetworkService);

  private decisionDialog = viewChild<ElementRef<HTMLDialogElement>>('decisionDialog');
  private exportDialog = viewChild<ElementRef<HTMLDialogElement>>('exportDialog');
  private decisionPressedOutside = false;
  private exportPressedOutside = false;

  readonly sevs = SEVS;

  // KPIs
  kpis = signal<DashboardKpis | null>(null);
  kpiLoading = signal(true);
  kpiError = signal('');

  // Charts
  charts = signal<DashboardCharts | null>(null);
  chartLoading = signal(true);
  chartError = signal('');

  // Work (decisions + open projects)
  allProjects = signal<ProjectListItem[]>([]);
  workRows = signal<ProjectWorkRow[]>([]);
  workLoading = signal(true);
  workError = signal('');
  failedProjects = signal<string[]>([]);
  waiting = signal<DecisionItem[]>([]);

  // Export
  exportProjects = signal<ProjectListItem[]>([]);
  exportLoadError = signal(false);
  exportOpen = signal(false);
  selectedExportProjectId = signal<number | null>(null);
  exportBusy = signal<{ pdf: boolean; excel: boolean }>({ pdf: false, excel: false });

  // Filters & expansion
  queueProj = signal('');
  projFilter = signal<'' | 'overdue' | 'snags'>('');
  expandedSlots = signal<Set<string>>(new Set());

  // Decision dialog state
  decisionOpen = signal(false);
  decisionTarget = signal<{ item: DecisionItem; actKey: DecisionActionKey; index: number } | null>(null);
  decisionReason = signal('');
  decisionReasonError = signal('');
  decisionSubmitError = signal('');
  decisionBusy = signal(false);

  readonly dashLead = computed(() => {
    const today = new Intl.DateTimeFormat('en-GB', {
      weekday: 'long',
      day: 'numeric',
      month: 'long',
    }).format(new Date());
    return `${this.auth.isAdmin() ? 'All' : 'Your'} active projects, ${today}`;
  });

  readonly decideProjectOptions = computed(() => {
    const map = new Map<number, string>();
    for (const w of this.waiting()) {
      map.set(w.x.projectId, w.x.projectName);
    }
    return [...map.entries()].map(([id, name]) => ({ id: String(id), name }));
  });

  readonly decisionSlots = computed(() => {
    const proj = this.queueProj();
    const list = proj ? this.waiting().filter((w) => String(w.x.projectId) === proj) : this.waiting();
    const expanded = this.expandedSlots();
    return SLOTS.map((slot) => {
      const all = list.filter(slot.matches);
      const shown = expanded.has(slot.key) ? all : all.slice(0, CAP);
      return {
        key: slot.key,
        title: slot.title,
        none: slot.none,
        all,
        shown,
      };
    });
  });

  readonly filteredProjectRows = computed(() => {
    const filter = this.projFilter();
    let rows = this.workRows()
      .map(({ p, tasks, snags }) => ({
        p,
        late: tasks.filter((t) => t.isOverdue).length,
        open: snags.filter((s) => s.status !== 'Closed').length,
      }))
      .sort((a, b) => b.late - a.late || b.open - a.open);

    if (filter === 'overdue') rows = rows.filter((d) => d.late > 0);
    if (filter === 'snags') rows = rows.filter((d) => d.open > 0);
    return rows;
  });

  readonly velocityPoints = computed(() => this.charts()?.weeklyTaskVelocity ?? []);
  readonly velocityTotal = computed(() =>
    this.velocityPoints().reduce((n, w) => n + w.completedCount, 0),
  );
  readonly velocityRows = computed(() => [...this.velocityPoints()].reverse());

  readonly sortedSeverity = computed(() =>
    [...(this.charts()?.openSnagsBySeverity ?? [])].sort(
      (a, b) => b.critical - a.critical || b.major - a.major || b.minor - a.minor,
    ),
  );
  readonly openSnagTotal = computed(() =>
    this.sortedSeverity().reduce((n, r) => n + snagTotal(r), 0),
  );
  readonly criticalSnagTotal = computed(() =>
    this.sortedSeverity().reduce((n, r) => n + r.critical, 0),
  );
  readonly severityWrappedNames = computed(() =>
    this.sortedSeverity().map((r) => wrapName(r.projectName)),
  );
  readonly severityChartHeight = computed(() => {
    const names = this.severityWrappedNames();
    if (!names.length) return 240;
    return 48 + names.length * Math.max(44, ...names.map((n) => n.length * 18 + 12));
  });

  readonly velocityData = computed<ChartConfiguration<'line'>['data']>(() => {
    const weeks = this.velocityPoints();
    const navy = this.cssVar('--st-marker', '#13294B');
    return {
      labels: weeks.map((r) => r.weekLabel),
      datasets: [
        {
          label: 'Completed',
          data: weeks.map((r) => r.completedCount),
          borderColor: navy,
          backgroundColor: navy,
        },
      ],
    };
  });

  readonly velocityOptions: ChartConfiguration<'line'>['options'] = {
    animation: false,
    responsive: true,
    maintainAspectRatio: false,
    scales: { y: { beginAtZero: true, ticks: { precision: 0 } } },
    plugins: { legend: { display: false } },
  };

  readonly severityData = computed<ChartConfiguration<'bar'>['data']>(() => {
    const sev = this.sortedSeverity();
    const navy = this.cssVar('--st-marker', '#13294B');
    const fills: Record<'critical' | 'major' | 'minor', string> = {
      critical: this.cssVar('--st-red', '#a61b1b'),
      major: navy,
      minor: '#ffffff',
    };
    return {
      labels: this.severityWrappedNames(),
      datasets: SEVS.map(({ label, key }) => ({
        label,
        data: sev.map((r) => r[key]),
        backgroundColor: fills[key],
        borderColor: navy,
        borderWidth: 2,
        maxBarThickness: 28,
      })),
    };
  });

  readonly severityOptions: ChartConfiguration<'bar'>['options'] = {
    animation: false,
    indexAxis: 'y',
    responsive: true,
    maintainAspectRatio: false,
    layout: { padding: { right: 24 } },
    plugins: { legend: { display: false } },
    scales: {
      x: { beginAtZero: true, ticks: { precision: 0 }, stacked: true },
      y: { stacked: true, ticks: { autoSkip: false } },
    },
  };

  readonly severityPlugins: Plugin<'bar'>[] = [
    {
      id: 'barTotals',
      afterDatasetsDraw: (chart) => {
        const rows = this.sortedSeverity();
        const {
          ctx,
          scales: { x, y },
        } = chart;
        if (!x || !y) return;
        ctx.save();
        ctx.font = `800 15px ${Chart.defaults.font.family}`;
        ctx.fillStyle = String(Chart.defaults.color || '#13294B');
        ctx.textBaseline = 'middle';
        rows.forEach((r, i) => {
          const total = snagTotal(r);
          ctx.fillText(String(total), x.getPixelForValue(total) + 6, y.getPixelForValue(i));
        });
        ctx.restore();
      },
    },
  ];

  readonly activeDecisionConfig = computed(() => {
    const target = this.decisionTarget();
    return target ? DECISION_ACTIONS[target.actKey] : null;
  });

  readonly decisionDialogTitle = computed(() => {
    const target = this.decisionTarget();
    if (!target) return '';
    return `${DECISION_ACTIONS[target.actKey].label} “${target.item.x.title}”?`;
  });

  ngOnInit(): void {
    setToast((message: string, tone?: string) => {
      if (tone === 'error') this.toast.error(message);
      else this.toast.success(message);
    });
    if (this.isBrowser) {
      Chart.defaults.font.family = getComputedStyle(this.document.body).fontFamily;
      Chart.defaults.font.size = 15;
      Chart.defaults.color = this.cssVar('--st-text', '#102a43');
    }
    this.refreshAll();
    this.loadExportProjects();
  }

  refreshAll(): void {
    this.loadKpis();
    this.loadWork();
    this.loadCharts();
  }

  private refreshAfterDecision(pos: number): void {
    this.loadKpis();
    this.loadWork(() => {
      if (this.isBrowser && this.document.activeElement === this.document.body) {
        this.focusAfterDecision(pos);
      }
    });
    this.loadCharts();
  }

  loadKpis(): void {
    this.kpiLoading.set(true);
    this.kpiError.set('');
    this.dashboardService.getKpis().subscribe({
      next: (kpis) => {
        this.kpis.set(kpis);
        this.kpiLoading.set(false);
      },
      error: (err) => {
        this.kpiError.set(errorMessage(err, 'Could not load dashboard summary.'));
        this.kpiLoading.set(false);
      },
    });
  }

  loadCharts(): void {
    this.chartLoading.set(true);
    this.chartError.set('');
    this.dashboardService.getCharts().subscribe({
      next: (charts) => {
        this.charts.set(charts);
        this.chartLoading.set(false);
      },
      error: (err) => {
        this.chartError.set(errorMessage(err, 'Charts could not be loaded.'));
        this.chartLoading.set(false);
      },
    });
  }

  loadWork(onDone?: () => void): void {
    this.workLoading.set(true);
    this.workError.set('');
    this.failedProjects.set([]);

    this.projectService
      .getPage({
        page: 1,
        pageSize: 100,
        search: '',
        status: '',
        sortBy: 'name',
        sortDesc: false,
        managerId: null,
      })
      .subscribe({
        next: (page) => {
          const items = page.items;
          this.allProjects.set(items);
          const mineList = items.filter((p) => this.isMine(p));

          const open = mineList.filter((p) => p.status !== 'Completed');
          if (!open.length) {
            this.workRows.set([]);
            this.waiting.set([]);
            this.workLoading.set(false);
            onDone?.();
            return;
          }

          const requests = open.map((p) =>
            forkJoin({
              tasks: this.taskService.getByProject(p.id),
              snags: this.snagService.getByProject(p.id, '', ''),
            }).pipe(
              map(({ tasks, snags }) => ({ ok: true as const, p, tasks, snags })),
              catchError((err) => of({ ok: false as const, p, err })),
            ),
          );

          forkJoin(requests).subscribe((results) => {
            const ok = results.filter((r): r is { ok: true; p: ProjectListItem; tasks: TaskDto[]; snags: SnagDto[] } => r.ok);
            const failed = results.filter((r) => !r.ok);

            if (open.length && !ok.length) {
              const firstErr = failed[0]?.err;
              this.workError.set(errorMessage(firstErr, 'Could not load decisions.'));
              this.workRows.set([]);
              this.workLoading.set(false);
              onDone?.();
              return;
            }

            this.failedProjects.set(failed.map((f) => f.p.name));
            this.workRows.set(ok.map(({ p, tasks, snags }) => ({ p, tasks, snags })));
            this.waiting.set(this.buildWaitingList(ok));
            this.workLoading.set(false);
            onDone?.();
          });
        },
        error: (err) => {
          this.workError.set(errorMessage(err, 'Could not load projects.'));
          this.workRows.set([]);
          this.workLoading.set(false);
          onDone?.();
        },
      });
  }

  loadExportProjects(): void {
    this.exportLoadError.set(false);
    this.projectService
      .getPage({
        page: 1,
        pageSize: 100,
        search: '',
        status: '',
        sortBy: 'name',
        sortDesc: false,
        managerId: null,
      })
      .subscribe({
        next: (page) => {
          this.exportProjects.set(page.items.filter((p) => this.isMine(p)));
        },
        error: () => {
          this.exportProjects.set([]);
          this.exportLoadError.set(true);
        },
      });
  }

  private buildWaitingList(rows: ProjectWorkRow[]): DecisionItem[] {
    const items: DecisionItem[] = [];
    for (const { tasks, snags } of rows) {
      for (const t of tasks) {
        if (t.status === 'InReview' || t.status === 'Blocked') {
          items.push({ kind: 'task', x: t });
        }
      }
      for (const s of snags) {
        if (s.status === 'Fixed') {
          items.push({ kind: 'snag', x: s });
        }
      }
    }
    return items.sort(
      (a, b) =>
        Number(this.isUrgent(b)) - Number(this.isUrgent(a)) ||
        String(a.x.dueDate || '9').localeCompare(String(b.x.dueDate || '9')),
    );
  }

  private isMine(p: ProjectListItem): boolean {
    return this.auth.isAdmin() || p.managerId === this.auth.userId();
  }

  private isUrgent(item: DecisionItem): boolean {
    if (item.kind === 'snag' && item.x.severity === 'Critical') return true;
    if (item.kind === 'task' && item.x.priority === 'Critical') return true;
    return !!item.x.dueDate && daysUntil(item.x.dueDate) < 0;
  }

  setProjFilter(event: Event, filter: '' | 'overdue' | 'snags'): void {
    event.preventDefault();
    this.projFilter.set(filter);
    if (this.isBrowser) {
      this.document.getElementById('projects-h')?.scrollIntoView?.({ behavior: 'smooth', block: 'start' });
    }
  }

  expandSlot(key: string): void {
    this.expandedSlots.update((prev) => {
      const next = new Set(prev);
      next.add(key);
      return next;
    });
    if (this.isBrowser) {
      setTimeout(() => {
        const links = this.document.querySelectorAll<HTMLAnchorElement>(`[data-slot="${key}"] h3 a`);
        links[CAP]?.focus();
      });
    }
  }

  statusTabClass(item: DecisionItem): string {
    if (item.kind === 'task') return TASK_TABS[item.x.status].css;
    return 'fixed';
  }

  statusTabIcon(item: DecisionItem): string {
    if (item.kind === 'task') return TASK_TABS[item.x.status].icon;
    return 'g-s-fixed';
  }

  projectTabClass(status: ProjectListItem['status']): string {
    return PROJECT_TABS[status].css;
  }

  projectTabIcon(status: ProjectListItem['status']): string {
    return PROJECT_TABS[status].icon;
  }

  itemLink(item: DecisionItem): unknown[] {
    return item.kind === 'task'
      ? ['/tasks', item.x.id]
      : ['/projects', item.x.projectId, 'snags', item.x.id];
  }

  sevIcon(sev: SnagSeverity): string {
    return `i-sev${sev === 'Critical' ? 3 : sev === 'Major' ? 2 : 1}`;
  }

  isLate(item: DecisionItem): boolean {
    return !!item.x.dueDate && daysUntil(item.x.dueDate) < 0;
  }

  dueLabel(item: DecisionItem): string {
    if (!item.x.dueDate) return 'No due date';
    if (item.kind === 'task') return relativeDue(item.x.dueDate, item.x.status);
    const days = daysUntil(item.x.dueDate);
    if (days === 0) return 'Due today';
    if (days === 1) return 'Due tomorrow';
    if (days > 1) return `Due in ${days} days`;
    return days === -1 ? '1 day late' : `${-days} days late`;
  }

  whoLabel(item: DecisionItem): string {
    const name = item.kind === 'task' ? item.x.assigneeName : item.x.assignedToName;
    return name || 'Unassigned';
  }

  cardActions(item: DecisionItem): DecisionActionKey[] {
    if (item.x.status === 'Blocked') return ['unblock'];
    return item.kind === 'task' ? ['approve', 'return'] : ['verify', 'reopen'];
  }

  actionLabel(key: DecisionActionKey): string {
    return DECISION_ACTIONS[key].label;
  }

  openSnagPhotos(snag: SnagDto, startIndex: number): void {
    const pipe = new FileUrlPipe();
    const items: { url: string; caption: string }[] = [];
    if (snag.photoUrl) {
      items.push({ url: pipe.transform(snag.photoUrl), caption: `Before photo, ${snag.title}` });
    }
    if (snag.afterPhotoUrl) {
      items.push({ url: pipe.transform(snag.afterPhotoUrl), caption: `After photo, ${snag.title}` });
    }
    if (!items.length) return;
    const idx = startIndex === 1 && !snag.photoUrl ? 0 : Math.min(startIndex, items.length - 1);
    viewPhotos(items, idx);
  }

  openDecision(item: DecisionItem, actKey: DecisionActionKey): void {
    const allCards = this.isBrowser
      ? [...this.document.querySelectorAll<HTMLAnchorElement>('#decide h3 a')]
      : [];
    const targetHref = item.kind === 'task' ? `/tasks/${item.x.id}` : `/projects/${item.x.projectId}/snags/${item.x.id}`;
    const index = Math.max(
      0,
      allCards.findIndex((a) => a.getAttribute('href')?.endsWith(targetHref)),
    );
    this.decisionTarget.set({ item, actKey, index });
    this.decisionReason.set('');
    this.decisionReasonError.set('');
    this.decisionSubmitError.set('');
    this.decisionBusy.set(false);
    this.decisionOpen.set(true);
    setTimeout(() => {
      const el = this.decisionDialog()?.nativeElement;
      if (el && !el.open) el.showModal?.();
    });
  }

  closeDecision(): void {
    const el = this.decisionDialog()?.nativeElement;
    if (el?.open) el.close?.();
    this.decisionOpen.set(false);
    this.decisionTarget.set(null);
  }

  onDecisionClosed(): void {
    this.decisionOpen.set(false);
    this.decisionTarget.set(null);
  }

  onDialogPointerDown(kind: 'decision' | 'export', event: PointerEvent): void {
    const el = (kind === 'decision' ? this.decisionDialog() : this.exportDialog())?.nativeElement;
    const outside = !!el && this.isOutsideDialog(el, event);
    if (kind === 'decision') this.decisionPressedOutside = outside;
    else this.exportPressedOutside = outside;
  }

  onDialogClick(kind: 'decision' | 'export', event: MouseEvent): void {
    const el = (kind === 'decision' ? this.decisionDialog() : this.exportDialog())?.nativeElement;
    const pressed = kind === 'decision' ? this.decisionPressedOutside : this.exportPressedOutside;
    if (!el || !pressed || !this.isOutsideDialog(el, event)) return;
    const edited = [...el.querySelectorAll<HTMLInputElement | HTMLTextAreaElement>('input, textarea')].some(
      (f) => f.value !== f.defaultValue,
    );
    if (!edited) el.close();
  }

  private isOutsideDialog(el: HTMLDialogElement, event: MouseEvent): boolean {
    if (event.target !== el) return false;
    const r = el.getBoundingClientRect();
    return event.clientX < r.left || event.clientX > r.right || event.clientY < r.top || event.clientY > r.bottom;
  }

  submitDecision(): void {
    const target = this.decisionTarget();
    if (!target || this.decisionBusy()) return;
    const { item, actKey, index } = target;
    const cfg = DECISION_ACTIONS[actKey];
    const reason = this.decisionReason().trim();

    if (cfg.required) {
      if (!reason) {
        this.decisionReasonError.set('Please enter a reason.');
        if (this.isBrowser) this.document.getElementById('f-reason')?.focus();
        return;
      }
      if (cfg.minlength && reason.length < cfg.minlength) {
        this.decisionReasonError.set(cfg.hint || `At least ${cfg.minlength} characters.`);
        if (this.isBrowser) this.document.getElementById('f-reason')?.focus();
        return;
      }
    }

    this.decisionReasonError.set('');
    this.decisionSubmitError.set('');
    this.decisionBusy.set(true);

    const req$: Observable<unknown> =
      actKey === 'approve'
        ? this.taskService.transition(item.x.id, 'Approve')
        : actKey === 'return'
          ? this.taskService.transition(item.x.id, 'Return', reason)
          : actKey === 'unblock'
            ? this.taskService.transition(item.x.id, 'Unblock')
            : actKey === 'verify'
              ? this.snagService.verify(item.x.id)
              : this.snagService.reopen(item.x.id, reason);

    req$.subscribe({
      next: () => {
        this.decisionBusy.set(false);
        const el = this.decisionDialog()?.nativeElement;
        if (el?.open) el.close?.();
        this.decisionOpen.set(false);
        this.decisionTarget.set(null);
        this.toast.success(`${cfg.done}: ${item.x.title}`);
        this.waiting.update((list) => list.filter((w) => !(w.kind === item.kind && w.x.id === item.x.id)));
        this.focusAfterDecision(index);
        this.refreshAfterDecision(index);
      },
      error: (err: unknown) => {
        this.decisionBusy.set(false);
        this.decisionSubmitError.set(errorMessage(err, 'Could not save decision.'));
      },
    });
  }

  private focusAfterDecision(pos: number): void {
    if (!this.isBrowser) return;
    setTimeout(() => {
      const next = this.document.querySelectorAll<HTMLElement>('#decide h3 a');
      const target = next[Math.min(pos, next.length - 1)] || this.document.getElementById('decide');
      target?.focus();
    });
  }

  openExport(): void {
    const list = this.exportProjects();
    if (!list.length) return;
    const saved = this.isBrowser ? localStorage.getItem(EXPORT_STORAGE_KEY) : null;
    const matched = list.find((p) => String(p.id) === saved) ?? list[0];
    this.selectedExportProjectId.set(matched.id);
    this.exportOpen.set(true);
    setTimeout(() => {
      const el = this.exportDialog()?.nativeElement;
      if (el && !el.open) el.showModal?.();
    });
  }

  closeExport(): void {
    const el = this.exportDialog()?.nativeElement;
    if (el?.open) el.close?.();
    this.exportOpen.set(false);
  }

  onExportProjectChange(value: string): void {
    const id = Number(value);
    this.selectedExportProjectId.set(id);
    if (this.isBrowser) {
      localStorage.setItem(EXPORT_STORAGE_KEY, String(id));
    }
  }

  runExport(type: 'pdf' | 'excel'): void {
    const projectId = this.selectedExportProjectId();
    if (!projectId || this.exportBusy()[type]) return;
    this.exportBusy.update((s) => ({ ...s, [type]: true }));
    this.reportExport.download(projectId, type).subscribe({
      next: (res) => {
        this.exportBusy.update((s) => ({ ...s, [type]: false }));
        this.closeExport();
        const header = res?.headers?.get('Content-Disposition') ?? '';
        const fallback = `project-${projectId}.${type === 'pdf' ? 'pdf' : 'xlsx'}`;
        const name = /filename="?([^";]+)"?/.exec(header)?.[1] ?? fallback;
        this.toast.success(`Downloaded ${name}`);
      },
      error: (err) => {
        this.exportBusy.update((s) => ({ ...s, [type]: false }));
        this.toast.error(errorMessage(err, 'Could not export report.'));
      },
    });
  }

  weekRange(weekStart: string): string {
    const from = new Date(weekStart.slice(0, 10));
    const to = new Date(+from + 6 * 864e5);
    return weekFmt.formatRange(from, to) + (Date.now() < +from + 7 * 864e5 ? ' (this week so far)' : '');
  }

  snagRowTotal(r: OpenSnagsBySeverityPoint): number {
    return snagTotal(r);
  }

  countLabel(n: number, word: string): string {
    return `${n} ${word}${n === 1 ? '' : 's'}`;
  }

  slipStatus(p: ProjectListItem): { cls: string; text: string } | null {
    if (p.status !== 'Active' || !p.startDate || !p.plannedEndDate) return null;
    const s = new Date(p.startDate).getTime();
    const end = new Date(p.plannedEndDate).getTime();
    const now = Date.now();
    if (!(end > s)) return null;
    const elapsed = Math.min(100, Math.max(0, Math.round(((now - s) / (end - s)) * 100)));
    if (now > end && p.progressPercent < 100) {
      return { cls: 'st-due late', text: 'Past end date' };
    }
    if (p.progressPercent - elapsed <= -10) {
      return { cls: 'st-due late', text: `Behind schedule (${elapsed}% elapsed)` };
    }
    return { cls: '', text: 'On track' };
  }

  private cssVar(name: string, fallback: string): string {
    if (!this.isBrowser) return fallback;
    return getComputedStyle(this.document.documentElement).getPropertyValue(name).trim() || fallback;
  }
}
