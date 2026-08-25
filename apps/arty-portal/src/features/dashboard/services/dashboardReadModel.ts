export interface DashboardReadModel {

    organizationId:string

    activeAssessments:number

    readinessPercent:number

    evidenceHealthPercent:number

    openFindings:number

    generatedAtUtc:string

}


export const dashboardReadModelPreview:
DashboardReadModel={

    organizationId:"preview",

    activeAssessments:4,

    readinessPercent:78,

    evidenceHealthPercent:92,

    openFindings:12,

    generatedAtUtc:
        new Date().toISOString(),

}


export function getDashboardReadModel(){

    return dashboardReadModelPreview

}
