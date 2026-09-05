import {
    useEffect,
    useState,
} from "react"

import {
    Alert,
    Box,
    Card,
    CardContent,
    Chip,
    CircularProgress,
    Stack,
    Typography,
} from "@mui/material"


import {
    getOrganizationWorkspace,
    type OrganizationWorkspaceReadModel,
} from "../../services/api/organizationWorkspace"


import {
    useArtySession,
} from "../../auth/ArtySessionContext"

import {
    useWorkspaceCapabilities,
} from "../shared/enterprise/hooks/useWorkspaceCapabilities"



export default function OrganizationWorkspacePage(){

const {
    context,
} =
useArtySession()

 const {
    can,
} =
useWorkspaceCapabilities()


const canManageOrganizations =
    can(
        "canManageOrganizations",
    )

const [
    workspace,
    setWorkspace,
] =
useState<OrganizationWorkspaceReadModel | null>(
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

if(
    !canManageOrganizations ||
    !organizationId
){
    return
}


let active=true


const load =
    async()=>{

        setLoading(true)
        setError(null)


        try{

            const result =
                await getOrganizationWorkspace(
                    organizationId,
                )


            if(active){
                setWorkspace(result)
            }

        }
        catch{

            if(active){
                setError(
                    "Unable to load organization workspace.",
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
canManageOrganizations,
organizationId,
])



if(!canManageOrganizations){

return (

<Stack spacing={2}>

<Alert severity="warning">

You do not have access to this workspace.

</Alert>

</Stack>

)

}


if(loading){

return (

<Box
sx={{
display:"grid",
placeItems:"center",
minHeight:240,
}}
>

<CircularProgress />

</Box>

)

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

<Stack
direction={{
xs:"column",
md:"row",
}}
spacing={1.5}
sx={{
justifyContent:"space-between",
alignItems:{
xs:"flex-start",
md:"center",
},
}}
>

<Box>

<Typography
variant="h4"
>

{workspace.organizationName}

</Typography>


<Typography
color="text.secondary"
>

Organization compliance workspace

</Typography>

</Box>


{context && (

<Chip
variant="outlined"
color="primary"
label={
context.role
}
/>

)}

</Stack>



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


<Card
variant="outlined"
>

<CardContent>

<Typography
variant="caption"
color="text.secondary"
>

READINESS

</Typography>


<Typography
variant="h5"
>

{workspace.readinessPercent}%

</Typography>

</CardContent>

</Card>



<Card
variant="outlined"
>

<CardContent>

<Typography
variant="caption"
color="text.secondary"
>

ACTIVE ASSESSMENTS

</Typography>


<Typography
variant="h5"
>

{workspace.activeAssessments}

</Typography>

</CardContent>

</Card>



<Card
variant="outlined"
>

<CardContent>

<Typography
variant="caption"
color="text.secondary"
>

EVIDENCE

</Typography>


<Typography
variant="h5"
>

{workspace.evidenceItems}

</Typography>

</CardContent>

</Card>



<Card
variant="outlined"
>

<CardContent>

<Typography
variant="caption"
color="text.secondary"
>

OPEN FINDINGS

</Typography>


<Typography
variant="h5"
>

{workspace.openFindings}

</Typography>

</CardContent>

</Card>


</Box>


</Stack>

)

}
