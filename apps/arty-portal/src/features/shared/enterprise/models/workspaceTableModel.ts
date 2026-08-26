import type {
  ReactNode,
} from "react"


export type WorkspaceSortDirection =
  "asc" |
  "desc"


export type WorkspaceTableRow = {
  id:string
}


export type WorkspaceTableColumn<
  Row extends WorkspaceTableRow = WorkspaceTableRow,
> = {
  field:string
  label:string
  sortable?:boolean
  width?:number
  align?:"left"|"center"|"right"
  getValue?:(row:Row)=>string|number|null|undefined
  renderCell?:(row:Row)=>ReactNode
}


type DefaultWorkspaceRow =
  WorkspaceTableRow & {
    name:string
    status:string
  }


export const defaultWorkspaceColumns:
WorkspaceTableColumn<DefaultWorkspaceRow>[] =
[
  {
    field:"name",
    label:"Name",
    sortable:true,
    getValue:row=>row.name,
  },
  {
    field:"status",
    label:"Status",
    sortable:true,
    getValue:row=>row.status,
  },
]


export type WorkspaceSelectionHandler =
(
  id:string,
)=>void