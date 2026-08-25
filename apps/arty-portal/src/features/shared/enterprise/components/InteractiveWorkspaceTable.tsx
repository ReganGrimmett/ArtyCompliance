import {
Table,
TableBody,
TableCell,
TableHead,
TableRow,
} from "@mui/material"

import type {
WorkspaceSelectionHandler,
WorkspaceTableColumn,
} from "../models/workspaceTableModel"


export default function InteractiveWorkspaceTable(
props:{
title?:string
columns:WorkspaceTableColumn[]
rows:{
id:string
name:string
status:string
}[]
onSelect:WorkspaceSelectionHandler
}
){

return (

<Table>

<TableHead>

<TableRow>

{
props.columns.map(
column =>
<TableCell key={column.field}>
{column.label}
</TableCell>
)
}

</TableRow>

</TableHead>


<TableBody>

{
props.rows.map(
row =>
<TableRow
key={row.id}
hover
onClick={
()=>props.onSelect(row.id)
}
sx={{
cursor:"pointer",
}}
>

<TableCell>
{row.name}
</TableCell>

<TableCell>
{row.status}
</TableCell>

</TableRow>
)
}

</TableBody>

</Table>

)

}
