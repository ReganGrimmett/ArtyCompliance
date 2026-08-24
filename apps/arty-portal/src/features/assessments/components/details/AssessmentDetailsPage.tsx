import {
  Stack,
} from "@mui/material"

import AssessmentMetadataPanel from "./AssessmentMetadataPanel"
import AssessmentScopePanel from "./AssessmentScopePanel"
import AssessmentTechnologyScopePanel from "./AssessmentTechnologyScopePanel"
import AssessmentServiceAgreementPanel from "./AssessmentServiceAgreementPanel"
import AssessmentResourcePanel from "./AssessmentResourcePanel"
import AssessmentC3PAOPanel from "./AssessmentC3PAOPanel"

export default function AssessmentDetailsPage() {

  return (
    <Stack spacing={3}>
      <AssessmentMetadataPanel />
      <AssessmentScopePanel />
      <AssessmentTechnologyScopePanel />
      <AssessmentServiceAgreementPanel />
      <AssessmentResourcePanel />
      <AssessmentC3PAOPanel />
    </Stack>
  )
}
