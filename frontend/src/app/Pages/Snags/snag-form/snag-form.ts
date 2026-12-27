import { Component, inject, input, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { applyServerErrors, errorMessage } from '../../../Core/Services/api-error';
import { SnagService } from '../../../Core/Services/snag-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { PhotoPicker } from '../../../Shared/Components/photo-picker/photo-picker';

@Component({
  imports: [ReactiveFormsModule, RouterLink, PhotoPicker],
  selector: 'app-snag-form',
  styleUrl: './snag-form.css',
  templateUrl: './snag-form.html',
})
export class SnagForm {
  private snagService = inject(SnagService);
  private toast = inject(ToastService);
  private router = inject(Router);

  readonly projectId = input.required<string>();
  saving = signal(false);
  error = signal('');
  private photo: File | null = null;

  form = new FormGroup({
    title: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(3), Validators.maxLength(200)] }),
    location: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(2), Validators.maxLength(200)] }),
    severity: new FormControl('Minor', { nonNullable: true }),
  });

  setPhoto(files: File[]) {
    this.photo = files[0] ?? null;
  }

  submit() {
    this.error.set('');
    if (this.form.invalid || !this.photo) {
      this.form.markAllAsTouched();
      this.error.set('Fill every field and add a photo.');
      return;
    }
    const value = this.form.getRawValue();
    const data = new FormData();
    data.append('title', value.title);
    data.append('location', value.location);
    data.append('severity', value.severity);
    data.append('photo', this.photo);

    this.saving.set(true);
    this.snagService
      .create(Number(this.projectId()), data)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (snag) => {
          this.toast.success('Snag logged.');
          this.router.navigate(['/projects', this.projectId(), 'snags', snag.id]);
        },
        error: (error) => {
          applyServerErrors(this.form, error);
          this.error.set(errorMessage(error));
        },
      });
  }
}
