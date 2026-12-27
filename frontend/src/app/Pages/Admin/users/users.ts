import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { applyServerErrors, errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { UserService } from '../../../Core/Services/user-service';
import { RoleDto, UserDto } from '../../../Models/user';
import { Dialog } from '../../../Shared/Components/dialog/dialog';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

@Component({
  imports: [ReactiveFormsModule, Dialog, FileUrlPipe, SiteDatePipe],
  selector: 'app-users',
  styleUrl: './users.css',
  templateUrl: './users.html',
})
export class Users implements OnInit {
  private userService = inject(UserService);
  private toast = inject(ToastService);
  auth = inject(AuthService);

  users = signal<UserDto[]>([]);
  roles = signal<RoleDto[]>([]);
  loading = signal(false);
  saving = signal(false);
  error = signal('');
  search = signal('');
  dialogOpen = signal(false);
  roleFilter = signal('');
  statusFilter = signal('');
  roleUser = signal<UserDto | null>(null);
  newRoleId = signal(0);

  filtered = computed(() => {
    const term = this.search().trim().toLowerCase();
    const role = this.roleFilter();
    const status = this.statusFilter();
    return this.users()
      .filter((u) => `${u.fullName} ${u.email}`.toLowerCase().includes(term))
      .filter((u) => !role || u.role === role)
      .filter((u) => !status || u.isActive === (status === 'active'))
      .sort((a, b) => a.id - b.id);
  });

  form = new FormGroup({
    fullName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
    email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email, Validators.maxLength(150)] }),
    phoneNumber: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(20)] }),
    jobTitle: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
    roleId: new FormControl(0, { nonNullable: true, validators: [Validators.min(1)] }),
    password: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(8)] }),
  });

  ngOnInit(): void {
    this.load();
    this.userService.getRoles().subscribe((roles) => this.roles.set(roles));
  }

  load() {
    this.loading.set(true);
    this.userService
      .getAll()
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (users) => this.users.set(users),
        error: (error) => this.error.set(errorMessage(error)),
      });
  }

  create() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    const value = this.form.getRawValue();
    this.userService
      .create({ ...value, roleId: Number(value.roleId) })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.toast.success('User created.');
          this.dialogOpen.set(false);
          this.form.reset();
          this.load();
        },
        error: (error) => {
          applyServerErrors(this.form, error);
          this.toast.error(errorMessage(error));
        },
      });
  }

  initials(name: string) {
    return name.trim().split(/\s+/).slice(0, 2).map((word) => word[0]).join('').toUpperCase();
  }

  openRole(user: UserDto) {
    this.roleUser.set(user);
    this.newRoleId.set(this.roles().find((r) => r.name === user.role)?.id ?? 0);
  }

  saveRole() {
    const user = this.roleUser();
    if (!user || !this.newRoleId()) return;
    this.saving.set(true);
    this.userService
      .changeRole(user.id, this.newRoleId())
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.toast.success('Role changed.');
          this.roleUser.set(null);
          this.load();
        },
        error: (error) => this.toast.error(errorMessage(error)),
      });
  }

  toggleActive(user: UserDto) {
    const word = user.isActive ? 'Deactivate' : 'Activate';
    if (!confirm(`${word} ${user.fullName}?`)) return;
    this.userService.setActive(user.id, !user.isActive).subscribe({
      next: () => this.load(),
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }
}