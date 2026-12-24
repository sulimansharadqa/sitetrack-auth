import { Component, computed, inject, input } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../Core/Services/auth-service';

@Component({
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  selector: 'app-project-layout',
  styleUrl: './project-layout.css',
  templateUrl: './project-layout.html',
})
export class ProjectLayout {
  private auth = inject(AuthService);
  readonly projectId = input.required<string>();

  tabs = computed(() => {
    const all = [
      { path: 'overview', label: 'Overview' },
      { path: 'tasks', label: 'Tasks' },
      { path: 'board', label: 'Board' },
      { path: 'timeline', label: 'Schedule' },
      { path: 'daily-reports', label: 'Daily reports' },
      { path: 'snags', label: 'Snags' },
      { path: 'documents', label: 'Documents' },
      { path: 'members', label: 'Members' },
    ];
    // Engineers log reports and snags on site, so planning views go last for them.
    const planning = ['board', 'timeline'];
    return this.auth.isEngineer()
      ? [...all.filter((t) => !planning.includes(t.path)), ...all.filter((t) => planning.includes(t.path))]
      : all;
  });
}