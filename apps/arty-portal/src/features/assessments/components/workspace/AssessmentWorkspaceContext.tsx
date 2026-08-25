import {
useState,
} from "react"

import type {
ReactNode,
} from "react"

import {
AssessmentWorkspaceContext,
} from "./AssessmentWorkspaceContextModel"

import {
createAssessmentWorkspacePermissionContext,
} from "../../models/assessmentWorkspacePermissionContext"

import {
normalizeAssessmentWorkspaceSection,
} from "../../models/assessmentWorkspaceRouteState"


interface Props {

workspace:
import("../../../../services/api/assessmentWorkspace").AssessmentWorkspaceReadModel

organizationId:
string

assessmentId:
string

execution:
import("../../../../services/api/assessmentExecution").AssessmentExecutionWorkspace

children:
ReactNode

}


export function AssessmentWorkspaceProvider({
workspace,
organizationId,
assessmentId,
execution,
children,
}:Props){

const [
section,
setSection,
]=useState(
normalizeAssessmentWorkspaceSection(
new URLSearchParams(window.location.search)
.get("section") ?? undefined,
),
)


const permissionContext =
createAssessmentWorkspacePermissionContext(
{
canViewWorkspace:true,
},
)


return (

<AssessmentWorkspaceContext.Provider

value={{
workspace,
organizationId,
assessmentId,
execution,
section,
setSection,
permissionContext,
}}

>

{children}

</AssessmentWorkspaceContext.Provider>

)

}
