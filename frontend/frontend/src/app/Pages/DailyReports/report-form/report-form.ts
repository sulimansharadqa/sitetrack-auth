import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { applyServerErrors, errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { NetworkService } from '../../../Core/Services/network-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { ProjectDetail } from '../../../Models/project';
import { Dialog } from '../../../Shared/Components/dialog/dialog';
import { DailyReportService } from '../../../Core/Services/daily-report-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { PhotoPicker } from '../../../Shared/Components/photo-picker/photo-picker';
import { WEATHERS, weatherIcon } from '../weather';

const today = () => new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Amman' }).format(new Date());

@Component({
  host: { '(window:beforeunload)': 'beforeUnload($event)' },
  imports: [ReactiveFormsModule, RouterLink, PhotoPicker, Dialog],
  selector: 'app-report-form',
  styleUrl: './report-form.css',
  templateUrl: './report-form.html',
})
export class ReportForm implements OnInit {
  private reportService = inject(DailyReportService);
  private toast = inject(ToastService);
  private router = inject(Router);
  private auth = inject(AuthService);
  private projectService = inject(ProjectService);
  network = inject(NetworkService);
  icon = weatherIcon;
  project = signal<ProjectDetail | null>(null);
  photoCount = signal(0);
  carried = signal(false);
  leaving = signal<((leave: boolean) => void) | null>(null);
  private sent = false;

  canLeave(): boolean | Promise<boolean> {
    if (this.sent || !this.photoCount()) return true;
    return new Promise((resolve) => this.leaving.set(resolve));
  }

  answer(leave: boolean) {
    this.leaving()?.(leave);
    this.leaving.set(null);
  }

  beforeUnload(event: BeforeUnloadEvent) {
    if (!this.sent && this.photoCount()) event.preventDefault();
  }

  readonly projectId = input.required<string>();
  saving = signal(false);
  error = signal('');
  private photos: File[] = [];
  maxDate = today();
  editDate = signal(false);
  weathers = WEATHERS;

  form = new FormGroup({
    reportDate: new FormControl(today(), { nonNullable: true, validators: [Validators.required] }),
    weather: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(50)] }),
    workersCount: new FormControl(1, { nonNullable: true, validators: [Validators.required, Validators.min(1)] }),
    workDone: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(10), Validators.maxLength(4000)] }),
    problems: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(2000)] }),
  });

  setPhotos(files: File[]) {
    this.photos = files;
    this.photoCount.set(files.length);
  }

  // Draft keeps the text fields only. Photos are files, so they are not kept.
  private get draftKey() {
    return `st-draft-report-${this.projectId()}-${this.auth.userId()}`;
  }

  ngOnInit() {
    const projectId = Number(this.projectId());
    this.projectService.getById(projectId).subscribe({ next: (project) => this.project.set(project), error: () => {} });
    let draft: Partial<ReturnType<typeof this.form.getRawValue>> = {};
    try {
      draft = JSON.parse(localStorage.getItem(this.draftKey) ?? '{}');
    } catch {}
    this.form.patchValue(draft);
    this.form.valueChanges.subscribe(() => {
      try {
        localStorage.setItem(this.draftKey, JSON.stringify(this.form.getRawValue()));
      } catch {}
    });
    if (draft.workersCount) return;
    this.reportService.getTimeline(projectId).subscribe({
      next: (reports) => {
        const last = reports.find((r) => r.authorId === this.auth.userId()) ?? reports[0];
        if (!last?.workersCount || this.form.controls.workersCount.dirty) return;
        this.form.controls.workersCount.setValue(last.workersCount);
        this.carried.set(true);
      },
      error: () => {},
    });
  }

  dateText(date: string) {
    const text = new Intl.DateTimeFormat('en-GB', { weekday: 'short', day: 'numeric', month: 'short' })
      .format(new Date(date + 'T12:00')).replace(',', '');
    return date === this.maxDate ? `Today, ${text}` : text;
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
          try {
            localStorage.removeItem(this.draftKey);
          } catch {}
          this.sent = true;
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