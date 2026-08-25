import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function ArtifactWorkspaceOverview(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Artifact Workspace
    </Typography>


    <Typography
     color="text.secondary"
    >
     Artifact definitions, collections, packages, and automation.
    </Typography>


   </CardContent>

  </Card>

 )

}
