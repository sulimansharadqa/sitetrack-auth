import { Pipe, PipeTransform } from '@angular/core';

const LABELS: Record<string, string> = {
  ToDo: 'To do',
  InProgress: 'In progress',
  InReview: 'In review',
  OnHold: 'On hold',
  SendForReview: 'Send for review',
};

@Pipe({ name: 'enumLabel' })
export class EnumLabelPipe implements PipeTransform {
  transform(value: string | null | undefined): string {
    return value ? (LABELS[value] ?? value) : '';
  }
}