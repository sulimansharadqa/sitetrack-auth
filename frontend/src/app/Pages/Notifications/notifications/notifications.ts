import { Location, NgTemplateOutlet } from '@angular/common';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, finalize, forkJoin, map, Observable, of, Subscription, switchMap } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { NetworkService } from '../../../Core/Services/network-service';
import { NotificationService } from '../../../Core/Services/notification-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { SnagService } from '../../../Core/Services/snag-service';
import { TaskService } from '../../../Core/Services/task-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { NotificationDto } from '../../../Models/notification';
import { ProjectListItem } from '../../../Models/project';
import { SnagDto } from '../../../Models/snag';
import { TaskDto } from '../../../Models/task';
import { Pagination } from '../../../Shared/Components/pagination/pagination';
import { daysUntil } from '../../../Shared/project-ui';

type NotificationCategory = 'task' | 'snag' | 'report' | 'project' | 'other';
type StatusFilter = '' | 'unread' | 'read';

interface NotificationTab {
  cls: string;
  label: string;
}

interface EnrichedNotification extends NotificationDto {
  cat: NotificationCategory;
  catSingular: string;
  catTone: string;
  actionLabel: string;
  project: string;
  rank: number;
  tab: NotificationTab | null;
  relativeTime: string;
}

const PAGE_SIZE = 10;
const TZ = 'Asia/Amman';
const COUNT_FORMAT = new Intl.NumberFormat('en');

const CATS: readonly [NotificationCategory, string, string, string][] = [
  ['task', 'Tasks', 'Task', 'hold'],
  ['snag', 'Snags', 'Snag', 'hold'],
  ['report', 'Reports', 'Report', 'hold'],
  ['project', 'Projects', 'Project', 'hold'],
  ['other', 'Other', 'Other', 'hold'],
];

const CAT_MAP = Object.fromEntries(
  CATS.map(([key, plural, singular, tone]) => [key, { key, plural, singular, tone }]),
) as Record<NotificationCategory, { key: NotificationCategory; plural: string; singular: string; tone: string }>;

function catOf(link: string | null): NotificationCategory {
  const path = String(link || '');
  if (/^\/tasks\b/.test(path)) return 'task';
  if (/\/snags\b/.test(path)) return 'snag';
  if (/\/daily-reports\b/.test(path)) return 'report';
  if (/^\/projects\b/.test(path)) return 'project';
  return 'other';
}

function actionLabel(cat: NotificationCategory, link: string | null): string {
  if (cat === 'task') return link === '/tasks/my' ? 'View tasks' : 'View task';
  if (cat === 'snag') return 'View snag';
  if (cat === 'report') return 'View reports';
  if (cat === 'project') return 'View project';
  return 'Open';
}

function dayKey(value: string | number): string {
  return new Intl.DateTimeFormat('en-CA', { timeZone: TZ }).format(new Date(value));
}

function formatRelativeSiteDate(iso: string): string {
  if (!iso) return '';
  const diff = Math.round((Date.parse(dayKey(iso)) - Date.parse(dayKey(Date.now()))) / 86_400_000);
  const time = new Intl.DateTimeFormat('en-GB', {
    timeZone: TZ,
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  }).format(new Date(iso));
  if (diff === 0) return `Today, ${time}`;
  if (diff === 1) return `Tomorrow, ${time}`;
  if (diff === -1) return `Yesterday, ${time}`;
  return new Intl.DateTimeFormat('en-GB', {
    timeZone: TZ,
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  }).format(new Date(iso));
}

function byUrgencyAndDate(a: EnrichedNotification, b: EnrichedNotification): number {
  return b.rank - a.rank || Date.parse(b.createdAt) - Date.parse(a.createdAt);
}

@Component({
  imports: [NgTemplateOutlet, Pagination],
  selector: 'app-notifications',
  styleUrl: './notifications.css',
  templateUrl: './notifications.html',
})
export class Notifications implements OnInit {
  private readonly notificationService = inject(NotificationService);
  private readonly projectService = inject(ProjectService);
  private readonly taskService = inject(TaskService);
  private readonly snagService = inject(SnagService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly location = inject(Location);
  private readonly destroyRef = inject(DestroyRef);
  readonly network = inject(NetworkService);

  private request?: Subscription;

  readonly items = signal<EnrichedNotification[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly statusFilter = signal<StatusFilter>('');
  readonly catFilter = signal<NotificationCategory | ''>('');
  private readonly requestedPage = signal(1);
  readonly markingAll = signal(false);
  readonly busyIds = signal<ReadonlySet<number>>(new Set());

  readonly unreadTotal = computed(() => this.items().filter((n) => !n.isRead).length);
  readonly readTotal = computed(() => this.items().length - this.unreadTotal());
  readonly countText = computed(() => {
    if (this.loading() && !this.items().length) return 'Checking alerts…';
    if (this.error() && !this.items().length) return 'Could not check unread count';
    const count = this.unreadTotal();
    return count ? `${COUNT_FORMAT.format(count)} unread` : 'Nothing unread';
  });

  private readonly byStatusBase = computed(() => {
    const status = this.statusFilter();
    if (status === 'unread') return this.items().filter((n) => !n.isRead);
    if (status === 'read') return this.items().filter((n) => n.isRead);
    return this.items();
  });

  readonly visibleCats = computed(() => {
    const base = this.byStatusBase();
    const active = this.catFilter();
    return CATS.filter(([key]) => base.some((n) => n.cat === key) || active === key).map(([key, plural]) => ({
      key,
      plural,
      count: base.filter((n) => n.cat === key).length,
    }));
  });

  readonly byCat = computed(() => {
    const cat = this.catFilter();
    return cat ? this.items().filter((n) => n.cat === cat) : this.items();
  });

  readonly unread = computed(() => this.byCat().filter((n) => !n.isRead).sort(byUrgencyAndDate));
  readonly read = computed(() => this.byCat().filter((n) => n.isRead).sort(byUrgencyAndDate));
  private readonly ordered = computed(() => {
    const status = this.statusFilter();
    if (status === 'unread') return this.unread();
    if (status === 'read') return this.read();
    return [...this.unread(), ...this.read()];
  });

  readonly totalPages = computed(() => Math.max(1, Math.ceil(this.ordered().length / PAGE_SIZE)));
  readonly page = computed(() => Math.min(this.requestedPage(), this.totalPages()));
  readonly slice = computed(() => this.ordered().slice((this.page() - 1) * PAGE_SIZE, this.page() * PAGE_SIZE));
  readonly sliceUnread = computed(() => this.slice().filter((n) => !n.isRead));
  readonly sliceRead = computed(() => this.slice().filter((n) => n.isRead));
  readonly showRead = computed(() => !this.sliceUnread().length || this.page() > 1);

  ngOnInit(): void {
    const query = this.route.snapshot.queryParamMap;
    const status = query.get('status');
    this.statusFilter.set(status === 'unread' || status === 'read' ? status : '');
    const cat = query.get('cat') as NotificationCategory | null;
    this.catFilter.set(cat && CAT_MAP[cat] ? cat : '');
    this.requestedPage.set(Math.max(1, Number(query.get('page')) || 1));
    this.load();
  }

  load() {
    this.loading.set(true);
    this.error.set('');
    this.request?.unsubscribe();
    this.request = this.notificationService
      .getMine()
      .pipe(
        switchMap((result) => this.enrich(result.notifications)),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (enriched) => {
          this.items.set(enriched);
          this.notificationService.setUnreadCount(this.unreadTotal());
          this.syncUrl();
        },
        error: (err) => {
          this.items.set([]);
          this.notificationService.setUnreadCount(0);
          this.error.set(errorMessage(err, 'Could not load notifications.'));
        },
      });
  }

  setStatus(status: StatusFilter) {
    this.statusFilter.set(status);
    this.requestedPage.set(1);
    this.syncUrl();
  }

  toggleCat(cat: NotificationCategory) {
    this.catFilter.set(this.catFilter() === cat ? '' : cat);
    this.requestedPage.set(1);
    this.syncUrl();
  }

  clearFilters() {
    this.statusFilter.set('');
    this.catFilter.set('');
    this.requestedPage.set(1);
    this.syncUrl();
  }

  goTo(page: number) {
    this.requestedPage.set(page);
    this.syncUrl();
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  markRead(item: EnrichedNotification) {
    if (item.isRead || this.busyIds().has(item.id)) return;
    this.setBusy(item.id, true);
    this.notificationService
      .markRead(item.id)
      .pipe(
        finalize(() => this.setBusy(item.id, false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.items.update((list) =>
            list.map((n) => {
              if (n.id !== item.id) return n;
              const rank = n.rank >= 3 ? 3 : 0;
              return { ...n, isRead: true, rank, tab: rank < 3 ? null : n.tab };
            }),
          );
          this.notificationService.setUnreadCount(this.unreadTotal());
          this.toast.success('Marked read');
        },
        error: (err) => this.toast.error(errorMessage(err)),
      });
  }

  open(event: Event, item: EnrichedNotification) {
    event.preventDefault();
    if (!item.link) return;
    if (!item.isRead) {
      this.setBusy(item.id, true);
      // Mark read in the background; a weak signal must not hold up the page change.
      this.notificationService.markRead(item.id).subscribe({
        error: () => this.toast.error('Could not mark as read.'),
      });
    }
    this.router.navigateByUrl(item.link);
  }

  markAll() {
    if (this.markingAll() || !this.unreadTotal() || !this.network.online()) return;
    this.markingAll.set(true);
    this.notificationService
      .markAllRead()
      .pipe(
        finalize(() => this.markingAll.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.items.update((list) =>
            list.map((n) => {
              const rank = n.rank >= 3 ? 3 : 0;
              return { ...n, isRead: true, rank, tab: rank < 3 ? null : n.tab };
            }),
          );
          this.notificationService.setUnreadCount(0);
          this.toast.success('All marked read');
        },
        error: (err) => this.toast.error(errorMessage(err)),
      });
  }

  private setBusy(id: number, busy: boolean) {
    this.busyIds.update((set) => {
      const next = new Set(set);
      if (busy) next.add(id);
      else next.delete(id);
      return next;
    });
  }

  private syncUrl() {
    const params = new URLSearchParams();
    if (this.statusFilter()) params.set('status', this.statusFilter());
    if (this.catFilter()) params.set('cat', this.catFilter());
    if (this.page() > 1) params.set('page', String(this.page()));
    const query = params.toString();
    this.location.replaceState(query ? `/notifications?${query}` : '/notifications');
  }

  private enrich(list: NotificationDto[]): Observable<EnrichedNotification[]> {
    if (!list.length) return of([]);

    const taskIds = new Set<number>();
    const snagIds = new Set<number>();
    let hasMyTasks = false;

    for (const n of list) {
      const link = String(n.link || '');
      const taskMatch = link.match(/^\/tasks\/(\d+)$/);
      const snagMatch = link.match(/^\/projects\/(\d+)\/snags\/(\d+)$/);
      if (taskMatch) taskIds.add(Number(taskMatch[1]));
      else if (snagMatch) snagIds.add(Number(snagMatch[2]));
      else if (link === '/tasks/my') hasMyTasks = true;
    }

    const projects$ = this.projectService
      .getPage({ page: 1, pageSize: 100, search: '', status: '', sortBy: 'endDate', sortDesc: false, managerId: null })
      .pipe(
        map((res) => res.items),
        catchError(() => of([] as ProjectListItem[])),
      );

    const tasks$ = taskIds.size
      ? forkJoin(
          Object.fromEntries(
            [...taskIds].map((id) => [id, this.taskService.getById(id).pipe(catchError(() => of(null)))]),
          ),
        )
      : of({} as Record<number, TaskDto | null>);

    const snags$ = snagIds.size
      ? forkJoin(
          Object.fromEntries(
            [...snagIds].map((id) => [id, this.snagService.getById(id).pipe(catchError(() => of(null)))]),
          ),
        )
      : of({} as Record<number, SnagDto | null>);

    const myTasks$ =
      hasMyTasks && this.auth.isEngineer()
        ? this.taskService.getMine().pipe(catchError(() => of([] as TaskDto[])))
        : of([] as TaskDto[]);

    return forkJoin({ projects: projects$, tasks: tasks$, snags: snags$, myTasks: myTasks$ }).pipe(
      map(({ projects, tasks, snags, myTasks }) => {
        const projNames = Object.fromEntries(projects.map((p) => [p.id, p.name]));
        const projValues = Object.values(projNames);

        return list.map((n) => {
          const link = String(n.link || '');
          const cat = catOf(n.link);
          const catInfo = CAT_MAP[cat];
          let projectId: number | null = null;
          let projectName = '';
          let rank = n.isRead ? 0 : 1;
          let tab: NotificationTab | null = n.isRead ? null : { cls: 'review', label: 'Unread' };

          const taskMatch = link.match(/^\/tasks\/(\d+)$/);
          const snagMatch = link.match(/^\/projects\/(\d+)\/snags\/(\d+)$/);
          const projMatch = link.match(/^\/projects\/(\d+)/);

          if (taskMatch) {
            const t = tasks[Number(taskMatch[1])];
            if (t) {
              projectId = t.projectId;
              projectName = t.projectName;
              if (t.status === 'Blocked' || t.isOverdue || t.priority === 'Critical') {
                rank = 3;
                tab = { cls: 'blocked', label: t.status === 'Blocked' ? 'Blocked' : t.isOverdue ? 'Overdue' : 'Critical' };
              } else if (t.returnReason || /returned/i.test(n.title)) {
                rank = 2;
                tab = { cls: 'prog', label: 'Returned' };
              }
            }
          } else if (snagMatch) {
            projectId = Number(snagMatch[1]);
            const s = snags[Number(snagMatch[2])];
            if (s) {
              projectName = s.projectName;
              const isOverdue = (s.status === 'Open' || s.status === 'Assigned') && !!s.dueDate && daysUntil(s.dueDate) < 0;
              if (s.severity === 'Critical' || isOverdue) {
                rank = 3;
                tab = { cls: 'blocked', label: s.severity === 'Critical' ? 'Critical' : 'Overdue' };
              } else if (s.reopenReason) {
                rank = 2;
                tab = { cls: 'prog', label: 'Reopened' };
              }
            }
          } else if (projMatch) {
            projectId = Number(projMatch[1]);
          }

          if (!projectId && link === '/tasks/my') {
            const match = myTasks.find((t) => (n.message || '').toLowerCase().includes((t.title || '').toLowerCase().slice(0, 18)));
            if (match) {
              projectId = match.projectId;
              projectName = match.projectName;
            }
          }

          if (!projectName && projectId && projNames[projectId]) {
            projectName = projNames[projectId];
          }
          if (!projectName) {
            projectName = projValues.find((name) => (n.message || '').includes(name)) || '';
          }
          if (n.isRead && rank < 3) tab = null;

          return {
            ...n,
            cat,
            catSingular: catInfo.singular,
            catTone: catInfo.tone,
            actionLabel: actionLabel(cat, n.link),
            project: projectName,
            rank,
            tab,
            relativeTime: formatRelativeSiteDate(n.createdAt),
          };
        });
      }),
    );
  }
}
