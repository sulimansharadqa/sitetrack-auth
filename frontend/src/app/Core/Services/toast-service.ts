import { Service, signal } from '@angular/core';

export type ToastType = 'success' | 'error';

export interface Toast {
    id: number;
    type: ToastType;
    message: string;
}

@Service()
export class ToastService {
    private nextId = 1;
    private toasts = signal<Toast[]>([]);
    readonly items = this.toasts.asReadonly();

    success(message: string) {
        this.show('success', message);
    }

    error(message: string) {
        this.show('error', message);
    }

    remove(id: number) {
        this.toasts.update((list) => list.filter((t) => t.id !== id));
    }

    private show(type: ToastType, message: string) {
        const toast: Toast = { id: this.nextId++, type, message };
        this.toasts.update((list) => [...list, toast]);
        setTimeout(() => this.remove(toast.id), 5000);
    }
}