declare module 'frappe-gantt' {
    interface GanttTask {
        id: string;
        name: string;
        start: string;
        end: string;
        custom_class?: string;
    }

    // Only the members the timeline page uses.
    export default class Gantt {
        constructor(element: Element, tasks: GanttTask[], options?: Record<string, unknown>);
        $popup_wrapper: HTMLElement;
        $container: HTMLElement;
        config: { column_width: number; view_mode: { name: string } };
        options: { column_width: number };
        dates: Date[];
        change_view_mode(mode: string, keepPosition?: boolean): void;
        show_popup(position: { x: number; y: number }): void;
        set_scroll_position?: (date?: unknown) => void;
        date_at(x: number): Date;
        x_of(date: Date): number;
    }
}
