import {
    useEffect,
    useState,
} from "react"


import {
    Alert,
    Box,
    Card,
    CardContent,
    CircularProgress,
    Stack,
    Typography,
} from "@mui/material"


import {
    getEvidenceWorkspace,
    type EvidenceWorkspaceReadModel,
} from "../../services/api/evidenceWorkspace"


import {
    useArtySession,
} from "../../auth/ArtySessionContext"



export default function EvidenceWorkspacePage(){

const {
    context,
} =
useArtySession()


const [
    workspace,
    setWorkspace,
] =
useState<EvidenceWorkspaceReadModel | null>(
    null,
)


const [
    loading,
    setLoading,
] =
useState(false)


const [
    error,
    setError,
] =
useState<string | null>(
    null,
)


const organizationId =
    context?.targetOrganizationId ?? null



useEffect(()=>{

if(!organizationId){

    return

}


let active=true



const load =
    async()=>{

        setLoading(true)
        setError(null)


        try{

            const result =
                await getEvidenceWorkspace(
                    organizationId,
                )


            if(active){

                setWorkspace(result)

            }

        }
        catch{

            if(active){

                setError(
                    "Unable to load evidence workspace.",
                )

            }

        }
        finally{

            if(active){

                setLoading(false)

            }

        }

    }



void load()



return ()=>{

active=false

}


},[
organizationId,
])



if(loading){

return <CircularProgress />

}



if(error){

return (

<Alert severity="error">
{error}
</Alert>

)

}



if(!workspace){

return (

<Alert severity="info">
Select an organization workspace.
</Alert>

)

}



return (

<Stack spacing={2.5}>


<Box>

<Typography
variant="h4"
>
Evidence Workspace
</Typography>


<Typography
color="text.secondary"
>
Organization evidence health and review status
</Typography>


{context && (

<Typography
variant="body2"
color="text.secondary"
sx={{
mt:1,
}}
>
Access mode: {context.role}
</Typography>

)}

</Box>



<Box
sx={{
display:"grid",
gridTemplateColumns:{
xs:"1fr",
md:"repeat(2,minmax(0,1fr))",
xl:"repeat(4,minmax(0,1fr))",
},
gap:2,
}}
>


<Card variant="outlined">

<CardContent>

<Typography
variant="caption"
color="text.secondary"
>
EVIDENCE HEALTH
</Typography>


<Typography
variant="h5"
>
{workspace.evidenceHealthPercent}%
</Typography>

</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography
variant="caption"
color="text.secondary"
>
TOTAL EVIDENCE
</Typography>


<Typography
variant="h5"
>
{workspace.totalEvidenceItems}
</Typography>

</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography
variant="caption"
color="text.secondary"
>
APPROVED
</Typography>


<Typography
variant="h5"
>
{workspace.approvedEvidenceItems}
</Typography>

</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography
variant="caption"
color="text.secondary"
>
PENDING REVIEW
</Typography>


<Typography
variant="h5"
>
{workspace.pendingReviewItems}
</Typography>

</CardContent>

</Card>


</Box>


</Stack>

)

}
