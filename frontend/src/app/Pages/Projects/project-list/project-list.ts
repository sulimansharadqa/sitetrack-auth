import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { debounceTime, finalize, Subscription } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { UserService } from '../../../Core/Services/user-service';
import { ProjectListItem } from '../../../Models/project';
import { UserLookupDto } from '../../../Models/user';
import { Pagination } from '../../../Shared/Components/pagination/pagination';
import { dueText, PROJECT_TABS } from '../../../Shared/project-ui';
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
  private userService = inject(UserService);
  private route = inject(ActivatedRoute);
  auth = inject(AuthService);
  private request?: Subscription;
  readonly tabs = PROJECT_TABS;
  readonly dueText = dueText;
  moreOpen = signal(false);
  managers = signal<UserLookupDto[]>([]);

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
    managerId: new FormControl<number | null>(null),
  });

  constructor() {
    this.filters.valueChanges.pipe(debounceTime(300), takeUntilDestroyed()).subscribe(() => this.load(1));
  }

  ngOnInit(): void {
    const status = this.route.snapshot.queryParamMap.get('status');
    if (status) {
      this.filters.patchValue({ status }, { emitEvent: false });
    }
    if (this.auth.isAdmin()) {
      this.userService.lookup('Project Manager').subscribe((people) => this.managers.set(people));
    }
    this.load(1);
  }

  load(page: number) {
    this.loading.set(true);
    this.error.set('');
    this.request?.unsubscribe();
    this.request = this.projectService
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