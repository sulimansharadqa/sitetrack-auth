import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuditLog } from './audit-log';

describe('AuditLog', () => {
  it('should create', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    expect(TestBed.createComponent(AuditLog).componentInstance).toBeTruthy();
  });
});
