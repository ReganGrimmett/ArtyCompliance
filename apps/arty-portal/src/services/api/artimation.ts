import {
apiClient,
} from "./client"



export type ArtimationRunnerReadModel = {

runnerId:string

runnerType:string

status:string

lastHeartbeatUtc:string

}



export type ArtimationExecutionReadModel = {

executionId:string

assessmentId:string

automationName:string

status:string

startedAtUtc:string

}



export type ArtimationCaptureActivityReadModel = {

executionId:string

capturedArtifacts:number

capturedScreenshots:number

generatedAtUtc:string

}



export async function getArtimationRunners(){

const response =
await apiClient.get<ArtimationRunnerReadModel[]>(
"/api/artimation/runners",
)

return response.data

}



export async function getArtimationExecutions(
assessmentId:string,
){

const response =
await apiClient.get<ArtimationExecutionReadModel[]>(
`/api/artimation/assessments/${assessmentId}/executions`,
)

return response.data

}
