import { HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { vi } from 'vitest';
import { AuthService } from '../../../Core/Services/auth-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { environment } from '../../../../environments/environment';
import { SnagForm } from './snag-form';

describe('SnagForm', () => {
  let component: SnagForm;
  let fixture: ComponentFixture<SnagForm>;
  let http: HttpTestingController;
  let admin: boolean;
  const navigate = vi.fn().mockResolvedValue(true);
  const toast = { success: vi.fn(), error: vi.fn() };

  beforeEach(async () => {
    admin = false;
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [SnagForm],
    })
      .overrideProvider(AuthService, { useValue: { isAdmin: () => admin, userId: () => 7 } })
      .overrideProvider(ToastService, { useValue: toast })
      .compileComponents();

    http = TestBed.inject(HttpTestingController);
    vi.spyOn(TestBed.inject(Router), 'navigate').mockImplementation(navigate);
    fixture = TestBed.createComponent(SnagForm);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('projectId', '1');
  });

  afterEach(() => http.verify());

  function loadProjects() {
    fixture.detectChanges();
    http.expectOne((request) => request.url === `${environment.apiUrl}/Projects`).flush({
      items: [
        { id: 1, name: 'Al-Noor Residential Complex', status: 'Active', managerId: 2 },
        { id: 2, name: 'Closed project', status: 'Completed', managerId: 2 },
        { id: 3, name: 'Petra Logistics Hub', status: 'Planning', managerId: 2 },
      ],
      page: 1,
      totalPages: 1,
    });
    fixture.detectChanges();
  }

  function fillRequiredFields() {
    const severity = fixture.nativeElement.querySelector('#snag-sev-Critical') as HTMLInputElement;
    severity.click();
    component.form.patchValue({ title: 'Cracked step', location: 'Level 2' });
    component.photo.set({ file: new File(['photo'], 'step.jpg', { type: 'image/jpeg' }), preview: 'blob:test' });
  }

  it('shows open projects and logs against the selected project with the chosen severity', () => {
    loadProjects();
    const project = fixture.nativeElement.querySelector('#snag-project') as HTMLSelectElement;
    expect(project.value).toBe('1');
    expect(Array.from(project.options, (option) => option.value)).toEqual(['1', '3']);
    expect(fixture.nativeElement.querySelector('#snag-engineer')).toBeNull();

    project.value = '3';
    project.dispatchEvent(new Event('change'));
    fillRequiredFields();
    component.submit();

    const create = http.expectOne(`${environment.apiUrl}/projects/3/snags`);
    expect(create.request.body.get('severity')).toBe('Critical');
    expect(create.request.body.get('photo').name).toBe('step.jpg');
    create.flush({ id: 23 });
    expect(navigate).toHaveBeenCalledWith(['/projects', 3, 'snags', 23]);
  });

  it('opens the logged snag if the optional assignment fails', () => {
    admin = true;
    loadProjects();
    http.expectOne(`${environment.apiUrl}/projects/1/members`).flush([{ userId: 8, fullName: 'Site Engineer' }]);
    const dueDate = fixture.nativeElement.querySelector('#snag-due-date') as HTMLInputElement;
    expect(dueDate.disabled).toBe(false);
    component.engineers.set([{ id: 8, label: 'Site Engineer' }]);
    const engineer = fixture.nativeElement.querySelector('#snag-engineer') as HTMLInputElement;
    engineer.dispatchEvent(new Event('focus'));
    fixture.detectChanges();
    const option = fixture.nativeElement.querySelector('#snag-engineer-list [role="option"]') as HTMLButtonElement;
    expect(option.textContent?.trim()).toBe('Site Engineer');
    option.click();
    fixture.detectChanges();
    expect(engineer.value).toBe('Site Engineer');
    expect(component.assignee()).toBe(8);
    component.form.controls.dueDate.setValue(component.today);
    fillRequiredFields();

    component.submit();
    http.expectOne(`${environment.apiUrl}/projects/1/snags`).flush({ id: 23 });
    const assign = http.expectOne(`${environment.apiUrl}/Snags/23/assign`);
    expect(assign.request.body).toEqual({ assignedToId: 8, dueDate: `${component.today}T00:00:00Z` });
    assign.flush({}, { status: 400, statusText: 'Bad Request' });
    expect(toast.error).toHaveBeenCalledWith('Snag logged, but assignment failed. Assign it from the snag page.');
    expect(navigate).toHaveBeenCalledWith(['/projects', 1, 'snags', 23]);
  });

  it('requires choosing a site engineer when a due date is entered without an assignee', () => {
    admin = true;
    loadProjects();
    http.expectOne(`${environment.apiUrl}/projects/1/members`).flush([{ userId: 8, fullName: 'Site Engineer' }]);
    fillRequiredFields();
    component.form.controls.dueDate.setValue(component.today);

    component.submit();

    expect(component.error()).toBe('Choose a site engineer from the list or clear the due date to assign later.');
  });
});
