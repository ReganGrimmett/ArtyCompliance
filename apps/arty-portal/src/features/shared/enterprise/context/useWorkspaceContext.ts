import {
useContext,
} from "react"

import {
WorkspaceContextStore,
} from "./WorkspaceContextModel"


export function useWorkspaceContext(){

const context =
useContext(
WorkspaceContextStore,
)

if(!context){

throw new Error(
"useWorkspaceContext must be used inside WorkspaceContextProvider",
)

}

return context

}
