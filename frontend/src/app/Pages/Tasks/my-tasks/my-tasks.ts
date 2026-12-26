import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { TaskService } from '../../../Core/Services/task-service';
import { TaskDto } from '../../../Models/task';
import { EnumLabelPipe } from '../../../Shared/Pipes/enum-label-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

const day = (value: string | number) =>
  new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Amman' }).format(new Date(value));

@Component({
  imports: [RouterLink, EnumLabelPipe, SiteDatePipe],
  selector: 'app-my-tasks',
  styleUrl: './my-tasks.css',
  templateUrl: './my-tasks.html',
})
export class MyTasks implements OnInit {
  private taskService = inject(TaskService);

  tasks = signal<TaskDto[]>([]);
  loading = signal(false);
  error = signal('');

  groups = computed(() => {
    const today = day(Date.now());
    const week = day(Date.now() + 7 * 24 * 60 * 60 * 1000);
    const open = this.tasks()
      .filter((t) => t.status !== 'Done')
      .sort((a, b) => a.dueDate.localeCompare(b.dueDate));
    return [
      { name: 'Overdue', tasks: open.filter((t) => t.isOverdue) },
      { name: 'Today', tasks: open.filter((t) => !t.isOverdue && day(t.dueDate) === today) },
      { name: 'This week', tasks: open.filter((t) => !t.isOverdue && day(t.dueDate) > today && day(t.dueDate) <= week) },
      { name: 'Later', tasks: open.filter((t) => !t.isOverdue && day(t.dueDate) > week) },
      { name: 'Done', tasks: this.tasks().filter((t) => t.status === 'Done') },
    ].filter((g) => g.tasks.length > 0);
  });

  ngOnInit(): void {
    this.loading.set(true);
    this.taskService
      .getMine()
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (tasks) => this.tasks.set(tasks),
        error: (error) => this.error.set(errorMessage(error, 'Could not load your tasks.')),
      });
  }
}