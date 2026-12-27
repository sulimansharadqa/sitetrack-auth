import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { CommentService } from '../../../Core/Services/comment-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { CommentDto } from '../../../Models/comment';
import { Dialog } from '../../Components/dialog/dialog';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

const textControl = () =>
  new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(1000)] });

@Component({
  imports: [ReactiveFormsModule, SiteDatePipe, FileUrlPipe, Dialog],
  selector: 'app-comment-thread',
  styleUrl: './comment-thread.css',
  templateUrl: './comment-thread.html',
})
export class CommentThread implements OnInit {
  private commentService = inject(CommentService);
  private toast = inject(ToastService);
  auth = inject(AuthService);

  readonly taskId = input.required<number>();
  comments = signal<CommentDto[]>([]);
  editing = signal<CommentDto | null>(null);
  deleting = signal<CommentDto | null>(null);

  form = new FormGroup({ text: textControl() });
  editForm = new FormGroup({ text: textControl() });

  ngOnInit(): void {
    this.load();
  }

  load() {
    this.commentService.getForTask(this.taskId()).subscribe({
      next: (comments) => this.comments.set(comments),
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }

  initials(name: string) {
    return name.split(/\s+/).slice(0, 2).map((word) => word[0]).join('').toUpperCase();
  }

  add() {
    const text = this.form.controls.text.value.trim();
    if (this.form.invalid || !text) return;
    this.commentService.create(this.taskId(), text).subscribe({
      next: () => {
        this.form.reset();
        this.toast.success('Comment posted');
        this.load();
      },
      error: (error) => this.toast.error(errorMessage(error)),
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
