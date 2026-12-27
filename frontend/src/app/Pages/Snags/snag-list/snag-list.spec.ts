import { HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { AuthService } from '../../../Core/Services/auth-service';
import { SnagDto } from '../../../Models/snag';
import { SnagList } from './snag-list';

describe('SnagList', () => {
  const snags: SnagDto[] = [
    {
      id: 1, projectId: 1, projectName: 'Project One', title: 'Missing guard rail',
      location: 'Stairwell', status: 'Assigned', severity: 'Critical', assignedToId: 8, assignedToName: 'Engineer One',
      dueDate: '2020-01-01T00:00:00Z', photoUrl: 'before.jpg', afterPhotoUrl: null, reopenReason: null,
      closedAt: null, createdAt: '2019-12-01T00:00:00Z', reportedById: 8, reportedByName: 'Engineer One',
    },
    {
      id: 2, projectId: 1, projectName: 'Project One', title: 'Cracked column',
      location: 'Basement', status: 'Open', severity: 'Major', assignedToId: null, assignedToName: null,
      dueDate: null, photoUrl: 'before.jpg', afterPhotoUrl: null, reopenReason: null,
      closedAt: null, createdAt: '2019-12-02T00:00:00Z', reportedById: 8, reportedByName: 'Engineer One',
    },
  ];
  let fixture: ComponentFixture<SnagList>;
  let http: HttpTestingController;

  async function render(query: Record<string, string> = {}, projectStatus = 'Active') {
    await TestBed.configureTestingModule({ imports: [SnagList] })
      .overrideProvider(AuthService, { useValue: { isAdmin: () => true, userId: () => 7 } })
      .overrideProvider(ActivatedRoute, { useValue: { queryParamMap: of(convertToParamMap(query)) } })
      .compileComponents();

    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(SnagList);
    fixture.componentRef.setInput('projectId', '1');
    fixture.detectChanges();
    http.expectOne(`${environment.apiUrl}/Projects/1`).flush({
      id: 1, status: projectStatus, managerId: 7, members: [{ userId: 8, fullName: 'Engineer One' }],
    });
    http.expectOne(`${environment.apiUrl}/projects/1/snags`).flush(snags);
    fixture.detectChanges();
  }

  afterEach(() => http?.verify());

  it('applies a linked focus to the table while preserving totals for every focus chip', async () => {
    await render({ focus: 'overdue', view: 'table' });

    const page = fixture.nativeElement as HTMLElement;
    expect(page.querySelector('tbody')?.textContent).toContain('Missing guard rail');
    expect(page.querySelector('tbody')?.textContent).not.toContain('Cracked column');
    expect(page.querySelectorAll('tbody tr')).toHaveLength(1);
    expect(page.querySelector('.focus-chip[aria-pressed="true"]')?.textContent).toContain('Overdue');
    const unassigned = Array.from(page.querySelectorAll('.focus-chip'))
      .find((button) => button.querySelector('span')?.textContent === 'Not assigned');
    expect(unassigned?.querySelector('b')?.textContent).toBe('1');

    page.querySelector<HTMLButtonElement>('.snag-count button')?.click();
    fixture.detectChanges();
    expect(page.querySelectorAll('tbody tr')).toHaveLength(2);
  });

  it('shows the template cards and disables project changes on a completed project', async () => {
    await render({}, 'Completed');

    const page = fixture.nativeElement as HTMLElement;
    expect(page.querySelectorAll('.snag-card')).toHaveLength(2);
    expect(page.querySelector('.snag-card .st-tab')?.classList.contains('assigned')).toBe(true);
    expect(page.querySelector('.st-note')?.textContent).toContain('read-only');
    expect(page.querySelector('.mob-fab')).toBeNull();
    expect(page.querySelector('.snag-act')).toBeNull();
  });

  it('assigns an open snag using the search-select combobox', async () => {
    HTMLDialogElement.prototype.showModal ??= function () { this.open = true; };
    HTMLDialogElement.prototype.close ??= function () { this.open = false; };
    await render();

    const page = fixture.nativeElement as HTMLElement;
    const assignButton = Array.from(page.querySelectorAll('button')).find((button) => button.textContent?.trim() === 'Assign');
    assignButton?.click();
    fixture.detectChanges();

    const input = page.querySelector<HTMLInputElement>('#snag-assignment-member')!;
    expect(input.getAttribute('role')).toBe('combobox');
    input.dispatchEvent(new Event('focus'));
    fixture.detectChanges();

    const option = page.querySelector<HTMLButtonElement>('#snag-assignment-list [role="option"]')!;
    expect(option.textContent?.trim()).toBe('Engineer One');
    option.click();
    fixture.detectChanges();

    expect(input.value).toBe('Engineer One');
    fixture.componentInstance.assignForm.controls.dueDate.setValue('2026-12-30');
    page.querySelector<HTMLFormElement>('app-dialog form')?.dispatchEvent(new Event('submit'));

    const assign = http.expectOne(`${environment.apiUrl}/Snags/2/assign`);
    expect(assign.request.body).toEqual({ assignedToId: 8, dueDate: '2026-12-30T00:00:00Z' });
    assign.flush({ ...snags[1], status: 'Assigned', assignedToId: 8, assignedToName: 'Engineer One', dueDate: '2026-12-30T00:00:00Z' });
  });
});
