import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { DecimalPipe } from '@angular/common';
import { switchMap } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { ProjectDetail, ProjectStatus } from '../../../Models/project';
import { TaskDto } from '../../../Models/task';
import { daysUntil, dueText, PROJECT_TABS } from '../../../Shared/project-ui';
import { EnumLabelPipe } from '../../../Shared/Pipes/enum-label-pipe';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

@Component({
  imports: [DecimalPipe, RouterLink, EnumLabelPipe, FileUrlPipe, SiteDatePipe],
  selector: 'app-project-overview',
  styleUrl: './project-overview.css',
  templateUrl: './project-overview.html',
})
export class ProjectOverview implements OnInit {
  private projectService = inject(ProjectService);
  private toast = inject(ToastService);
  private router = inject(Router);
  auth = inject(AuthService);
  readonly tabs = PROJECT_TABS;
  private siteDate = new SiteDatePipe();

  timeLeft(endDate: string): string {
    const days = daysUntil(endDate);
    return days > 0 ? `${days} ${days === 1 ? 'day' : 'days'} left` : dueText(endDate);
  }

  snagDue(date: string): string {
    const days = daysUntil(date);
    if (days === 0) return 'Due today';
    if (days === 1) return 'Due tomorrow';
    return `${days < 0 ? 'Was due' : 'Due'} ${this.siteDate.transform(date)}`;
  }

  reportDay(date: string): string {
    const days = daysUntil(date);
    if (days === 0) return 'Today';
    return days === -1 ? 'Yesterday' : this.siteDate.transform(date);
  }
  readonly severityIcons = { Minor: 'i-sev1', Major: 'i-sev2', Critical: 'i-sev3' };

  readonly projectId = input.required<string>();
  project = signal<ProjectDetail | null>(null);
  tasks = signal<TaskDto[]>([]);
  tasksFailed = signal(false);
  reviewCount = computed(() => this.tasks().filter((t) => t.status === 'InReview').length);
  needs = computed(() => {
    const overdue = this.tasks().filter((t) => t.isOverdue).length;
    const blocked = this.tasks().filter((t) => t.status === 'Blocked').length;
    const fixed = this.project()?.openSnags.filter((s) => s.status === 'Fixed').length ?? 0;
    const plural = (n: number, word: string) => `${n} ${word}${n === 1 ? '' : 's'}`;
    return [
      { count: overdue, label: `${plural(overdue, 'task')} overdue`, late: true, tab: 'tasks', query: { overdueOnly: true } },
      { count: blocked, label: `${plural(blocked, 'task')} blocked`, late: true, tab: 'tasks', query: { status: 'Blocked' } },
      { count: fixed, label: `${plural(fixed, 'snag')} to verify`, late: false, tab: 'snags', query: { status: 'Fixed' } },
    ].filter((item) => item.count > 0);
  });
  error = signal('');

  isOwner = computed(() => this.auth.isAdmin() || this.project()?.managerId === this.auth.userId());
  isReadOnly = computed(() => this.project()?.status === 'Completed');
  nextStatuses = computed<ProjectStatus[]>(() => {
    switch (this.project()?.status) {
      case 'Planning':
        return ['Active', 'OnHold'];
      case 'Active':
        return ['OnHold', 'Completed'];
      case 'OnHold':
        return ['Active', 'Completed'];
      default:
        return [];
    }
  });

  initials(name: string): string {
    return name.split(' ').map((part) => part[0]).slice(0, 2).join('').toUpperCase();
  }

  ngOnInit(): void {
    this.load();
    this.projectService.getTasks(Number(this.projectId())).subscribe({
      next: (tasks) => this.tasks.set(tasks),
      error: () => this.tasksFailed.set(true),
    });
  }

  changeCover(event: Event) {
    const file = (event.target as HTMLInputElement).files?.[0];
    const p = this.project();
    if (!file || !p) return;
    if (file.size > 2 * 1024 * 1024) {
      this.toast.error('The photo must be 2 MB or smaller.');
      return;
    }
    this.projectService
      .uploadCover(file)
      .pipe(
        switchMap(({ coverPhotoUrl }) =>
          this.projectService.update(p.id, {
            name: p.name,
            clientName: p.clientName,
            location: p.location,
            startDate: p.startDate,
            plannedEndDate: p.plannedEndDate,
            budget: p.budget,
            coverPhotoUrl,
          }),
        ),
      )
      .subscribe({
        next: () => this.load(),
        error: (error) => this.toast.error(errorMessage(error)),
      });
  }

  load() {
    this.projectService.getById(Number(this.projectId())).subscribe({
      next: (project) => this.project.set(project),
      error: (error) => this.error.set(errorMessage(error, 'Could not load the project.')),
    });
  }

  changeStatus(status: ProjectStatus) {
    const warning = status === 'Completed' ? ' A completed project becomes read-only.' : '';
    if (!confirm(`Change status to ${status}?${warning}`)) return;
    this.projectService.changeStatus(Number(this.projectId()), status).subscribe({
      next: () => this.load(),
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }

  removeCover() {
    if (!confirm('Remove the cover photo?')) return;
    this.projectService.deleteCover(Number(this.projectId())).subscribe({
      next: () => this.load(),
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }

  deleteProject() {
    if (!confirm('Delete this project and everything in it? This cannot be undone.')) return;
    this.projectService.delete(Number(this.projectId())).subscribe({
      next: () => this.router.navigate(['/projects']),
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }
}