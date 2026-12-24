export interface MemberDto {
    projectId: number;
    userId: number;
    fullName: string;
    email: string;
    photoUrl: string | null;
    projectRole: string;
    joinedAt: string;
}

export interface AddMemberDto {
    userId: number;
    projectRole: string;
}