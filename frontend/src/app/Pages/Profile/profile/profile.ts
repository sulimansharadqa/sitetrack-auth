import { Component, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { ImageResize } from '../../../Core/Services/image-resize';
import { applyServerErrors, errorMessage } from '../../../Core/Services/api-error';
import { ToastService } from '../../../Core/Services/toast-service';
import { UserService } from '../../../Core/Services/user-service';
import { UserDto } from '../../../Models/user';
import { Dialog } from '../../../Shared/Components/dialog/dialog';
import { FileUrlPipe } from '../../../Shared/Pipes/file-url-pipe';
import { AuthService } from '../../../Core/Services/auth-service';

@Component({
  imports: [ReactiveFormsModule, Dialog, FileUrlPipe],
  selector: 'app-profile',
  styleUrl: './profile.css',
  templateUrl: './profile.html',
})
export class Profile implements OnInit, OnDestroy {
  private users = inject(UserService);
  private toast = inject(ToastService);
  private images = inject(ImageResize);
    protected auth = inject(AuthService);

  menuOpen = signal(false);
  cameraOpen = signal(false);
  stream = signal<MediaStream | null>(null);

  me = signal<UserDto | null>(null);
  error = signal('');
  saving = signal(false);

  form = new FormGroup({
    fullName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
    email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email, Validators.maxLength(150)] }),
    phoneNumber: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(20)] }),
    jobTitle: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
  });

  passwordForm = new FormGroup({
    currentPassword: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    newPassword: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(8)] }),
    confirmNewPassword: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });

  ngOnInit(): void {
    this.users.getMe().subscribe({
      next: (user) => {
        this.me.set(user);
        this.form.patchValue(user);
      },
      error: (error) => this.error.set(errorMessage(error)),
    });
  }

  save() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.users
      .updateProfile(this.form.getRawValue())
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (user) => {
          this.me.set(user);
          this.toast.success('Profile saved.');
        },
        error: (error) => {
          applyServerErrors(this.form, error);
          this.toast.error(errorMessage(error));
        },
      });
  }

  pickFile(event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (file) this.uploadPhoto(file);
  }

  async openCamera() {
    this.menuOpen.set(false);
    this.cameraOpen.set(true);
    try {
      const stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'user' } });
      this.stopCamera();
      // The dialog may have been closed while the browser was asking for permission
      if (this.cameraOpen()) this.stream.set(stream);
      else stream.getTracks().forEach((track) => track.stop());
    } catch {
      this.cameraOpen.set(false);
      this.toast.error('Could not open the camera. Allow camera access or upload a photo.');
    }
  }

  capture(video: HTMLVideoElement) {
    if (!video.videoWidth) return;
    const canvas = document.createElement('canvas');
    canvas.width = video.videoWidth;
    canvas.height = video.videoHeight;
    canvas.getContext('2d')!.drawImage(video, 0, 0);
    canvas.toBlob((blob) => {
      if (blob) this.uploadPhoto(new File([blob], 'camera.jpg', { type: 'image/jpeg' }));
    }, 'image/jpeg');
    this.closeCamera();
  }

  closeCamera() {
    this.cameraOpen.set(false);
    this.stopCamera();
  }

  ngOnDestroy(): void {
    this.closeCamera();
  }

  private stopCamera() {
    this.stream()?.getTracks().forEach((track) => track.stop());
    this.stream.set(null);
  }

  private async uploadPhoto(file: File) {
    let small: File;
    try {
      small = await this.images.resize(file);
    } catch {
      this.toast.error(`Could not read ${file.name}. Choose a photo.`);
      return;
    }
    this.users.uploadPhoto(small).subscribe({
      next: (user) => {
        this.me.set(user);
        this.toast.success('Photo updated.');
      },
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }

  changePassword() {
    const value = this.passwordForm.getRawValue();
    if (this.passwordForm.invalid || value.newPassword !== value.confirmNewPassword) {
      this.passwordForm.markAllAsTouched();
      this.toast.error('Check the passwords: at least 8 characters and both must match.');
      return;
    }
    this.users.changePassword(value).subscribe({
      next: () => {
        this.passwordForm.reset();
        this.toast.success('Password changed.');
      },
      error: (error) => this.toast.error(errorMessage(error)),
    });
  }
}