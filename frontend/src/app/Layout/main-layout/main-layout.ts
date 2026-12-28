import { afterNextRender, Component, computed, DestroyRef, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map, startWith } from 'rxjs';
import { OfflineBanner } from '../../Shared/Components/offline-banner/offline-banner';
import { AuthService } from '../../Core/Services/auth-service';
import { NotificationService } from '../../Core/Services/notification-service';
import { UserService } from '../../Core/Services/user-service';
import { FileUrlPipe } from '../../Shared/Pipes/file-url-pipe';

interface NavItem {
  label: string;
  url: string;
  icon: string;
}

@Component({
  imports: [OfflineBanner, RouterOutlet, RouterLink, RouterLinkActive, FileUrlPipe],
  selector: 'app-main-layout',
  styleUrl: './main-layout.css',
  templateUrl: './main-layout.html',
})
export class MainLayout {
  auth = inject(AuthService);
  private router = inject(Router);
  private destroyRef = inject(DestroyRef);
  users = inject(UserService);
  notifications = inject(NotificationService);
  unreadCount = this.notifications.unreadCount;

  constructor() {
    // Browser only: the server has no token. On error the initials stay.
    afterNextRender(() => {
      this.users.getMe().subscribe({ error: () => {} });
      this.notifications.refreshCount();
      const timer = setInterval(() => {
        if (!document.hidden && navigator.onLine) this.notifications.refreshCount();
      }, 60_000);
      this.destroyRef.onDestroy(() => clearInterval(timer));
    });
  }

  adminItems: NavItem[] = [
    { label: 'Users', url: '/admin/users', icon: 'i-users' },
    { label: 'Jobs', url: '/admin/jobs', icon: 'i-clock' },
    { label: 'Audit log', url: '/admin/audit-log', icon: 'i-log' },
    { label: 'Task comments', url: '/admin/task-comments', icon: 'i-comment' },
  ];

  initials = computed(() =>
    this.auth
      .fullName()
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map((word) => word[0].toUpperCase())
      .join(''),
  );

  // title of the deepest active route, shown in the top bar
  title = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      startWith(null),
      map(() => {
        let route = this.router.routerState.snapshot.root;
        while (route.firstChild) route = route.firstChild;
        return route.title ?? 'SiteTrack';
      }),
    ),
  );

  // where the top bar back arrow goes, from the nearest route that sets data.back
  back = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      startWith(null),
      map(() => {
        let route = this.router.routerState.snapshot.root;
        let back: string | null = null;
        while (route.firstChild) {
          route = route.firstChild;
          back = route.data['back'] ?? back;
        }
        return back?.replace(':projectId', route.params['projectId']) ?? null;
      }),
    ),
  );

  private url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      startWith(null),
      map(() => this.router.url.split(/[?#]/)[0]),
    ),
    { requireSync: true },
  );

  isCurrent(link: string) {
    const url = this.url();
    // A single task belongs to Projects, which its URL does not show.
    if (link === '/projects' && /^\/tasks\/\d/.test(url)) return true;
    return url === link || url.startsWith(link + '/');
  }

  items = computed<NavItem[]>(() => {
    const projects = { label: 'Projects', url: '/projects', icon: 'i-proj' };
    const alerts = { label: 'Alerts', url: '/notifications', icon: 'i-bell' };
    if (this.auth.isEngineer()) {
      return [{ label: 'My tasks', url: '/tasks/my', icon: 'i-tasks' }, projects, alerts];
    }
    return [{ label: 'Dashboard', url: '/dashboard', icon: 'i-dash' }, projects, alerts];
  });
}