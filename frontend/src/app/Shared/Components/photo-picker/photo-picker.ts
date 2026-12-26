import { Component, inject, input, output, signal } from '@angular/core';
import { ImageResize } from '../../../Core/Services/image-resize';
import { ToastService } from '../../../Core/Services/toast-service';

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
export class PhotoPicker {
  private images = inject(ImageResize);
  private toast = inject(ToastService);

  readonly label = input('Photo');
  readonly max = input(1);
  readonly filesChange = output<File[]>();

  readonly inputId = 'photos-' + Math.random().toString(36).slice(2);
  photos = signal<Photo[]>([]);
  busy = signal(false);

  async pick(event: Event) {
    const element = event.target as HTMLInputElement;
    const chosen = Array.from(element.files ?? []).slice(0, this.max() - this.photos().length);
    element.value = '';
    this.busy.set(true);
    for (const file of chosen) {
      try {
        const small = await this.images.resize(file);
        this.photos.update((list) => [...list, { file: small, preview: URL.createObjectURL(small) }]);
      } catch {
        this.toast.error(`Could not read ${file.name}. Choose a photo.`);
      }
    }
    this.busy.set(false);
    this.emit();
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