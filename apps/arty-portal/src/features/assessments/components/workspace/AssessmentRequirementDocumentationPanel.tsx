import {
  Button,
  Card,
  CardContent,
  Divider,
  Stack,
  TextField,
  Typography,
} from "@mui/material"

import {
  useState,
} from "react"

import type {
  AssessmentExecutionNode,
} from "../../../../services/api/assessmentExecution"


interface Props {
  node: AssessmentExecutionNode
}


export default function AssessmentRequirementDocumentationPanel({
  node,
}: Props) {

  const [
    organizationStatement,
    setOrganizationStatement,
  ] = useState("")


  const [
    providerStatement,
    setProviderStatement,
  ] = useState("")


  return (
    <Stack spacing={2}>

      <Typography
        variant="subtitle1"
        sx={{
          fontWeight: 700,
        }}
      >
        Documentation
      </Typography>


      <Card variant="outlined">
        <CardContent>

          <Typography
            variant="subtitle2"
            sx={{
              fontWeight: 700,
            }}
          >
            Organization Implementation Statement
          </Typography>

          <Typography
            variant="caption"
            color="text.secondary"
          >
            Requirement: {node.code}
          </Typography>


          <TextField
            fullWidth
            multiline
            minRows={4}
            value={organizationStatement}
            onChange={(event) =>
              setOrganizationStatement(
                event.target.value,
              )
            }
            placeholder="Describe how the organization implements this requirement."
            sx={{
              mt: 2,
            }}
          />


        </CardContent>
      </Card>



      <Card variant="outlined">
        <CardContent>

          <Typography
            variant="subtitle2"
            sx={{
              fontWeight: 700,
            }}
          >
            Provider SRM Statement
          </Typography>


          <TextField
            fullWidth
            multiline
            minRows={4}
            value={providerStatement}
            onChange={(event) =>
              setProviderStatement(
                event.target.value,
              )
            }
            placeholder="Provider implementation guidance statement."
            sx={{
              mt: 2,
            }}
          />


          <Stack
            direction="row"
            spacing={1}
            sx={{
              mt: 2,
            }}
          >

            <Button
              variant="outlined"
            >
              Import Provider Template
            </Button>


          </Stack>


        </CardContent>
      </Card>



      <Card variant="outlined">
        <CardContent>

          <Typography
            variant="subtitle2"
            sx={{
              fontWeight: 700,
            }}
          >
            Related Documents
          </Typography>


          <Typography
            variant="body2"
            color="text.secondary"
          >
            SSP sections, policies, procedures, and assessment documents linked to this requirement.
          </Typography>


          <Divider
            sx={{
              my: 2,
            }}
          />


          <Button
            variant="outlined"
          >
            Link Document
          </Button>


          <Button
            variant="outlined"
            sx={{
              ml: 1,
            }}
          >
            Open SSP Section
          </Button>


        </CardContent>
      </Card>


    </Stack>
  )
}
