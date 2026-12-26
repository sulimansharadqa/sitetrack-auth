
import { Injectable } from '@angular/core';

const MAX_SIDE = 1600;
const MAX_BYTES = 2 * 1024 * 1024;

@Injectable({
  providedIn: 'root'
})
export class ImageResize {

  // Resize image to at most 1600px and keep it under 2MB.
  async resize(file: File): Promise<File> {
    const image = await createImageBitmap(file);

    const scale = Math.min(
      1,
      MAX_SIDE / Math.max(image.width, image.height)
    );

    const canvas = document.createElement('canvas');

    canvas.width = Math.round(image.width * scale);
    canvas.height = Math.round(image.height * scale);

    const context = canvas.getContext('2d');

    if (!context) {
      image.close();
      throw new Error('Could not create canvas context.');
    }

    context.drawImage(
      image,
      0,
      0,
      canvas.width,
      canvas.height
    );

    image.close();

    let quality = 0.85;
    let blob = await this.toJpeg(canvas, quality);

    while (blob.size >= MAX_BYTES && quality > 0.4) {
      quality = Math.max(0.4, quality - 0.15);
      blob = await this.toJpeg(canvas, quality);
    }

    if (blob.size >= MAX_BYTES) {
      throw new Error('Image is still larger than 2MB.');
    }

    return new File(
      [blob],
      file.name.replace(/\.\w+$/, '') + '.jpg',
      { type: 'image/jpeg' }
    );
  }

  private toJpeg(
    canvas: HTMLCanvasElement,
    quality: number
  ): Promise<Blob> {
    return new Promise((resolve, reject) => {
      canvas.toBlob(
        (blob) => {
          if (blob) {
            resolve(blob);
          } else {
            reject(new Error('Image conversion failed.'));
          }
        },
        'image/jpeg',
        quality
      );
    });
  }
}
