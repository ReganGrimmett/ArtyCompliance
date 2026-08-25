import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function FindingWorkspace(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{fontWeight:700}}
    >
     Findings Workspace
    </Typography>

    <Typography color="text.secondary">
     Findings, risks, remediation, and approvals.
    </Typography>

   </CardContent>

  </Card>

 )

}
