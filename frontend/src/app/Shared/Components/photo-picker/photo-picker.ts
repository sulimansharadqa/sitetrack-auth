import { afterNextRender, Component, computed, ElementRef, inject, input, OnDestroy, output, signal, viewChild } from '@angular/core';
import { ImageResize } from '../../../Core/Services/image-resize';
import { ToastService } from '../../../Core/Services/toast-service';
import { createPhotoPicker, setToast } from '../../template-ui/template-ui';

interface Photo {
  file: File;
  preview: string;
}

@Component({
  imports: [],
  selector: 'app-photo-picker',
  styleUrl: './photo-picker.css',
  templateUrl: './photo-picker.html',
})
export class PhotoPicker implements OnDestroy {
  private images = inject(ImageResize);
  private toast = inject(ToastService);

  readonly label = input('Photo');
  readonly max = input(1);
  readonly filesChange = output<File[]>();

  readonly inputId = 'photos-' + Math.random().toString(36).slice(2);
  photos = signal<Photo[]>([]);

  private file = viewChild.required<ElementRef<HTMLInputElement>>('file');
  private picker?: ReturnType<typeof createPhotoPicker>;
  pending = signal(0);
  waiting = computed(() => Array.from({ length: this.pending() }, (_, i) => i));

  constructor() {
    afterNextRender(() => {
      setToast((message: string) => this.toast.error(message));
      this.picker = createPhotoPicker({
        input: this.file().nativeElement,
        shape: 'rect',
        aspect: 4 / 3,
        outWidth: 1200,
        title: 'Add report photo',
        editTitle: 'Adjust report photo',
        cameraTitle: 'Take report photo',
        fileName: 'report-photo.jpg',
        getAspect: undefined,
        onDelete: undefined,
        onSave: (file: File) => this.add([file]),
        onMulti: (files: File[]) => this.add(files),
      });
    });
  }

  // Closes the camera or editor if the page is left while one is open.
  ngOnDestroy() {
    document.querySelectorAll<HTMLDialogElement>('body > dialog.st-sheet').forEach((d) => d.close());
  }

  open() {
    if (this.photos().length + this.pending() >= this.max()) return this.full();
    this.picker?.openActions();
  }

  private full() {
    this.toast.error(`${this.max()} photos at most.`);
  }

  // Every photo still goes through the 1600px / 2MB resize.
  async add(files: File[]) {
    const chosen = files.slice(0, Math.max(0, this.max() - this.photos().length - this.pending()));
    if (chosen.length < files.length) this.full();
    this.pending.update((n) => n + chosen.length);
    for (const file of chosen) {
      try {
        const small = await this.images.resize(file);
        this.photos.update((list) => [...list, { file: small, preview: URL.createObjectURL(small) }]);
      } catch {
        this.toast.error(`Could not read ${file.name}. Choose a photo.`);
      }
      this.pending.update((n) => n - 1);
      this.emit();
    }
  }

  remove(index: number) {
    URL.revokeObjectURL(this.photos()[index].preview);
    this.photos.update((list) => list.filter((_, i) => i !== index));
    this.emit();
  }

  private emit() {
    this.filesChange.emit(this.photos().map((p) => p.file));
  }
}