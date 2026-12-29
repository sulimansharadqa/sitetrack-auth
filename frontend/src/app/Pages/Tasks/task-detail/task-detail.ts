import { Component, computed, effect, ElementRef, inject, input, OnInit, signal, viewChild } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { TaskService } from '../../../Core/Services/task-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { ProjectDetail } from '../../../Models/project';
import { TaskAction, TaskDto } from '../../../Models/task';
import { TaskForm } from '../../../Shared/Components/task-form/task-form';
import { EnumLabelPipe } from '../../../Shared/Pipes/enum-label-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';
import { relativeDue, TASK_TABS } from '../../../Shared/project-ui';

type Ask = 'Block' | 'Return' | 'Unblock' | 'Approve' | 'Delete';
import { CommentThread } from '../../../Shared/Components/comment-thread/comment-thread';

@Component({
  imports: [ReactiveFormsModule, RouterLink, TaskForm, CommentThread, EnumLabelPipe, SiteDatePipe],
  selector: 'app-task-detail',
  styleUrl: './task-detail.css',
  templateUrl: './task-detail.html',
})
export class TaskDetail implements OnInit {
  private taskService = inject(TaskService);
  private projectService = inject(ProjectService);
  private toast = inject(ToastService);
  private router = inject(Router);
  private auth = inject(AuthService);

  readonly taskId = input.required<string>();

  task = signal<TaskDto | null>(null);
  project = signal<ProjectDetail | null>(null);
  error = signal('');
  busy = signal(false);
  editOpen = signal(false);
  phases = signal<string[]>([]);
  // Which confirm sheet is open.
  asking = signal<Ask | null>(null);
  reasonError = signal('');
  reason = new FormGroup({ text: new FormControl('', { nonNullable: true }) });
  private box = viewChild.required<ElementRef<HTMLDialogElement>>('box');

  readonly tabs = TASK_TABS;
  readonly due = relativeDue;
  readonly labels: Record<TaskAction, string> = {
    Start: 'Start task',
    SendForReview: 'Send for review',
    Approve: 'Approve',
    Return: 'Return',
    Block: 'Block',
    Unblock: 'Unblock',
  };
  readonly sheets: Record<Ask, { title: string; submit: string }> = {
    Block: { title: 'Block task?', submit: 'Block task' },
    Return: { title: 'Return task', submit: 'Return' },
    Unblock: { title: 'Unblock task?', submit: 'Unblock task' },
    Approve: { title: 'Approve task?', submit: 'Approve task' },
    Delete: { title: 'Delete task?', submit: 'Delete task' },
  };
  private done: Record<TaskAction, string> = {
    Start: 'Task started',
    SendForReview: 'Sent for review',
    Approve: 'Task approved',
    Return: 'Task returned',
    Block: 'Task blocked',
    Unblock: 'Task unblocked',
  };

  isAdmin = computed(() => this.auth.isAdmin());
  isBoss = computed(() => this.auth.isAdmin() || this.project()?.managerId === this.auth.userId());
  private isAssignee = computed(() => this.task()?.assigneeId === this.auth.userId());
  isReadOnly = computed(() => this.project()?.status === 'Completed');
  canEdit = computed(() => this.isBoss() && !this.isReadOnly() && this.task()?.status !== 'Done');

  // Same rules as the API (brief, table 5.1).
  actions = computed<TaskAction[]>(() => {
    const status = this.task()?.status;
    if (!status || this.isReadOnly()) return [];
    const list: TaskAction[] = [];
    if (status === 'ToDo' && this.isAssignee()) list.push('Start');
    if (status === 'InProgress' && this.isAssignee()) list.push('SendForReview');
    if (status === 'InReview' && this.isBoss()) list.push('Approve', 'Return');
    if ((status === 'ToDo' || status === 'InProgress') && (this.isAssignee() || this.isBoss())) list.push('Block');
    if (status === 'Blocked' && this.isBoss()) list.push('Unblock');
    return list;
  });

  primary = computed(() => this.actions().find((action) => action !== 'Block') ?? null);
  others = computed(() => this.actions().filter((action) => action !== this.primary()));

  // A description that only repeats the title is not shown.
  description = computed(() => {
    const title = this.task()?.title.trim() ?? '';
    const text = this.task()?.description?.trim() ?? '';
    if (text === title) return '';
    return text.startsWith(title + '.') ? text.slice(title.length + 1).trim() : text;
  });

  constructor() {
    effect(() => {
      const box = this.box().nativeElement;
      if (this.asking() && !box.open) box.showModal();
      if (!this.asking() && box.open) box.close();
    });
  }

  ngOnInit(): void {
    this.load();
  }

  load() {
    this.error.set('');
    this.taskService.getById(Number(this.taskId())).subscribe({
      next: (task) => {
        this.task.set(task);
        this.projectService.getById(task.projectId).subscribe((project) => this.project.set(project));
        this.taskService.getByProject(task.projectId).subscribe((all) => this.phases.set([...new Set(all.map((t) => t.phase))]));
      },
      error: (error) => this.error.set(errorMessage(error, 'Could not load the task.')),
    });
  }

  goToComments() {
    document.getElementById('comment-' + this.taskId())?.focus();
  }

  run(action: TaskAction) {
    if (action === 'Start' || action === 'SendForReview') this.send(action, null);
    else this.ask(action);
  }

  ask(kind: Ask) {
    this.reason.reset();
    this.reasonError.set('');
    this.asking.set(kind);
  }

  // Cancel and Esc ask before throwing typed text away.
  dismiss(event: Event) {
    event.preventDefault();
    if (!this.reason.controls.text.value || window.confirm('Discard what you typed?')) this.asking.set(null);
  }

  confirm() {
    const kind = this.asking()!;
    if (kind === 'Delete') return this.remove();
    const text = this.reason.controls.text.value.trim();
    if (kind === 'Block' && text.length < 5) {
      return this.reasonError.set('Write at least 5 characters explaining why this task is blocked.');
    }
    if (kind === 'Return' && !text) return this.reasonError.set('Write a reason before returning this task.');
    this.send(kind, text || null);
  }

  private send(action: TaskAction, reason: string | null) {
    this.busy.set(true);
    this.taskService
      .transition(Number(this.taskId()), action, reason)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => {
          this.asking.set(null);
          this.toast.success(this.done[action]);
          this.load();
        },
        error: (error) => this.toast.error(errorMessage(error)),
      });
  }

  onSaved() {
    this.editOpen.set(false);
    this.load();
  }

  private remove() {
    this.busy.set(true);
    this.taskService
      .delete(Number(this.taskId()))
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => {
          this.toast.success('Task deleted');
          this.router.navigate(['/projects', this.task()!.projectId, 'tasks']);
        },
        error: (error) => this.toast.error(errorMessage(error)),
      });
  }
}