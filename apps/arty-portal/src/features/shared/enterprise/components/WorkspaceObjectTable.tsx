export interface WorkspaceRow {

id:string

name:string

status:string

}


export default function WorkspaceObjectTable(
props:{
rows:WorkspaceRow[]
}
){

return (

<table>

<tbody>

{
props.rows.map(
row =>
<tr key={row.id}>

<td>
{row.name}
</td>

<td>
{row.status}
</td>

</tr>
)
}

</tbody>

</table>

)

}
