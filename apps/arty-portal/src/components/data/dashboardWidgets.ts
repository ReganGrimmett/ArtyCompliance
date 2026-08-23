export interface DashboardWidgetDefinition {
    id: string;
    title: string;
    description?: string;
    size:
        | "small"
        | "medium"
        | "large";
}
