import { afterRenderEffect, Component, computed, ElementRef, inject, input, OnInit, signal, viewChild, ViewEncapsulation } from '@angular/core';
import { RouterLink } from '@angular/router';
import Gantt from 'frappe-gantt';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { TaskService } from '../../../Core/Services/task-service';
import { ProjectDetail } from '../../../Models/project';
import { TaskDto, TaskStatus } from '../../../Models/task';
import { EnumLabelPipe } from '../../../Shared/Pipes/enum-label-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';
import { daysUntil, relativeDue, TASK_TABS } from '../../../Shared/project-ui';

type Filter = TaskStatus | 'Late';
const NOT_DONE: Filter[] = ['ToDo', 'InProgress', 'InReview', 'Blocked'];

@Component({
  imports: [RouterLink, EnumLabelPipe, SiteDatePipe],
  selector: 'app-task-timeline',
  styleUrl: './task-timeline.css',
  templateUrl: './task-timeline.html',
  encapsulation: ViewEncapsulation.None,
})
export class TaskTimeline implements OnInit {
  private taskService = inject(TaskService);
  private projectService = inject(ProjectService);
  private auth = inject(AuthService);

  readonly projectId = input.required<string>();
  readonly tabs = TASK_TABS;
  readonly legend: TaskStatus[] = ['ToDo', 'InProgress', 'InReview', 'Blocked', 'Done'];

  private project = signal<ProjectDetail | null>(null);
  private tasks = signal<TaskDto[]>([]);
  loading = signal(true);
  error = signal('');
  readonly options: Filter[] = ['ToDo', 'InProgress', 'InReview', 'Blocked', 'Done', 'Late'];
  selected = signal<ReadonlySet<Filter>>(new Set(NOT_DONE));
  filterLabel = computed(() => {
    const picked = this.options.filter((o) => this.selected().has(o));
    if (picked.join() === NOT_DONE.join()) return 'Not done';
    if (picked.length === this.options.length) return 'All tasks';
    if (!picked.length) return 'Nothing';
    return picked.length > 2 ? `${picked.length} selected` : picked.map((o) => new EnumLabelPipe().transform(o)).join(', ');
  });
  namesHidden = signal(false);

  readOnly = computed(() => this.project()?.status === 'Completed');
  canEdit = computed(
    () => !this.readOnly() && (this.auth.isAdmin() || this.project()?.managerId === this.auth.userId()),
  );
  total = computed(() => this.tasks().length);
  summary = computed(() => {
    const tasks = this.tasks();
    if (!tasks.length) return '';
    const late = tasks.filter((t) => t.isOverdue).length;
    const blocked = tasks.filter((t) => t.status === 'Blocked').length;
    const undated = tasks.filter((t) => !t.startDate || !t.dueDate).length;
    return `${late} late, ${blocked} blocked` + (undated ? `, ${undated} without dates (not shown)` : '');
  });
  visible = computed(() =>
    this.tasks()
      .filter((t) => t.startDate && t.dueDate && (this.selected().has(t.status) || (t.isOverdue && this.selected().has('Late'))))
      .sort((a, b) => a.phase.localeCompare(b.phase) || a.startDate.localeCompare(b.startDate)),
  );

  private chart = viewChild<ElementRef<HTMLElement>>('chart');
  private names = viewChild<ElementRef<HTMLElement>>('names');
  private gantt?: Gantt;
  private namesWidth = 0;
  private zoomTo?: { x: number; width: number };
  private frame = 0;

  constructor() {
    // The library draws by hand, so redraw when the list or the chart element changes.
    afterRenderEffect(() => {
      const chart = this.chart()?.nativeElement;
      const names = this.names()?.nativeElement;
      const list = this.visible();
      if (chart && names && list.length) this.draw(chart, names, list);
    });
  }

  ngOnInit(): void {
    this.projectService.getById(Number(this.projectId())).subscribe((project) => this.project.set(project));
    this.load();
  }

  load() {
    this.loading.set(true);
    this.error.set('');
    this.taskService
      .getByProject(Number(this.projectId()))
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (tasks) => this.tasks.set(tasks),
        error: (error) => this.error.set(errorMessage(error)),
      });
  }

  toggle(option: Filter) {
    const next = new Set(this.selected());
    if (!next.delete(option)) next.add(option);
    this.selected.set(next);
  }

  showNotDone() {
    this.selected.set(new Set(NOT_DONE));
  }

  showAll() {
    this.selected.set(new Set(this.options));
  }

  lateDays(task: TaskDto) {
    return Math.max(1, -daysUntil(task.dueDate));
  }

  toggleFullscreen(box: HTMLElement) {
    if (document.fullscreenElement) document.exitFullscreen();
    else box.requestFullscreen();
  }

  setNamesWidth(box: HTMLElement, width: number) {
    this.namesWidth = Math.max(96, Math.min(width, box.clientWidth - 160));
    box.style.setProperty('--names-w', this.namesWidth + 'px');
  }

  startResize(event: PointerEvent) {
    (event.target as HTMLElement).setPointerCapture(event.pointerId);
  }

  resize(event: PointerEvent, box: HTMLElement, names: HTMLElement) {
    if ((event.target as HTMLElement).hasPointerCapture(event.pointerId)) {
      this.setNamesWidth(box, event.clientX - names.getBoundingClientRect().left);
    }
  }

  resizeByKey(event: KeyboardEvent, box: HTMLElement, names: HTMLElement) {
    const step = { ArrowLeft: -24, ArrowRight: 24 }[event.key];
    if (!step) return;
    event.preventDefault();
    this.setNamesWidth(box, names.offsetWidth + step);
  }

  // Ctrl + wheel zooms by changing the column width, one redraw per frame, anchored on the pointer.
  zoom(event: WheelEvent) {
    const gantt = this.gantt;
    if (!event.ctrlKey || !gantt) return;
    event.preventDefault();
    const box = gantt.$container;
    this.zoomTo ??= { x: event.clientX - box.getBoundingClientRect().left, width: gantt.config.column_width };
    // Stop zooming out once the whole date range fits.
    this.zoomTo.width = Math.max(
      24,
      box.clientWidth / gantt.dates.length,
      Math.min(480, this.zoomTo.width * Math.exp(-event.deltaY * 0.003)),
    );
    this.frame ||= requestAnimationFrame(() => {
      const { x, width } = this.zoomTo!;
      this.frame = 0;
      this.zoomTo = undefined;
      const date = gantt.date_at(box.scrollLeft + x);
      // Skip the library's scroll to today, it fights the pointer anchor.
      gantt.set_scroll_position = () => {};
      // update_options would reset the view mode, so redraw the current one.
      gantt.options.column_width = width;
      gantt.change_view_mode(gantt.config.view_mode.name, true);
      delete gantt.set_scroll_position;
      box.scrollLeft = gantt.x_of(date) - x;
      box.querySelectorAll('animate').forEach((node) => node.remove());
    });
  }

  private draw(chart: HTMLElement, names: HTMLElement, list: TaskDto[]) {
    const box = chart.parentElement!;
    if (this.namesWidth) this.setNamesWidth(box, this.namesWidth);

    const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
    svg.setAttribute('role', 'img');
    svg.setAttribute('aria-label', `Schedule of ${list.length} tasks. Task names, status and dates are listed on the left.`);
    chart.replaceChildren(svg);

    const bars = list.map((t) => ({
      id: String(t.id),
      name: t.title,
      start: t.startDate.slice(0, 10),
      end: t.dueDate.slice(0, 10),
      custom_class: 'g-' + t.status.toLowerCase() + (t.isOverdue ? ' g-late' : ''),
    }));
    const gantt = new Gantt(svg, bars, {
      view_modes: ['Day', 'Week', 'Month', 'Year'],
      view_mode_select: true,
      readonly: true,
      bar_height: 28,
      padding: 28,
      // At least 400px. 103 = 75 header + 28 padding, 56 per row.
      container_height: Math.max(400, 103 + 56 * list.length),
      scroll_to: 'today',
      infinite_padding: false,
      holidays: {},
      popup: (context: { task: { id: string } }) => this.popup(list.find((t) => t.id === Number(context.task.id))!),
    });
    gantt.change_view_mode('Week'); // the library opens on the first mode

    // The library has no edge check, so keep the popup inside the visible chart.
    const show = gantt.show_popup.bind(gantt);
    gantt.show_popup = (position) => {
      show(position);
      const popup = gantt.$popup_wrapper;
      const view = gantt.$container;
      const right = view.scrollLeft + view.clientWidth - 8;
      let x = position.x + 10;
      if (x + popup.offsetWidth > right) x = position.x - 10 - popup.offsetWidth;
      popup.style.left = Math.max(view.scrollLeft + 8, Math.min(x, right - popup.offsetWidth)) + 'px';
      popup.style.top = Math.max(8, Math.min(position.y - 10, view.clientHeight - popup.offsetHeight - 8)) + 'px';
    };

    names.style.paddingTop = chart.querySelector<HTMLElement>('.grid-header')!.offsetHeight + 'px';
    this.gantt = gantt;
  }

  // Built with textContent so task text is never read as HTML.
  private popup(task: TaskDto) {
    const date = new SiteDatePipe();
    const wrap = document.createElement('div');
    const title = wrap.appendChild(document.createElement('div'));
    title.className = 'title';
    title.textContent = task.title;
    const sub = wrap.appendChild(document.createElement('div'));
    sub.className = 'subtitle';
    sub.append(
      `${task.phase} · ${new EnumLabelPipe().transform(task.status)}`,
      document.createElement('br'),
      `${date.transform(task.startDate)} to ${date.transform(task.dueDate)}`,
      document.createElement('br'),
      relativeDue(task.dueDate, task.status),
    );
    return wrap.innerHTML;
  }
}
