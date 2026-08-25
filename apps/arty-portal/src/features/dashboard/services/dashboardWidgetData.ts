import type {
    DashboardReadModel,
} from "./dashboardService"


export interface DashboardWidgetData {

    readiness:string

    evidence:string

    findings:string

}


export function mapDashboardWidgetData(
    model:DashboardReadModel,
):DashboardWidgetData{

return {

readiness:
    `${model.readinessPercent}%`,

evidence:
    `${model.evidenceHealthPercent}%`,

findings:
    String(
        model.openFindings,
    ),

}

}
