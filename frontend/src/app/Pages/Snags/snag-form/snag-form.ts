import { DecimalPipe, formatDate } from '@angular/common';
import { Component, computed, DestroyRef, inject, input, OnInit, signal, ViewEncapsulation } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { BehaviorSubject, catchError, debounceTime, EMPTY, expand, finalize, map, of, reduce, switchMap } from 'rxjs';
import { applyServerErrors, errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ImageResize } from '../../../Core/Services/image-resize';
import { MemberService } from '../../../Core/Services/member-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { SnagService } from '../../../Core/Services/snag-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { UserService } from '../../../Core/Services/user-service';
import { ProjectListItem, ProjectQuery } from '../../../Models/project';
import { SnagSeverity } from '../../../Models/snag';

@Component({
  imports: [DecimalPipe, ReactiveFormsModule, RouterLink],
  selector: 'app-snag-form',
  styleUrl: './snag-form.css',
  templateUrl: './snag-form.html',
  encapsulation: ViewEncapsulation.None,
})
export class SnagForm implements OnInit {
  private readonly snagService = inject(SnagService);
  private readonly projectService = inject(ProjectService);
  private readonly memberService = inject(MemberService);
  private readonly userService = inject(UserService);
  private readonly auth = inject(AuthService);
  private readonly images = inject(ImageResize);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly projectId = input.required<string>();
  readonly projects = signal<ProjectListItem[]>([]);
  readonly selectedProjectId = signal<number | null>(null);
  readonly loading = signal(true);
  readonly loadError = signal('');
  readonly saving = signal(false);
  readonly error = signal('');
  readonly photo = signal<{ file: File; preview: string } | null>(null);
  readonly preparingPhoto = signal(false);
  readonly photoError = signal('');
  readonly today = formatDate(new Date(), 'yyyy-MM-dd', 'en-US');
  readonly severities = [
    { name: 'Minor', icon: 'i-sev1', hint: 'Small defect, work carries on.' },
    { name: 'Major', icon: 'i-sev2', hint: 'Needs a fix before the next stage.' },
    { name: 'Critical', icon: 'i-sev3', hint: 'Unsafe or stops work.' },
  ];

  private readonly assignmentProjectId = computed(() => {
    const project = this.projects().find((item) => item.id === this.selectedProjectId());
    return project && (this.auth.isAdmin() || project.managerId === this.auth.userId()) ? project.id : null;
  });
  readonly canAssign = computed(() => this.assignmentProjectId() !== null);
  private readonly engineerQuery = new BehaviorSubject('');
  readonly engineerName = signal('');
  readonly engineers = signal<{ id: number; label: string }[]>([]);
  readonly engineerListOpen = signal(false);
  readonly engineerActive = signal(-1);
  readonly matchingEngineers = computed(() => {
    const query = this.engineerName().trim().toLowerCase();
    const list = this.engineers();
    // A chosen name still lists everyone.
    const chosen = list.some((engineer) => engineer.label.toLowerCase() === query);
    return chosen ? list : list.filter((engineer) => engineer.label.toLowerCase().includes(query));
  });
  readonly assignee = signal<number | null>(null);
  readonly engineerError = signal('');

  readonly form = new FormGroup({
    title: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(3), Validators.maxLength(200)] }),
    location: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(2), Validators.maxLength(200)] }),
    severity: new FormControl<SnagSeverity | ''>('', { nonNullable: true, validators: [Validators.required] }),
    dueDate: new FormControl('', { nonNullable: true }),
  });

  constructor() {
    this.destroyRef.onDestroy(() => this.releasePhoto());
    toObservable(this.assignmentProjectId).pipe(
      switchMap((projectId) => {
        if (!projectId) return of([]);
        return this.memberService.getMembers(projectId).pipe(
          switchMap((members) => {
            const memberIds = new Set(members.map((member) => member.userId));
            return this.engineerQuery.pipe(
              debounceTime(150),
              switchMap((search) => this.userService.lookup('Site Engineer', search).pipe(
                map((users) => {
                  this.engineerError.set('');
                  return users.filter((user) => memberIds.has(user.id)).map((user) => ({
                    id: user.id,
                    label: members.some((member) => member.userId !== user.id && member.fullName === user.fullName)
                      ? `${user.fullName} (${user.email})` : user.fullName,
                  }));
                }),
                catchError(() => this.engineerLookupFailed()),
              )),
            );
          }),
          catchError(() => this.engineerLookupFailed()),
        );
      }),
      takeUntilDestroyed(this.destroyRef),
    ).subscribe((engineers) => this.engineers.set(engineers));
  }

  ngOnInit() {
    const query: ProjectQuery = { page: 1, pageSize: 100, search: '', status: '', sortBy: 'name', sortDesc: false, managerId: null };
    this.projectService.getPage(query).pipe(
      expand((page) => page.page < page.totalPages
        ? this.projectService.getPage({ ...query, page: page.page + 1 }) : EMPTY),
      reduce((projects, page) => projects.concat(page.items.filter((project) => project.status !== 'Completed')), [] as ProjectListItem[]),
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false)),
    ).subscribe({
      next: (projects) => {
        this.projects.set(projects);
        const id = Number(this.projectId());
        this.selectedProjectId.set(projects.some((project) => project.id === id) ? id : null);
      },
      error: (error) => this.loadError.set(errorMessage(error, 'Could not load projects.')),
    });
  }

  selectProject(event: Event) {
    this.engineers.set([]);
    this.engineerError.set('');
    this.clearEngineer();
    this.selectedProjectId.set(Number((event.target as HTMLSelectElement).value) || null);
  }

  typeEngineer(name: string) {
    this.engineerName.set(name);
    const match = this.engineers().find((engineer) => engineer.label === name);
    this.assignee.set(match?.id ?? null);
    this.engineerListOpen.set(true);
    this.engineerActive.set(-1);
    if (!match) this.engineerQuery.next(name.trim());
  }

  chooseEngineer(engineer: { id: number; label: string }) {
    this.engineerName.set(engineer.label);
    this.assignee.set(engineer.id);
    this.engineerListOpen.set(false);
    this.engineerActive.set(-1);
    this.engineerQuery.next('');
  }

  onEngineerKey(event: KeyboardEvent) {
    const list = this.matchingEngineers();
    if (event.key === 'Escape' && this.engineerListOpen()) {
      event.preventDefault();
      this.engineerListOpen.set(false);
    } else if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      this.engineerListOpen.set(true);
      const step = event.key === 'ArrowDown' ? 1 : -1;
      if (list.length) this.engineerActive.set((this.engineerActive() + step + list.length) % list.length);
    } else if (event.key === 'Enter' && this.engineerListOpen() && list[this.engineerActive()]) {
      event.preventDefault();
      this.chooseEngineer(list[this.engineerActive()]);
    }
  }

  clearEngineer() {
    this.engineerName.set('');
    this.assignee.set(null);
    this.engineerListOpen.set(false);
    this.engineerActive.set(-1);
    this.form.controls.dueDate.reset('');
    this.engineerQuery.next('');
  }

  async choosePhoto(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;

    this.photoError.set('');
    this.preparingPhoto.set(true);
    try {
      const resized = await this.images.resize(file);
      if (this.destroyRef.destroyed) return;
      this.releasePhoto();
      this.photo.set({ file: resized, preview: URL.createObjectURL(resized) });
    } catch {
      this.photoError.set('Could not prepare the photo. Take another photo up to 2 MB.');
    } finally {
      this.preparingPhoto.set(false);
    }
  }

  clearPhoto() {
    this.releasePhoto();
    this.photo.set(null);
    this.photoError.set('');
  }

  submit() {
    if (this.saving() || this.preparingPhoto()) return;
    this.error.set('');
    const projectId = this.selectedProjectId();
    const photo = this.photo();
    const assignee = this.assignee();
    const value = this.form.getRawValue();

    if (!projectId || this.form.invalid || !photo) {
      this.form.markAllAsTouched();
      this.error.set('Choose a project, fill every required field and add a photo.');
      return;
    }
    if (this.engineerName().trim() && !assignee) {
      this.error.set('Choose a site engineer from the list or clear the search to assign later.');
      return;
    }
    if (!assignee && value.dueDate) {
      this.error.set('Choose a site engineer from the list or clear the due date to assign later.');
      return;
    }
    if (assignee && (!value.dueDate || value.dueDate < this.today)) {
      this.error.set('Choose a due date for the assignment.');
      return;
    }

    const data = new FormData();
    data.append('title', value.title);
    data.append('location', value.location);
    data.append('severity', value.severity);
    data.append('photo', photo.file);

    this.saving.set(true);
    this.snagService.create(projectId, data).pipe(
      switchMap((snag) => {
        if (!assignee) return of({ snag, message: 'Snag logged.' });
        return this.snagService.assign(snag.id, assignee, `${value.dueDate}T00:00:00Z`).pipe(
          map(() => ({ snag, message: 'Snag logged and assigned.' })),
          catchError(() => of({ snag, message: '' })),
        );
      }),
      finalize(() => this.saving.set(false)),
    ).subscribe({
      next: ({ snag, message }) => {
        if (message) this.toast.success(message);
        else this.toast.error('Snag logged, but assignment failed. Assign it from the snag page.');
        this.router.navigate(['/projects', projectId, 'snags', snag.id]);
      },
      error: (error) => {
        applyServerErrors(this.form, error);
        this.error.set(errorMessage(error));
      },
    });
  }

  private releasePhoto() {
    const photo = this.photo();
    if (photo) URL.revokeObjectURL(photo.preview);
  }

  private engineerLookupFailed() {
    this.engineerError.set('Could not load site engineers. You can still log and assign the snag later.');
    return of([]);
  }
}
