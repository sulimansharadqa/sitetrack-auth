import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { TaskService } from '../../../Core/Services/task-service';
import { TaskDto } from '../../../Models/task';
import { MySnags } from '../../../Shared/Components/my-snags/my-snags';
import { TodayReports } from '../../../Shared/Components/today-reports/today-reports';
import { EnumLabelPipe } from '../../../Shared/Pipes/enum-label-pipe';
import { daysUntil, relativeDue, TASK_TABS } from '../../../Shared/project-ui';

@Component({
  imports: [NgTemplateOutlet, RouterLink, MySnags, TodayReports, EnumLabelPipe],
  selector: 'app-my-tasks',
  styleUrl: './my-tasks.css',
  templateUrl: './my-tasks.html',
})
export class MyTasks implements OnInit {
  private taskService = inject(TaskService);

  tasks = signal<TaskDto[]>([]);
  loading = signal(false);
  error = signal('');

  readonly tabs = TASK_TABS;
  readonly due = relativeDue;
  // ng-template variables have no type.
  asTask = (task: TaskDto) => task;

  openTasks = computed(() =>
    this.tasks()
      .filter((t) => t.status !== 'Done')
      .sort((a, b) => a.dueDate.localeCompare(b.dueDate)),
  );

  // The most urgent task the engineer can still work on.
  first = computed(() => {
    const open = this.openTasks().filter((t) => t.status !== 'InReview');
    return open.find((t) => t.isOverdue) ?? open[0] ?? null;
  });

  groups = computed(() => {
    const rest = this.openTasks().filter((t) => t !== this.first());
    const days = (t: TaskDto) => daysUntil(t.dueDate);
    const done = this.tasks().filter((t) => t.status === 'Done' && t.completedAt && daysUntil(t.completedAt) >= -7);
    return [
      { name: 'Overdue', open: true, tasks: rest.filter((t) => t.isOverdue) },
      { name: 'Today', open: true, tasks: rest.filter((t) => days(t) === 0) },
      { name: 'This week', open: false, tasks: rest.filter((t) => days(t) > 0 && days(t) <= 7) },
      { name: 'Later', open: false, tasks: rest.filter((t) => days(t) > 7) },
      { name: 'Done, last 7 days', open: false, tasks: done },
    ].filter((g) => g.tasks.length > 0);
  });

  // A plain "#id" link would reload the app because of <base href="/">.
  jump(id: string) {
    const section = document.getElementById(id);
    section?.setAttribute('open', '');
    section?.scrollIntoView();
  }

  comments(count: number) {
    return count ? `, ${count} comment${count > 1 ? 's' : ''}` : '';
  }

  ngOnInit(): void {
    this.load();
  }

  load() {
    this.loading.set(true);
    this.error.set('');
    this.taskService
      .getMine()
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (tasks) => this.tasks.set(tasks),
        error: (error) => this.error.set(errorMessage(error, 'Could not load your tasks.')),
      });
  }
}