export type TaskStatus = 'ToDo' | 'InProgress' | 'InReview' | 'Done' | 'Blocked';
export type TaskPriority = 'Low' | 'Medium' | 'High' | 'Critical';
export type TaskAction = 'Start' | 'SendForReview' | 'Approve' | 'Return' | 'Block' | 'Unblock';

export interface TaskDto {
    id: number;
    projectId: number;
    projectName: string;
    title: string;
    description: string | null;
    phase: string;
    assigneeId: number;
    assigneeName: string;
    assigneePhotoUrl: string | null;
    priority: TaskPriority;
    status: TaskStatus;
    startDate: string;
    dueDate: string;
    completedAt: string | null;
    returnReason: string | null;
    isOverdue: boolean;
    commentsCount: number;
}

export interface SaveTaskDto {
    title: string;
    description: string | null;
    phase: string;
    assigneeId: number;
    priority: TaskPriority;
    startDate: string;
    dueDate: string;
}

export interface TaskFilter {
    assigneeId: string;
    phase: string;
    status: string;
    overdueOnly: boolean;
}