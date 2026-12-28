import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideCharts, withDefaultRegisterables } from 'ng2-charts';
import { of } from 'rxjs';
import { AuthService } from '../../../Core/Services/auth-service';
import { DashboardService } from '../../../Core/Services/dashboard-service';
import { ProjectService } from '../../../Core/Services/project-service';
import { ReportExportService } from '../../../Core/Services/report-export-service';
import { SnagService } from '../../../Core/Services/snag-service';
import { TaskService } from '../../../Core/Services/task-service';
import { Dashboard } from './dashboard';

describe('Dashboard', () => {
  let component: Dashboard;
  let fixture: ComponentFixture<Dashboard>;

  const mockKpis = {
    activeProjectsCount: 2,
    overdueTasksCount: 5,
    openSnagsCount: 4,
    averageProgressPercent: 38,
  };

  const mockCharts = {
    weeklyTaskVelocity: [
      { weekStart: '2026-12-21T00:00:00Z', weekLabel: 'Dec 21', completedCount: 3 },
      { weekStart: '2026-12-28T00:00:00Z', weekLabel: 'Dec 28', completedCount: 1 },
    ],
    openSnagsBySeverity: [
      { projectId: 1, projectName: 'Al-Noor Residential Complex', minor: 0, major: 1, critical: 2 },
      { projectId: 2, projectName: 'Amman Rotana Tower', minor: 0, major: 1, critical: 0 },
    ],
  };

  const mockProjects = {
    items: [
      {
        id: 1,
        name: 'Al-Noor Residential Complex',
        code: 'ANR',
        clientName: 'Client A',
        location: 'Amman',
        startDate: '2026-01-01T00:00:00Z',
        plannedEndDate: '2027-06-25T00:00:00Z',
        budget: 100000,
        coverPhotoUrl: null,
        status: 'Active' as const,
        managerId: 2,
        managerName: 'Manager One',
        totalTasksCount: 10,
        doneTasksCount: 4,
        progressPercent: 42,
      },
    ],
    totalCount: 1,
    page: 1,
    pageSize: 100,
  };

  const mockTasks = [
    {
      id: 8,
      projectId: 1,
      projectName: 'Al-Noor Residential Complex',
      title: 'Casting ground floor columns',
      description: null,
      phase: 'Structure',
      assigneeId: 3,
      assigneeName: 'Engineer Two',
      assigneePhotoUrl: null,
      priority: 'High' as const,
      status: 'InReview' as const,
      startDate: '2026-12-01T00:00:00Z',
      dueDate: '2026-12-28T00:00:00Z',
      completedAt: null,
      returnReason: null,
      isOverdue: true,
      commentsCount: 0,
    },
    {
      id: 9,
      projectId: 1,
      projectName: 'Al-Noor Residential Complex',
      title: 'Sump pump inspection',
      description: null,
      phase: 'MEP',
      assigneeId: 4,
      assigneeName: 'Engineer One',
      assigneePhotoUrl: null,
      priority: 'Low' as const,
      status: 'Blocked' as const,
      startDate: '2026-12-01T00:00:00Z',
      dueDate: '2026-12-26T00:00:00Z',
      completedAt: null,
      returnReason: 'Wrong flow rating',
      isOverdue: true,
      commentsCount: 0,
    },
  ];

  const mockSnags = [
    {
      id: 5,
      projectId: 1,
      projectName: 'Al-Noor Residential Complex',
      title: 'Cracked blinding near sump',
      location: 'Basement',
      severity: 'Major' as const,
      status: 'Fixed' as const,
      photoUrl: '/uploads/before.jpg',
      afterPhotoUrl: '/uploads/after.jpg',
      reopenReason: null,
      dueDate: '2026-12-26T00:00:00Z',
      closedAt: null,
      createdAt: '2026-12-20T00:00:00Z',
      reportedById: 2,
      reportedByName: 'Manager One',
      assignedToId: 3,
      assignedToName: 'Engineer Two',
    },
  ];

  const taskServiceSpy = {
    getByProject: () => of(mockTasks),
    transition: () => of(undefined),
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Dashboard],
      providers: [
        provideCharts(withDefaultRegisterables()),
        {
          provide: AuthService,
          useValue: {
            isAdmin: () => true,
            userId: () => 1,
          },
        },
        {
          provide: DashboardService,
          useValue: {
            getKpis: () => of(mockKpis),
            getCharts: () => of(mockCharts),
          },
        },
        {
          provide: ProjectService,
          useValue: {
            getPage: () => of(mockProjects),
          },
        },
        { provide: TaskService, useValue: taskServiceSpy },
        {
          provide: SnagService,
          useValue: {
            getByProject: () => of(mockSnags),
            verify: () => of(mockSnags[0]),
            reopen: () => of(mockSnags[0]),
          },
        },
        {
          provide: ReportExportService,
          useValue: {
            download: () => of(null),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Dashboard);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('should create and render KPIs, decision slots, charts, and projects', () => {
    expect(component).toBeTruthy();
    const el: HTMLElement = fixture.nativeElement;

    expect(el.querySelector('#dash-lead')?.textContent).toContain('All active projects,');
    expect(el.querySelectorAll('.st-fig').length).toBe(4);
    expect(el.querySelector('.st-fig.warn .v')?.textContent?.trim()).toBe('5');

    const slots = el.querySelectorAll('.st-slot');
    expect(slots.length).toBe(3);
    expect(slots[0].querySelector('.slot-count')?.textContent?.trim()).toBe('1');
    expect(slots[1].querySelector('.slot-count')?.textContent?.trim()).toBe('1');
    expect(slots[2].querySelector('.slot-count')?.textContent?.trim()).toBe('1');

    expect(el.querySelectorAll('.proj-rows li').length).toBe(1);
    expect(el.querySelector('.sev-sum')?.textContent).toContain('4 open, 2 Critical');
  });

  it('should filter projects when clicking overdue KPI and reset on Show all', () => {
    component.setProjFilter(new Event('click'), 'overdue');
    fixture.detectChanges();
    expect(component.projFilter()).toBe('overdue');
    expect(fixture.nativeElement.querySelector('#clearProjFilter')).toBeTruthy();

    component.projFilter.set('');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#clearProjFilter')).toBeFalsy();
  });

  it('should require a reason when returning a task', () => {
    const item = component.waiting().find((w) => w.kind === 'task' && w.x.status === 'InReview')!;
    component.openDecision(item, 'return');
    component.submitDecision();
    expect(component.decisionReasonError()).toBe('Please enter a reason.');

    component.decisionReason.set('Missing rebar check');
    component.submitDecision();
    expect(component.decisionOpen()).toBe(false);
  });
});
