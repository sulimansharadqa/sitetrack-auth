export type SnagSeverity = 'Minor' | 'Major' | 'Critical';
export type SnagStatus = 'Open' | 'Assigned' | 'Fixed' | 'Closed';

export interface SnagDto {
    id: number;
    projectId: number;
    projectName: string;
    title: string;
    location: string;
    severity: SnagSeverity;
    status: SnagStatus;
    photoUrl: string;
    afterPhotoUrl: string | null;
    reopenReason: string | null;
    dueDate: string | null;
    closedAt: string | null;
    createdAt: string;
    reportedById: number;
    reportedByName: string;
    assignedToId: number | null;
    assignedToName: string | null;
}