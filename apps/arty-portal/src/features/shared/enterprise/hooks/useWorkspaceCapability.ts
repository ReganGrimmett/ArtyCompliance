import {
useMemo,
} from "react"

import {
getWorkspaceCapability,
} from "../workspaceCapabilityResolver"


export function useWorkspaceCapability(
workspaceId:string,
){

return useMemo(
()=>getWorkspaceCapability(workspaceId),
[workspaceId],
)

}
