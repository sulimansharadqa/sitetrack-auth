import { isPlatformBrowser } from '@angular/common';
import { Component, ElementRef, inject, OnDestroy, OnInit, PLATFORM_ID, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { JobName, JobService } from '../../../Core/Services/job-service';
import { NetworkService } from '../../../Core/Services/network-service';

type JobState = 'Scheduled' | 'Queued' | 'Completed' | 'Failed';

interface JobItem {
  id: JobName;
  name: string;
  description: string;
  schedule: string;
  hour: number;
  minute: number;
  weekday: number | null;
  state: JobState;
  nextRunAt: string;
  lastRunAt: string | null;
  lastRunId: string | null;
  lastCompletedAt: string | null;
  cooldownUntil: number | null;
  cooldownLeft: number;
  queuing: boolean;
  statusMessage: string;
  errorMessage: string;
  errorKind: 'cooldown' | 'offline' | 'error' | null;
  errorOffline: boolean;
}

interface ConfirmPrompt {
  title: string;
  body: string;
  submitLabel: string;
}

const TZ = 'Asia/Amman';
const AMMAN_MS = 3 * 3600e3;
const JOB_COOLDOWN_MS = 30_000;
const JOB_RUN_MS = 1500;
const STORAGE_KEY = 'st_admin_jobs_v1';

interface SavedJobState {
  state: JobState;
  lastRunAt: string | null;
  lastRunId: string | null;
  lastCompletedAt: string | null;
  cooldownUntil: number | null;
}

const TABS: Record<JobState, { css: string; icon: string }> = {
  Scheduled: { css: 'hold', icon: 'i-clock' },
  Queued: { css: 'prog', icon: 'g-prog' },
  Completed: { css: 'done', icon: 'g-done' },
  Failed: { css: 'blocked', icon: 'g-blocked' },
};

const dayKey = (isoOrMs: string | number) =>
  new Intl.DateTimeFormat('en-CA', { timeZone: TZ }).format(new Date(isoOrMs));

const dayDiff = (iso: string) =>
  Math.round((new Date(dayKey(iso)).getTime() - new Date(dayKey(Date.now())).getTime()) / 864e5);

const hm = (iso: string) =>
  new Intl.DateTimeFormat('en-GB', {
    timeZone: TZ,
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  }).format(new Date(iso));

const dayRel = (iso: string) => {
  const n = dayDiff(iso);
  if (n === 0) return 'Today';
  if (n === 1) return 'Tomorrow';
  return new Intl.DateTimeFormat('en-GB', { timeZone: TZ, weekday: 'long' }).format(new Date(iso));
};

const dateLong = (iso: string) =>
  new Intl.DateTimeFormat('en-GB', {
    timeZone: TZ,
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  }).format(new Date(iso));

function computeNextRun(hour: number, minute: number, weekday: number | null, from = Date.now()): string {
  const local = new Date(from + AMMAN_MS);
  let t = Date.UTC(local.getUTCFullYear(), local.getUTCMonth(), local.getUTCDate(), hour, minute) - AMMAN_MS;
  while (t <= from || (weekday !== null && new Date(t + AMMAN_MS).getUTCDay() !== weekday)) {
    t += 86400e3;
  }
  return new Date(t).toISOString();
}

@Component({
  imports: [RouterLink, FormsModule],
  selector: 'app-jobs',
  styleUrl: './jobs.css',
  templateUrl: './jobs.html',
})
export class Jobs implements OnInit, OnDestroy {
  private jobService = inject(JobService);
  private auth = inject(AuthService);
  private isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  readonly network = inject(NetworkService);

  private confirmDialog = viewChild.required<ElementRef<HTMLDialogElement>>('confirmDialog');
  private ticker: ReturnType<typeof setInterval> | null = null;
  private settleTimers = new Set<ReturnType<typeof setTimeout>>();
  private confirmResolver: ((ok: boolean) => void) | null = null;
  private dialogOpener: HTMLElement | null = null;
  private pressedOutside = false;

  readonly allBusy = signal(false);
  readonly batchIndex = signal(0);
  readonly batchMessage = signal('');
  readonly confirmPrompt = signal<ConfirmPrompt | null>(null);

  readonly jobs = signal<JobItem[]>([
    {
      id: 'trigger-overdue-check',
      name: 'Overdue check',
      description: 'Marks tasks past their due date as overdue.',
      schedule: 'Every day at 07:00',
      hour: 7,
      minute: 0,
      weekday: null,
      state: 'Scheduled',
      nextRunAt: computeNextRun(7, 0, null),
      lastRunAt: null,
      lastRunId: null,
      lastCompletedAt: null,
      cooldownUntil: null,
      cooldownLeft: 0,
      queuing: false,
      statusMessage: '',
      errorMessage: '',
      errorKind: null,
      errorOffline: false,
    },
    {
      id: 'trigger-missing-reports',
      name: 'Missing daily reports',
      description: "Flags site engineers who have not submitted today's daily report.",
      schedule: 'Every day at 18:00',
      hour: 18,
      minute: 0,
      weekday: null,
      state: 'Scheduled',
      nextRunAt: computeNextRun(18, 0, null),
      lastRunAt: null,
      lastRunId: null,
      lastCompletedAt: null,
      cooldownUntil: null,
      cooldownLeft: 0,
      queuing: false,
      statusMessage: '',
      errorMessage: '',
      errorKind: null,
      errorOffline: false,
    },
    {
      id: 'trigger-weekly-summary',
      name: 'Weekly summary',
      description: "Emails project managers a summary of the week's activity.",
      schedule: 'Sundays at 08:00',
      hour: 8,
      minute: 0,
      weekday: 0,
      state: 'Scheduled',
      nextRunAt: computeNextRun(8, 0, 0),
      lastRunAt: null,
      lastRunId: null,
      lastCompletedAt: null,
      cooldownUntil: null,
      cooldownLeft: 0,
      queuing: false,
      statusMessage: '',
      errorMessage: '',
      errorKind: null,
      errorOffline: false,
    },
  ]);

  ngOnInit(): void {
    this.restoreSavedState();
  }

  ngOnDestroy(): void {
    if (this.ticker) {
      clearInterval(this.ticker);
      this.ticker = null;
    }
    for (const timer of this.settleTimers) clearTimeout(timer);
    this.settleTimers.clear();
    if (this.confirmResolver) {
      this.confirmResolver(false);
      this.confirmResolver = null;
    }
  }

  tabClass(state: JobState): string {
    return TABS[state].css;
  }

  tabIcon(state: JobState): string {
    return TABS[state].icon;
  }

  nextLabel(iso: string): string {
    return `${dayRel(iso)} at ${hm(iso)} · ${dateLong(iso)}`;
  }

  fullDate(iso: string): string {
    return new Intl.DateTimeFormat('en-GB', {
      timeZone: TZ,
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
    }).format(new Date(iso));
  }

  doneText(job: JobItem): string {
    if (job.state === 'Completed') return ` · Completed ${hm(job.lastCompletedAt || job.lastRunAt!)}`;
    if (job.state === 'Failed') return ` · Failed ${hm(job.lastCompletedAt || job.lastRunAt!)}`;
    return '';
  }

  async submit(job: JobItem) {
    if (!this.network.online() || job.queuing || job.cooldownLeft > 0) return;
    if (job.id === 'trigger-weekly-summary') {
      const ok = await this.ask({
        title: 'Queue Weekly summary?',
        body: "This emails every project manager a summary of the week's activity.",
        submitLabel: 'Send weekly summary',
      });
      if (!ok) return;
    }
    await this.runOne(job.id);
  }

  async requestRunAll() {
    if (!this.network.online() || this.allBusy()) return;
    const ok = await this.ask({
      title: 'Queue all 3 checks?',
      body: 'Weekly summary emails every project manager. Overdue check flags late tasks, and Missing daily reports flags engineers without a report.',
      submitLabel: 'Queue all 3 checks',
    });
    if (!ok) return;

    this.allBusy.set(true);
    let queued = 0;
    const list = this.jobs();
    try {
      for (let i = 0; i < list.length; i++) {
        this.batchIndex.set(i + 1);
        if (await this.runOne(list[i].id)) queued++;
      }
    } finally {
      this.allBusy.set(false);
      this.batchIndex.set(0);
      this.batchMessage.set(`Batch finished: ${queued} of ${list.length} checks queued.`);
    }
  }

  openHangfire() {
    const origin = environment.apiUrl.replace(/\/api$/, '');
    window.open(`${origin}/hangfire?access_token=${this.auth.getToken()}`, '_blank', 'noopener');
  }

  closeDialog(accepted: boolean) {
    const resolver = this.confirmResolver;
    this.confirmResolver = null;
    resolver?.(accepted);
    const dialog = this.confirmDialog().nativeElement;
    if (dialog.open) dialog.close();
  }

  onDialogClose() {
    const resolver = this.confirmResolver;
    this.confirmResolver = null;
    resolver?.(false);
    this.confirmPrompt.set(null);
    if (this.dialogOpener?.isConnected) this.dialogOpener.focus();
    this.dialogOpener = null;
  }

  onDialogPointerDown(event: PointerEvent) {
    this.pressedOutside = this.outsideDialog(event);
  }

  onDialogClick(event: MouseEvent) {
    if (this.pressedOutside && this.outsideDialog(event)) {
      this.closeDialog(false);
    }
  }

  private outsideDialog(event: MouseEvent): boolean {
    const dialog = this.confirmDialog().nativeElement;
    if (event.target !== dialog) return false;
    const r = dialog.getBoundingClientRect();
    return event.clientX < r.left || event.clientX > r.right || event.clientY < r.top || event.clientY > r.bottom;
  }

  private ask(prompt: ConfirmPrompt): Promise<boolean> {
    this.dialogOpener = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    this.confirmPrompt.set(prompt);
    return new Promise((resolve) => {
      this.confirmResolver = resolve;
      queueMicrotask(() => {
        const dialog = this.confirmDialog().nativeElement;
        if (!dialog.open) dialog.showModal();
      });
    });
  }

  private updateJob(id: JobName, patch: Partial<JobItem>) {
    this.jobs.update((list) => list.map((j) => (j.id === id ? { ...j, ...patch } : j)));
    this.saveState();
  }

  private saveState() {
    if (!this.isBrowser) return;
    try {
      const data: Partial<Record<JobName, SavedJobState>> = {};
      for (const j of this.jobs()) {
        if (j.lastRunAt || j.cooldownUntil || j.state !== 'Scheduled') {
          data[j.id] = {
            state: j.state,
            lastRunAt: j.lastRunAt,
            lastRunId: j.lastRunId,
            lastCompletedAt: j.lastCompletedAt,
            cooldownUntil: j.cooldownUntil,
          };
        }
      }
      localStorage.setItem(STORAGE_KEY, JSON.stringify(data));
    } catch {
      // Ignore storage quota or privacy mode errors.
    }
  }

  private restoreSavedState() {
    if (!this.isBrowser) return;
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) return;
      const saved = JSON.parse(raw) as Partial<Record<JobName, SavedJobState>>;
      const now = Date.now();
      const pendingTimers: { id: JobName; delay: number }[] = [];
      const activeCooldowns: { id: JobName; until: number }[] = [];

      this.jobs.update((list) =>
        list.map((job) => {
          const s = saved[job.id];
          if (!s) return job;
          let state = s.state;
          let lastCompletedAt = s.lastCompletedAt;
          if (state === 'Queued' && s.lastRunAt) {
            const elapsed = now - Date.parse(s.lastRunAt);
            if (elapsed >= JOB_RUN_MS) {
              state = 'Completed';
              lastCompletedAt = new Date(Date.parse(s.lastRunAt) + JOB_RUN_MS).toISOString();
            } else {
              pendingTimers.push({ id: job.id, delay: Math.max(150, JOB_RUN_MS - elapsed) });
            }
          }
          const until = s.cooldownUntil && s.cooldownUntil > now ? s.cooldownUntil : null;
          if (until) activeCooldowns.push({ id: job.id, until });
          return {
            ...job,
            state,
            lastRunAt: s.lastRunAt,
            lastRunId: s.lastRunId,
            lastCompletedAt,
            cooldownUntil: until,
            cooldownLeft: until ? Math.ceil((until - now) / 1000) : 0,
          };
        }),
      );

      for (const c of activeCooldowns) this.startCooldown(c.id, c.until);
      for (const p of pendingTimers) {
        const timer = setTimeout(() => {
          this.settleTimers.delete(timer);
          const latest = this.jobs().find((j) => j.id === p.id);
          if (latest && latest.state === 'Queued') {
            this.updateJob(p.id, { state: 'Completed', lastCompletedAt: new Date().toISOString() });
          }
        }, p.delay);
        this.settleTimers.add(timer);
      }
    } catch {
      // Ignore malformed storage state.
    }
  }

  private async runOne(id: JobName): Promise<boolean> {
    const current = this.jobs().find((j) => j.id === id);
    if (!current || !this.network.online() || current.queuing || current.cooldownLeft > 0) return false;

    this.updateJob(id, {
      statusMessage: '',
      errorMessage: '',
      errorKind: null,
      errorOffline: false,
      queuing: true,
    });

    try {
      const result = await firstValueFrom(this.jobService.trigger(id));
      const nowIso = new Date().toISOString();
      const jobId = result.jobId ? String(result.jobId) : null;
      const until = Date.now() + JOB_COOLDOWN_MS;
      const nextRunAt = computeNextRun(current.hour, current.minute, current.weekday);

      this.updateJob(id, {
        queuing: false,
        state: 'Queued',
        lastRunAt: nowIso,
        lastRunId: jobId,
        lastCompletedAt: null,
        nextRunAt,
        statusMessage: `${result.message}${jobId ? ` Job #${jobId}.` : ''}`,
      });
      this.startCooldown(id, until);

      const timer = setTimeout(() => {
        this.settleTimers.delete(timer);
        const latest = this.jobs().find((j) => j.id === id);
        if (latest && latest.state === 'Queued') {
          this.updateJob(id, {
            state: 'Completed',
            lastCompletedAt: new Date().toISOString(),
          });
        }
      }, 1500);
      this.settleTimers.add(timer);
      return true;
    } catch (err: unknown) {
      const httpErr = err as { status?: number; error?: { cooldownUntil?: string } };
      if (httpErr?.status === 409 && httpErr.error?.cooldownUntil) {
        const until = Date.parse(httpErr.error.cooldownUntil);
        this.updateJob(id, {
          queuing: false,
          errorKind: 'cooldown',
          errorOffline: false,
          errorMessage: `${current.name} is already queued. Try again when the countdown ends.`,
        });
        this.startCooldown(id, until);
      } else if (httpErr?.status === 0 || !this.network.online()) {
        this.updateJob(id, {
          queuing: false,
          errorKind: 'offline',
          errorOffline: true,
          errorMessage: "You're offline. Reconnect to run this check.",
        });
      } else {
        this.updateJob(id, {
          queuing: false,
          errorKind: 'error',
          errorOffline: false,
          errorMessage: `Couldn't queue ${current.name}. ${errorMessage(err)}`,
        });
      }
      return false;
    }
  }

  private startCooldown(id: JobName, untilMs: number) {
    if (!(untilMs > Date.now())) return;
    this.updateJob(id, { cooldownUntil: untilMs });
    this.tick();
    this.ticker ??= setInterval(() => this.tick(), 250);
  }

  private tick() {
    const now = Date.now();
    let anyActive = false;

    this.jobs.update((list) =>
      list.map((job) => {
        if (!job.cooldownUntil) return job;
        const left = Math.ceil((job.cooldownUntil - now) / 1000);
        if (left > 0) {
          anyActive = true;
          return { ...job, cooldownLeft: left };
        }
        return {
          ...job,
          cooldownUntil: null,
          cooldownLeft: 0,
          ...(job.errorKind === 'cooldown' ? { errorMessage: '', errorKind: null } : {}),
          statusMessage: `${job.name} can be run again.`,
        };
      }),
    );

    if (!anyActive && this.ticker) {
      clearInterval(this.ticker);
      this.ticker = null;
    }
  }
}
