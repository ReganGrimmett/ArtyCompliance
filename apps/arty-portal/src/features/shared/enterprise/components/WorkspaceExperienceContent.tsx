import WorkspaceFilterBar from "./WorkspaceFilterBar"
import WorkspaceObjectTable from "./WorkspaceObjectTable"
import WorkspaceDetailPanel from "./WorkspaceDetailPanel"

export default function WorkspaceExperienceContent(
props:{
title:string
description:string
}
){

return (

<section>

<WorkspaceFilterBar />

<WorkspaceObjectTable
rows={[
{
id:"1",
name:props.title,
status:"Active"
}
]}
/>

<WorkspaceDetailPanel
title={props.title}
details={props.description}
/>

</section>

)

}
