import WorkspaceObjectTable from "./WorkspaceObjectTable"

export default function ComplianceWorkspaceTable(
props:{
objects:{
id:string
name:string
status:string
}[]
}
){

return (

<WorkspaceObjectTable
rows={props.objects}
/>

)

}
