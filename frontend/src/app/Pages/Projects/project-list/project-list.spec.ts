import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ProjectList } from './project-list';

describe('ProjectList', () => {
  let component: ProjectList;
  let fixture: ComponentFixture<ProjectList>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProjectList],
    }).compileComponents();

    fixture = TestBed.createComponent(ProjectList);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should word the due line', () => {
    expect(component.dueText('2000-01-01')).toContain('days late');
    expect(component.dueText('2999-01-01')).toContain('Due in');
  });
});
