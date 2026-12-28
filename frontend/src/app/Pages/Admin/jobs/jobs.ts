import { Component, inject, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { JobName, JobService } from '../../../Core/Services/job-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { environment } from '../../../../environments/environment';

@Component({
  imports: [],
  selector: 'app-jobs',
  styleUrl: './jobs.css',
  templateUrl: './jobs.html',
})
export class Jobs {
  private jobService = inject(JobService);
  private toast = inject(ToastService);
  private auth = inject(AuthService);

  running = signal('');

  jobs: { id: JobName; title: string; schedule: string }[] = [
    { id: 'trigger-overdue-check', title: 'Overdue task reminders', schedule: 'Every day at 08:00' },
    { id: 'trigger-missing-reports', title: 'Missing daily report reminders', schedule: 'Every day at 18:00' },
    { id: 'trigger-weekly-summary', title: 'Weekly summary email', schedule: 'Every Sunday morning' },
  ];

  run(job: JobName) {
    this.running.set(job);
    this.jobService
      .trigger(job)
      .pipe(finalize(() => this.running.set('')))
      .subscribe({
        next: (result) => this.toast.success(result.message),
        error: (error) => this.toast.error(errorMessage(error)),
      });
  }

  openHangfire() {
    const origin = environment.apiUrl.replace(/\/api$/, '');
    window.open(`${origin}/hangfire?access_token=${this.auth.getToken()}`, '_blank', 'noopener');
  }
}
