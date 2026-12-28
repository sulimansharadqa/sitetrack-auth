import { Component, computed, ElementRef, inject, OnDestroy, OnInit, signal, viewChild } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { debounceTime, Subscription } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuditFilters, AuditService } from '../../../Core/Services/audit-service';
import { UserService } from '../../../Core/Services/user-service';
import { AuditLogDto } from '../../../Models/audit';
import { UserDto } from '../../../Models/user';
import { openSheet } from '../../../Shared/template-ui/template-ui';

// The strings the backend writes to the audit log.
const ACTIONS: Record<string, { tone: string; icon: string }> = {
  'Project Created': { tone: 'neutral', icon: 'i-plus' },
  'Project Updated': { tone: 'neutral', icon: 'g-todo' },
  'Project Status Changed': { tone: 'warn', icon: 'i-alert' },
  'Project Cover Removed': { tone: 'neutral', icon: 'g-todo' },
  'Member Added': { tone: 'neutral', icon: 'i-plus' },
  'Member Removed': { tone: 'danger', icon: 'g-blocked' },
  'Task Approved': { tone: 'good', icon: 'g-done' },
  'Task Returned': { tone: 'warn', icon: 'i-alert' },
  'Snag Verified': { tone: 'good', icon: 'g-done' },
  'Snag Reopened': { tone: 'warn', icon: 'i-alert' },
  'Role Changed': { tone: 'warn', icon: 'i-alert' },
  'Account Deactivated': { tone: 'danger', icon: 'g-blocked' },
  'Account Reactivated': { tone: 'good', icon: 'g-done' },
  'User Created': { tone: 'neutral', icon: 'i-plus' },
  'Project Deleted': { tone: 'danger', icon: 'g-blocked' },
  'Task Deleted': { tone: 'danger', icon: 'g-blocked' },
  'Comment Deleted': { tone: 'danger', icon: 'g-blocked' },
};
const LABELS: Record<keyof AuditFilters, string> = {
  search: 'Search', userId: 'User', action: 'Action', entityName: 'Record type', fromDate: 'From date', toDate: 'To date',
};
const TZ = 'Asia/Amman';
const DATE = new Intl.DateTimeFormat('en-GB', { timeZone: TZ, day: 'numeric', month: 'short', year: 'numeric' });
const TIME = new Intl.DateTimeFormat('en-GB', { timeZone: TZ, hour: '2-digit', minute: '2-digit', second: '2-digit', hourCycle: 'h23' });
const dayKey = (date: Date) => new Intl.DateTimeFormat('en-CA', { timeZone: TZ }).format(date);

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  selector: 'app-audit-log',
  styleUrl: './audit-log.css',
  templateUrl: './audit-log.html',
  host: { '(document:keydown./)': 'focusSearch($event)' },
})
export class AuditLog implements OnInit, OnDestroy {
  private auditService = inject(AuditService);
  private userService = inject(UserService);
  private drawer = viewChild.required<ElementRef<HTMLDialogElement>>('drawer');
  private searchBox = viewChild.required<ElementRef<HTMLInputElement>>('searchBox');
  private request?: Subscription;
  private media = typeof matchMedia === 'function' ? matchMedia('(max-width: 1023px)') : null;
  private onMedia = () => this.phone.set(!!this.media?.matches);

  actions = Object.keys(ACTIONS);
  entities = ['Project', 'Task', 'Snag', 'User'];
  phone = signal(!!this.media?.matches);
  more = signal(false);
  users = signal<UserDto[]>([]);
  logs = signal<AuditLogDto[]>([]);
  page = signal(1);
  totalPages = signal(0);
  total = signal(0);
  loading = signal(true);
  error = signal('');
  dateError = signal(false);
  selected = signal<AuditLogDto | null>(null);

  filters = new FormGroup({
    search: new FormControl('', { nonNullable: true }),
    userId: new FormControl('', { nonNullable: true }),
    action: new FormControl('', { nonNullable: true }),
    entityName: new FormControl('', { nonNullable: true }),
    fromDate: new FormControl('', { nonNullable: true }),
    toDate: new FormControl('', { nonNullable: true }),
  });
  applied = signal<AuditFilters>(this.filters.getRawValue());

  chips = computed(() =>
    (Object.keys(LABELS) as (keyof AuditFilters)[])
      .filter((key) => this.applied()[key])
      .map((key) => {
        let value = this.applied()[key];
        if (key === 'userId') value = this.users().find((u) => String(u.id) === value)?.fullName ?? `User #${value}`;
        if (key === 'search') value = `“${value}”`;
        if (key === 'fromDate' || key === 'toDate') value = DATE.format(new Date(value + 'T00:00:00Z'));
        return { key, label: LABELS[key], value };
      }),
  );

  ngOnInit(): void {
    this.media?.addEventListener('change', this.onMedia);
    this.userService.getAll().subscribe({ next: (users) => this.users.set(users), error: () => {} });
    const { search, ...others } = this.filters.controls;
    search.valueChanges.pipe(debounceTime(300)).subscribe(() => this.apply());
    Object.values(others).forEach((control) => control.valueChanges.subscribe(() => this.apply()));
    this.load(1);
  }

  ngOnDestroy() {
    this.media?.removeEventListener('change', this.onMedia);
    this.request?.unsubscribe();
  }

  apply() {
    const next = this.filters.getRawValue();
    const bad = !!(next.fromDate && next.toDate && next.fromDate > next.toDate);
    this.dateError.set(bad);
    if (bad || JSON.stringify(next) === JSON.stringify(this.applied())) return;
    this.applied.set(next);
    this.load(1);
  }

  load(page: number) {
    this.request?.unsubscribe();
    this.loading.set(true);
    this.error.set('');
    this.request = this.auditService.getPage(page, this.applied()).subscribe({
      next: (result) => {
        this.logs.set(result.items);
        this.page.set(result.page);
        this.totalPages.set(result.totalPages);
        this.total.set(result.totalCount);
        this.loading.set(false);
      },
      error: (error) => {
        this.error.set(errorMessage(error, 'Could not load entries.'));
        this.loading.set(false);
      },
    });
  }

  private set(values: Partial<AuditFilters>) {
    this.filters.patchValue(values, { emitEvent: false });
    this.apply();
  }

  remove(key: keyof AuditFilters) {
    this.set({ [key]: '' });
  }

  clear() {
    this.set({ search: '', userId: '', action: '', entityName: '', fromDate: '', toDate: '' });
  }

  clearDates() {
    this.set({ fromDate: '', toDate: '' });
  }

  private daysAgo(days: number) {
    return dayKey(new Date(Date.now() - days * 864e5));
  }

  isRange(days: number) {
    const { fromDate, toDate } = this.filters.getRawValue();
    return fromDate === this.daysAgo(days) && toDate === this.daysAgo(0);
  }

  range(days: number) {
    this.set(this.isRange(days) ? { fromDate: '', toDate: '' } : { fromDate: this.daysAgo(days), toDate: this.daysAgo(0) });
  }

  focusSearch(event: Event) {
    if ((event.target as HTMLElement).closest('input, textarea, select')) return;
    event.preventDefault();
    this.searchBox().nativeElement.focus();
  }

  open(log: AuditLogDto) {
    this.selected.set(log);
    openSheet(this.drawer().nativeElement);
  }

  meta(action: string) {
    return ACTIONS[action] ?? { tone: 'neutral', icon: 'g-todo' };
  }

  initials(name: string) {
    return name.split(/\s+/).slice(0, 2).map((word) => word[0]).join('').toUpperCase();
  }

  record(log: AuditLogDto) {
    return log.entityId == null ? log.entityName : `${log.entityName} #${log.entityId}`;
  }

  link(log: AuditLogDto) {
    // A deleted project or task has no page to open.
    if (log.action === 'Project Deleted' || log.action === 'Task Deleted') return null;
    if (log.entityName === 'Project') return ['/projects', log.entityId, 'overview'];
    if (log.entityName === 'Task') return ['/tasks', log.entityId];
    return log.entityName === 'User' ? ['/admin/users'] : null;
  }

  date(iso: string) {
    return DATE.format(new Date(iso));
  }

  time(iso: string) {
    return TIME.format(new Date(iso));
  }

  utc(iso: string) {
    return new Date(iso).toISOString().replace('T', ' ').slice(0, 19) + ' UTC';
  }
}
