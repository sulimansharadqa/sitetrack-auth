import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { SnagService } from '../../../Core/Services/snag-service';
import { SnagDto } from '../../../Models/snag';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

@Component({
  imports: [ReactiveFormsModule, RouterLink, SiteDatePipe],
  selector: 'app-snag-list',
  styleUrl: './snag-list.css',
  templateUrl: './snag-list.html',
})
export class SnagList implements OnInit {
  private snagService = inject(SnagService);

  readonly projectId = input.required<string>();
  snags = signal<SnagDto[]>([]);
  loading = signal(false);
  error = signal('');

  filters = new FormGroup({
    status: new FormControl('', { nonNullable: true }),
    severity: new FormControl('', { nonNullable: true }),
  });

  ngOnInit(): void {
    this.load();
  }

  load() {
    const { status, severity } = this.filters.getRawValue();
    this.loading.set(true);
    this.error.set('');
    this.snagService
      .getByProject(Number(this.projectId()), status, severity)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (snags) => this.snags.set(snags),
        error: (error) => this.error.set(errorMessage(error, 'Could not load snags.')),
      });
  }
}
