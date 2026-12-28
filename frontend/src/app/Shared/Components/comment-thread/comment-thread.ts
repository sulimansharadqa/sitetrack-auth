import { Component, ElementRef, inject, input, OnInit, signal, viewChild } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { NetworkService } from '../../../Core/Services/network-service';
import { CommentService } from '../../../Core/Services/comment-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { CommentDto } from '../../../Models/comment';
import { Dialog } from '../../Components/dialog/dialog';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';

const textControl = () =>
  new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(1000)] });

@Component({
  imports: [ReactiveFormsModule, FileUrlPipe, Dialog],
  selector: 'app-comment-thread',
  styleUrl: './comment-thread.css',
  templateUrl: './comment-thread.html',
  host: { '(document:click)': 'menu.set(0)', '(document:keydown.escape)': 'menu.set(0)' },
})
export class CommentThread implements OnInit {
  private commentService = inject(CommentService);
  private toast = inject(ToastService);
  auth = inject(AuthService);

  readonly taskId = input.required<number>();
  readonly readOnly = input(false);
  network = inject(NetworkService);
  private list = viewChild<ElementRef<HTMLElement>>('list');
  menu = signal(0);
  discarding = signal(false);
  private kept: CommentDto | null = null;

  closeEdit() {
    const comment = this.editing();
    if (!comment) return;
    this.editing.set(null);
    if ((this.editForm.controls.text.value ?? '') !== comment.text) {
      this.kept = comment;
      this.discarding.set(true);
    }
  }

  discard() {
    this.kept = null;
    this.discarding.set(false);
  }

  keepEditing() {
    this.editing.set(this.kept);
    this.discarding.set(false);
  }
  loaded = signal(false);
  loadError = signal(false);
  posting = signal(false);
  formError = signal('');
  comments = signal<CommentDto[]>([]);
  editing = signal<CommentDto | null>(null);
  deleting = signal<CommentDto | null>(null);

  form = new FormGroup({ text: textControl() });
  editForm = new FormGroup({ text: textControl() });

  private get draftKey() {
    return `st-draft-comment-${this.taskId()}-${this.auth.userId()}`;
  }

  ngOnInit() {
    try {
      this.form.controls.text.setValue(sessionStorage.getItem(this.draftKey) ?? '');
    } catch {}
    this.form.controls.text.valueChanges.subscribe((text) => {
      this.formError.set('');
      try {
        sessionStorage.setItem(this.draftKey, text ?? '');
      } catch {}
    });
    this.load();
  }

  load() {
    this.loadError.set(false);
    this.commentService.getForTask(this.taskId()).subscribe({
      next: (list) => {
        this.comments.set([...list].sort((a, b) => a.createdAt.localeCompare(b.createdAt)));
        this.loaded.set(true);
        setTimeout(() => {
          const box = this.list()?.nativeElement;
          if (box) box.scrollTop = box.scrollHeight;
        });
      },
      error: () => this.loadError.set(true),
    });
  }

  initials(name: string) {
    return name.split(/\s+/).slice(0, 2).map((word) => word[0]).join('').toUpperCase();
  }

  when(date: string) {
    return new Intl.DateTimeFormat('en-GB', { dateStyle: 'long', timeStyle: 'short', timeZone: 'Asia/Amman' }).format(new Date(date));
  }

  preview(text: string) {
    return text.length > 60 ? text.slice(0, 60) + '…' : text;
  }

  toggleMenu(event: Event, id: number) {
    event.stopPropagation();
    // The menu is position: fixed, so it is placed next to its button.
    const button = event.currentTarget as HTMLElement;
    const pop = button.nextElementSibling as HTMLElement;
    const r = button.getBoundingClientRect();
    pop.style.top = `${r.bottom + 4}px`;
    pop.style.left = `${Math.max(8, r.right - 120)}px`;
    this.menu.update((open) => (open === id ? 0 : id));
  }

  add() {
    if (this.posting() || this.readOnly() || !this.network.online()) return;
    const text = (this.form.controls.text.value ?? '').trim();
    if (!text) {
      this.formError.set('Write a comment before posting.');
      return;
    }
    this.posting.set(true);
    this.commentService.create(this.taskId(), text).subscribe({
      next: () => {
        this.posting.set(false);
        this.form.reset({ text: '' });
        this.toast.success('Comment posted');
        this.load();
      },
      error: (error) => {
        this.posting.set(false);
        this.formError.set(errorMessage(error));
      },
    });
  }

  startEdit(comment: CommentDto) {
    this.editForm.setValue({ text: comment.text });
    this.editing.set(comment);
  }

  saveEdit() {
    const text = this.editForm.controls.text.value.trim();
    const comment = this.editing();
    if (!comment || this.editForm.invalid || !text) return;
    this.commentService.update(comment.id, text).subscribe({
      next: () => {
        this.editing.set(null);
        this.toast.success('Comment saved');
        this.load();
      },
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }

  remove() {
    const comment = this.deleting();
    if (!comment) return;
    this.commentService.delete(comment.id).subscribe({
      next: () => {
        this.deleting.set(null);
        this.toast.success('Comment deleted');
        this.load();
      },
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }
}
