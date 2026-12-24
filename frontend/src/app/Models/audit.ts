export interface AuditLogDto {
    id: number;
    userId: number;
    userName: string;
    action: string;
    entityName: string;
    entityId: number | null;
    details: string | null;
    timestamp: string;
}