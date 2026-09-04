import {
 Button,
 Card,
 CardContent,
 Dialog,
 DialogActions,
 DialogContent,
 DialogTitle,
 Stack,
 Typography,
} from "@mui/material"

import {
 useState,
} from "react"

import {
 retireArtifactWorkspaceDefinition,
} from "../../models/artifactWorkspaceCommands"


type Props = {

 artifactId?:string

 organizationId?:string

 concurrencyToken?:string

 onEdit?:()=>void

 onRetire?:()=>void

 onDelete?:()=>void

}


export default function ArtifactLifecycleActionsPanel(
props:Props,
){

async function retireArtifact(){

if(
!props.organizationId ||
!props.artifactId ||
!props.concurrencyToken
){

setMessage(
"Missing lifecycle security context."
)

return

}

setLoading(true)

setMessage("")

try {

await retireArtifactWorkspaceDefinition(
props.organizationId,
props.artifactId,
props.concurrencyToken,
)

setMessage(
"Artifact retired successfully."
)

props.onRetire?.()

}
catch {

setMessage(
"Artifact retirement failed."
)

}
finally {

setLoading(false)

}

}

const [
confirmDelete,
setConfirmDelete,
] =
useState(false)


const [
confirmRetire,
setConfirmRetire,
] =
useState(false)


const [
loading,
setLoading,
] =
useState(false)


const [
message,
setMessage,
] =
useState("")


return (

<Card variant="outlined">

<CardContent>

<Stack spacing={2}>


<Typography
sx={{
fontWeight:700,
}}
>
Artifact Lifecycle Actions
</Typography>


<Stack
direction="row"
spacing={1}
>


<Button
variant="outlined"
disabled={!props.artifactId}
onClick={
props.onEdit
}
>
Edit
</Button>


<Button
variant="outlined"
disabled={!props.artifactId}
onClick={
()=>setConfirmRetire(true)
}
>
Retire
</Button>


<Button
variant="outlined"
color="error"
disabled={!props.artifactId}
onClick={
()=>setConfirmDelete(true)
}
>
Delete
</Button>


</Stack>


<Typography>
{message}
</Typography>

</Stack>

</CardContent>


<Dialog
open={confirmRetire}
onClose={
()=>setConfirmRetire(false)
}
>

<DialogTitle>
Retire Artifact
</DialogTitle>

<DialogContent>
<Typography>
Retiring removes the artifact from active availability while preserving historical records.
</Typography>
</DialogContent>

<DialogActions>

<Button
onClick={
()=>setConfirmRetire(false)
}
>
Cancel
</Button>

<Button
variant="contained"
disabled={loading}
onClick={
()=>{
setConfirmRetire(false)
retireArtifact()
}
}
>
Confirm Retire
</Button>

</DialogActions>

</Dialog>


<Dialog
open={confirmDelete}
onClose={
()=>setConfirmDelete(false)
}
>

<DialogTitle>
Delete Artifact Definition
</DialogTitle>

<DialogContent>
<Typography>
Deletion requires confirmation and should preserve audit history according to retention rules.
</Typography>
</DialogContent>

<DialogActions>

<Button
onClick={
()=>setConfirmDelete(false)
}
>
Cancel
</Button>

<Button
color="error"
variant="contained"
onClick={
()=>{
setConfirmDelete(false)
props.onDelete?.()
}
}
>
Confirm Delete
</Button>

</DialogActions>

</Dialog>


</Card>

)

}

