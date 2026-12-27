import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TaskTimeline } from './task-timeline';

describe('TaskTimeline', () => {
  let component: TaskTimeline;
  let fixture: ComponentFixture<TaskTimeline>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TaskTimeline],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(TaskTimeline);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('projectId', '1');
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});