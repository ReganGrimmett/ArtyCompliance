import {
  Box,
  Card,
  Typography,
} from "@mui/material"

import {
  useAssessmentWorkspace,
} from "./AssessmentWorkspaceContext"


export default function AssessmentWorkspaceOverviewMetrics() {

 const {
  workspace,
 } = useAssessmentWorkspace()


 return (

  <Box
    sx={{
      display: "grid",
      gridTemplateColumns: {
        xs: "1fr",
        md: "repeat(3, 1fr)",
      },
      gap: 2,
    }}
  >

   <Card sx={{p:2}}>
    <Typography variant="subtitle2">
      Lifecycle
    </Typography>
    <Typography>
      {workspace.lifecycleStatus}
    </Typography>
   </Card>


   <Card sx={{p:2}}>
    <Typography variant="subtitle2">
      QA Status
    </Typography>
    <Typography>
      {workspace.qaStatus}
    </Typography>
   </Card>


   <Card sx={{p:2}}>
    <Typography variant="subtitle2">
      Progress
    </Typography>
    <Typography>
      Assessment tracking active
    </Typography>
   </Card>


  </Box>

 )

}
