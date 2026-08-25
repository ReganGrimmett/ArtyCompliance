import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function EnterpriseRelationshipPanel(){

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
     Connected compliance objects.
    </Typography>

   </CardContent>

  </Card>

 )

}
