import { Component, inject, input, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { applyServerErrors, errorMessage } from '../../../Core/Services/api-error';
import { DailyReportService } from '../../../Core/Services/daily-report-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { PhotoPicker } from '../../../Shared/Components/photo-picker/photo-picker';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

const today = () => new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Amman' }).format(new Date());

@Component({
  imports: [ReactiveFormsModule, RouterLink, PhotoPicker, SiteDatePipe],
  selector: 'app-report-form',
  styleUrl: './report-form.css',
  templateUrl: './report-form.html',
})
export class ReportForm {
  private reportService = inject(DailyReportService);
  private toast = inject(ToastService);
  private router = inject(Router);

  readonly projectId = input.required<string>();
  saving = signal(false);
  error = signal('');
  private photos: File[] = [];
  maxDate = today();
  editDate = signal(false);
  weathers = ['Sunny', 'Cloudy', 'Rainy', 'Windy', 'Hot', 'Cold'];

  form = new FormGroup({
    reportDate: new FormControl(today(), { nonNullable: true, validators: [Validators.required] }),
    weather: new FormControl('Sunny', { nonNullable: true, validators: [Validators.required, Validators.maxLength(50)] }),
    workersCount: new FormControl(1, { nonNullable: true, validators: [Validators.required, Validators.min(1)] }),
    workDone: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(10), Validators.maxLength(4000)] }),
    problems: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(2000)] }),
  });

  setPhotos(files: File[]) {
    this.photos = files;
  }

  step(by: number) {
    const workers = this.form.controls.workersCount;
    workers.setValue(Math.max(1, Number(workers.value) + by));
  }

  submit() {
    this.error.set('');
    if (this.form.invalid || this.photos.length < 1) {
      this.form.markAllAsTouched();
      this.error.set('Fill every field and add 1 to 6 photos.');
      return;
    }
    const value = this.form.getRawValue();
    // Files cannot go in JSON, so the report is sent as FormData.
    const data = new FormData();
    data.append('reportDate', value.reportDate);
    data.append('weather', value.weather);
    data.append('workersCount', String(value.workersCount));
    data.append('workDone', value.workDone);
    data.append('problems', value.problems);
    this.photos.forEach((photo) => data.append('photos', photo));

    this.saving.set(true);
    this.reportService
      .create(Number(this.projectId()), data)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.toast.success('Report sent.');
          this.router.navigate(['/projects', this.projectId(), 'daily-reports']);
        },
        error: (error) => {
          applyServerErrors(this.form, error);
          this.error.set(errorMessage(error));
        },
      });
  }
}