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

  private pressedOutside = false;

  private outside(event: MouseEvent) {
    const element = this.box().nativeElement;
    if (event.target !== element) return false;
    const r = element.getBoundingClientRect();
    return event.clientX < r.left || event.clientX > r.right || event.clientY < r.top || event.clientY > r.bottom;
  }

  // The press must start outside too, so dragging a text selection does not close.
  press(event: PointerEvent) {
    this.pressedOutside = this.outside(event);
  }

  clickOutside(event: MouseEvent) {
    const element = this.box().nativeElement;
    // Typed text survives a stray tap; the close button still discards it.
    const edited = [...element.querySelectorAll<HTMLInputElement | HTMLTextAreaElement>('input, textarea')].some((f) => f.value !== f.defaultValue);
    if (this.pressedOutside && this.outside(event) && !edited) element.close();
  }

  constructor() {
    effect(() => {
      const element = this.box().nativeElement;
      if (this.open() && !element.open) element.showModal();
      if (!this.open() && element.open) element.close();
    });
  }
}