import { ProjectStatus } from '../Models/project';

export const PROJECT_TABS: Record<ProjectStatus, { css: string; icon: string }> = {
  Planning: { css: 'planning', icon: 'g-p-planning' },
  Active: { css: 'active', icon: 'g-prog' },
  OnHold: { css: 'hold', icon: 'g-p-hold' },
  Completed: { css: 'completed', icon: 'g-done' },
};

// Days are counted on the Amman calendar, same as the dates shown.
export function daysUntil(date: string): number {
  const today = new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Amman' }).format(new Date());
  return Math.round((Date.parse(date.slice(0, 10)) - Date.parse(today)) / 86_400_000);
}

export function dueText(endDate: string): string {
  const days = daysUntil(endDate);
  if (days === 0) return 'Due today';
  const count = `${Math.abs(days)} ${Math.abs(days) === 1 ? 'day' : 'days'}`;
  return days > 0 ? `Due in ${count}` : `${count} late`;
}
