export interface NotificationDto {
    id: number;
    userId: number;
    title: string;
    message: string;
    link: string | null;
    isRead: boolean;
    createdAt: string;
}

export interface UserNotifications {
    notifications: NotificationDto[];
    unreadCount: number;
}