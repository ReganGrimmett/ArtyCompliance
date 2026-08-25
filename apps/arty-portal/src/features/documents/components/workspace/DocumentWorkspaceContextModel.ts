import {
createContext,
} from "react"

import type {
DocumentWorkspaceState,
} from "../../models/documentWorkspaceModel"

import type {
DocumentWorkspaceSection,
} from "./DocumentWorkspaceSection"


export interface DocumentWorkspaceContextValue {

document:
DocumentWorkspaceState

section:
DocumentWorkspaceSection

canEdit:
boolean

}


export const DocumentWorkspaceContext =
createContext<
DocumentWorkspaceContextValue | undefined
>(undefined)
