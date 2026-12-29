import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize, map, Observable } from 'rxjs';
import { applyServerErrors, errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { UserService } from '../../../Core/Services/user-service';
import { UserLookupDto } from '../../../Models/user';

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  selector: 'app-project-form',
  styleUrl: './project-form.css',
  templateUrl: './project-form.html',
})
export class ProjectForm implements OnInit {
  private projectService = inject(ProjectService);
  private userService = inject(UserService);
  private toast = inject(ToastService);
  private router = inject(Router);
  auth = inject(AuthService);

  // Empty on /projects/new, filled on /projects/:projectId/edit.
  readonly projectId = input<string>();
  isEdit = computed(() => !!this.projectId());

  managers = signal<UserLookupDto[]>([]);
  saving = signal(false);
  managersOpen = signal(false);
  managerSearch = signal('');
  matches = computed(() => {
    const text = this.managerSearch().trim().toLowerCase();
    return this.managers().filter((m) => m.fullName.toLowerCase().includes(text));
  });
  private coverPhotoUrl: string | null = null;

  form = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(3), Validators.maxLength(200)] }),
    code: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(50)] }),
    clientName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(200)] }),
    location: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(250)] }),
    startDate: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    plannedEndDate: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    budget: new FormControl<number | null>(null, { validators: [Validators.required, Validators.min(0)] }),
    managerId: new FormControl<number | null>(null),
  });

  ngOnInit(): void {
    if (!this.isEdit()) {
      const today = new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Amman' }).format(new Date());
      this.form.controls.startDate.setValue(today);
    }
   if (this.auth.isAdmin()) {
  this.userService.lookup('Project Manager').subscribe((people) => this.managers.set(people));
 }
    if (this.isEdit()) {
      this.form.controls.code.disable();
      this.projectService.getById(Number(this.projectId())).subscribe({
        next: (project) => {
          this.coverPhotoUrl = project.coverPhotoUrl;
          this.managerSearch.set(project.managerName);
          this.form.patchValue({
            ...project,
            startDate: project.startDate.slice(0, 10),
            plannedEndDate: project.plannedEndDate.slice(0, 10),
          });
        },
        error: (error) => this.toast.error(errorMessage(error)),
      });
    }
  }

  searchManager(event: Event) {
    this.managerSearch.set((event.target as HTMLInputElement).value);
    this.form.controls.managerId.setValue(null);
    this.managersOpen.set(true);
  }

  pickManager(manager: UserLookupDto | null) {
    this.form.controls.managerId.setValue(manager?.id ?? null);
    this.managerSearch.set(manager?.fullName ?? '');
    this.managersOpen.set(false);
  }

  // Close only when focus leaves the whole control, so an option can still be clicked.
  closeManagers(event: FocusEvent) {
    const box = event.currentTarget as HTMLElement;
    if (!box.contains(event.relatedTarget as Node | null)) this.managersOpen.set(false);
  }

  submit() {
    const value = this.form.getRawValue();
    if (value.plannedEndDate && value.plannedEndDate < value.startDate) {
      this.toast.error('The end date must be on or after the start date.');
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);

    const body = {
      name: value.name,
      clientName: value.clientName,
      location: value.location,
      startDate: `${value.startDate}T00:00:00Z`,
      plannedEndDate: `${value.plannedEndDate}T00:00:00Z`,
      budget: Number(value.budget),
      // The photo is changed from the overview menu; keep the current one here.
      coverPhotoUrl: this.coverPhotoUrl,
    };
   const save: Observable<number> = this.isEdit()
  ? this.projectService.update(Number(this.projectId()), { ...body, managerId: value.managerId }).pipe(map(() => Number(this.projectId())))
  : this.projectService.create({ ...body, code: value.code, managerId: value.managerId }).pipe(map((p) => p.id));
    save.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: (id) => {
        this.toast.success('Project saved.');
        this.router.navigate(['/projects', id]);
      },
      error: (error) => {
        applyServerErrors(this.form, error);
        this.toast.error(errorMessage(error));
      },
    });
  }
}