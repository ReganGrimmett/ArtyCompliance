import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function FrameworkWorkspaceOverview(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Framework Workspace
    </Typography>


    <Typography color="text.secondary">
     Framework metadata, versions, relationships, and usage.
    </Typography>


   </CardContent>

  </Card>

 )

}
