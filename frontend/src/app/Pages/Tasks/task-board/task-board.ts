import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { TaskService } from '../../../Core/Services/task-service';
import { TaskDto, TaskStatus } from '../../../Models/task';
import { relativeDue, TASK_TABS } from '../../../Shared/project-ui';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { EnumLabelPipe } from '../../../Shared/Pipes/enum-label-pipe';

@Component({
  imports: [RouterLink, EnumLabelPipe, FileUrlPipe],
  selector: 'app-task-board',
  styleUrl: './task-board.css',
  templateUrl: './task-board.html',
})
export class TaskBoard implements OnInit {
  private taskService = inject(TaskService);

  readonly projectId = input.required<string>();
  tasks = signal<TaskDto[]>([]);
  error = signal('');
  loading = signal(true);
  // Phones show one column at a time.
  selected = signal<TaskStatus>('ToDo');
  readonly tabs = TASK_TABS;
  readonly due = relativeDue;

  private statuses: TaskStatus[] = ['ToDo', 'InProgress', 'InReview', 'Blocked', 'Done'];
  columns = computed(() =>
    this.statuses.map((status) => ({ status, tasks: this.tasks().filter((t) => t.status === status) })),
  );

  ngOnInit(): void {
    this.load();
  }

  initials(name: string) {
    return name.split(/\s+/).slice(0, 2).map((word) => word[0]).join('').toUpperCase();
  }

  load() {
    this.loading.set(true);
    this.error.set('');
    this.taskService.getByProject(Number(this.projectId())).pipe(finalize(() => this.loading.set(false))).subscribe({
      next: (tasks) => this.tasks.set(tasks),
      error: (error) => this.error.set(errorMessage(error)),
    });
  }
}