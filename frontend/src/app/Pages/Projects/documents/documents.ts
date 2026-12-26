import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, ElementRef, inject, input, OnInit, signal, viewChild } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ImageResize } from '../../../Core/Services/image-resize';
import { ProjectService } from '../../../Core/Services/project-service';
import { DocumentService } from '../../../Core/Services/document-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { DocumentDto } from '../../../Models/document';
import { ProjectDetail } from '../../../Models/project';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

const MAX_BYTES = 2 * 1024 * 1024;
const CATEGORY_KEY = 'st-doc-category';

@Component({
  imports: [NgTemplateOutlet, ReactiveFormsModule, FileUrlPipe, SiteDatePipe],
  selector: 'app-documents',
  styleUrl: './documents.css',
  templateUrl: './documents.html',
})
export class Documents implements OnInit {
  private documentService = inject(DocumentService);
  private toast = inject(ToastService);
  private auth = inject(AuthService);
  private projectService = inject(ProjectService);
  private images = inject(ImageResize);

  readonly projectId = input.required<string>();

  documents = signal<DocumentDto[]>([]);
  error = signal('');
  saving = signal(false);
  loading = signal(true);
  project = signal<ProjectDetail | null>(null);
  expanded = signal(new Set<string>());
  changedId = signal(0);
  fileStatus = signal('');
  fileError = signal('');
  private file: File | null = null;
  private box = viewChild.required<ElementRef<HTMLDialogElement>>('box');
  private picker = viewChild.required<ElementRef<HTMLInputElement>>('picker');

  readonly categories = ['Drawings', 'Permits', 'Contracts', 'Specifications', 'Photos', 'Other'];

  isReadOnly = computed(() => this.project()?.status === 'Completed');
  canUpload = computed(() => {
    const project = this.project();
    if (!project || this.isReadOnly()) return false;
    const me = this.auth.userId();
    return this.auth.isAdmin() || project.managerId === me || project.members.some((m) => m.userId === me);
  });

  // Same file name uploaded again becomes the next version.
  groups = computed(() => {
    const map = new Map<string, DocumentDto[]>();
    const newest = [...this.documents()].sort((a, b) => b.uploadedAt.localeCompare(a.uploadedAt) || b.version - a.version);
    for (const doc of newest) {
      map.set(doc.name, [...(map.get(doc.name) ?? []), doc]);
    }
    return [...map.values()];
  });

  search = signal('');
  listOpen = signal(false);
  active = signal(-1);
  shown = computed(() => {
    const query = this.search().trim().toLowerCase();
    return this.groups().filter((versions) => versions[0].name.toLowerCase().includes(query));
  });
  options = computed(() => {
    // A chosen name still lists every document.
    const chosen = this.groups().some((versions) => versions[0].name === this.search());
    return (chosen ? this.groups() : this.shown()).map((versions) => versions[0].name);
  });

  form = new FormGroup({
    category: new FormControl('Drawings', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
  });

  ngOnInit(): void {
    this.projectService.getById(Number(this.projectId())).subscribe({
      next: (project) => this.project.set(project),
      error: (error) => this.toast.error(errorMessage(error)),
    });
    this.load();
  }

  load() {
    this.error.set('');
    this.documentService
      .getByProject(Number(this.projectId()))
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (documents) => this.documents.set(documents),
        error: (error) => this.error.set(errorMessage(error, 'Could not load documents.')),
      });
  }

  type(value: string) {
    this.search.set(value);
    this.listOpen.set(true);
    this.active.set(-1);
  }

  choose(name: string) {
    this.search.set(name);
    this.listOpen.set(false);
    this.active.set(-1);
  }

  onKey(event: KeyboardEvent) {
    const list = this.options();
    if (event.key === 'Escape' && this.listOpen()) {
      event.preventDefault();
      this.listOpen.set(false);
    } else if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      this.listOpen.set(true);
      const step = event.key === 'ArrowDown' ? 1 : -1;
      if (list.length) this.active.set((this.active() + step + list.length) % list.length);
    } else if (event.key === 'Enter' && this.listOpen() && list[this.active()]) {
      event.preventDefault();
      this.choose(list[this.active()]);
    }
  }

  toggle(name: string) {
    const open = new Set(this.expanded());
    if (!open.delete(name)) open.add(name);
    this.expanded.set(open);
  }

  open() {
    const saved = localStorage.getItem(CATEGORY_KEY);
    this.form.controls.category.setValue(saved && this.categories.includes(saved) ? saved : 'Drawings');
    this.file = null;
    this.picker().nativeElement.value = '';
    this.fileStatus.set('');
    this.fileError.set('');
    this.box().nativeElement.showModal();
  }

  pick(source: HTMLInputElement) {
    const file = source.files?.[0] ?? null;
    this.file = file;
    this.fileStatus.set('');
    this.fileError.set(file ? this.problem(file) : '');
    if (!file || this.fileError()) return;
    // Photos are saved as JPEG, so the stored name uses .jpg.
    const photo = file.type.startsWith('image/');
    const name = photo ? file.name.replace(/\.\w+$/, '') + '.jpg' : file.name;
    const known = this.documents().some((d) => d.name === name);
    this.fileStatus.set(
      `${file.name}, ${this.size(file.size)}. ${known ? 'Saved as a new version of this document.' : 'Saved as a new document.'}${photo ? ' Photo shrinks before upload.' : ''}`,
    );
  }

  async upload() {
    let file = this.file;
    if (!file) return this.fileError.set('Choose a file.');
    if (this.problem(file)) return this.fileError.set(this.problem(file));
    this.saving.set(true);
    try {
      if (file.type.startsWith('image/')) file = await this.images.resize(file);
    } catch {
      this.saving.set(false);
      return this.fileError.set('Could not shrink this photo to 2 MB. Choose a smaller one.');
    }
    const category = this.form.controls.category.value;
    localStorage.setItem(CATEGORY_KEY, category);
    this.documentService
      .upload(Number(this.projectId()), category, file)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (saved) => {
          this.box().nativeElement.close();
          this.toast.success(`${saved.name} uploaded as version ${saved.version}`);
          this.changedId.set(saved.id);
          this.search.set('');
          this.load();
        },
        error: (error) => this.fileError.set(errorMessage(error)),
      });
  }

  // Photos are shrunk before upload, so only other files need the size check.
  private problem(file: File) {
    if (!/\.(pdf|jpe?g|png|webp)$/i.test(file.name)) return 'Only PDF, JPG, PNG or WebP files can be uploaded.';
    if (!file.type.startsWith('image/') && file.size > MAX_BYTES) {
      return `This file is ${this.size(file.size)}. The limit is 2 MB. Choose a smaller file, or send a photo of the page.`;
    }
    return '';
  }

  private size(bytes: number) {
    return bytes < 1048576 ? `${Math.ceil(bytes / 1024)} KB` : `${(bytes / 1048576).toFixed(1)} MB`;
  }
}
