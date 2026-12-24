import { Pipe, PipeTransform } from '@angular/core';
import { environment } from '../../../environments/environment';

// Uploaded files come back as "/uploads/...". They live on the API server, not on Angular.
@Pipe({ name: 'fileUrl' })
export class FileUrlPipe implements PipeTransform {
  transform(path: string | null | undefined): string {
    if (!path) return '';
    if (path.startsWith('http') || path.startsWith('data:')) return path;
    const origin = environment.apiUrl.replace(/\/api$/, '');
    return `${origin}/${path.replace(/^\//, '')}`;
  }
}