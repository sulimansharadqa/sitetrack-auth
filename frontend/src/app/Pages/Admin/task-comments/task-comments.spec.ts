import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TaskComments } from './task-comments';

describe('TaskComments', () => {
  it('should create', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    expect(TestBed.createComponent(TaskComments).componentInstance).toBeTruthy();
  });
});
