import {
apiClient,
} from "./client"



export type NotificationReadModel = {

notificationId:string

organizationId:string

category:string

severity:string

title:string

message:string

isRead:boolean

createdAtUtc:string

}



export async function getNotifications(
organizationId:string,
){

const response =
await apiClient.get<NotificationReadModel[]>(
`/api/organizations/${organizationId}/notifications`,
)

return response.data

}
