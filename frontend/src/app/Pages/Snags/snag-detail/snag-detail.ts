import { Component, computed, DestroyRef, inject, input, signal, ViewEncapsulation } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { catchError, EMPTY, finalize, forkJoin, Observable, of, startWith, Subject, switchMap } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ImageResize } from '../../../Core/Services/image-resize';
import { ProjectService } from '../../../Core/Services/project-service';
import { SnagService } from '../../../Core/Services/snag-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { ProjectDetail } from '../../../Models/project';
import { SnagDto } from '../../../Models/snag';
import { Dialog } from '../../../Shared/Components/dialog/dialog';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';
import { relativeDue } from '../../../Shared/project-ui';
import { createSearchSelect } from '../../../Shared/search-select';

const SITE_DATE_TIME = new Intl.DateTimeFormat('en-GB', {
  timeZone: 'Asia/Amman', dateStyle: 'long', timeStyle: 'short',
});

@Component({
  imports: [ReactiveFormsModule, RouterLink, Dialog, FileUrlPipe],
  selector: 'app-snag-detail',
  styleUrl: './snag-detail.css',
  templateUrl: './snag-detail.html',
  encapsulation: ViewEncapsulation.None,
})
export class SnagDetail {
  private readonly snagService = inject(SnagService);
  private readonly projectService = inject(ProjectService);
  private readonly toast = inject(ToastService);
  private readonly auth = inject(AuthService);
  private readonly images = inject(ImageResize);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh = new Subject<void>();

  readonly projectId = input.required<string>();
  readonly snagId = input.required<string>();
  readonly snag = signal<SnagDto | null>(null);
  readonly project = signal<ProjectDetail | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly actionError = signal('');
  readonly busy = signal(false);
  readonly dialog = signal<'assign' | 'reopen' | ''>('');
  readonly severityIcons = { Minor: 'i-sev1', Major: 'i-sev2', Critical: 'i-sev3' };

  private readonly owner = computed(() => this.auth.isAdmin() || this.project()?.managerId === this.auth.userId());
  private readonly fixer = computed(() => this.auth.isAdmin() || this.snag()?.assignedToId === this.auth.userId());
  readonly readOnly = computed(() => this.project()?.status === 'Completed');
  private readonly canWrite = computed(() => {
    const project = this.project();
    return !!project && project.id === this.snag()?.projectId && !this.readOnly();
  });

  readonly canAssign = computed(() => this.canWrite() && this.owner() && this.snag()?.status === 'Open');
  readonly canFix = computed(() => this.canWrite() && this.fixer() && this.snag()?.status === 'Assigned');
  readonly canCheck = computed(() => this.canWrite() && this.owner() && this.snag()?.status === 'Fixed');

  readonly waiting = computed(() => {
    const snag = this.snag();
    if (snag?.status === 'Open') return 'Waiting for the project manager to assign this snag.';
    if (snag?.status === 'Assigned' && !this.fixer()) {
      return `Waiting for ${snag.assignedToName ?? 'the assignee'} to fix it and add an after photo.`;
    }
    if (snag?.status === 'Fixed' && !this.owner()) return 'Fixed. Waiting for the project manager to check it.';
    return '';
  });
  readonly history = computed(() => {
    const snag = this.snag();
    if (!snag) return [];
    const items: { label: string; date?: string }[] = [{ label: `Logged by ${snag.reportedByName}`, date: snag.createdAt }];
    if (snag.assignedToName) {
      const due = snag.dueDate ? `, due ${new SiteDatePipe().transform(snag.dueDate)}` : '';
      items.push({ label: `Assigned to ${snag.assignedToName}${due}` });
    }
    if (snag.afterPhotoUrl) items.push({ label: 'Fixed, after photo added' });
    if (snag.reopenReason) items.push({ label: `Reopened: ${snag.reopenReason}` });
    if (snag.closedAt) items.push({ label: 'Closed', date: snag.closedAt });
    return items;
  });

  readonly photos = computed(() => [
    { label: 'Before', url: this.snag()?.photoUrl },
    { label: 'After', url: this.snag()?.afterPhotoUrl },
  ]);
  readonly viewerPhotos = computed(() => this.photos().filter((photo) => !!photo.url));
  readonly viewerActive = signal(false);
  readonly photoIndex = signal(0);
  readonly photoState = signal<'loading' | 'ready' | 'failed'>('loading');
  readonly zoom = signal(1);
  readonly pan = signal({ x: 0, y: 0 });
  private drag?: { id: number; x: number; y: number };

  readonly memberOptions = computed(() => {
    const members = this.project()?.members ?? [];
    const names = members.map((member) => member.fullName);
    return members.map((member) => ({
      id: member.userId,
      label: names.indexOf(member.fullName) === names.lastIndexOf(member.fullName)
        ? member.fullName : `${member.fullName} (#${member.userId})`,
    }));
  });
  readonly assigneeSelect = createSearchSelect(this.memberOptions, (member, value) => {
    this.assignForm.controls.assignee.setValue(member ? member.label : value);
  });
  readonly assignForm = new FormGroup({
    assignee: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    dueDate: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });
  readonly reopenForm = new FormGroup({
    reason: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(3), Validators.maxLength(1000)] }),
  });

  constructor() {
    const ids = computed(() => ({ project: Number(this.projectId()), snag: Number(this.snagId()) }));
    toObservable(ids).pipe(
      switchMap(({ project, snag }) => this.refresh.pipe(
        startWith(undefined),
        switchMap(() => {
          this.loading.set(true);
          this.error.set('');
          this.snag.set(null);
          this.project.set(null);
          this.dialog.set('');
          this.closeViewer();
          return forkJoin({
            project: this.projectService.getById(project).pipe(catchError(() => of(null))),
            snag: this.snagService.getById(snag),
          }).pipe(
            catchError((error) => {
              this.error.set(errorMessage(error, 'Could not load the snag.'));
              return EMPTY;
            }),
            finalize(() => this.loading.set(false)),
          );
        }),
      )),
      takeUntilDestroyed(),
    ).subscribe(({ project, snag }) => {
      this.project.set(project);
      this.snag.set(snag);
    });
  }

  load() {
    this.refresh.next();
  }

  dateTime(value: string) {
    return SITE_DATE_TIME.format(new Date(value));
  }

  dueText(snag: SnagDto) {
    if (!snag.dueDate) return 'Not set';
    const status = snag.status === 'Fixed' || snag.status === 'Closed' ? 'Done' : 'ToDo';
    return `${this.dateTime(snag.dueDate)} (${relativeDue(snag.dueDate, status)})`;
  }

  openAction(action: 'assign' | 'reopen') {
    this.assignForm.reset();
    this.assigneeSelect.clear();
    this.reopenForm.reset();
    this.actionError.set('');
    this.dialog.set(action);
  }

  assign() {
    if (!this.canAssign() || this.busy()) return;
    const { assignee, dueDate } = this.assignForm.getRawValue();
    const member = this.memberOptions().find((option) => option.label === assignee);
    if (!member || !dueDate) {
      this.actionError.set('Choose an assignee and a due date.');
      return;
    }
    this.send(this.snagService.assign(Number(this.snagId()), member.id, `${dueDate}T00:00:00Z`), 'Snag assigned.');
  }

  async markFixed(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file || this.busy() || !this.canFix()) return;

    const id = Number(this.snagId());
    this.busy.set(true);
    try {
      const photo = await this.images.resize(file);
      if (this.destroyRef.destroyed || id !== Number(this.snagId())) {
        this.busy.set(false);
        return;
      }
      this.send(this.snagService.markFixed(id, photo), 'Marked as fixed.');
    } catch {
      this.busy.set(false);
      if (!this.destroyRef.destroyed) this.toast.error('Could not prepare the photo. Take another photo up to 2 MB.');
    }
  }

  verify() {
    if (!this.canCheck() || this.busy() || !confirm('Verify and close this snag? A closed snag cannot be changed.')) return;
    this.send(this.snagService.verify(Number(this.snagId())), 'Snag closed.');
  }

  reopen() {
    if (!this.canCheck() || this.busy()) return;
    if (this.reopenForm.invalid) {
      this.reopenForm.markAllAsTouched();
      return;
    }
    this.send(this.snagService.reopen(Number(this.snagId()), this.reopenForm.controls.reason.value), 'Snag reopened.');
  }

  openPhoto(label: string, viewer: HTMLDialogElement) {
    const index = this.viewerPhotos().findIndex((photo) => photo.label === label);
    if (index === -1) return;
    this.photoIndex.set(index);
    this.photoState.set('loading');
    this.setZoom(1);
    this.viewerActive.set(true);
    viewer.showModal();
  }

  closeViewer() {
    this.viewerActive.set(false);
    this.endPan();
  }

  stepPhoto(step: number) {
    const count = this.viewerPhotos().length;
    if (count < 2) return;
    this.photoState.set('loading');
    this.photoIndex.update((index) => (index + step + count) % count);
    this.setZoom(1);
  }

  setZoom(value: number) {
    this.zoom.set(Math.max(1, Math.min(4, value)));
    this.pan.set({ x: 0, y: 0 });
  }

  viewerKey(event: KeyboardEvent) {
    switch (event.key) {
      case 'ArrowLeft': this.stepPhoto(-1); break;
      case 'ArrowRight': this.stepPhoto(1); break;
      case '+':
      case '=': this.setZoom(this.zoom() + 0.5); break;
      case '-': this.setZoom(this.zoom() - 0.5); break;
      case '0': this.setZoom(1); break;
      default: return;
    }
    event.preventDefault();
  }

  startPan(event: PointerEvent, stage: HTMLElement) {
    if (this.zoom() <= 1 || event.button !== 0) return;
    stage.setPointerCapture(event.pointerId);
    this.drag = { id: event.pointerId, x: event.clientX, y: event.clientY };
  }

  movePan(event: PointerEvent, stage: HTMLElement, image: HTMLImageElement) {
    const drag = this.drag;
    if (!drag || event.pointerId !== drag.id) return;

    const maxX = Math.max(0, (image.clientWidth * this.zoom() - stage.clientWidth) / 2);
    const maxY = Math.max(0, (image.clientHeight * this.zoom() - stage.clientHeight) / 2);
    this.pan.update(({ x, y }) => ({
      x: Math.max(-maxX, Math.min(maxX, x + event.clientX - drag.x)),
      y: Math.max(-maxY, Math.min(maxY, y + event.clientY - drag.y)),
    }));
    this.drag = { id: drag.id, x: event.clientX, y: event.clientY };
  }

  endPan() {
    this.drag = undefined;
  }

  private send(request: Observable<SnagDto>, message: string) {
    const id = Number(this.snagId());
    this.actionError.set('');
    this.busy.set(true);
    request.pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.busy.set(false)),
    ).subscribe({
      next: (snag) => {
        if (Number(this.snagId()) !== id) return;
        this.snag.set(snag);
        this.dialog.set('');
        this.toast.success(message);
      },
      error: (error) => {
        if (Number(this.snagId()) !== id) return;
        const message = errorMessage(error);
        if (this.dialog()) this.actionError.set(message);
        else this.toast.error(message);
      },
    });
  }
}
