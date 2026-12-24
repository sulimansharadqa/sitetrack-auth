import { Pipe, PipeTransform } from '@angular/core';

// The server stores UTC. Everyone on site reads Amman time.
@Pipe({ name: 'siteDate' })
export class SiteDatePipe implements PipeTransform {
  transform(value: string | null | undefined, withTime = false): string {
    if (!value) return '';
    return new Intl.DateTimeFormat('en-GB', {
      timeZone: 'Asia/Amman',
      day: 'numeric',
      month: 'short',
      year: 'numeric',
      ...(withTime ? { hour: '2-digit', minute: '2-digit' } : {}),
    }).format(new Date(value));
  }
}