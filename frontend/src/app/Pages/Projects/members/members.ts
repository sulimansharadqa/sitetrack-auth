import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { MemberService } from '../../../Core/Services/member-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { UserService } from '../../../Core/Services/user-service';
import { MemberDto } from '../../../Models/member';
import { ProjectDetail } from '../../../Models/project';
import { UserLookupDto } from '../../../Models/user';
import { Dialog } from '../../../Shared/Components/dialog/dialog';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

@Component({
  imports: [ReactiveFormsModule, Dialog, FileUrlPipe, SiteDatePipe],
  selector: 'app-members',
  styleUrl: './members.css',
  templateUrl: './members.html',
})
export class Members implements OnInit {
  private memberService = inject(MemberService);
  private userService = inject(UserService);
  private projectService = inject(ProjectService);
  private toast = inject(ToastService);
  private auth = inject(AuthService);

  readonly projectId = input.required<string>();

  members = signal<MemberDto[]>([]);
  project = signal<ProjectDetail | null>(null);
  people = signal<UserLookupDto[]>([]);
  loading = signal(false);
  error = signal('');
  dialogOpen = signal(false);

  // The API still checks that a manager owns this project.
  canEdit = computed(() => {
    const project = this.project();
    if (!project || project.status === 'Completed') return false;
    return this.auth.isAdmin() || project.managerId === this.auth.userId();
  });
  // The project owner is always listed first.
  rows = computed(() => {
    const owner = this.project()?.managerId;
    return [...this.members()].sort((a, b) => Number(b.userId === owner) - Number(a.userId === owner));
  });
  candidates = computed(() => this.people().filter((p) => !this.members().some((m) => m.userId === p.id)));

  form = new FormGroup({
    userId: new FormControl(0, { nonNullable: true, validators: [Validators.min(1)] }),
    projectRole: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(50)] }),
  });

  ngOnInit(): void {
    this.load();
    this.projectService.getById(Number(this.projectId())).subscribe({
      next: (project) => {
        this.project.set(project);
        if (this.canEdit()) {
          this.userService.lookup().subscribe((people) => this.people.set(people));
        }
      },
      error: (error) => this.error.set(errorMessage(error)),
    });
  }

  initials(name: string): string {
    return name.trim().split(/\s+/).slice(0, 2).map((word) => word[0]).join('').toUpperCase();
  }

  load() {
    this.loading.set(true);
    this.memberService
      .getMembers(Number(this.projectId()))
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (members) => this.members.set(members),
        error: (error) => this.error.set(errorMessage(error)),
      });
  }

  add() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    this.memberService.add(Number(this.projectId()), { userId: Number(value.userId), projectRole: value.projectRole }).subscribe({
      next: () => {
        this.dialogOpen.set(false);
        this.form.reset();
        this.toast.success('Member added.');
        this.load();
      },
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }

  remove(member: MemberDto) {
    if (!confirm(`Remove ${member.fullName} from this project?`)) return;
    this.memberService.remove(Number(this.projectId()), member.userId).subscribe({
      next: () => this.load(),
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }
}