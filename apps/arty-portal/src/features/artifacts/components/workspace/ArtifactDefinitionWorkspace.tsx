import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function ArtifactDefinitionWorkspace(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Artifact Definition
    </Typography>


    <Typography color="text.secondary">
     Provider controlled artifact metadata, relationships, and versions.
    </Typography>

   </CardContent>

  </Card>

 )

}
