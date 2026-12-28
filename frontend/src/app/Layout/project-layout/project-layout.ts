import { afterNextRender, Component, computed, DestroyRef, ElementRef, inject, input, signal, viewChild } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { filter, map, startWith } from 'rxjs';
import { AuthService } from '../../Core/Services/auth-service';

@Component({
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  selector: 'app-project-layout',
  styleUrl: './project-layout.css',
  templateUrl: './project-layout.html',
})
export class ProjectLayout {
  private auth = inject(AuthService);
  private router = inject(Router);
  // The template shows report form and detail without the project tabs.
  hideTabs = toSignal(
    this.router.events.pipe(
      filter((e) => e instanceof NavigationEnd),
      startWith(null),
      map(() => {
        let route = this.router.routerState.snapshot.root;
        while (route.firstChild) route = route.firstChild;
        return !!route.data['noTabs'];
      }),
    ),
  );
  readonly projectId = input.required<string>();

  // Arrows show only when the tab strip overflows.
  private strip = viewChild.required<ElementRef<HTMLElement>>('strip');
  overflow = signal(false);
  atStart = signal(true);
  atEnd = signal(false);

  constructor() {
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      const strip = this.strip().nativeElement;
      const observer = new ResizeObserver(() => {
        const current = strip.querySelector<HTMLElement>('[aria-current]');
        if (current) strip.scrollLeft = current.offsetLeft - (strip.clientWidth - current.offsetWidth) / 2;
        this.updateArrows();
      });
      observer.observe(strip);
      destroyRef.onDestroy(() => observer.disconnect());
    });
  }

  updateArrows() {
    const strip = this.strip().nativeElement;
    this.overflow.set(strip.scrollWidth > strip.clientWidth + 2);
    this.atStart.set(strip.scrollLeft < 2);
    this.atEnd.set(strip.scrollLeft > strip.scrollWidth - strip.clientWidth - 2);
  }

  scroll(direction: number) {
    const strip = this.strip().nativeElement;
    strip.scrollBy({ left: direction * strip.clientWidth * 0.7 });
  }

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