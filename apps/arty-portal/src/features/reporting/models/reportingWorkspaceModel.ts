export interface ReportingMetric {

id:string

label:string

value:string

scope:string

}


export const reportingMetricsPreview:

ReportingMetric[]=[

{
id:"metric-001",
label:"Assessment Completion",
value:"72%",
scope:"Organization",
},

{
id:"metric-002",
label:"Evidence Readiness",
value:"86%",
scope:"Organization",
},

{
id:"metric-003",
label:"Open Findings",
value:"14",
scope:"Organization",
},

{
id:"metric-004",
label:"Provider Assessments",
value:"24",
scope:"Provider",
},

]


export interface ReportingTrend {

period:string

value:string

}


export const assessmentTrendPreview:

ReportingTrend[]=[

{
period:"Q1",
value:"45%",
},

{
period:"Q2",
value:"63%",
},

{
period:"Q3",
value:"72%",
},

]
