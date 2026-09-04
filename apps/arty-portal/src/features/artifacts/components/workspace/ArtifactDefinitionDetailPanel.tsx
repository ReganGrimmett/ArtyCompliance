import {
  Button,
  Card,
  CardContent,
  Chip,
  Divider,
  Stack,
  Tabs,
  Tab,
  Typography,
} from "@mui/material"

import {
  useState,
} from "react"

import ArtifactDefinitionVersionHistory from "./ArtifactDefinitionVersionHistory"
import ArtifactDefinitionStudio from "./ArtifactDefinitionStudio"
import ArtifactRelationshipPanel from "./ArtifactRelationshipPanel"
import ArtifactWorkspaceSummaryHeader from "./ArtifactWorkspaceSummaryHeader"
import ArtifactWorkspaceContextBar from "./ArtifactWorkspaceContextBar"
import ArtifactEvidenceWorkspaceExperience from "./ArtifactEvidenceWorkspaceExperience"
type ArtifactDetail = {

  id:string

  key:string

  status:string

  sourceType:string

  version?:string

  frameworkMappings?:string[]

  createdAtUtc?:string

  updatedAtUtc?:string

  concurrencyToken?:string

}


type Props = {

  organizationId?:string

  artifact?:ArtifactDetail

  actions?:React.ReactNode

  onEdit?:()=>void

  onRetire?:()=>void

  onPublish?:()=>void

}


function MetadataCard(
props:{
title:string
children:React.ReactNode
}
){

return (

<Card
variant="outlined"
>

<CardContent>

<Stack spacing={1}>

<Typography
variant="subtitle2"
sx={{
fontWeight:700,
}}
>

{props.title}

</Typography>

{props.children}

</Stack>

</CardContent>

</Card>

)

}


export default function ArtifactDefinitionDetailPanel(
props:Props,
){

const [
tab,
setTab,
] = useState(0)


const artifact =
props.artifact


if(!artifact){

return (

<Card
variant="outlined"
>

<CardContent>

<Typography
color="text.secondary"
>

Select an artifact definition to view governance details.

</Typography>

</CardContent>

</Card>

)

}


return (

<Stack spacing={3} sx={{ width:"100%" }}>


<Card
variant="outlined"
>

<CardContent>

<Stack spacing={2}>


<Stack
direction="row"
sx={{
justifyContent:"space-between",
alignItems:"flex-start",
}}
>


<ArtifactWorkspaceContextBar

artifactName={
artifact.key
}

artifactStatus={
artifact.status
}

/>

<ArtifactWorkspaceSummaryHeader

name={
artifact.key
}

status={
artifact.status
}

sourceType={
artifact.sourceType
}

version={
artifact.version
}

/>


<Stack
direction="row"
spacing={1}
>

{
props.onEdit &&

<Button
variant="outlined"
size="small"
onClick={props.onEdit}
>
Edit
</Button>

}


{
props.onPublish &&

<Button
variant="contained"
size="small"
onClick={props.onPublish}
>
Publish
</Button>

}


{
props.onRetire &&

<Button
variant="outlined"
color="warning"
size="small"
onClick={props.onRetire}
>
Retire
</Button>

}

</Stack>


</Stack>


<Divider />


<Chip
label={
artifact.status
}
sx={{
width:"fit-content",
}}
/>


</Stack>

</CardContent>

</Card>



<Tabs
value={tab}
onChange={
(_,value)=>
setTab(value)
}
>

<Tab label="Overview" />

<Tab label="Evidence" />

<Tab label="Relationships" />

<Tab label="Versions" />

<Tab label="Assessments" />

<Tab label="Activity" />

</Tabs>



{
tab === 0 &&

<Stack spacing={2}>


<MetadataCard
title="Definition Identity"
>

<Typography>
Key: {artifact.key}
</Typography>


<Typography>
Source: {artifact.sourceType}
</Typography>


</MetadataCard>



<MetadataCard
title="Governance State"
>

<Typography>
Status: {artifact.status}
</Typography>


<Typography>
Current Version: {artifact.version ?? "Not published"}
</Typography>

</MetadataCard>


</Stack>

}



{
tab === 1 &&

<ArtifactEvidenceWorkspaceExperience

organizationId={
props.organizationId
}

artifactDefinitionId={
  artifact.id
}

/>

}



{
tab === 2 &&

<ArtifactRelationshipPanel />

}



{
tab === 3 &&

<ArtifactDefinitionVersionHistory

organizationId={
  props.organizationId ?? ""
}

artifactDefinitionId={
  artifact.id
}

/>

}



{
tab === 4 &&

<MetadataCard
title="Assessment Usage"
>

<Typography
color="text.secondary"
>

Assessment references will appear here.

</Typography>

</MetadataCard>

}



{
tab === 5 &&

<MetadataCard
title="Activity History"
>

<Typography
color="text.secondary"
>

Audit activity timeline foundation.

</Typography>

</MetadataCard>

}


{
tab === 6 &&

<ArtifactDefinitionStudio

initialValue={{
name:
artifact.key,

artifactType:
artifact.sourceType,

}}

 />

}


</Stack>

)

}

