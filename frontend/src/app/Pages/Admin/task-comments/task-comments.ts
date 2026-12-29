import { Component, computed, ElementRef, inject, input, OnDestroy, OnInit, signal, viewChild } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { debounceTime, Subscription } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { CommentService } from '../../../Core/Services/comment-service';
import { NetworkService } from '../../../Core/Services/network-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { UserService } from '../../../Core/Services/user-service';
import { AdminCommentDto } from '../../../Models/comment';
import { ProjectListItem } from '../../../Models/project';
import { UserDto } from '../../../Models/user';
import { Dialog } from '../../../Shared/Components/dialog/dialog';
import { EnumLabelPipe } from '../../../Shared/Pipes/enum-label-pipe';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { TASK_TABS } from '../../../Shared/project-ui';

type FilterKey = 'search' | 'projectId' | 'authorId' | 'taskId';

@Component({
  imports: [ReactiveFormsModule, RouterLink, Dialog, EnumLabelPipe, FileUrlPipe],
  selector: 'app-task-comments',
  styleUrl: './task-comments.css',
  templateUrl: './task-comments.html',
  host: { '(document:keydown./)': 'focusSearch($event)' },
})
export class TaskComments implements OnInit, OnDestroy {
  private commentService = inject(CommentService);
  private projectService = inject(ProjectService);
  private userService = inject(UserService);
  private toast = inject(ToastService);
  private searchBox = viewChild.required<ElementRef<HTMLInputElement>>('searchBox');
  private request?: Subscription;
  network = inject(NetworkService);
  // From ?taskId= when opened from a task page.
  readonly taskId = input<string>();
  tabs = TASK_TABS;

  more = signal(false);
  comments = signal<AdminCommentDto[]>([]);
  projects = signal<ProjectListItem[]>([]);
  users = signal<UserDto[]>([]);
  page = signal(1);
  totalPages = signal(0);
  total = signal(0);
  loading = signal(true);
  error = signal('');
  deleting = signal<AdminCommentDto | null>(null);

  filters = new FormGroup({
    search: new FormControl('', { nonNullable: true }),
    projectId: new FormControl('', { nonNullable: true }),
    authorId: new FormControl('', { nonNullable: true }),
    taskId: new FormControl('', { nonNullable: true }),
  });
  private applied = signal(this.filters.getRawValue());

  chips = computed(() => {
    const { search, projectId, authorId, taskId } = this.applied();
    const chips: { key: FilterKey; label: string; value: string }[] = [];
    if (search) chips.push({ key: 'search', label: 'Search', value: `“${search}”` });
    if (projectId) chips.push({ key: 'projectId', label: 'Project', value: this.projects().find((p) => String(p.id) === projectId)?.name ?? `#${projectId}` });
    if (authorId) chips.push({ key: 'authorId', label: 'Author', value: this.users().find((u) => String(u.id) === authorId)?.fullName ?? `#${authorId}` });
    if (taskId) chips.push({ key: 'taskId', label: 'Task', value: this.comments()[0]?.taskTitle ?? `#${taskId}` });
    return chips;
  });

  ngOnInit(): void {
    this.filters.controls.taskId.setValue(this.taskId() ?? '');
    this.projectService.getPage({ page: 1, pageSize: 100, sortBy: 'name', sortDesc: false, search: '', status: '', managerId: null }).subscribe({ next: (r) => this.projects.set(r.items), error: () => { } });
    this.userService.getAll().subscribe({ next: (users) => this.users.set(users), error: () => { } });
    this.filters.controls.search.valueChanges.pipe(debounceTime(300)).subscribe(() => this.load(1));
    this.filters.controls.projectId.valueChanges.subscribe(() => this.load(1));
    this.filters.controls.authorId.valueChanges.subscribe(() => this.load(1));
    this.load(1);
  }

  ngOnDestroy() {
    this.request?.unsubscribe();
  }

  load(page: number) {
    const filters = this.filters.getRawValue();
    this.applied.set(filters);
    this.request?.unsubscribe();
    this.loading.set(true);
    this.error.set('');
    this.request = this.commentService.getAll(page, filters.search.trim(), filters.projectId, filters.authorId, filters.taskId).subscribe({
      next: (result) => {
        // Deleting the last item of the last page steps back one page.
        if (!result.items.length && page > 1) return this.load(page - 1);
        this.comments.set(result.items);
        this.page.set(result.page);
        this.totalPages.set(result.totalPages);
        this.total.set(result.totalCount);
        this.loading.set(false);
      },
      error: (error) => {
        this.error.set(errorMessage(error, 'Could not load comments.'));
        this.loading.set(false);
      },
    });
  }

  remove(key: FilterKey) {
    this.filters.controls[key].setValue('', { emitEvent: false });
    this.load(1);
  }

  clear() {
    this.filters.reset(undefined, { emitEvent: false });
    this.load(1);
  }

  confirmDelete() {
    const comment = this.deleting();
    if (!comment) return;
    this.deleting.set(null);
    this.commentService.delete(comment.id).subscribe({
      next: () => {
        this.toast.success('Comment deleted');
        this.load(this.page());
      },
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }

  focusSearch(event: Event) {
    if ((event.target as HTMLElement).closest('input, textarea, select')) return;
    event.preventDefault();
    this.searchBox().nativeElement.focus();
  }

  initials(name: string) {
    return name.split(/\s+/).slice(0, 2).map((word) => word[0]).join('').toUpperCase();
  }

  when(date: string) {
    return new Intl.DateTimeFormat('en-GB', { dateStyle: 'long', timeStyle: 'short', timeZone: 'Asia/Amman' }).format(new Date(date));
  }
}