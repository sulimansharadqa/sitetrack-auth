export interface DocumentDto {
    id: number;
    projectId: number;
    name: string;
    category: string;
    fileUrl: string;
    version: number;
    uploadedByName: string;
    uploadedAt: string;
}