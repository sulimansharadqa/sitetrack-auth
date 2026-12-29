import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { AuthService } from '../../../Core/Services/auth-service';
import { JobService } from '../../../Core/Services/job-service';
import { NetworkService } from '../../../Core/Services/network-service';
import { Jobs } from './jobs';

describe('Jobs', () => {
  let component: Jobs;
  let fixture: ComponentFixture<Jobs>;
  let triggerMock: ReturnType<typeof vi.fn>;
  let onlineSignal: ReturnType<typeof signal<boolean>>;

  beforeEach(async () => {
    localStorage.removeItem('st_admin_jobs_v1');
    triggerMock = vi.fn().mockReturnValue(of({ message: 'Overdue check queued.', jobId: '4210' }));
    onlineSignal = signal(true);

    await TestBed.configureTestingModule({
      imports: [Jobs],
      providers: [
        provideRouter([]),
        { provide: JobService, useValue: { trigger: triggerMock } },
        { provide: AuthService, useValue: { getToken: () => 'tok' } },
        { provide: NetworkService, useValue: { online: onlineSignal.asReadonly() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Jobs);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('should create and render 3 scheduled checks matching the template layout', () => {
    expect(component).toBeTruthy();
    const el: HTMLElement = fixture.nativeElement;
    expect(el.querySelector('#jobs-count')?.textContent?.trim()).toBe('3 scheduled checks');
    const cards = el.querySelectorAll('.job-list > .st-card.job');
    expect(cards.length).toBe(3);
    expect(cards[0].querySelector('h2')?.textContent?.trim()).toBe('Overdue check');
    expect(cards[0].querySelector('.st-tab-label')?.textContent?.trim()).toBe('Scheduled');
    expect(cards[1].querySelector('h2')?.textContent?.trim()).toBe('Missing daily reports');
    expect(cards[2].querySelector('h2')?.textContent?.trim()).toBe('Weekly summary');
  });

  it('should queue Overdue check immediately, update status tab and last run, and start cooldown', async () => {
    const el: HTMLElement = fixture.nativeElement;
    const runBtn = el.querySelector<HTMLButtonElement>('[data-fn-name="trigger-overdue-check"] .st-acts button');
    expect(runBtn).toBeTruthy();
    runBtn!.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(triggerMock).toHaveBeenCalledWith('trigger-overdue-check');
    const card = el.querySelector('[data-fn-name="trigger-overdue-check"]')!;
    expect(card.querySelector('.st-tab-label')?.textContent?.trim()).toBe('Queued');
    expect(card.querySelector('.job-status')?.textContent?.trim()).toBe('Overdue check queued. Job #4210.');
    expect(card.querySelector('.job-last a')?.textContent?.trim()).toBe('Job #4210');
    expect(runBtn!.disabled).toBe(true);
    expect(runBtn!.textContent?.trim()).toContain('Queued · retry in');
  });

  it('should show inline error with Retry button when triggering fails', async () => {
    triggerMock.mockReturnValueOnce(throwError(() => ({ status: 500, error: { detail: 'Hangfire down.' } })));
    const el: HTMLElement = fixture.nativeElement;
    const runBtn = el.querySelector<HTMLButtonElement>('[data-fn-name="trigger-missing-reports"] .st-acts button');
    runBtn!.click();
    await fixture.whenStable();
    fixture.detectChanges();

    const card = el.querySelector('[data-fn-name="trigger-missing-reports"]')!;
    const errEl = card.querySelector<HTMLElement>('.job-err')!;
    expect(errEl.hidden).toBe(false);
    expect(errEl.querySelector('.err-msg')?.textContent).toContain("Couldn't queue Missing daily reports.");
    expect(errEl.querySelector('button')?.textContent?.trim()).toBe('Retry');
  });

  it('should disable action buttons when offline', () => {
    onlineSignal.set(false);
    fixture.detectChanges();

    const el: HTMLElement = fixture.nativeElement;
    const runAll = el.querySelector<HTMLButtonElement>('#run-all')!;
    const runBtn = el.querySelector<HTMLButtonElement>('[data-fn-name="trigger-overdue-check"] .st-acts button')!;
    expect(runAll.disabled).toBe(true);
    expect(runBtn.disabled).toBe(true);
  });

  it('should restore saved run history and active cooldown on init', async () => {
    const runAt = new Date(Date.now() - 5000).toISOString();
    localStorage.setItem(
      'st_admin_jobs_v1',
      JSON.stringify({
        'trigger-overdue-check': {
          state: 'Queued',
          lastRunAt: runAt,
          lastRunId: '9999',
          lastCompletedAt: null,
          cooldownUntil: Date.now() + 20_000,
        },
      }),
    );

    const freshFixture = TestBed.createComponent(Jobs);
    freshFixture.detectChanges();
    await freshFixture.whenStable();

    const el: HTMLElement = freshFixture.nativeElement;
    const card = el.querySelector('[data-fn-name="trigger-overdue-check"]')!;
    expect(card.querySelector('.st-tab-label')?.textContent?.trim()).toBe('Completed');
    expect(card.querySelector('.job-last a')?.textContent?.trim()).toBe('Job #9999');
    expect(card.querySelector<HTMLButtonElement>('.st-acts button')!.disabled).toBe(true);
  });
});
