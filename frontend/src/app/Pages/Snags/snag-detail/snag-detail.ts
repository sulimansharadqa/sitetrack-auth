import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize, Observable } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { SnagService } from '../../../Core/Services/snag-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { ProjectDetail } from '../../../Models/project';
import { SnagDto } from '../../../Models/snag';
import { Dialog } from '../../../Shared/Components/dialog/dialog';
import { PhotoPicker } from '../../../Shared/Components/photo-picker/photo-picker';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

@Component({
  imports: [ReactiveFormsModule, RouterLink, Dialog, PhotoPicker, FileUrlPipe, SiteDatePipe],
  selector: 'app-snag-detail',
  styleUrl: './snag-detail.css',
  templateUrl: './snag-detail.html',
})
export class SnagDetail implements OnInit {
  private snagService = inject(SnagService);
  private projectService = inject(ProjectService);
  private toast = inject(ToastService);
  private auth = inject(AuthService);

  readonly projectId = input.required<string>();
  readonly snagId = input.required<string>();

  snag = signal<SnagDto | null>(null);
  project = signal<ProjectDetail | null>(null);
  error = signal('');
  busy = signal(false);
  dialog = signal<'assign' | 'reopen' | 'fix' | ''>('');
  private afterPhoto: File | null = null;

  private isBoss = computed(() => this.auth.isAdmin() || this.project()?.managerId === this.auth.userId());
  private isOpenProject = computed(() => !!this.project() && this.project()!.status !== 'Completed');
  // Same rules as the API (brief, table 5.2).
  canAssign = computed(() => this.isOpenProject() && this.isBoss() && this.snag()?.status === 'Open');
  canFix = computed(
    () => this.isOpenProject() && this.snag()?.status === 'Assigned' && (this.auth.isAdmin() || this.snag()?.assignedToId === this.auth.userId()),
  );
  canCheck = computed(() => this.isOpenProject() && this.isBoss() && this.snag()?.status === 'Fixed');

  assignForm = new FormGroup({
    assignedToId: new FormControl(0, { nonNullable: true, validators: [Validators.min(1)] }),
    dueDate: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });
  reopenForm = new FormGroup({
    reason: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(3), Validators.maxLength(1000)] }),
  });

  ngOnInit(): void {
    this.load();
    this.projectService.getById(Number(this.projectId())).subscribe((project) => this.project.set(project));
  }

  load() {
    this.snagService.getById(Number(this.snagId())).subscribe({
      next: (snag) => this.snag.set(snag),
      error: (error) => this.error.set(errorMessage(error, 'Could not load the snag.')),
    });
  }

  assign() {
    if (this.assignForm.invalid) {
      this.assignForm.markAllAsTouched();
      return;
    }
    const value = this.assignForm.getRawValue();
    this.send(this.snagService.assign(Number(this.snagId()), Number(value.assignedToId), `${value.dueDate}T00:00:00Z`), 'Snag assigned.');
  }

  setAfterPhoto(files: File[]) {
    this.afterPhoto = files[0] ?? null;
  }

  markFixed() {
    if (!this.afterPhoto) {
      this.toast.error('Add the after photo first.');
      return;
    }
    this.send(this.snagService.markFixed(Number(this.snagId()), this.afterPhoto), 'Marked as fixed.');
  }

  verify() {
    if (!confirm('Verify and close this snag? A closed snag cannot be changed.')) return;
    this.send(this.snagService.verify(Number(this.snagId())), 'Snag closed.');
  }

  reopen() {
    if (this.reopenForm.invalid) {
      this.reopenForm.markAllAsTouched();
      return;
    }
    this.send(this.snagService.reopen(Number(this.snagId()), this.reopenForm.controls.reason.value), 'Snag reopened.');
  }

  private send(request: Observable<SnagDto>, message: string) {
    this.busy.set(true);
    request.pipe(finalize(() => this.busy.set(false))).subscribe({
      next: (snag) => {
        this.snag.set(snag);
        this.dialog.set('');
        this.toast.success(message);
      },
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }
}
