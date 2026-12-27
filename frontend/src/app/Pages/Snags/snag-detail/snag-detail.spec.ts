import { HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { environment } from '../../../../environments/environment';
import { AuthService } from '../../../Core/Services/auth-service';
import { ImageResize } from '../../../Core/Services/image-resize';
import { ToastService } from '../../../Core/Services/toast-service';
import { SnagDto } from '../../../Models/snag';
import { SnagDetail } from './snag-detail';

describe('SnagDetail', () => {
  const logged: SnagDto = {
    id: 1, projectId: 1, projectName: 'Al-Noor Residential Complex',
    title: 'Honeycombing on column C3', location: 'Ground floor', severity: 'Critical', status: 'Open',
    photoUrl: '/uploads/before.jpg', afterPhotoUrl: null, reopenReason: null,
    dueDate: null, closedAt: null, createdAt: '2026-12-20T09:00:00Z',
    reportedById: 8, reportedByName: 'Engineer One', assignedToId: null, assignedToName: null,
  };
  let fixture: ComponentFixture<SnagDetail>;
  let http: HttpTestingController;
  const resize = vi.fn();

  async function render(snag: SnagDto, projectStatus = 'Active', admin = false) {
    await TestBed.configureTestingModule({ imports: [SnagDetail] })
      .overrideProvider(AuthService, { useValue: { isAdmin: () => admin, userId: () => 8 } })
      .overrideProvider(ImageResize, { useValue: { resize } })
      .overrideProvider(ToastService, { useValue: { success: vi.fn(), error: vi.fn() } })
      .compileComponents();

    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(SnagDetail);
    fixture.componentRef.setInput('projectId', '1');
    fixture.componentRef.setInput('snagId', '1');
    fixture.detectChanges();
    http.expectOne(`${environment.apiUrl}/Projects/1`).flush({
      id: 1, managerId: 7, status: projectStatus, members: [{ userId: 8, fullName: 'Engineer One' }],
    });
    http.expectOne(`${environment.apiUrl}/Snags/1`).flush(snag);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  afterEach(() => http?.verify());

  it('shows the template facts, photo placeholder and current history entry', async () => {
    const page = await render(logged);

    expect(page.querySelector('.st-tab.open')?.textContent).toContain('Open');
    expect(page.querySelector('.facts a')?.getAttribute('href')).toBe('/projects/1/overview');
    expect(page.querySelector('.ba img')?.getAttribute('alt')).toBe('Before photo');
    expect(page.querySelector('.ba .photo-ph')?.textContent).toContain('No after photo yet');
    expect(page.querySelector('.timeline .now')?.textContent).toContain('Logged by Engineer One');
    expect(page.querySelector('.snag-acts')).toBeNull();
  });

  it('resizes and submits the selected after photo and shows the fixed state', async () => {
    const assigned: SnagDto = { ...logged, status: 'Assigned', assignedToId: 8, assignedToName: 'Engineer One' };
    const page = await render(assigned);
    const photo = new File(['original'], 'original.png', { type: 'image/png' });
    const resized = new File(['resized'], 'after.jpg', { type: 'image/jpeg' });
    resize.mockResolvedValue(resized);
    const input = page.querySelector<HTMLInputElement>('.snag-acts input[type="file"]')!;
    Object.defineProperty(input, 'files', { value: [photo] });
    input.dispatchEvent(new Event('change'));
    await Promise.resolve();

    const upload = http.expectOne(`${environment.apiUrl}/Snags/1/mark-fixed`);
    expect(resize).toHaveBeenCalledWith(photo);
    expect(upload.request.body.get('afterPhoto').name).toBe('after.jpg');
    upload.flush({ ...assigned, status: 'Fixed', afterPhotoUrl: '/uploads/after.jpg' });
    fixture.detectChanges();

    expect(page.querySelector('.st-tab.fixed')?.textContent).toContain('Fixed');
    expect(page.querySelector('.ba img[alt="After photo"]')).toBeTruthy();
    expect(page.querySelector('.timeline .now')?.textContent).toContain('Fixed, after photo added');
  });

  it('removes the action bar on completed projects even for the assigned engineer', async () => {
    const page = await render({ ...logged, status: 'Assigned', assignedToId: 8 }, 'Completed');

    expect(page.querySelector('.snag-read-only')?.textContent).toContain('read-only');
    expect(page.querySelector('.snag-acts')).toBeNull();
  });

  it('opens the selected photo and resets zoom when moving to the other photo', async () => {
    const page = await render({ ...logged, status: 'Fixed', afterPhotoUrl: '/uploads/after.jpg' });
    const viewer = page.querySelector<HTMLDialogElement>('#viewer')!;
    // The test DOM does not implement the native modal lifecycle.
    viewer.showModal = vi.fn(() => { viewer.open = true; });
    page.querySelector<HTMLButtonElement>('[aria-label="Enlarge after photo"]')?.click();
    fixture.detectChanges();

    expect(viewer.open).toBe(true);
    expect(viewer.querySelector('img')?.alt).toBe('After photo');
    viewer.querySelector<HTMLButtonElement>('[aria-label="Zoom in"]')?.click();
    fixture.detectChanges();
    expect(viewer.querySelector('.viewer-zlbl')?.textContent).toBe('150%');

    viewer.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft' }));
    fixture.detectChanges();
    expect(viewer.querySelector('img')?.alt).toBe('Before photo');
    expect(viewer.querySelector('.viewer-zlbl')?.textContent).toBe('100%');
    viewer.dispatchEvent(new Event('close'));
    fixture.detectChanges();
    expect(viewer.querySelector('img')).toBeNull();
  });

  it('assigns an open snag using the search-select combobox', async () => {
    HTMLDialogElement.prototype.showModal ??= function () { this.open = true; };
    HTMLDialogElement.prototype.close ??= function () { this.open = false; };
    const page = await render(logged, 'Active', true);

    const assignButton = Array.from(page.querySelectorAll('button')).find((button) => button.textContent?.trim() === 'Assign');
    assignButton?.click();
    fixture.detectChanges();

    const input = page.querySelector<HTMLInputElement>('#snag-detail-assignee')!;
    expect(input.getAttribute('role')).toBe('combobox');
    input.dispatchEvent(new Event('focus'));
    fixture.detectChanges();

    const option = page.querySelector<HTMLButtonElement>('#snag-detail-list [role="option"]')!;
    expect(option.textContent?.trim()).toBe('Engineer One');
    option.click();
    fixture.detectChanges();

    expect(input.value).toBe('Engineer One');
    fixture.componentInstance.assignForm.controls.dueDate.setValue('2026-12-30');
    page.querySelector<HTMLFormElement>('app-dialog form')?.dispatchEvent(new Event('submit'));

    const assign = http.expectOne(`${environment.apiUrl}/Snags/1/assign`);
    expect(assign.request.body).toEqual({ assignedToId: 8, dueDate: '2026-12-30T00:00:00Z' });
    assign.flush({ ...logged, status: 'Assigned', assignedToId: 8, assignedToName: 'Engineer One', dueDate: '2026-12-30T00:00:00Z' });
  });
});
