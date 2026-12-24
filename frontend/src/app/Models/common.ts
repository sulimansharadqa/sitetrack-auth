export interface PageResult<T> {
    items: T[];
    page: number;
    pageSize: number;
    totalCount: number;
    totalPages: number;
}

export interface ProblemDetails {
    status?: number;
    title?: string;
    detail?: string;
    message?: string;
    errors?: Record<string, string[]>;
}

export type Role = 'Admin' | 'Project Manager' | 'Site Engineer';