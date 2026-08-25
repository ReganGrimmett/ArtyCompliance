import {
createContext,
} from "react"

import type {
WorkspaceContext,
} from "../models/workspaceContextModel"


export interface WorkspaceContextState {

context:
WorkspaceContext | null

setContext:
(context:WorkspaceContext)=>void

clearContext:
()=>void

}


export const WorkspaceContextStore =
createContext<WorkspaceContextState | null>(null)
