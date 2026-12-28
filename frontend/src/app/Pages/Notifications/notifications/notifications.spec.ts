import { HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { environment } from '../../../../environments/environment';
import { AuthService } from '../../../Core/Services/auth-service';
import { NotificationDto } from '../../../Models/notification';
import { Notifications } from './notifications';

describe('Notifications', () => {
  const sampleNotifications: NotificationDto[] = [
    {
      id: 1,
      userId: 7,
      title: 'Sent for review',
      message: 'Casting ground floor columns is waiting for you.',
      link: '/tasks/11',
      isRead: false,
      createdAt: '2026-12-27T08:00:00Z',
    },
    {
      id: 2,
      userId: 7,
      title: 'Missing daily report',
      message: 'No report for Al-Noor Residential Complex today.',
      link: '/projects/5/daily-reports',
      isRead: false,
      createdAt: '2026-12-27T08:00:00Z',
    },
    {
      id: 3,
      userId: 7,
      title: 'New snag',
      message: 'Cracked tile on floor 2',
      link: '/projects/5/snags/21',
      isRead: true,
      createdAt: '2026-12-26T09:30:00Z',
    },
  ];

  let fixture: ComponentFixture<Notifications>;
  let http: HttpTestingController;

  async function render(query: Record<string, string> = {}) {
    await TestBed.configureTestingModule({ imports: [Notifications] })
      .overrideProvider(AuthService, { useValue: { isEngineer: () => false, isAdmin: () => true, userId: () => 7 } })
      .overrideProvider(ActivatedRoute, { useValue: { snapshot: { queryParamMap: convertToParamMap(query) } } })
      .compileComponents();

    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Notifications);
    fixture.detectChanges();

    http.expectOne(`${environment.apiUrl}/Notifications`).flush({
      notifications: sampleNotifications,
      unreadCount: 2,
    });
    http.expectOne((req) => req.url === `${environment.apiUrl}/Projects`).flush({
      items: [{ id: 5, name: 'Al-Noor Residential Complex' }],
      page: 1,
      pageSize: 100,
      totalCount: 1,
      totalPages: 1,
    });
    http.expectOne(`${environment.apiUrl}/Tasks/11`).flush({
      id: 11,
      projectId: 5,
      projectName: 'Al-Noor Residential Complex',
      title: 'Casting ground floor columns',
      status: 'InReview',
      priority: 'High',
      isOverdue: false,
      returnReason: null,
    });
    http.expectOne(`${environment.apiUrl}/Snags/21`).flush({
      id: 21,
      projectId: 5,
      projectName: 'Al-Noor Residential Complex',
      title: 'Cracked tile',
      severity: 'Major',
      status: 'Open',
      dueDate: null,
      reopenReason: null,
    });
    fixture.detectChanges();
  }

  afterEach(() => http?.verify());

  it('renders template header, status/category filters, and enriched notification cards', async () => {
    await render();

    const page = fixture.nativeElement as HTMLElement;
    expect(page.querySelector('.notes-head #count')?.textContent?.trim()).toBe('2 unread');
    expect(page.querySelectorAll('.notes-filter-row')).toHaveLength(2);
    expect(page.querySelector('.notes-sec')?.textContent?.trim()).toBe('Unread (2)');
    expect(page.querySelector('.tasks-done summary')?.textContent?.trim()).toBe('Read (1)');

    const unreadCards = page.querySelectorAll('.cards.notes > .st-card.flagged');
    expect(unreadCards).toHaveLength(2);
    expect(unreadCards[0].querySelector('.st-tab')?.textContent?.trim()).toBe('Unread');
    expect(unreadCards[0].querySelector('h3')?.textContent?.trim()).toBe('Sent for review');
    expect(unreadCards[0].querySelector('.note-cat')?.textContent?.trim()).toBe('Task');
    expect(unreadCards[0].querySelector('.note-proj')?.textContent?.trim()).toBe('Al-Noor Residential Complex');
    expect(unreadCards[0].querySelector('.note-open')?.textContent?.trim()).toBe('View task');
    expect(unreadCards[0].querySelector('.note-toggle')?.textContent?.trim()).toBe('Mark read');
  });

  it('filters notifications by status and category chips', async () => {
    await render();

    const page = fixture.nativeElement as HTMLElement;
    const catChips = Array.from(page.querySelectorAll('#nf-cat-row .focus-chip'));
    const reportChip = catChips.find((el) => el.textContent?.includes('Reports')) as HTMLButtonElement;
    reportChip.click();
    fixture.detectChanges();

    expect(page.querySelectorAll('.cards.notes > .st-card')).toHaveLength(1);
    expect(page.querySelector('.cards.notes h3')?.textContent?.trim()).toBe('Missing daily report');

    const statusChips = Array.from(page.querySelectorAll('.notes-filter-row:first-child .focus-chip'));
    const readChip = statusChips.find((el) => el.textContent?.includes('Read')) as HTMLButtonElement;
    readChip.click();
    fixture.detectChanges();

    expect(page.querySelector('.st-state b')?.textContent?.trim()).toBe('No read notifications.');
  });

  it('marks a notification read and marks all read', async () => {
    await render();

    const page = fixture.nativeElement as HTMLElement;
    const firstMarkRead = page.querySelector('.note-toggle') as HTMLButtonElement;
    firstMarkRead.click();

    http.expectOne(`${environment.apiUrl}/Notifications/1/read`).flush(null);
    http.expectOne(`${environment.apiUrl}/Notifications/unread-count`).flush({ unreadCount: 1 });
    fixture.detectChanges();

    expect(page.querySelector('.notes-head #count')?.textContent?.trim()).toBe('1 unread');

    const markAllBtn = page.querySelector('#all') as HTMLButtonElement;
    markAllBtn.click();
    http.expectOne(`${environment.apiUrl}/Notifications/read-all`).flush(null);
    fixture.detectChanges();

    expect(page.querySelector('.notes-head #count')?.textContent?.trim()).toBe('Nothing unread');
    expect(markAllBtn.disabled).toBe(true);
  });
});
