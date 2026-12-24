export interface CommentDto {
    id: number;
    taskId: number;
    authorId: number;
    authorName: string;
    authorPhotoUrl: string | null;
    text: string;
    createdAt: string;
    updatedAt: string | null;
}

export interface AdminCommentDto extends CommentDto {
    taskTitle: string;
    projectId: number;
    projectName: string;
}