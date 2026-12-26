import { afterNextRender, Component, computed, ElementRef, inject, input, OnInit, output, signal, viewChild } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize, Observable } from 'rxjs';
import { applyServerErrors, errorMessage } from '../../../Core/Services/api-error';
import { TaskService } from '../../../Core/Services/task-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { SaveTaskDto, TaskDto, TaskPriority } from '../../../Models/task';

@Component({
  imports: [ReactiveFormsModule],
  selector: 'app-task-form',
  styleUrl: './task-form.css',
  templateUrl: './task-form.html',
})
export class TaskForm implements OnInit {
  private taskService = inject(TaskService);
  private toast = inject(ToastService);

  readonly projectId = input.required<number>();
  readonly task = input<TaskDto | null>(null);
  readonly members = input<{ userId: number; fullName: string }[]>([]);
  readonly phases = input<string[]>([]);
  readonly assignOnly = input(false);
  readonly saved = output<void>();
  readonly closed = output<void>();

  private box = viewChild.required<ElementRef<HTMLDialogElement>>('box');
  search = signal('');
  listOpen = signal(false);
  active = signal(-1);
  matches = computed(() => {
    const query = this.search().trim().toLowerCase();
    // A chosen name still lists everyone.
    const chosen = this.members().some((m) => m.fullName.toLowerCase() === query);
    return chosen ? this.members() : this.members().filter((m) => m.fullName.toLowerCase().includes(query));
  });
  saving = signal(false);
  phaseOpen = signal(false);
  phaseActive = signal(-1);

  form = new FormGroup({
    title: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(3), Validators.maxLength(200)] }),
    description: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(2000)] }),
    phase: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
    assigneeId: new FormControl(0, { nonNullable: true, validators: [Validators.min(1)] }),
    priority: new FormControl<TaskPriority>('Medium', { nonNullable: true }),
    startDate: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    dueDate: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });

  constructor() {
    afterNextRender(() => this.box().nativeElement.showModal());
  }

  ngOnInit(): void {
    const task = this.task();
    if (task) {
      this.form.patchValue({
        ...task,
        description: task.description ?? '',
        startDate: task.startDate.slice(0, 10),
        dueDate: task.dueDate.slice(0, 10),
      });
      const member = this.members().find((m) => m.userId === task.assigneeId);
      if (member) this.search.set(member.fullName);
      else this.form.controls.assigneeId.setValue(0);
    }
  }

  type(value: string) {
    this.search.set(value);
    this.form.controls.assigneeId.setValue(0);
    this.form.markAsDirty();
    this.listOpen.set(true);
    this.active.set(-1);
  }

  choose(member: { userId: number; fullName: string }) {
    this.search.set(member.fullName);
    this.form.controls.assigneeId.setValue(member.userId);
    this.form.markAsDirty();
    this.listOpen.set(false);
  }

  onKey(event: KeyboardEvent) {
    const list = this.matches();
    if (event.key === 'Escape' && this.listOpen()) {
      event.preventDefault();
      this.listOpen.set(false);
    } else if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      this.listOpen.set(true);
      const step = event.key === 'ArrowDown' ? 1 : -1;
      if (list.length) this.active.set((this.active() + step + list.length) % list.length);
    } else if (event.key === 'Enter' && this.listOpen() && list[this.active()]) {
      event.preventDefault();
      this.choose(list[this.active()]);
    }
  }

  // Cancel and Esc ask before throwing typed data away.
  private keep() {
    return this.form.dirty && !confirm('Discard what you typed?');
  }

  dismiss() {
    if (!this.keep()) this.slideOut();
  }

  // Esc would close at once, so stop it and slide out instead.
  onCancel(event: Event) {
    event.preventDefault();
    this.dismiss();
  }

  onBackdrop(event: MouseEvent) {
    const box = this.box().nativeElement;
    const r = box.getBoundingClientRect();
    const outside = event.clientX < r.left || event.clientX > r.right || event.clientY < r.top || event.clientY > r.bottom;
    if (event.target === box && outside && !this.form.dirty) this.slideOut();
  }

  // The opening slide played backwards, then close.
  private slideOut(then?: () => void) {
    const box = this.box().nativeElement;
    const side = !this.assignOnly() && matchMedia('(min-width: 1024px)').matches;
    const still = matchMedia('(prefers-reduced-motion: reduce)').matches;
    const animation = box.animate(
      { transform: ['none', side ? 'translateX(100%)' : 'translateY(100%)'] },
      { duration: still ? 0 : 220, easing: 'cubic-bezier(.8, 0, .8, .2)', fill: 'forwards' },
    );
    animation.finished.then(() => {
      box.close();
      then?.();
    });
  }

  matchingPhases() {
    const query = this.form.controls.phase.value.trim().toLowerCase();
    // A chosen phase still lists all of them.
    const chosen = this.phases().some((p) => p.toLowerCase() === query);
    return chosen ? this.phases() : this.phases().filter((p) => p.toLowerCase().includes(query));
  }

  typePhase() {
    this.phaseOpen.set(true);
    this.phaseActive.set(-1);
  }

  choosePhase(phase: string) {
    this.form.controls.phase.setValue(phase);
    this.form.markAsDirty();
    this.phaseOpen.set(!phase);
    this.phaseActive.set(-1);
  }

  onPhaseKey(event: KeyboardEvent) {
    const list = this.matchingPhases();
    if (event.key === 'Escape' && this.phaseOpen()) {
      event.preventDefault();
      this.phaseOpen.set(false);
    } else if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      this.phaseOpen.set(true);
      const step = event.key === 'ArrowDown' ? 1 : -1;
      if (list.length) this.phaseActive.set((this.phaseActive() + step + list.length) % list.length);
    } else if (event.key === 'Enter' && this.phaseOpen() && list[this.phaseActive()]) {
      event.preventDefault();
      this.choosePhase(list[this.phaseActive()]);
    }
  }

  submit() {
    const value = this.form.getRawValue();
    if (!value.assigneeId) {
      this.toast.error('Choose a person from the suggestions.');
      return;
    }
    if (value.dueDate && value.dueDate < value.startDate) {
      this.toast.error('The due date must be on or after the start date.');
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const body: SaveTaskDto = {
      ...value,
      assigneeId: Number(value.assigneeId),
      description: value.description || null,
      startDate: `${value.startDate}T00:00:00Z`,
      dueDate: `${value.dueDate}T00:00:00Z`,
    };
    const task = this.task();
    const request: Observable<unknown> = task
      ? this.taskService.update(task.id, body)
      : this.taskService.create(this.projectId(), body);

    this.saving.set(true);
    request.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => {
        this.toast.success('Task saved.');
        this.slideOut(() => this.saved.emit());
      },
      error: (error) => {
        applyServerErrors(this.form, error);
        this.toast.error(errorMessage(error));
      },
    });
  }
}