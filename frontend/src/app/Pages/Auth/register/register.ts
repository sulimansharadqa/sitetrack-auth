import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { applyServerErrors, errorMessage } from '../../../Core/Services/api-error';
import { AuthService } from '../../../Core/Services/auth-service';
import { ToastService } from '../../../Core/Services/toast-service';
import { passwordsMatch } from '../../../Shared/passwords-match';

@Component({
    imports: [ReactiveFormsModule, RouterLink],
    selector: 'app-register',
    styleUrl: '../login/login.css',
    templateUrl: './register.html',
})
export class Register {
    private auth = inject(AuthService);
    private router = inject(Router);
    private toast = inject(ToastService);

    loading = signal(false);
    error = signal('');

    form = new FormGroup(
        {
            fullName: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
            email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
            phoneNumber: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
            jobTitle: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
            password: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(8)] }),
            confirmPassword: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
        },
        { validators: passwordsMatch },
    );

    submit() {
        this.error.set('');
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }
        this.loading.set(true);
        this.auth
            .register(this.form.getRawValue())
            .pipe(finalize(() => this.loading.set(false)))
            .subscribe({
                next: () => {
                    this.toast.success('Account created. Sign in to continue.');
                    this.router.navigateByUrl('/login');
                },
                error: (error) => {
                    applyServerErrors(this.form, error);
                    if (error.status === 409) {
                        this.form.controls.email.setErrors({ server: errorMessage(error) });
                    } else if (this.form.valid) {
                        this.error.set(errorMessage(error, 'Registration failed. Try again.'));
                    }
                },
            });
    }
}