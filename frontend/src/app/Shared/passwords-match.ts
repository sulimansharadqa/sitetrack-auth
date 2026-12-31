import { ValidatorFn } from '@angular/forms';

// For forms that have "password" and "confirmPassword" controls.
export const passwordsMatch: ValidatorFn = (form) =>
    form.get('password')?.value === form.get('confirmPassword')?.value ? null : { mismatch: true };