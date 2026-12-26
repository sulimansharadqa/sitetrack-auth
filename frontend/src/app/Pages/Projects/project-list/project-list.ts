import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { ProjectListItem } from '../../../Models/project';
import { Pagination } from '../../../Shared/Components/pagination/pagination';
import { EnumLabelPipe } from '../../../Shared/Pipes/enum-label-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

@Component({
  imports: [ReactiveFormsModule, RouterLink, Pagination, EnumLabelPipe, SiteDatePipe],
  selector: 'app-project-list',
  styleUrl: './project-list.css',
  templateUrl: './project-list.html',
})
export class ProjectList implements OnInit {
  private projectService = inject(ProjectService);
  private auth = inject(AuthService);

  projects = signal<ProjectListItem[]>([]);
  currentPage = signal(1);
  totalPages = signal(0);
  totalCount = signal(0);
  loading = signal(false);
  error = signal('');
  canCreate = computed(() => this.auth.isAdmin() || this.auth.isManager());

  filters = new FormGroup({
    search: new FormControl('', { nonNullable: true }),
    status: new FormControl('', { nonNullable: true }),
    sortBy: new FormControl('endDate', { nonNullable: true }),
    sortDesc: new FormControl(false, { nonNullable: true }),
  });

  ngOnInit(): void {
    this.load(1);
  }

  load(page: number) {
    this.loading.set(true);
    this.error.set('');
    this.projectService
      .getPage({ page, pageSize: 6, ...this.filters.getRawValue() })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.projects.set(result.items);
          this.currentPage.set(result.page);
          this.totalPages.set(result.totalPages);
          this.totalCount.set(result.totalCount);
        },
        error: (error) => this.error.set(errorMessage(error, 'Could not load projects.')),
      });
  }
}