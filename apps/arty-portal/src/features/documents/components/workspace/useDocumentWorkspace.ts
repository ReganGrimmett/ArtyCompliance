import {
useContext,
} from "react"

import {
DocumentWorkspaceContext,
} from "./DocumentWorkspaceContextModel"


export function useDocumentWorkspace(){

const context =
useContext(
DocumentWorkspaceContext,
)

if(!context){

throw new Error(
"useDocumentWorkspace must be used inside DocumentWorkspaceProvider",
)

}

return context

}
