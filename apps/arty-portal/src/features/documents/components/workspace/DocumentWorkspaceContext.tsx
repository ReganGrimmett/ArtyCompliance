import {
  createContext,
  useContext,
} from "react"

import type {
  DocumentWorkspaceState,
} from "../../models/documentWorkspaceModel"

import type {
  DocumentWorkspaceSection,
} from "./DocumentWorkspaceSection"


interface Context {
  document:DocumentWorkspaceState
  section:DocumentWorkspaceSection
  canEdit:boolean
}


const DocumentWorkspaceContext =
  createContext<Context | undefined>(
    undefined,
  )


export function DocumentWorkspaceProvider({
  value,
  children,
}:{
  value:Context
  children:React.ReactNode
}){

  return (
    <DocumentWorkspaceContext.Provider
      value={value}
    >
      {children}
    </DocumentWorkspaceContext.Provider>
  )
}


export function useDocumentWorkspace(){

  const context =
    useContext(
      DocumentWorkspaceContext,
    )

  if(!context){
    throw new Error(
      "DocumentWorkspaceProvider missing",
    )
  }

  return context
}
