import WorkspaceEmptyState from "./WorkspaceEmptyState"

import {
useWorkspaceBoundary,
} from "../hooks/useWorkspaceBoundary"


export default function WorkspaceBoundaryGuard(
props:{
children:React.ReactNode
}
){

const {
hasWorkspace,
}=useWorkspaceBoundary()


if(!hasWorkspace){

return (

<WorkspaceEmptyState

message="Select a workspace before accessing compliance data."

/>

)

}


return (

<>

{props.children}

</>

)

}
