import { HttpErrorResponse } from '@angular/common/http';
import { FormGroup } from '@angular/forms';
import { ProblemDetails } from '../../Models/common';

// Turns any API error into one readable sentence.
export function errorMessage(error: unknown, fallback = 'Something went wrong. Please try again.'): string {
    if (!(error instanceof HttpErrorResponse)) return fallback;
    if (error.status === 0) return 'Cannot reach the server.';
    const problem = error.error as ProblemDetails | null;
    const firstFieldError = problem?.errors ? Object.values(problem.errors)[0]?.[0] : undefined;
    return firstFieldError ?? problem?.detail ?? problem?.message ?? problem?.title ?? fallback;
}

// The API sends field names like "Title". Our form controls are named "title".
export function applyServerErrors(form: FormGroup, error: unknown): void {
    if (!(error instanceof HttpErrorResponse)) return;
    const errors = (error.error as ProblemDetails | null)?.errors ?? {};
    for (const [field, messages] of Object.entries(errors)) {
        const name = field.charAt(0).toLowerCase() + field.slice(1);
        form.get(name)?.setErrors({ server: messages[0] });
        form.get(name)?.markAsTouched();
    }
}