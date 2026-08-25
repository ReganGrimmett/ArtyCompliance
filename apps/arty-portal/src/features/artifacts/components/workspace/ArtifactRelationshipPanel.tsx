import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function ArtifactRelationshipPanel(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Relationships
    </Typography>


    <Typography
     color="text.secondary"
    >
     Requirements, documents, evidence, and assessments connected to this artifact.
    </Typography>


   </CardContent>

  </Card>

 )

}
