import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { TaskComments } from './task-comments';

describe('TaskComments', () => {
  it('filters by the task from the address and can remove the filter', async () => {
    await TestBed.configureTestingModule({ imports: [TaskComments] }).compileComponents();
    const fixture = TestBed.createComponent(TaskComments);
    fixture.componentRef.setInput('taskId', '6');
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);

    http.expectOne((r) => r.url.endsWith('/admin/task-comments') && r.params.get('taskId') === '6');

    fixture.componentInstance.remove('taskId');
    http.expectOne((r) => r.url.endsWith('/admin/task-comments') && !r.params.has('taskId'));
  });
});