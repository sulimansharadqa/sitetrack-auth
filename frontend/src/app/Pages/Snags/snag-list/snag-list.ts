import { Location, NgTemplateOutlet } from '@angular/common';
import { afterRenderEffect, Component, computed, DestroyRef, ElementRef, inject, input, OnInit, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, EMPTY, finalize, forkJoin, startWith, Subject, switchMap, tap } from 'rxjs';
import { applyServerErrors, errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { SnagService } from '../../../Core/Services/snag-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { ProjectDetail } from '../../../Models/project';
import { SnagDto, SnagSeverity } from '../../../Models/snag';
import { Dialog } from '../../../Shared/Components/dialog/dialog';
import { Pagination } from '../../../Shared/Components/pagination/pagination';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';
import { daysUntil, relativeDue } from '../../../Shared/project-ui';
import { createSearchSelect } from '../../../Shared/search-select';

const PAGE_SIZE = 10;
const STATUS_GROUP = { Open: 0, Assigned: 0, Fixed: 1, Closed: 2 };
const SEVERITY_RANK = { Critical: 0, Major: 1, Minor: 2 };
const activeWork = (snag: SnagDto) => snag.status === 'Open' || snag.status === 'Assigned';

const FOCUS = [
  { key: 'critical', label: 'Critical open', matches: (snag: SnagDto) => activeWork(snag) && snag.severity === 'Critical' },
  { key: 'overdue', label: 'Overdue', matches: (snag: SnagDto) => activeWork(snag) && !!snag.dueDate && daysUntil(snag.dueDate) < 0 },
  { key: 'unassigned', label: 'Not assigned', matches: (snag: SnagDto) => snag.status === 'Open' },
  { key: 'verify', label: 'To verify', matches: (snag: SnagDto) => snag.status === 'Fixed' },
] as const;
type FocusKey = typeof FOCUS[number]['key'];

@Component({
  imports: [Dialog, NgTemplateOutlet, Pagination, ReactiveFormsModule, RouterLink, SiteDatePipe],
  selector: 'app-snag-list',
  styleUrl: './snag-list.css',
  templateUrl: './snag-list.html',
})
export class SnagList implements OnInit {
  private readonly snagService = inject(SnagService);
  private readonly projectService = inject(ProjectService);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly location = inject(Location);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh = new Subject<void>();
  private readonly cards = viewChild<ElementRef<HTMLElement>>('cards');

  readonly projectId = input.required<string>();
  readonly project = signal<ProjectDetail | null>(null);
  readonly snags = signal<SnagDto[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');

  readonly readOnly = computed(() => this.project()?.status === 'Completed');
  private readonly owner = computed(() => this.auth.isAdmin() || this.project()?.managerId === this.auth.userId());
  readonly canManage = computed(() => !!this.project() && !this.readOnly() && this.owner());
  readonly canAdd = computed(() => !this.readOnly() && !!this.project()
    && (this.owner() || !!this.project()?.members.some((member) => member.userId === this.auth.userId())));

  readonly statuses = ['Open', 'Assigned', 'Fixed', 'Closed'] as const;
  readonly severities = ['Critical', 'Major', 'Minor'] as const;
  private readonly severityIcons = { Minor: 'i-sev1', Major: 'i-sev2', Critical: 'i-sev3' };
  readonly filters = new FormGroup({
    status: new FormControl('', { nonNullable: true }),
    severity: new FormControl('', { nonNullable: true }),
    assignedToId: new FormControl('', { nonNullable: true }),
    sort: new FormControl('urgent', { nonNullable: true }),
    q: new FormControl('', { nonNullable: true }),
  });
  readonly filterValues = signal(this.filters.getRawValue());
  readonly moreOpen = signal(false);
  readonly focus = signal<FocusKey | ''>('');
  readonly view = signal<'cards' | 'table'>('cards');
  private readonly requestedPage = signal(1);
  readonly focusChips = computed(() => FOCUS.map(({ key, label, matches }) => ({
    key, label, count: this.snags().filter(matches).length,
  })));
  readonly hasFilters = computed(() => {
    const { status, severity, assignedToId, q } = this.filterValues();
    return !!(status || severity || assignedToId || q.trim() || this.focus());
  });

  private readonly filtered = computed(() => {
    const { status, severity, assignedToId, sort, q } = this.filterValues();
    const search = q.trim().toLowerCase();
    const focus = FOCUS.find((item) => item.key === this.focus());
    return this.snags().filter((snag) =>
      (!status || snag.status === status)
      && (!severity || snag.severity === severity)
      && (!assignedToId || (assignedToId === 'none' ? snag.assignedToId == null : snag.assignedToId === Number(assignedToId)))
      && (!focus || focus.matches(snag))
      && (!search || `${snag.title} ${snag.location}`.toLowerCase().includes(search)),
    ).sort((a, b) => {
      const group = STATUS_GROUP[a.status] - STATUS_GROUP[b.status];
      if (group) return group;
      if (sort === 'newest') return b.createdAt.localeCompare(a.createdAt);
      const due = (a.dueDate ?? '9').localeCompare(b.dueDate ?? '9');
      return sort === 'due' ? due : SEVERITY_RANK[a.severity] - SEVERITY_RANK[b.severity] || due;
    });
  });
  readonly count = computed(() => {
    const snags = this.filtered();
    if (!snags.length) return '';
    const counts = this.statuses.map((status) => {
      const count = snags.filter((snag) => snag.status === status).length;
      return count ? `${count} ${status.toLowerCase()}` : '';
    }).filter(Boolean);
    return `${snags.length} snag${snags.length === 1 ? '' : 's'}: ${counts.join(', ')}.`;
  });
  readonly totalPages = computed(() => Math.max(1, Math.ceil(this.filtered().length / PAGE_SIZE)));
  readonly page = computed(() => Math.min(this.requestedPage(), this.totalPages()));
  readonly rows = computed(() => this.filtered().slice((this.page() - 1) * PAGE_SIZE, this.page() * PAGE_SIZE));

  readonly action = signal<{ type: 'assign' | 'verify'; snag: SnagDto } | null>(null);
  readonly saving = signal(false);
  readonly actionError = signal('');
  readonly assignForm = new FormGroup({
    assignee: new FormControl('', { nonNullable: true }),
    dueDate: new FormControl('', { nonNullable: true }),
  });
  readonly memberOptions = computed(() => {
    const members = this.project()?.members ?? [];
    return members.map((member) => ({
      id: member.userId,
      label: members.some((other) => other.userId !== member.userId && other.fullName === member.fullName)
        ? `${member.fullName} (#${member.userId})` : member.fullName,
    }));
  });
  readonly assigneeSelect = createSearchSelect(this.memberOptions, (member, value) => {
    this.assignForm.controls.assignee.setValue(member ? member.label : value);
  });

  constructor() {
    toObservable(this.projectId).pipe(
      switchMap((id) => this.refresh.pipe(
        startWith(undefined),
        tap(() => {
          this.loading.set(true);
          this.error.set('');
          this.project.set(null);
          this.snags.set([]);
          this.action.set(null);
        }),
        switchMap(() => forkJoin({
          project: this.projectService.getById(Number(id)),
          snags: this.snagService.getByProject(Number(id), '', ''),
        }).pipe(
          catchError((error) => {
            this.error.set(errorMessage(error, 'Could not load snags.'));
            return EMPTY;
          }),
          finalize(() => this.loading.set(false)),
        )),
      )),
      takeUntilDestroyed(),
    ).subscribe(({ project, snags }) => {
      this.project.set(project);
      this.snags.set(snags);
      this.requestedPage.set(this.page());
    });

    afterRenderEffect((onCleanup) => {
      const grid = this.cards()?.nativeElement;
      this.rows();
      if (!grid) return;
      const cards = Array.from(grid.children).filter((element): element is HTMLElement => element instanceof HTMLElement);
      const pack = () => {
        const columns = getComputedStyle(grid).gridTemplateColumns.trim().split(/\s+/).length;
        const height = cards.map((card) => columns > 1 ? `span ${card.offsetHeight + 42}` : '');
        grid.classList.toggle('packed', columns > 1);
        cards.forEach((card, index) => {
          if (card.style.gridRowEnd !== height[index]) card.style.gridRowEnd = height[index];
        });
      };
      pack();
      if (typeof ResizeObserver === 'undefined') return;
      const observer = new ResizeObserver(pack);
      observer.observe(grid);
      cards.forEach((card) => observer.observe(card));
      onCleanup(() => observer.disconnect());
    });
  }

  ngOnInit() {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((query) => {
      const focus = FOCUS.find((item) => item.key === query.get('focus'));
      const status = this.statuses.find((value) => value === query.get('status'));
      const severity = this.severities.find((value) => value === query.get('severity'));
      const sort = query.get('sort');
      this.filters.setValue({
        status: status ?? '',
        severity: severity ?? '',
        assignedToId: query.get('assignedToId') ?? '',
        sort: sort === 'due' || sort === 'newest' ? sort : 'urgent',
        q: query.get('q') ?? '',
      }, { emitEvent: false });
      this.filterValues.set(this.filters.getRawValue());
      this.focus.set(focus?.key ?? '');
      this.view.set(query.get('view') === 'table' ? 'table' : 'cards');
      this.requestedPage.set(Math.max(1, Math.floor(Number(query.get('page'))) || 1));
      this.moreOpen.set(!!(this.filterValues().severity || this.filterValues().assignedToId || this.filterValues().sort !== 'urgent'));
    });
    this.filters.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.filterValues.set(this.filters.getRawValue());
      this.resetPage();
    });
  }

  load() {
    this.refresh.next();
  }

  toggleFocus(key: FocusKey) {
    this.focus.update((current) => current === key ? '' : key);
    this.resetPage();
  }

  showView(view: 'cards' | 'table') {
    this.view.set(view);
    this.resetPage();
  }

  clearFilters() {
    this.focus.set('');
    this.filters.patchValue({ status: '', severity: '', assignedToId: '', q: '' });
  }

  goTo(page: number) {
    this.requestedPage.set(page);
    this.saveUrl();
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  isOverdue(snag: SnagDto) {
    return FOCUS[1].matches(snag);
  }

  severityIcon(severity: SnagSeverity) {
    return this.severityIcons[severity];
  }

  dueText(snag: SnagDto) {
    return activeWork(snag) && snag.dueDate ? relativeDue(snag.dueDate, 'ToDo') : '';
  }

  beginAction(type: 'assign' | 'verify', snag: SnagDto) {
    this.assignForm.reset();
    this.assigneeSelect.clear();
    this.actionError.set('');
    this.action.set({ type, snag });
  }

  saveAction() {
    const action = this.action();
    if (!action || !this.canManage() || this.saving()) return;
    let request = action.type === 'verify' ? this.snagService.verify(action.snag.id) : null;
    if (action.type === 'assign') {
      const { assignee, dueDate } = this.assignForm.getRawValue();
      const member = this.memberOptions().find((option) => option.label === assignee);
      if (!member || !dueDate) {
        this.actionError.set('Choose an assignee and a due date.');
        return;
      }
      request = this.snagService.assign(action.snag.id, member.id, `${dueDate}T00:00:00Z`);
    }
    if (!request) return;

    this.actionError.set('');
    this.saving.set(true);
    request.pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.saving.set(false)),
    ).subscribe({
      next: (updated) => {
        this.snags.update((snags) => snags.map((snag) => snag.id === updated.id ? updated : snag));
        this.requestedPage.set(this.page());
        this.saveUrl();
        this.action.set(null);
        this.toast.success(action.type === 'assign' ? 'Snag assigned.' : 'Snag closed.');
      },
      error: (error) => {
        applyServerErrors(this.assignForm, error);
        this.actionError.set(errorMessage(error));
      },
    });
  }

  private resetPage() {
    this.requestedPage.set(1);
    this.saveUrl();
  }

  private saveUrl() {
    const filters = this.filterValues();
    const queryParams = {
      ...filters,
      sort: filters.sort === 'urgent' ? '' : filters.sort,
      focus: this.focus(),
      view: this.view() === 'cards' ? '' : this.view(),
      page: this.page() > 1 ? String(this.page()) : '',
    };
    const tree = this.router.createUrlTree(['/projects', this.projectId(), 'snags'], {
      queryParams: Object.fromEntries(Object.entries(queryParams).filter(([, value]) => value)),
    });
    this.location.replaceState(this.router.serializeUrl(tree));
  }
}
