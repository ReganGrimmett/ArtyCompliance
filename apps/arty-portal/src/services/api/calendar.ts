import {
apiClient,
} from "./client"



export type CalendarEventReadModel = {

eventId:string

organizationId:string

eventType:string

title:string

startUtc:string

endUtc:string

status:string

}



export type ResourceScheduleReadModel = {

resourceId:string

scheduledEvents:number

availableSlots:number

generatedAtUtc:string

}



export async function getCalendarEvents(
organizationId:string,
){

const response =
await apiClient.get<CalendarEventReadModel[]>(
`/api/organizations/${organizationId}/calendar/events`,
)

return response.data

}



export async function getResourceSchedule(
resourceId:string,
){

const response =
await apiClient.get<ResourceScheduleReadModel>(
`/api/calendar/resources/${resourceId}/schedule`,
)

return response.data

}

export type OperatingCalendarEntry = {
  id: string; assessmentId: string | null; title: string; kindKey: string
  status: string; atUtc: string; timeZoneId: string
}
export type OperatingCalendarPage = {
  skip: number; take: number; total: number; items: OperatingCalendarEntry[]
}
export type ArtimationCalendarKind = 'Planned' | 'Occurrences' | 'Observations'
export type ArtimationCalendarEntry = {
  key: string; kind: string; scheduleId: string; scheduleVersionId: string
  name: string; assessmentId: string | null; atUtc: string; status: string
  configurationStatus: string; throughUtc: string | null; rangeDisposition: string | null
  jobId: string | null; runState: string | null; diagnosticCode: string | null; nextAttemptAtUtc: string | null
}
export type ArtimationCalendarPage = {
  kind: ArtimationCalendarKind; fromUtc: string; toUtc: string
  items: ArtimationCalendarEntry[]; hasMore: boolean; continuation: string | null
}
export async function getOperatingCalendarPage(organizationId: string, fromUtc: string, toUtc: string,
  skip = 0, signal?: AbortSignal) {
  return (await apiClient.get<OperatingCalendarPage>(`/api/organizations/${organizationId}/calendar/workspace`,
    { params: { fromUtc, toUtc, skip, take: 25 }, signal })).data
}
export async function getArtimationCalendarPage(organizationId: string, fromUtc: string, toUtc: string,
  kind: ArtimationCalendarKind, continuation?: string, signal?: AbortSignal) {
  return (await apiClient.get<ArtimationCalendarPage>(`/api/organizations/${organizationId}/calendar/artimation`,
    { params: { fromUtc, toUtc, kind, continuation, take: 25 }, signal })).data
}
