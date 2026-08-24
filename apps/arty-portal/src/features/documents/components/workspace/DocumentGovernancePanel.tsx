import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function DocumentGovernancePanel(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Governance
    </Typography>


    <Typography
     color="text.secondary"
    >
     Reviews, approvals, publishing, and audit history.
    </Typography>


   </CardContent>

  </Card>

 )

}
