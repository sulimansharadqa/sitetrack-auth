import { Location, NgTemplateOutlet } from '@angular/common';
import { afterRenderEffect, Component, computed, DestroyRef, ElementRef, inject, input, OnInit, signal, viewChild } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize, Subscription } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { TaskService } from '../../../Core/Services/task-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { ProjectDetail } from '../../../Models/project';
import { TaskAction, TaskDto, TaskPriority } from '../../../Models/task';
import { Pagination } from '../../../Shared/Components/pagination/pagination';
import { TaskForm } from '../../../Shared/Components/task-form/task-form';
import { relativeDue, TASK_TABS } from '../../../Shared/project-ui';
import { EnumLabelPipe } from '../../../Shared/Pipes/enum-label-pipe';

const PAGE_SIZE = 10;
const PRIORITY: Record<TaskPriority, number> = { Critical: 0, High: 1, Medium: 2, Low: 3 };
const NEXT: Partial<Record<TaskDto['status'], string>> = {
  ToDo: 'Next: start',
  InProgress: 'Next: send for review',
  InReview: 'Waiting for manager review',
  Blocked: 'Blocked, waiting for manager',
};

@Component({
  imports: [NgTemplateOutlet, ReactiveFormsModule, RouterLink, Pagination, TaskForm, EnumLabelPipe],
  selector: 'app-task-list',
  styleUrl: './task-list.css',
  templateUrl: './task-list.html',
})
export class TaskList implements OnInit {
  private taskService = inject(TaskService);
  private projectService = inject(ProjectService);
  private auth = inject(AuthService);
  private toast = inject(ToastService);
  private route = inject(ActivatedRoute);
  private location = inject(Location);
  private destroyRef = inject(DestroyRef);
  private request?: Subscription;

  readonly projectId = input.required<string>();
  id = computed(() => Number(this.projectId()));

  project = signal<ProjectDetail | null>(null);
  tasks = signal<TaskDto[]>([]);
  loading = signal(true);
  error = signal('');
  page = signal(1);
  moreOpen = signal(false);
  doneToggled = signal<boolean | null>(null);
  changed = signal<number | null>(null);
  busy = signal<number | null>(null);
  editing = signal<{ task: TaskDto | null; assignOnly: boolean } | null>(null);

  readOnly = computed(() => this.project()?.status === 'Completed');
  owner = computed(() => this.auth.isAdmin() || this.project()?.managerId === this.auth.userId());
  canWrite = computed(() => this.owner() && !this.readOnly());

  filters = new FormGroup({
    assigneeId: new FormControl('', { nonNullable: true }),
    phase: new FormControl('', { nonNullable: true }),
    status: new FormControl('', { nonNullable: true }),
    overdueOnly: new FormControl(false, { nonNullable: true }),
  });
  filterCount = signal(0);

  // Phase choices come from all tasks, not only the filtered ones.
  private all = signal<TaskDto[]>([]);
  phases = computed(() => [...new Set(this.all().map((t) => t.phase))]);

  private open = computed(() =>
    this.tasks()
      .filter((t) => t.status !== 'Done')
      .sort((a, b) => this.byUrgency(a, b)),
  );
  private done = computed(() =>
    this.tasks()
      .filter((t) => t.status === 'Done')
      .sort((a, b) => b.dueDate.localeCompare(a.dueDate) || PRIORITY[a.priority] - PRIORITY[b.priority]),
  );
  private ordered = computed(() => [...this.open(), ...this.done()]);
  totalPages = computed(() => Math.max(1, Math.ceil(this.ordered().length / PAGE_SIZE)));
  private slice = computed(() => this.ordered().slice((this.page() - 1) * PAGE_SIZE, this.page() * PAGE_SIZE));
  sliceOpen = computed(() => this.slice().filter((t) => t.status !== 'Done'));
  sliceDone = computed(() => this.slice().filter((t) => t.status === 'Done'));
  doneCount = computed(() => this.done().length);
  doneOpen = computed(
    () =>
      this.doneToggled() ??
      (this.filters.controls.status.value === 'Done' ||
        !this.sliceOpen().length ||
        this.sliceDone().some((t) => t.id === this.changed()) ||
        this.page() > 1),
  );

  private box = viewChild<ElementRef<HTMLElement>>('box');

  constructor() {
    this.filters.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => {
      this.page.set(1);
      this.load();
    });

    // Masonry: each card spans as many 1px rows as it is tall.
    let observer: ResizeObserver | undefined;
    afterRenderEffect(() => {
      this.slice();
      this.doneOpen();
      const box = this.box()?.nativeElement;
      observer?.disconnect();
      if (!box) return;
      observer = new ResizeObserver(() => this.pack(box));
      observer.observe(box);
      this.pack(box);
      document.fonts?.ready.then(() => this.pack(box));
      box.querySelector('.st-card.changed')?.scrollIntoView({ block: 'nearest' });
    });
    this.destroyRef.onDestroy(() => observer?.disconnect());
  }

  ngOnInit(): void {
    this.projectService.getById(this.id()).subscribe((project) => this.project.set(project));
    this.loadPhases();

    // The overview links here with a filter already chosen.
    const query = this.route.snapshot.queryParamMap;
    this.filters.patchValue(
      {
        assigneeId: query.get('assigneeId') ?? '',
        phase: query.get('phase') ?? '',
        status: query.get('status') ?? '',
        overdueOnly: !['', '0', 'false', null].includes(query.get('overdueOnly')),
      },
      { emitEvent: false },
    );
    this.page.set(Math.max(1, Number(query.get('page')) || 1));
    this.load();
  }

  load(changed: number | null = null) {
    const filter = this.filters.getRawValue();
    this.filterCount.set(Object.values(filter).filter(Boolean).length);
    this.changed.set(changed);
    this.doneToggled.set(null);
    this.error.set('');
    this.loading.set(!this.tasks().length);
    this.request?.unsubscribe();
    this.request = this.taskService
      .getByProject(this.id(), filter)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (tasks) => {
          this.tasks.set(tasks);
          const index = this.ordered().findIndex((t) => t.id === changed);
          if (index !== -1) this.page.set(Math.floor(index / PAGE_SIZE) + 1);
          this.page.set(Math.min(this.page(), this.totalPages()));
          this.saveUrl();
        },
        error: (error) => {
          this.tasks.set([]);
          this.error.set(errorMessage(error, 'Could not load tasks.'));
        },
      });
  }

  goTo(page: number) {
    this.page.set(page);
    this.changed.set(null);
    this.doneToggled.set(null);
    this.saveUrl();
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  clearFilters() {
    this.filters.reset();
  }

  onSaved() {
    const id = this.editing()?.task?.id ?? null;
    this.editing.set(null);
    this.loadPhases();
    this.load(id);
  }

  // Section 5.1: the one next step this user may take from the list.
  action(task: TaskDto): { action: TaskAction; label: string } | null {
    if (this.readOnly()) return null;
    const mine = task.assigneeId === this.auth.userId();
    if (task.status === 'ToDo' && mine) return { action: 'Start', label: 'Start task' };
    if (task.status === 'InProgress' && mine) return { action: 'SendForReview', label: 'Send for review' };
    if (task.status === 'InReview' && this.owner()) return { action: 'Approve', label: 'Approve' };
    if (task.status === 'Blocked' && this.owner()) return { action: 'Unblock', label: 'Unblock' };
    return null;
  }

  run(task: TaskDto, action: TaskAction) {
    this.busy.set(task.id);
    this.taskService
      .transition(task.id, action)
      .pipe(finalize(() => this.busy.set(null)))
      .subscribe({
        next: () => {
          this.toast.success('Task updated');
          this.load(task.id);
        },
        error: (error) => this.toast.error(errorMessage(error)),
      });
  }

  tab(task: TaskDto) {
    return TASK_TABS[task.status];
  }

  hint(task: TaskDto) {
    return NEXT[task.status];
  }

  isRemoved(task: TaskDto) {
    const project = this.project();
    return !task.assigneeId || (!!project && !project.members.some((m) => m.userId === task.assigneeId));
  }

  meta(task: TaskDto) {
    const assignee = !task.assigneeId ? 'Unassigned' : task.assigneeName + (this.isRemoved(task) ? ' (removed)' : '');
    const comments = task.commentsCount ? `, ${task.commentsCount} comment${task.commentsCount > 1 ? 's' : ''}` : '';
    return `${task.phase}, ${assignee}, ${task.priority}${comments}`;
  }

  due(task: TaskDto) {
    return relativeDue(task.dueDate, task.status);
  }

  private loadPhases() {
    this.taskService.getByProject(this.id()).subscribe((tasks) => this.all.set(tasks));
  }

  // Blocked first, then what needs this user, then review or returned, other late, active.
  private rank(task: TaskDto) {
    if (task.status === 'Blocked') return 0;
    const act = this.action(task) !== null;
    if (act && (task.isOverdue || task.status === 'InReview' || task.returnReason)) return 1;
    if (task.status === 'InReview' || task.returnReason) return 2;
    if (task.isOverdue) return 3;
    return act ? 4 : 5;
  }

  private byUrgency(a: TaskDto, b: TaskDto) {
    return (
      this.rank(a) - this.rank(b) ||
      Number(b.isOverdue) - Number(a.isOverdue) ||
      a.dueDate.localeCompare(b.dueDate) ||
      PRIORITY[a.priority] - PRIORITY[b.priority]
    );
  }

  private saveUrl() {
    const params = new URLSearchParams();
    for (const [key, value] of Object.entries(this.filters.getRawValue())) if (value) params.set(key, String(value));
    if (this.page() > 1) params.set('page', String(this.page()));
    this.location.replaceState(`/projects/${this.id()}/tasks`, params.toString());
  }

  private pack(box: HTMLElement) {
    for (const grid of box.querySelectorAll<HTMLElement>('.cards.masonry')) {
      const cards = [...grid.querySelectorAll<HTMLElement>(':scope > .st-card')];
      if (getComputedStyle(grid).gridTemplateColumns.trim().split(/\s+/).length <= 1) {
        grid.classList.remove('packed');
        cards.forEach((card) => (card.style.gridRowEnd = ''));
        continue;
      }
      const heights = cards.map((card) => card.offsetHeight);
      grid.classList.add('packed');
      cards.forEach((card, i) => (card.style.gridRowEnd = `span ${Math.ceil(heights[i] + 42)}`));
    }
  }
}
