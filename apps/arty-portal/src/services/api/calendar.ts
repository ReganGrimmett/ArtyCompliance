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
