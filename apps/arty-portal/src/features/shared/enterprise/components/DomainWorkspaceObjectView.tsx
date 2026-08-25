import ComplianceWorkspaceTable from "./ComplianceWorkspaceTable"

export default function DomainWorkspaceObjectView(
props:{
title:string
objects:{
id:string
name:string
status:string
}[]
}
){

return (

<section>

<h2>
{props.title}
</h2>

<ComplianceWorkspaceTable
objects={props.objects}
/>

</section>

)

}
