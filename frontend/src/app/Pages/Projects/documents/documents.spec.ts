import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Documents } from './documents';

describe('Documents', () => {
  let component: Documents;
  let fixture: ComponentFixture<Documents>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Documents],
    }).compileComponents();

    fixture = TestBed.createComponent(Documents);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('projectId', '1');
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('filters documents by name', () => {
    const doc = (id: number, name: string) => ({
      id, name, projectId: 1, category: 'Drawings', fileUrl: '', version: 1, uploadedByName: 'A', uploadedAt: '2026-01-01T00:00:00Z',
    });
    component.documents.set([doc(1, 'Plans.pdf'), doc(2, 'Permit.pdf')]);
    component.type('perm');
    expect(component.shown().map((v) => v[0].name)).toEqual(['Permit.pdf']);
    component.choose('');
    expect(component.shown().length).toBe(2);
  });
});
