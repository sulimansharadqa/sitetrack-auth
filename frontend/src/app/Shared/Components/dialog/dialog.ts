import { Component, ElementRef, effect, input, output, viewChild } from '@angular/core';

@Component({
  imports: [],
  selector: 'app-dialog',
  styleUrl: './dialog.css',
  templateUrl: './dialog.html',
})
export class Dialog {
  readonly title = input.required<string>();
  readonly open = input(false);
  readonly closed = output<void>();

  private box = viewChild.required<ElementRef<HTMLDialogElement>>('box');

  constructor() {
    effect(() => {
      const element = this.box().nativeElement;
      if (this.open() && !element.open) element.showModal();
      if (!this.open() && element.open) element.close();
    });
  }
}